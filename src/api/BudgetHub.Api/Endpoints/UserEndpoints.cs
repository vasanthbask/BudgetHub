using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using BudgetHub.Api.Security;
using BudgetHub.Application.Auth;
using BudgetHub.Application.Budgets;
using BudgetHub.Infrastructure.Identity;

namespace BudgetHub.Api.Endpoints;

public sealed class UserListRequest
{
    [Range(1, 100_000)]
    public int? Page { get; init; }

    [Range(1, 100)]
    public int? PageSize { get; init; }

    [StringLength(100)]
    public string? Search { get; init; }
}

public sealed record SetDisabledRequest([Required] bool? IsDisabled);

public sealed record SetAdminRequest([Required] bool? IsAdmin);

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/users")
            .WithTags("Users (admin)")
            .RequireAuthorization(policy => policy.RequireRole(AppRoles.Admin))
            .AddEndpointFilter<ActiveAdminFilter>();

        group.MapGet("", ListAsync)
            .RequireRateLimiting(RateLimits.BudgetReads)
            .Produces<PagedResult<AdminUserView>>()
            .WithSummary("Lists users.");
        group.MapPut("/{userId:guid}/disabled", SetDisabledAsync)
            .RequireRateLimiting(RateLimits.BudgetWrites)
            .WithSummary("Disables or enables a user. Disabling ends their sessions.");
        group.MapPut("/{userId:guid}/admin", SetAdminAsync)
            .RequireRateLimiting(RateLimits.BudgetWrites)
            .WithSummary("Grants or removes the Admin role.");

        return app;
    }

    private static async Task<IResult> ListAsync(
        [AsParameters] UserListRequest request, IUserAdminService admin, CancellationToken ct) =>
        Results.Ok(await admin.ListAsync(request.Search, request.Page ?? 1, request.PageSize ?? 25, ct));

    private static async Task<IResult> SetDisabledAsync(
        Guid userId, SetDisabledRequest request, ClaimsPrincipal user, IUserAdminService admin, CancellationToken ct) =>
        ToResult(await admin.SetDisabledAsync(user.GetUserId(), userId, request.IsDisabled == true, ct));

    private static async Task<IResult> SetAdminAsync(
        Guid userId, SetAdminRequest request, ClaimsPrincipal user, IUserAdminService admin) =>
        ToResult(await admin.SetAdminAsync(user.GetUserId(), userId, request.IsAdmin == true));

    private static IResult ToResult(UserAdminError error) => error switch
    {
        UserAdminError.None => Results.NoContent(),
        UserAdminError.NotFound => Problem(StatusCodes.Status404NotFound, "The user was not found."),
        UserAdminError.OwnAccount => Problem(StatusCodes.Status400BadRequest, "You cannot change your own account here."),
        _ => Problem(StatusCodes.Status400BadRequest, "The user must confirm their email first.")
    };

    private static IResult Problem(int statusCode, string title) => Results.Problem(statusCode: statusCode, title: title);
}