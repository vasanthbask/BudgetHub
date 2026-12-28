namespace BudgetHub.Domain.Budgets;

public sealed class Budget
{
    public const int BudgetNameMaxLength = 200;
    public const int OpportunityIdMaxLength = 50;
    public const int OrderParentMaxLength = 100;
    public const int AccountMaxLength = 200;
    public const int DescriptionMaxLength = 1000;

    private Budget()
    {
    }

    public int BudgetId { get; private set; }
    public string BudgetName { get; private set; } = string.Empty;
    public string OpportunityId { get; private set; } = string.Empty;
    public string? OrderParent { get; private set; }
    public decimal TotalNRR { get; private set; }
    public decimal TotalMRR { get; private set; }
    public decimal TotalCapex { get; private set; }
    public string? Description { get; private set; }
    public string Account { get; private set; } = string.Empty;

    public DateTimeOffset CreatedDate { get; private set; }
    public Guid CreatedBy { get; private set; }
    public DateTimeOffset? UpdatedDate { get; private set; }
    public Guid? UpdatedBy { get; private set; }

    public bool IsDeleted { get; private set; }
    public DateTimeOffset? DeletedDate { get; private set; }
    public Guid? DeletedBy { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public static Budget Create(BudgetDetails details, Guid userId, DateTimeOffset now)
    {
        var budget = new Budget { CreatedBy = userId, CreatedDate = now };
        budget.Apply(details);
        return budget;
    }

    public void Update(BudgetDetails details, Guid userId, DateTimeOffset now)
    {
        if (IsDeleted)
        {
            throw new InvalidOperationException("A deleted budget cannot be updated.");
        }

        Apply(details);
        MarkUpdated(userId, now);
    }

    public void SoftDelete(Guid userId, DateTimeOffset now)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedBy = userId;
        DeletedDate = now;
    }

    public void Restore(Guid userId, DateTimeOffset now)
    {
        if (!IsDeleted)
        {
            return;
        }

        IsDeleted = false;
        DeletedBy = null;
        DeletedDate = null;
        MarkUpdated(userId, now);
    }

    private void Apply(BudgetDetails details)
    {
        // Validate everything first, so a failure never leaves a half-updated budget.
        var budgetName = Required(details.BudgetName, BudgetNameMaxLength, nameof(details.BudgetName));
        var opportunityId = Required(details.OpportunityId, OpportunityIdMaxLength, nameof(details.OpportunityId));
        var account = Required(details.Account, AccountMaxLength, nameof(details.Account));
        var orderParent = Optional(details.OrderParent, OrderParentMaxLength, nameof(details.OrderParent));
        var description = Optional(details.Description, DescriptionMaxLength, nameof(details.Description));
        ArgumentOutOfRangeException.ThrowIfNegative(details.TotalNRR);
        ArgumentOutOfRangeException.ThrowIfNegative(details.TotalMRR);
        ArgumentOutOfRangeException.ThrowIfNegative(details.TotalCapex);

        BudgetName = budgetName;
        OpportunityId = opportunityId;
        Account = account;
        OrderParent = orderParent;
        Description = description;
        TotalNRR = details.TotalNRR;
        TotalMRR = details.TotalMRR;
        TotalCapex = details.TotalCapex;
    }

    private void MarkUpdated(Guid userId, DateTimeOffset now)
    {
        UpdatedBy = userId;
        UpdatedDate = now;
    }

    private static string Required(string? value, int maxLength, string name) =>
        Optional(value, maxLength, name)
        ?? throw new ArgumentException($"{name} is required.", name);

    private static string? Optional(string? value, int maxLength, string name)
    {
        var trimmed = value?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length <= maxLength
            ? trimmed
            : throw new ArgumentException($"{name} cannot exceed {maxLength} characters.", name);
    }
}