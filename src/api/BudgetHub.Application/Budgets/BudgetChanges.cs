using System.Text.Json;
using BudgetHub.Domain.Budgets;

namespace BudgetHub.Application.Budgets;

internal static class BudgetChanges
{
    public static Dictionary<string, object?> Capture(Budget budget) => new()
    {
        ["budgetName"] = budget.BudgetName,
        ["opportunityId"] = budget.OpportunityId,
        ["account"] = budget.Account,
        ["orderParent"] = budget.OrderParent,
        ["description"] = budget.Description,
        ["totalNRR"] = budget.TotalNRR,
        ["totalMRR"] = budget.TotalMRR,
        ["totalCapex"] = budget.TotalCapex
    };

    // Returns null when nothing changed.
    public static string? Compare(Dictionary<string, object?> before, Dictionary<string, object?> after)
    {
        var changes = after
            .Where(item => !Equals(before.GetValueOrDefault(item.Key), item.Value))
            .ToDictionary(
                item => item.Key,
                item => new { old = before.GetValueOrDefault(item.Key), @new = item.Value });

        return changes.Count == 0 ? null : JsonSerializer.Serialize(changes);
    }
}