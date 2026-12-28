using BudgetHub.Domain.Budgets;

namespace BudgetHub.Application.Budgets;

public interface IBudgetStore
{
    Task<Budget?> FindAsync(int budgetId, bool includeDeleted, CancellationToken ct);
    Task AddAsync(Budget budget, BudgetHistory history, CancellationToken ct);

    // Saves the budget and its history together. Returns false if someone else changed the budget first.
    Task<bool> SaveAsync(BudgetHistory history, CancellationToken ct);
}