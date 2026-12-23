using Microsoft.AspNetCore.Identity;

namespace BudgetHub.Infrastructure.Identity;

public sealed class AppUser : IdentityUser<Guid>
{
    public string DisplayName { get; set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; set; }
    public bool IsDisabled { get; set; }
}