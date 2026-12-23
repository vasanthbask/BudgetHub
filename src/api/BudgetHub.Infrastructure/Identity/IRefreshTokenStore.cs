namespace BudgetHub.Infrastructure.Identity;

public interface IRefreshTokenStore
{
    Task<RefreshToken?> FindByHashAsync(byte[] hash, CancellationToken ct);
    Task AddAsync(RefreshToken token, CancellationToken ct);

    // Saves both changes together. Returns false if another request used the token first.
    Task<bool> ReplaceAsync(RefreshToken current, RefreshToken replacement, DateTimeOffset now, CancellationToken ct);

    Task RevokeSessionAsync(Guid sessionId, DateTimeOffset now, CancellationToken ct);
    Task RevokeAllAsync(Guid userId, DateTimeOffset now, CancellationToken ct);
    Task<List<RefreshToken>> GetActiveAsync(Guid userId, DateTimeOffset now, CancellationToken ct);
    Task DeleteAllAsync(Guid userId, CancellationToken ct);
}