
using System.Security.Claims;
using BudgetHub.Application.Auth;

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