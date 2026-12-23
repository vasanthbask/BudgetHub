using BudgetHub.Infrastructure.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace BudgetHub.Api.Tests;

public class SessionServiceTests
{
    private static readonly CancellationToken None = CancellationToken.None;
    private readonly FakeClock _clock = new();
    private readonly SessionService _sessions;
    private readonly Guid _userId = Guid.NewGuid();

    public SessionServiceTests()
    {
        _sessions = new SessionService(
            new FakeStore(), Options.Create(new JwtOptions()), _clock, NullLogger<SessionService>.Instance);
    }

    [Fact]
    public async Task Refresh_returns_a_new_token()
    {
        var first = await _sessions.StartAsync(_userId, null, None);

        var result = await _sessions.RotateAsync(first.Value, null, None);

        Assert.Equal(RotationStatus.Rotated, result.Status);
        Assert.Equal(_userId, result.UserId);
        Assert.NotEqual(first.Value, result.Token!.Value);
    }

    [Fact]
    public async Task Racing_tabs_get_a_conflict_and_keep_the_session()
    {
        var first = await _sessions.StartAsync(_userId, null, None);
        var second = await _sessions.RotateAsync(first.Value, null, None);

        var race = await _sessions.RotateAsync(first.Value, null, None);
        var next = await _sessions.RotateAsync(second.Token!.Value, null, None);

        Assert.Equal(RotationStatus.Conflict, race.Status);
        Assert.Equal(RotationStatus.Rotated, next.Status);
    }

    [Fact]
    public async Task Reusing_an_old_token_ends_the_session()
    {
        var first = await _sessions.StartAsync(_userId, null, None);
        var second = await _sessions.RotateAsync(first.Value, null, None);
        _clock.Advance(TimeSpan.FromMinutes(1));

        var stolen = await _sessions.RotateAsync(first.Value, null, None);
        var next = await _sessions.RotateAsync(second.Token!.Value, null, None);

        Assert.Equal(RotationStatus.Invalid, stolen.Status);
        Assert.Equal(RotationStatus.Invalid, next.Status);
    }

    [Fact]
    public async Task Token_expires_after_seven_days()
    {
        var token = await _sessions.StartAsync(_userId, null, None);
        _clock.Advance(TimeSpan.FromDays(7));

        var result = await _sessions.RotateAsync(token.Value, null, None);

        Assert.Equal(RotationStatus.Invalid, result.Status);
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        var token = await _sessions.StartAsync(_userId, null, None);

        await _sessions.EndAsync(token.Value, None);
        var result = await _sessions.RotateAsync(token.Value, null, None);

        Assert.Equal(RotationStatus.Invalid, result.Status);
    }

    private sealed class FakeClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public void Advance(TimeSpan time) => _now += time;

        public override DateTimeOffset GetUtcNow() => _now;
    }



    private sealed class FakeStore : IRefreshTokenStore
    {
        private readonly List<RefreshToken> _tokens = [];

        public Task<RefreshToken?> FindByHashAsync(byte[] hash, CancellationToken ct) =>
            Task.FromResult(_tokens.SingleOrDefault(t => t.TokenHash.SequenceEqual(hash)));

        public Task AddAsync(RefreshToken token, CancellationToken ct)
        {
            _tokens.Add(token);
            return Task.CompletedTask;
        }

        public Task<bool> ReplaceAsync(
            RefreshToken current, RefreshToken replacement, DateTimeOffset now, CancellationToken ct)
        {
            current.RevokedDate = now;
            current.ReplacedByTokenId = replacement.Id;
            _tokens.Add(replacement);
            return Task.FromResult(true);
        }

        public Task RevokeSessionAsync(Guid sessionId, DateTimeOffset now, CancellationToken ct) =>
            Revoke(t => t.SessionId == sessionId, now);

        public Task RevokeAllAsync(Guid userId, DateTimeOffset now, CancellationToken ct) =>
            Revoke(t => t.UserId == userId, now);

        public Task<List<RefreshToken>> GetActiveAsync(Guid userId, DateTimeOffset now, CancellationToken ct) =>
            Task.FromResult(_tokens
                .Where(t => t.UserId == userId && t.RevokedDate is null && t.ExpiresDate > now)
                .ToList());

        public Task DeleteAllAsync(Guid userId, CancellationToken ct)
        {
            _tokens.RemoveAll(t => t.UserId == userId);
            return Task.CompletedTask;
        }

        private Task Revoke(Func<RefreshToken, bool> match, DateTimeOffset now)
        {
            foreach (var token in _tokens.Where(t => match(t) && t.RevokedDate is null))
            {
                token.RevokedDate = now;
            }

            return Task.CompletedTask;
        }
    }
}