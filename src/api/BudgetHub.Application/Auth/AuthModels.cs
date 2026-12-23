namespace BudgetHub.Application.Auth;

public enum AuthError
{
    None,
    InvalidCredentials,
    EmailNotConfirmed,
    InvalidToken,
    RefreshConflict,
    PasswordRejected
}

public sealed record AuthTokens(
    string AccessToken,
    DateTimeOffset AccessTokenExpires,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpires);

public sealed record AuthResult(
    AuthError Error,
    AuthTokens? Tokens = null,
    IReadOnlyList<string>? Messages = null)
{
    public static readonly AuthResult Success = new(AuthError.None);
}

public sealed record UserProfile(Guid Id, string Email, string DisplayName, IReadOnlyList<string> Roles);