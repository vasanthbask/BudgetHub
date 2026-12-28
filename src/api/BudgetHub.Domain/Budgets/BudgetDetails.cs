namespace BudgetHub.Domain.Budgets;

public sealed record BudgetDetails(
    string BudgetName,
    string OpportunityId,
    string Account,
    string? OrderParent,
    string? Description,
    decimal TotalNRR,
    decimal TotalMRR,
    decimal TotalCapex);