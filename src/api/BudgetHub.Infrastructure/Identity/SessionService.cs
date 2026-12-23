using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BudgetHub.Infrastructure.Identity;

public enum RotationStatus
{
    Rotated,
    Invalid,
    Conflict
}

public sealed record IssuedRefreshToken(string Value, DateTimeOffset Expires, Guid SessionId);

public sealed record RotationResult(RotationStatus Status, Guid UserId = default, IssuedRefreshToken? Token = null);

public sealed class SessionService(
    IRefreshTokenStore store,
    IOptions<JwtOptions> options,
    TimeProvider clock,
    ILogger<SessionService> logger)
{
    // A token replaced moments ago is treated as two browser tabs racing, not as theft.
    private static readonly TimeSpan RaceWindow = TimeSpan.FromSeconds(10);

    public async Task<IssuedRefreshToken> StartAsync(Guid userId, string? ipAddress, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var (entity, issued) = CreateToken(
            userId, Guid.NewGuid(), now.AddDays(options.Value.SessionDays), ipAddress, now);

        await store.AddAsync(entity, ct);
        return issued;
    }

    public async Task<RotationResult> RotateAsync(string value, string? ipAddress, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var current = await store.FindByHashAsync(Hash(value), ct);

        if (current is null)
        {
            return new RotationResult(RotationStatus.Invalid);
        }

        if (current.RevokedDate is { } revokedDate)
        {
            if (current.ReplacedByTokenId is null)
            {
                return new RotationResult(RotationStatus.Invalid);
            }

            if (now - revokedDate <= RaceWindow)
            {
                return new RotationResult(RotationStatus.Conflict);
            }

            logger.LogWarning(
                "Refresh token reuse detected for user {UserId}. Revoking session {SessionId}.",
                current.UserId, current.SessionId);
            await store.RevokeSessionAsync(current.SessionId, now, ct);
            return new RotationResult(RotationStatus.Invalid);
        }

        if (current.ExpiresDate <= now)
        {
            return new RotationResult(RotationStatus.Invalid);
        }

        var (replacement, issued) = CreateToken(
            current.UserId, current.SessionId, current.SessionExpiresDate, ipAddress, now);

        return await store.ReplaceAsync(current, replacement, now, ct)
            ? new RotationResult(RotationStatus.Rotated, current.UserId, issued)
            : new RotationResult(RotationStatus.Conflict);
    }

    public async Task EndAsync(string value, CancellationToken ct)
    {
        var token = await store.FindByHashAsync(Hash(value), ct);

        if (token is not null)
        {
            await store.RevokeSessionAsync(token.SessionId, clock.GetUtcNow(), ct);
        }
    }

    public Task EndAllAsync(Guid userId, CancellationToken ct) =>
        store.RevokeAllAsync(userId, clock.GetUtcNow(), ct);

    public Task EndSessionAsync(Guid sessionId, CancellationToken ct) =>
        store.RevokeSessionAsync(sessionId, clock.GetUtcNow(), ct);

    public Task<List<RefreshToken>> GetActiveAsync(Guid userId, CancellationToken ct) =>
        store.GetActiveAsync(userId, clock.GetUtcNow(), ct);

    public Task DeleteAllAsync(Guid userId, CancellationToken ct) => store.DeleteAllAsync(userId, ct);

    private (RefreshToken Entity, IssuedRefreshToken Issued) CreateToken(
        Guid userId, Guid sessionId, DateTimeOffset sessionExpires, string? ipAddress, DateTimeOffset now)
    {
        var value = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        var expires = now.AddDays(options.Value.RefreshTokenDays);

        if (expires > sessionExpires)
        {
            expires = sessionExpires;
        }

        var entity = new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = Hash(value),
            SessionId = sessionId,
            SessionExpiresDate = sessionExpires,
            CreatedDate = now,
            ExpiresDate = expires,
            CreatedByIp = ipAddress
        };

        return (entity, new IssuedRefreshToken(value, expires, sessionId));
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}