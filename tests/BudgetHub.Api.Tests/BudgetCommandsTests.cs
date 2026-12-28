using BudgetHub.Application.Budgets;
using BudgetHub.Domain.Budgets;

namespace BudgetHub.Api.Tests;

public class BudgetCommandsTests
{
    // Budgets in the fake store have an empty row version.
    private const string CurrentVersion = "";
    private static readonly CancellationToken None = CancellationToken.None;
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly BudgetDetails Details =
      new("Tower upgrade", "OPP-1", "Contoso", null, null, 100m, 20m, 0m);
    private readonly FakeStore _store = new();
    private readonly BudgetCommands _commands;

    public BudgetCommandsTests() => _commands = new BudgetCommands(_store, TimeProvider.System);

    [Fact]
    public async Task Create_records_history()
    {
        await _commands.CreateAsync(Details, UserId, None);

        var history = Assert.Single(_store.History);
        Assert.Equal(BudgetAction.Created, history.Action);
        Assert.Equal(UserId, history.ChangedBy);
        Assert.Contains("Contoso", history.Changes);
    }

    [Fact]
    public async Task Update_records_only_the_changed_fields()
    {
        await _commands.CreateAsync(Details, UserId, None);

        await _commands.UpdateAsync(0, Details with { Account = "Fabrikam" }, CurrentVersion, UserId, None);

        Assert.Equal("""{"account":{"old":"Contoso","new":"Fabrikam"}}""", _store.History[1].Changes);
    }

    [Fact]
    public async Task Update_without_edits_saves_nothing()
    {
        await _commands.CreateAsync(Details, UserId, None);

        var result = await _commands.UpdateAsync(0, Details, CurrentVersion, UserId, None);

        Assert.Equal(BudgetError.None, result.Error);
        Assert.Single(_store.History);
    }

    [Fact]
    public async Task Old_version_is_rejected()
    {
        await _commands.CreateAsync(Details, UserId, None);

        var update = await _commands.UpdateAsync(0, Details with { Account = "Fabrikam" }, "AA", UserId, None);
        var delete = await _commands.DeleteAsync(0, "AA", UserId, None);

        Assert.Equal(BudgetError.Conflict, update.Error);
        Assert.Equal(BudgetError.Conflict, delete.Error);
        Assert.Single(_store.History);
    }

    [Fact]
    public async Task Deleted_budget_can_only_be_restored()
    {
        await _commands.CreateAsync(Details, UserId, None);
        await _commands.DeleteAsync(0, CurrentVersion, UserId, None);

        var update = await _commands.UpdateAsync(0, Details, CurrentVersion, UserId, None);
        var restore = await _commands.RestoreAsync(0, UserId, None);

        Assert.Equal(BudgetError.NotFound, update.Error);
        Assert.Equal(BudgetError.None, restore.Error);
        Assert.Equal(BudgetAction.Restored, _store.History[^1].Action);
    }

    private sealed class FakeStore : IBudgetStore
    {
        private Budget? _budget;

        public List<BudgetHistory> History { get; } = [];

        public Task<Budget?> FindAsync(int budgetId, bool includeDeleted, CancellationToken ct) =>
            Task.FromResult(_budget is { } budget && (includeDeleted || !budget.IsDeleted) ? budget : null);

        public Task AddAsync(Budget budget, BudgetHistory history, CancellationToken ct)
        {
            _budget = budget;
            History.Add(history);
            return Task.CompletedTask;
        }

        public Task<bool> SaveAsync(BudgetHistory history, CancellationToken ct)
        {
            History.Add(history);
            return Task.FromResult(true);
        }
    }
}