using System.Security.Claims;
using BudgetHub.Application.Auth;
using BudgetHub.Infrastructure.Identity;

namespace BudgetHub.Api.Security;

public static class PrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue("sub"), out var id) ? id : Guid.Empty;
}

// An access token works until it expires, so writes also check that the account is still active.
public sealed class ActiveUserFilter(IAuthService auth) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next) =>
        await auth.GetProfileAsync(context.HttpContext.User.GetUserId()) is null
            ? TypedResults.Unauthorized()
            : await next(context);
}

// Checks the role in the database, so a removed admin loses access immediately.
public sealed class ActiveAdminFilter(IAuthService auth) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var profile = await auth.GetProfileAsync(context.HttpContext.User.GetUserId());

        if (profile is null)
        {
            return TypedResults.Unauthorized();
        }

        return profile.Roles.Contains(AppRoles.Admin) ? await next(context) : TypedResults.Forbid();
    }
}