using System.Text.Json;

namespace BudgetHub.Application.Budgets;

public enum BudgetSort
{
    CreatedDate,
    UpdatedDate,
    Account,
    OpportunityId,
    OrderParent,
    TotalNRR,
    TotalMRR,
    TotalCapex,
    BudgetName
}

public sealed record BudgetFilter(
    int Page,
    int PageSize,
    BudgetSort Sort,
    bool Descending,
    string? Search,
    string? Account,
    string? OpportunityId,
    bool Deleted);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);

public sealed record BudgetView(
    int BudgetId,
    string BudgetName,
    string OpportunityId,
    string Account,
    string? OrderParent,
    string? Description,
    decimal TotalNRR,
    decimal TotalMRR,
    decimal TotalCapex,
    DateTimeOffset CreatedDate,
    string? CreatedBy,
    DateTimeOffset? UpdatedDate,
    string? UpdatedBy,
    bool IsDeleted,
    DateTimeOffset? DeletedDate,
    string? DeletedBy,
    string Version);

public sealed record BudgetHistoryView(
    string Action,
    DateTimeOffset ChangedDate,
    string? ChangedBy,
    JsonElement Changes);

public enum BudgetError
{
    None,
    NotFound,
    Conflict
}

public sealed record BudgetResult(BudgetError Error, int BudgetId = 0);