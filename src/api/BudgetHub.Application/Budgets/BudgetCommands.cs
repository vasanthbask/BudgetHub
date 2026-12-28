using BudgetHub.Domain.Budgets;

namespace BudgetHub.Application.Budgets;

public sealed class BudgetCommands(IBudgetStore store, TimeProvider clock)
{
    private static readonly BudgetResult NotFound = new(BudgetError.NotFound);
    private static readonly BudgetResult Conflict = new(BudgetError.Conflict);

    public async Task<BudgetResult> CreateAsync(BudgetDetails details, Guid userId, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var budget = Budget.Create(details, userId, now);
        var changes = BudgetChanges.Compare([], BudgetChanges.Capture(budget)) ?? "{}";

        await store.AddAsync(budget, CreateHistory(budget, BudgetAction.Created, userId, now, changes), ct);
        return new BudgetResult(BudgetError.None, budget.BudgetId);
    }

    public async Task<BudgetResult> UpdateAsync(
        int budgetId, BudgetDetails details, string version, Guid userId, CancellationToken ct)
    {
        var budget = await store.FindAsync(budgetId, includeDeleted: false, ct);
        if (budget is null)
        {
            return NotFound;
        }

        if (!HasVersion(budget, version))
        {
            return Conflict;
        }

        var now = clock.GetUtcNow();
        var before = BudgetChanges.Capture(budget);
        budget.Update(details, userId, now);
        var changes = BudgetChanges.Compare(before, BudgetChanges.Capture(budget));

        // Saving a form without edits must not create a history entry.
        if (changes is null)
        {
            return new BudgetResult(BudgetError.None, budgetId);
        }

        return await SaveAsync(budget, BudgetAction.Updated, userId, now, changes, ct);
    }

    public async Task<BudgetResult> DeleteAsync(int budgetId, string version, Guid userId, CancellationToken ct)
    {
        var budget = await store.FindAsync(budgetId, includeDeleted: false, ct);
        if (budget is null)
        {
            return NotFound;
        }

        if (!HasVersion(budget, version))
        {
            return Conflict;
        }

        var now = clock.GetUtcNow();
        budget.SoftDelete(userId, now);
        return await SaveAsync(budget, BudgetAction.Deleted, userId, now, "{}", ct);
    }

    public async Task<BudgetResult> RestoreAsync(int budgetId, Guid userId, CancellationToken ct)
    {
        var budget = await store.FindAsync(budgetId, includeDeleted: true, ct);
        if (budget is null)
        {
            return NotFound;
        }

        if (!budget.IsDeleted)
        {
            return new BudgetResult(BudgetError.None, budgetId);
        }

        var now = clock.GetUtcNow();
        budget.Restore(userId, now);
        return await SaveAsync(budget, BudgetAction.Restored, userId, now, "{}", ct);
    }

    private async Task<BudgetResult> SaveAsync(
        Budget budget, BudgetAction action, Guid userId, DateTimeOffset now, string changes, CancellationToken ct) =>
        await store.SaveAsync(CreateHistory(budget, action, userId, now, changes), ct)
            ? new BudgetResult(BudgetError.None, budget.BudgetId)
            : Conflict;

    private static BudgetHistory CreateHistory(
        Budget budget, BudgetAction action, Guid userId, DateTimeOffset now, string changes) => new()
        {
            Budget = budget,
            Action = action,
            ChangedBy = userId,
            ChangedDate = now,
            Changes = changes
        };

    private static bool HasVersion(Budget budget, string version) =>
        string.Equals(Convert.ToHexString(budget.RowVersion), version, StringComparison.OrdinalIgnoreCase);
}