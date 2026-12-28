using System.ComponentModel.DataAnnotations;
using BudgetHub.Application.Budgets;
using BudgetHub.Domain.Budgets;

namespace BudgetHub.Api.Endpoints;

// Properties instead of constructor parameters: the OpenAPI generator fails on validation
// attributes in a constructor used with [AsParameters].
public sealed class BudgetListRequest
{
    [Range(1, 100_000)]
    public int? Page { get; init; }

    [Range(1, 100)]
    public int? PageSize { get; init; }

    public BudgetSort? Sort { get; init; }

    public bool? Descending { get; init; }

    [StringLength(100)]
    public string? Search { get; init; }

    [StringLength(Budget.AccountMaxLength)]
    public string? Account { get; init; }

    [StringLength(Budget.OpportunityIdMaxLength)]
    public string? OpportunityId { get; init; }

    public bool? Deleted { get; init; }

    public BudgetFilter ToFilter() => new(
        Page ?? 1,
        PageSize ?? 25,
        Sort ?? BudgetSort.CreatedDate,
        Descending ?? true,
        Search,
        Account,
        OpportunityId,
        Deleted ?? false);
}

public sealed record CreateBudgetRequest(
    [Required, StringLength(Budget.BudgetNameMaxLength)] string BudgetName,
    [Required, StringLength(Budget.OpportunityIdMaxLength)] string OpportunityId,
    [Required, StringLength(Budget.AccountMaxLength)] string Account,
    [StringLength(Budget.OrderParentMaxLength)] string? OrderParent,
    [StringLength(Budget.DescriptionMaxLength)] string? Description,
    [Required, Money] decimal? TotalNRR,
    [Required, Money] decimal? TotalMRR,
    [Required, Money] decimal? TotalCapex)
{
    public BudgetDetails ToDetails() =>
        new(
            BudgetName, OpportunityId, Account, OrderParent, Description,
            TotalNRR ?? 0, TotalMRR ?? 0, TotalCapex ?? 0);
}

public sealed record UpdateBudgetRequest(
    [Required, StringLength(Budget.BudgetNameMaxLength)] string BudgetName,
    [Required, StringLength(Budget.OpportunityIdMaxLength)] string OpportunityId,
    [Required, StringLength(Budget.AccountMaxLength)] string Account,
    [StringLength(Budget.OrderParentMaxLength)] string? OrderParent,
    [StringLength(Budget.DescriptionMaxLength)] string? Description,
    [Required, Money] decimal? TotalNRR,
    [Required, Money] decimal? TotalMRR,
    [Required, Money] decimal? TotalCapex,
    [Required, StringLength(16)] string Version)
{
    public BudgetDetails ToDetails() =>
        new(
            BudgetName, OpportunityId, Account, OrderParent, Description,
            TotalNRR ?? 0, TotalMRR ?? 0, TotalCapex ?? 0);
}


[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class MoneyAttribute : ValidationAttribute
{
    private const decimal Max = 999_999_999_999.99m;

    public MoneyAttribute() : base("{0} must be between 0 and 999,999,999,999.99, with at most 2 decimals.")
    {
    }

    // [Required] handles missing values.
    public override bool IsValid(object? value) =>
        value is null || (value is decimal amount && amount is >= 0 and <= Max && decimal.Round(amount, 2) == amount);
}