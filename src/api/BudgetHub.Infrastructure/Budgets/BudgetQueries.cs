using System.Linq.Expressions;
using System.Text.Json;
using BudgetHub.Application.Budgets;
using BudgetHub.Domain.Budgets;
using BudgetHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BudgetHub.Infrastructure.Budgets;

internal sealed class BudgetQueries(AppDbContext db) : IBudgetQueries
{
    private const int MaxHistoryItems = 200;

    public async Task<PagedResult<BudgetView>> ListAsync(BudgetFilter filter, CancellationToken ct)
    {
        var budgets = filter.Deleted
            ? db.Budgets.IgnoreQueryFilters().AsNoTracking().Where(b => b.IsDeleted)
            : db.Budgets.AsNoTracking();

        if (Clean(filter.Search) is { } search)
        {
            budgets = budgets.Where(b =>
                b.BudgetName.Contains(search)
                || b.OpportunityId.Contains(search)
                || b.Account.Contains(search)
                || (b.OrderParent != null && b.OrderParent.Contains(search))
                || (b.Description != null && b.Description.Contains(search)));
        }

        if (Clean(filter.Account) is { } account)
        {
            budgets = budgets.Where(b => b.Account == account);
        }

        if (Clean(filter.OpportunityId) is { } opportunityId)
        {
            budgets = budgets.Where(b => b.OpportunityId == opportunityId);
        }

        var totalCount = await budgets.CountAsync(ct);

        // The ID breaks ties, so rows never repeat or go missing between pages.
        var page = Sort(budgets, filter)
            .ThenBy(b => b.BudgetId)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize);

        var items = await ToViews(page).ToListAsync(ct);
        return new PagedResult<BudgetView>(items, filter.Page, filter.PageSize, totalCount);
    }

    public Task<BudgetView?> GetAsync(int budgetId, bool includeDeleted, CancellationToken ct) =>
        ToViews(Find(budgetId, includeDeleted)).SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<BudgetHistoryView>?> GetHistoryAsync(
        int budgetId, bool includeDeleted, CancellationToken ct)
    {
        if (!await Find(budgetId, includeDeleted).AnyAsync(ct))
        {
            return null;
        }

        var rows = await db.BudgetHistory
            .AsNoTracking()
            .Where(h => h.BudgetId == budgetId)
            .OrderByDescending(h => h.BudgetHistoryId)
            .Take(MaxHistoryItems)
            .Select(h => new
            {
                h.Action,
                h.ChangedDate,
                ChangedBy = db.Users.Where(u => u.Id == h.ChangedBy).Select(u => u.DisplayName).FirstOrDefault(),
                h.Changes
            })
            .ToListAsync(ct);

        return
        [
            .. rows.Select(r => new BudgetHistoryView(
                r.Action.ToString(), r.ChangedDate, r.ChangedBy, JsonSerializer.Deserialize<JsonElement>(r.Changes)))
        ];
    }

    public async Task<IReadOnlyList<string>> SuggestAccountsAsync(string term, CancellationToken ct) =>
        await db.Budgets
            .AsNoTracking()
            .Where(b => b.Account.StartsWith(term))
            .Select(b => b.Account)
            .Distinct()
            .OrderBy(account => account)
            .Take(10)
            .ToListAsync(ct);

    private IQueryable<Budget> Find(int budgetId, bool includeDeleted)
    {
        var budgets = includeDeleted ? db.Budgets.IgnoreQueryFilters() : db.Budgets;
        return budgets.AsNoTracking().Where(b => b.BudgetId == budgetId);
    }

    private IQueryable<BudgetView> ToViews(IQueryable<Budget> budgets) =>
      budgets.Select(b => new BudgetView(
          b.BudgetId,
          b.BudgetName,
          b.OpportunityId,
          b.Account,
          b.OrderParent,
          b.Description,
          b.TotalNRR,
          b.TotalMRR,
          b.TotalCapex,
          b.CreatedDate,
          db.Users.Where(u => u.Id == b.CreatedBy).Select(u => u.DisplayName).FirstOrDefault(),
          b.UpdatedDate,
          db.Users.Where(u => u.Id == b.UpdatedBy).Select(u => u.DisplayName).FirstOrDefault(),
          b.IsDeleted,
          b.DeletedDate,
          db.Users.Where(u => u.Id == b.DeletedBy).Select(u => u.DisplayName).FirstOrDefault(),
          Convert.ToHexString(b.RowVersion)));

    private static IOrderedQueryable<Budget> Sort(IQueryable<Budget> budgets, BudgetFilter filter)
    {
        return filter.Sort switch
        {
            BudgetSort.UpdatedDate => By(b => b.UpdatedDate),
            BudgetSort.Account => By(b => b.Account),
            BudgetSort.OpportunityId => By(b => b.OpportunityId),
            BudgetSort.OrderParent => By(b => b.OrderParent),
            BudgetSort.TotalNRR => By(b => b.TotalNRR),
            BudgetSort.TotalMRR => By(b => b.TotalMRR),
            BudgetSort.TotalCapex => By(b => b.TotalCapex),
            BudgetSort.BudgetName => By(b => b.BudgetName),
            _ => By(b => b.CreatedDate)
        };

        IOrderedQueryable<Budget> By<TKey>(Expression<Func<Budget, TKey>> key) =>
            filter.Descending ? budgets.OrderByDescending(key) : budgets.OrderBy(key);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}