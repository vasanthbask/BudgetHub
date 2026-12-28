using BudgetHub.Application.Auth;
using BudgetHub.Application.Budgets;
using BudgetHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BudgetHub.Infrastructure.Identity;

internal sealed class UserAdminService(
    AppDbContext db,
    UserManager<AppUser> users,
    SessionService sessions) : IUserAdminService
{
    // Deleted accounts keep a row for old budgets, but nobody can manage them.
    private const string DeletedEmailSuffix = "@deleted.invalid";

    public async Task<PagedResult<AdminUserView>> ListAsync(
        string? search, int page, int pageSize, CancellationToken ct)
    {
        var query = db.Users
            .AsNoTracking()
            .Where(u => u.Email != null && !u.Email.EndsWith(DeletedEmailSuffix));

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u => u.Email!.Contains(term) || u.DisplayName.Contains(term));
        }

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(u => u.Email)
            .ThenBy(u => u.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new AdminUserView(
                u.Id,
                u.Email!,
                u.DisplayName,
                u.CreatedDate,
                u.EmailConfirmed,
                u.IsDisabled,
                db.UserRoles.Any(ur =>
                    ur.UserId == u.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == AppRoles.Admin))))
            .ToListAsync(ct);

        return new PagedResult<AdminUserView>(items, page, pageSize, totalCount);
    }

    public async Task<UserAdminError> SetDisabledAsync(
        Guid adminId, Guid userId, bool isDisabled, CancellationToken ct)
    {
        if (adminId == userId)
        {
            return UserAdminError.OwnAccount;
        }

        var user = await FindAsync(userId);
        if (user is null)
        {
            return UserAdminError.NotFound;
        }

        user.IsDisabled = isDisabled;
        ThrowIfFailed(await users.UpdateAsync(user));

        if (isDisabled)
        {
            await sessions.EndAllAsync(userId, ct);
        }

        return UserAdminError.None;
    }

    // Admins cannot change their own role, so at least one admin always remains.
    public async Task<UserAdminError> SetAdminAsync(Guid adminId, Guid userId, bool isAdmin)
    {
        if (adminId == userId)
        {
            return UserAdminError.OwnAccount;
        }

        var user = await FindAsync(userId);
        if (user is null)
        {
            return UserAdminError.NotFound;
        }

        if (isAdmin && !user.EmailConfirmed)
        {
            return UserAdminError.EmailNotConfirmed;
        }

        if (await users.IsInRoleAsync(user, AppRoles.Admin) != isAdmin)
        {
            ThrowIfFailed(isAdmin
                ? await users.AddToRoleAsync(user, AppRoles.Admin)
                : await users.RemoveFromRoleAsync(user, AppRoles.Admin));
        }

        return UserAdminError.None;
    }

    private async Task<AppUser?> FindAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user?.Email?.EndsWith(DeletedEmailSuffix, StringComparison.OrdinalIgnoreCase) == false ? user : null;
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"The user could not be updated: {string.Join(", ", result.Errors.Select(e => e.Code))}");
        }
    }
}