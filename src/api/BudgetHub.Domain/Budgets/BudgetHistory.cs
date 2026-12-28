namespace BudgetHub.Domain.Budgets;

public enum BudgetAction
{
    Created,
    Updated,
    Deleted,
    Restored
}

public sealed class BudgetHistory
{
    public long BudgetHistoryId { get; init; }
    public int BudgetId { get; init; }
    public Budget? Budget { get; init; }
    public BudgetAction Action { get; init; }
    public DateTimeOffset ChangedDate { get; init; }
    public Guid ChangedBy { get; init; }

    // JSON holding the old and new values.
    public string Changes { get; init; } = "{}";
}