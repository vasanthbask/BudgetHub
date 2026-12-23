using BudgetHub.Api.Security;
using BudgetHub.Application.Auth;

namespace BudgetHub.Api.Endpoints;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/auth").WithTags("Auth");
        var credentials = group.MapGroup("").RequireRateLimiting(RateLimits.Credentials);
        var session = group.MapGroup("")
            .RequireRateLimiting(RateLimits.Session)
            .AddEndpointFilter<SameOriginFilter>();

        credentials.MapPost("/register", RegisterAsync).WithSummary("Creates an account and emails a confirmation link.");
        credentials.MapPost("/confirm-email", ConfirmEmailAsync).WithSummary("Confirms an email address.");
        credentials.MapPost("/login", LoginAsync).WithSummary("Returns an access token and sets the refresh cookie.");
        credentials.MapPost("/forgot-password", ForgotPasswordAsync).WithSummary("Emails a password reset link.");
        credentials.MapPost("/reset-password", ResetPasswordAsync).WithSummary("Sets a new password.");

        session.MapPost("/refresh", RefreshAsync).WithSummary("Replaces the refresh cookie and returns a new access token.");
        session.MapPost("/logout", LogoutAsync).WithSummary("Ends the current session.");

        return app;
    }

    private static async Task<IResult> RegisterAsync(RegisterRequest request, IAuthService auth, CancellationToken ct)
    {
        var result = await auth.RegisterAsync(request.Email, request.Password, request.DisplayName, ct);

        return result.Error == AuthError.None
            ? Results.Accepted(value: new MessageResponse("Check your email to continue."))
            : ToProblem(result, passwordField: nameof(request.Password));
    }

    private static async Task<IResult> ConfirmEmailAsync(ConfirmEmailRequest request, IAuthService auth)
    {
        var result = await auth.ConfirmEmailAsync(request.UserId, request.Token);
        return result.Error == AuthError.None ? Results.NoContent() : ToProblem(result);
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request, IAuthService auth, HttpContext context, CancellationToken ct)
    {
        var result = await auth.LoginAsync(request.Email, request.Password, GetIpAddress(context), ct);
        return ToTokenResult(context, result);
    }

    private static async Task<IResult> RefreshAsync(IAuthService auth, HttpContext context, CancellationToken ct)
    {
        if (RefreshCookie.Read(context.Request) is not { Length: > 0 } refreshToken)
        {
            return ToProblem(new AuthResult(AuthError.InvalidToken), StatusCodes.Status401Unauthorized);
        }

        var result = await auth.RefreshAsync(refreshToken, GetIpAddress(context), ct);

        if (result.Error == AuthError.InvalidToken)
        {
            RefreshCookie.Delete(context.Response);
            return ToProblem(result, StatusCodes.Status401Unauthorized);
        }

        return ToTokenResult(context, result);
    }

    private static async Task<IResult> LogoutAsync(IAuthService auth, HttpContext context, CancellationToken ct)
    {
        if (RefreshCookie.Read(context.Request) is { Length: > 0 } refreshToken)
        {
            await auth.LogoutAsync(refreshToken, ct);
        }

        RefreshCookie.Delete(context.Response);
        return Results.NoContent();
    }

    private static async Task<IResult> ForgotPasswordAsync(
        ForgotPasswordRequest request, IAuthService auth, CancellationToken ct)
    {
        await auth.ForgotPasswordAsync(request.Email, ct);
        return Results.Accepted(value: new MessageResponse("If the account exists, a reset link is on its way."));
    }

    private static async Task<IResult> ResetPasswordAsync(
        ResetPasswordRequest request, IAuthService auth, CancellationToken ct)
    {
        var result = await auth.ResetPasswordAsync(request.UserId, request.Token, request.NewPassword, ct);

        return result.Error == AuthError.None
            ? Results.NoContent()
            : ToProblem(result, passwordField: nameof(request.NewPassword));
    }

    private static IResult ToTokenResult(HttpContext context, AuthResult result)
    {
        if (result.Tokens is not { } tokens)
        {
            return ToProblem(result);
        }

        RefreshCookie.Write(context.Response, tokens);
        context.Response.Headers.CacheControl = "no-store";
        return Results.Ok(new AccessTokenResponse(tokens.AccessToken, tokens.AccessTokenExpires));
    }

    private static IResult ToProblem(AuthResult result, int? statusCode = null, string passwordField = "Password")
    {
        if (result.Error == AuthError.PasswordRejected)
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                [passwordField] = [.. result.Messages ?? []]
            });
        }

        var (status, title) = result.Error switch
        {
            AuthError.InvalidCredentials => (StatusCodes.Status401Unauthorized, "Email or password is incorrect."),
            AuthError.EmailNotConfirmed => (StatusCodes.Status403Forbidden, "Confirm your email before signing in."),
            AuthError.RefreshConflict => (StatusCodes.Status409Conflict, "The session was refreshed by another request."),
            _ => (StatusCodes.Status400BadRequest, "The link or session is invalid or has expired.")
        };

        return Results.Problem(
            statusCode: statusCode ?? status,
            title: title,
            extensions: new Dictionary<string, object?> { ["code"] = result.Error.ToString() });
    }

    private static string? GetIpAddress(HttpContext context) => context.Connection.RemoteIpAddress?.ToString();
}