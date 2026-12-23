using BudgetHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BudgetHub.Infrastructure.Identity;

internal sealed class RefreshTokenStore(AppDbContext db) : IRefreshTokenStore
{
    public Task<RefreshToken?> FindByHashAsync(byte[] hash, CancellationToken ct) =>
        db.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == hash, ct);

    public async Task AddAsync(RefreshToken token, CancellationToken ct)
    {
        db.RefreshTokens.Add(token);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> ReplaceAsync(
        RefreshToken current, RefreshToken replacement, DateTimeOffset now, CancellationToken ct)
    {
        current.RevokedDate = now;
        current.ReplacedByTokenId = replacement.Id;
        db.RefreshTokens.Add(replacement);

        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }

    public Task RevokeSessionAsync(Guid sessionId, DateTimeOffset now, CancellationToken ct) =>
        db.RefreshTokens
            .Where(t => t.SessionId == sessionId && t.RevokedDate == null)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.RevokedDate, now), ct);

    public Task RevokeAllAsync(Guid userId, DateTimeOffset now, CancellationToken ct) =>
        db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedDate == null)
            .ExecuteUpdateAsync(set => set.SetProperty(t => t.RevokedDate, now), ct);

    public Task<List<RefreshToken>> GetActiveAsync(Guid userId, DateTimeOffset now, CancellationToken ct) =>
        db.RefreshTokens
            .AsNoTracking()
            .Where(t => t.UserId == userId && t.RevokedDate == null && t.ExpiresDate > now)
            .ToListAsync(ct);

    public Task DeleteAllAsync(Guid userId, CancellationToken ct) =>
        db.RefreshTokens.Where(t => t.UserId == userId).ExecuteDeleteAsync(ct);
}