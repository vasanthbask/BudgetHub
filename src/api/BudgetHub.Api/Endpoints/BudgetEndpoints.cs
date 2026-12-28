using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using BudgetHub.Api.Security;
using BudgetHub.Application.Budgets;
using BudgetHub.Infrastructure.Identity;

namespace BudgetHub.Api.Endpoints;

public static class BudgetEndpoints
{
    public static IEndpointRouteBuilder MapBudgetEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/budgets").WithTags("Budgets").RequireAuthorization();
        var reads = group.MapGroup("").RequireRateLimiting(RateLimits.BudgetReads);
        var writes = group.MapGroup("")
            .RequireRateLimiting(RateLimits.BudgetWrites)
            .AddEndpointFilter<ActiveUserFilter>();

        reads.MapGet("", ListAsync)
            .Produces<PagedResult<BudgetView>>()
            .WithSummary("Lists budgets with paging, sorting and filters. Only admins can list deleted ones.");
        reads.MapGet("/{budgetId:int}", GetAsync).Produces<BudgetView>().WithSummary("Returns one budget.");
        reads.MapGet("/{budgetId:int}/history", GetHistoryAsync)
            .Produces<IReadOnlyList<BudgetHistoryView>>()
            .WithSummary("Returns who changed a budget, when and how.");
        reads.MapGet("/accounts", SuggestAccountsAsync)
            .Produces<IReadOnlyList<string>>()
            .WithSummary("Suggests existing account names.");

        writes.MapPost("", CreateAsync).Produces<BudgetView>(StatusCodes.Status201Created).WithSummary("Creates a budget.");
        writes.MapPut("/{budgetId:int}", UpdateAsync).Produces<BudgetView>().WithSummary("Updates a budget.");
        writes.MapDelete("/{budgetId:int}", DeleteAsync).WithSummary("Soft-deletes a budget.");
        writes.MapPost("/{budgetId:int}/restore", RestoreAsync)
            .RequireAuthorization(policy => policy.RequireRole(AppRoles.Admin))
            .Produces<BudgetView>()
            .WithSummary("Restores a deleted budget. Admins only.");

        return app;
    }

    private static async Task<IResult> ListAsync(
        [AsParameters] BudgetListRequest request, ClaimsPrincipal user, IBudgetQueries queries, CancellationToken ct) =>
        request.Deleted == true && !IsAdmin(user)
            ? Results.Forbid()
            : Results.Ok(await queries.ListAsync(request.ToFilter(), ct));

    private static async Task<IResult> GetAsync(
        int budgetId, ClaimsPrincipal user, IBudgetQueries queries, CancellationToken ct) =>
        await queries.GetAsync(budgetId, IsAdmin(user), ct) is { } budget ? Results.Ok(budget) : Results.NotFound();

    private static async Task<IResult> GetHistoryAsync(
        int budgetId, ClaimsPrincipal user, IBudgetQueries queries, CancellationToken ct) =>
        await queries.GetHistoryAsync(budgetId, IsAdmin(user), ct) is { } history
            ? Results.Ok(history)
            : Results.NotFound();

    private static async Task<IResult> SuggestAccountsAsync(
        [Required, StringLength(100)] string term, IBudgetQueries queries, CancellationToken ct) =>
        Results.Ok(await queries.SuggestAccountsAsync(term.Trim(), ct));

    private static async Task<IResult> CreateAsync(
        CreateBudgetRequest request, ClaimsPrincipal user, BudgetCommands commands, IBudgetQueries queries,
        CancellationToken ct)
    {
        var result = await commands.CreateAsync(request.ToDetails(), user.GetUserId(), ct);
        var budget = await queries.GetAsync(result.BudgetId, includeDeleted: false, ct);
        return Results.Created($"/api/v1/budgets/{result.BudgetId}", budget);
    }

    private static async Task<IResult> UpdateAsync(
        int budgetId, UpdateBudgetRequest request, ClaimsPrincipal user, BudgetCommands commands,
        IBudgetQueries queries, CancellationToken ct)
    {
        var result = await commands.UpdateAsync(
            budgetId, request.ToDetails(), request.Version, user.GetUserId(), ct);
        return await ToResultAsync(result, queries, ct);
    }

    private static async Task<IResult> DeleteAsync(
        int budgetId, [Required, StringLength(16)] string version, ClaimsPrincipal user, BudgetCommands commands,
        CancellationToken ct)
    {
        var result = await commands.DeleteAsync(budgetId, version, user.GetUserId(), ct);
        return result.Error == BudgetError.None ? Results.NoContent() : ToProblem(result.Error);
    }

    private static async Task<IResult> RestoreAsync(
        int budgetId, ClaimsPrincipal user, BudgetCommands commands, IBudgetQueries queries, CancellationToken ct) =>
        await ToResultAsync(await commands.RestoreAsync(budgetId, user.GetUserId(), ct), queries, ct);

    private static async Task<IResult> ToResultAsync(BudgetResult result, IBudgetQueries queries, CancellationToken ct) =>
        result.Error == BudgetError.None
            ? Results.Ok(await queries.GetAsync(result.BudgetId, includeDeleted: false, ct))
            : ToProblem(result.Error);

    private static IResult ToProblem(BudgetError error) => error == BudgetError.Conflict
        ? Results.Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Someone else changed this budget. Reload it and try again.",
            extensions: new Dictionary<string, object?> { ["code"] = "BudgetConflict" })
        : Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "The budget was not found.");

    private static bool IsAdmin(ClaimsPrincipal user) => user.IsInRole(AppRoles.Admin);
}