using BudgetHub.Application.Budgets;

namespace BudgetHub.Application.Auth;

public sealed record AdminUserView(
    Guid Id,
    string Email,
    string DisplayName,
    DateTimeOffset CreatedDate,
    bool EmailConfirmed,
    bool IsDisabled,
    bool IsAdmin);

public enum UserAdminError
{
    None,
    NotFound,
    OwnAccount,
    EmailNotConfirmed
}

public interface IUserAdminService
{
    Task<PagedResult<AdminUserView>> ListAsync(string? search, int page, int pageSize, CancellationToken ct);
    Task<UserAdminError> SetDisabledAsync(Guid adminId, Guid userId, bool isDisabled, CancellationToken ct);
    Task<UserAdminError> SetAdminAsync(Guid adminId, Guid userId, bool isAdmin);
}