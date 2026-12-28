using BudgetHub.Application.Budgets;
using BudgetHub.Domain.Budgets;
using BudgetHub.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BudgetHub.Infrastructure.Budgets;

internal sealed class BudgetStore(AppDbContext db) : IBudgetStore
{
    public Task<Budget?> FindAsync(int budgetId, bool includeDeleted, CancellationToken ct)
    {
        IQueryable<Budget> budgets = includeDeleted ? db.Budgets.IgnoreQueryFilters() : db.Budgets;
        return budgets.SingleOrDefaultAsync(b => b.BudgetId == budgetId, ct);
    }

    public async Task AddAsync(Budget budget, BudgetHistory history, CancellationToken ct)
    {
        db.Budgets.Add(budget);
        db.BudgetHistory.Add(history);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> SaveAsync(BudgetHistory history, CancellationToken ct)
    {
        db.BudgetHistory.Add(history);

        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}