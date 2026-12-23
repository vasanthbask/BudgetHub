namespace BudgetHub.Application.Auth;

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(string email, string password, string displayName, CancellationToken ct);
    Task<AuthResult> ConfirmEmailAsync(Guid userId, string token);
    Task<AuthResult> LoginAsync(string email, string password, string? ipAddress, CancellationToken ct);
    Task<AuthResult> RefreshAsync(string refreshToken, string? ipAddress, CancellationToken ct);
    Task LogoutAsync(string refreshToken, CancellationToken ct);
    Task ForgotPasswordAsync(string email, CancellationToken ct);
    Task<AuthResult> ResetPasswordAsync(Guid userId, string token, string newPassword, CancellationToken ct);
    Task<UserProfile?> GetProfileAsync(Guid userId);
}