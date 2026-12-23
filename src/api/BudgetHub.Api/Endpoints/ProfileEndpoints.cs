using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using BudgetHub.Api.Security;
using BudgetHub.Application.Auth;

namespace BudgetHub.Api.Endpoints;

public sealed record UpdateProfileRequest(
    [Required, StringLength(100, MinimumLength = 2)] string DisplayName);

public sealed record ChangePasswordRequest(
    [Required, StringLength(128)] string CurrentPassword,
    [Required, StringLength(128)] string NewPassword);

public sealed record DeleteAccountRequest(
    [Required, StringLength(128)] string Password);

public static class ProfileEndpoints
{
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/profile").WithTags("Profile").RequireAuthorization();

        group.MapGet("", GetAsync).Produces<UserProfile>().WithSummary("Returns the signed-in user's profile.");
        group.MapPut("", UpdateAsync).WithSummary("Changes the display name.");
        group.MapGet("/sessions", GetSessionsAsync).WithSummary("Lists active sessions.");
        group.MapDelete("/sessions/{sessionId:guid}", EndSessionAsync).WithSummary("Ends one session.");

        group.MapPost("/change-password", ChangePasswordAsync)
            .RequireRateLimiting(RateLimits.Credentials)
            .WithSummary("Changes the password and ends every session.");
        group.MapPost("/delete-account", DeleteAccountAsync)
            .RequireRateLimiting(RateLimits.Credentials)
            .WithSummary("Deletes the account and its personal data.");

        return app;
    }

    private static async Task<IResult> GetAsync(ClaimsPrincipal principal, IAuthService auth) =>
        await auth.GetProfileAsync(GetId(principal, "sub")) is { } profile
            ? Results.Ok(profile)
            : Results.Unauthorized();

    private static async Task<IResult> UpdateAsync(
        UpdateProfileRequest request, ClaimsPrincipal principal, IProfileService profiles) =>
        await profiles.UpdateDisplayNameAsync(GetId(principal, "sub"), request.DisplayName)
            ? Results.NoContent()
            : Results.Unauthorized();

    private static async Task<IResult> GetSessionsAsync(
        ClaimsPrincipal principal, IProfileService profiles, CancellationToken ct) =>
        Results.Ok(await profiles.GetSessionsAsync(GetId(principal, "sub"), GetId(principal, "sid"), ct));

    private static async Task<IResult> EndSessionAsync(
        Guid sessionId, ClaimsPrincipal principal, IProfileService profiles, CancellationToken ct) =>
        await profiles.EndSessionAsync(GetId(principal, "sub"), sessionId, ct)
            ? Results.NoContent()
            : Results.NotFound();

    private static async Task<IResult> ChangePasswordAsync(
        ChangePasswordRequest request, ClaimsPrincipal principal, IProfileService profiles, CancellationToken ct)
    {
        var result = await profiles.ChangePasswordAsync(
            GetId(principal, "sub"), request.CurrentPassword, request.NewPassword, ct);

        return result.Error switch
        {
            AuthError.None => Results.NoContent(),
            AuthError.PasswordRejected => FieldProblem(nameof(request.NewPassword), [.. result.Messages ?? []]),
            _ => FieldProblem(nameof(request.CurrentPassword), "The password is incorrect.")
        };
    }

    private static async Task<IResult> DeleteAccountAsync(
        DeleteAccountRequest request, ClaimsPrincipal principal, IProfileService profiles, CancellationToken ct)
    {
        var result = await profiles.DeleteAccountAsync(GetId(principal, "sub"), request.Password, ct);

        return result.Error == AuthError.None
            ? Results.NoContent()
            : FieldProblem(nameof(request.Password), "The password is incorrect.");
    }

    private static IResult FieldProblem(string field, params string[] messages) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = messages });

    private static Guid GetId(ClaimsPrincipal principal, string claim) =>
        Guid.TryParse(principal.FindFirstValue(claim), out var id) ? id : Guid.Empty;
}