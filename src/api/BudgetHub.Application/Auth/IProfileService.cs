namespace BudgetHub.Application.Auth;

public sealed record UserSession(
    Guid Id,
    DateTimeOffset LastUsedDate,
    DateTimeOffset ExpiresDate,
    string? IpAddress,
    bool IsCurrent);

public interface IProfileService
{
    Task<bool> UpdateDisplayNameAsync(Guid userId, string displayName);
    Task<AuthResult> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword, CancellationToken ct);
    Task<IReadOnlyList<UserSession>> GetSessionsAsync(Guid userId, Guid currentSessionId, CancellationToken ct);
    Task<bool> EndSessionAsync(Guid userId, Guid sessionId, CancellationToken ct);
    Task<AuthResult> DeleteAccountAsync(Guid userId, string password, CancellationToken ct);
}