using System.Security.Claims;
using BudgetHub.Application.Auth;

namespace BudgetHub.Api.Endpoints;

public static class ProfileEndpoints
{
    public static IEndpointRouteBuilder MapProfileEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/profile").WithTags("Profile").RequireAuthorization();

        group.MapGet("", async Task<IResult> (ClaimsPrincipal principal, IAuthService auth) =>
                Guid.TryParse(principal.FindFirstValue("sub"), out var userId)
                && await auth.GetProfileAsync(userId) is { } profile
                    ? Results.Ok(profile)
                    : Results.Unauthorized())
            .Produces<UserProfile>()
            .WithSummary("Returns the signed-in user's profile.");

        return app;
    }
}