using BudgetHub.Application.Auth;
using Microsoft.AspNetCore.Identity;

namespace BudgetHub.Infrastructure.Identity;

internal sealed class ProfileService(UserManager<AppUser> users, SessionService sessions) : IProfileService
{
    private static readonly AuthResult WrongPassword = new(AuthError.InvalidCredentials);

    public async Task<bool> UpdateDisplayNameAsync(Guid userId, string displayName)
    {
        var user = await FindActiveAsync(userId);
        if (user is null)
        {
            return false;
        }

        user.DisplayName = displayName.Trim();
        return (await users.UpdateAsync(user)).Succeeded;
    }

    public async Task<AuthResult> ChangePasswordAsync(
        Guid userId, string currentPassword, string newPassword, CancellationToken ct)
    {
        var user = await FindActiveAsync(userId);
        if (user is null || !await IsPasswordCorrectAsync(user, currentPassword))
        {
            return WrongPassword;
        }

        var changed = await users.ChangePasswordAsync(user, currentPassword, newPassword);
        if (!changed.Succeeded)
        {
            return new AuthResult(
                AuthError.PasswordRejected,
                Messages: [.. changed.Errors.Select(e => e.Description)]);
        }

        await sessions.EndAllAsync(userId, ct);
        return AuthResult.Success;
    }

    public async Task<IReadOnlyList<UserSession>> GetSessionsAsync(
        Guid userId, Guid currentSessionId, CancellationToken ct)
    {
        var tokens = await sessions.GetActiveAsync(userId, ct);

        return
        [
            .. tokens
                .OrderByDescending(t => t.CreatedDate)
                .Select(t => new UserSession(
                    t.SessionId, t.CreatedDate, t.ExpiresDate, t.CreatedByIp, t.SessionId == currentSessionId))
        ];
    }

    public async Task<bool> EndSessionAsync(Guid userId, Guid sessionId, CancellationToken ct)
    {
        // Only the owner's sessions are searched, so users cannot end each other's sessions.
        var tokens = await sessions.GetActiveAsync(userId, ct);
        if (tokens.All(t => t.SessionId != sessionId))
        {
            return false;
        }

        await sessions.EndSessionAsync(sessionId, ct);
        return true;
    }

    public async Task<AuthResult> DeleteAccountAsync(Guid userId, string password, CancellationToken ct)
    {
        var user = await FindActiveAsync(userId);
        if (user is null || !await IsPasswordCorrectAsync(user, password))
        {
            return WrongPassword;
        }

        // The row stays because budgets refer to it, but all personal data is removed.
        var placeholder = $"deleted-{user.Id:N}@deleted.invalid";
        user.DisplayName = "Deleted user";
        user.UserName = placeholder;
        user.Email = placeholder;
        user.EmailConfirmed = false;
        user.PasswordHash = null;
        user.IsDisabled = true;

        // Saves the changes and cancels any email links already sent.
        var saved = await users.UpdateSecurityStampAsync(user);
        if (!saved.Succeeded)
        {
            throw new InvalidOperationException("The account could not be deleted.");
        }

        await sessions.DeleteAllAsync(userId, ct);
        return AuthResult.Success;
    }

    private async Task<AppUser?> FindActiveAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        return user is { IsDisabled: false } ? user : null;
    }

    // Wrong guesses count towards the same lockout as the login page.
    private async Task<bool> IsPasswordCorrectAsync(AppUser user, string password)
    {
        if (await users.IsLockedOutAsync(user))
        {
            return false;
        }

        if (await users.CheckPasswordAsync(user, password))
        {
            await users.ResetAccessFailedCountAsync(user);
            return true;
        }

        await users.AccessFailedAsync(user);
        return false;
    }
}