using BudgetHub.Domain.Budgets;

namespace BudgetHub.Api.Tests;

public class BudgetTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private static readonly BudgetDetails Valid =
        new(" Tower upgrade ", " OPP-1 ", " Contoso ", null, "  ", 100m, 20m, 0m);

    [Fact]
    public void Create_trims_text_and_sets_audit_fields()
    {
        var budget = Budget.Create(Valid, UserId, Now);

        Assert.Equal("Tower upgrade", budget.BudgetName);
        Assert.Equal("OPP-1", budget.OpportunityId);
        Assert.Equal("Contoso", budget.Account);
        Assert.Null(budget.Description);
        Assert.Equal(UserId, budget.CreatedBy);
        Assert.Equal(Now, budget.CreatedDate);
    }

    [Fact]
    public void Failed_update_leaves_budget_unchanged()
    {
        var budget = Budget.Create(Valid, UserId, Now);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            budget.Update(Valid with { Account = "Fabrikam", TotalNRR = -1m }, UserId, Now));

        Assert.Equal("Contoso", budget.Account);
    }

    [Fact]
    public void Deleted_budget_cannot_be_updated()
    {
        var budget = Budget.Create(Valid, UserId, Now);
        budget.SoftDelete(UserId, Now);

        Assert.Throws<InvalidOperationException>(() => budget.Update(Valid, UserId, Now));
    }

    [Fact]
    public void Restore_clears_delete_fields()
    {
        var budget = Budget.Create(Valid, UserId, Now);
        budget.SoftDelete(UserId, Now);

        budget.Restore(UserId, Now);

        Assert.False(budget.IsDeleted);
        Assert.Null(budget.DeletedBy);
        Assert.Null(budget.DeletedDate);
    }
}