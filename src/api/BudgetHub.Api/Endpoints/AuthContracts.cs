using System.ComponentModel.DataAnnotations;

namespace BudgetHub.Api.Endpoints;

public sealed record RegisterRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(128)] string Password,
    [Required, StringLength(100, MinimumLength = 2)] string DisplayName);

public sealed record LoginRequest(
    [Required, StringLength(254)] string Email,
    [Required, StringLength(128)] string Password);

public sealed record ConfirmEmailRequest(
    Guid UserId,
    [Required, StringLength(2000)] string Token);

public sealed record ForgotPasswordRequest(
    [Required, EmailAddress, StringLength(254)] string Email);

public sealed record ResetPasswordRequest(
    Guid UserId,
    [Required, StringLength(2000)] string Token,
    [Required, StringLength(128)] string NewPassword);

public sealed record AccessTokenResponse(string AccessToken, DateTimeOffset ExpiresAt);

public sealed record MessageResponse(string Message);