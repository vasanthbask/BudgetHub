namespace BudgetHub.Application.Budgets;

public interface IBudgetQueries
{
    Task<PagedResult<BudgetView>> ListAsync(BudgetFilter filter, CancellationToken ct);
    Task<BudgetView?> GetAsync(int budgetId, bool includeDeleted, CancellationToken ct);
    Task<IReadOnlyList<BudgetHistoryView>?> GetHistoryAsync(int budgetId, bool includeDeleted, CancellationToken ct);
    Task<IReadOnlyList<string>> SuggestAccountsAsync(string term, CancellationToken ct);
}