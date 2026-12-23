using System.Text;
using BudgetHub.Application.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace BudgetHub.Infrastructure.Identity;

internal sealed class AuthService(
    UserManager<AppUser> users,
    SessionService sessions,
    AccessTokenService accessTokens,
    IEmailSender email,
    IConfiguration configuration,
    TimeProvider clock) : IAuthService
{
    private static readonly AuthResult InvalidCredentials = new(AuthError.InvalidCredentials);
    private static readonly AuthResult InvalidToken = new(AuthError.InvalidToken);

    // Verified when the email is unknown, so both cases take a similar time.
    private static readonly string DummyHash =
        new PasswordHasher<AppUser>().HashPassword(new AppUser(), Guid.NewGuid().ToString());

    public async Task<AuthResult> RegisterAsync(
        string emailAddress, string password, string displayName, CancellationToken ct)
    {
        emailAddress = emailAddress.Trim();

        // Check the password first, so its errors never depend on whether the email exists.
        var passwordErrors = await ValidatePasswordAsync(password);
        if (passwordErrors.Count > 0)
        {
            return new AuthResult(AuthError.PasswordRejected, Messages: passwordErrors);
        }

        var user = await users.FindByEmailAsync(emailAddress);

        if (user is null)
        {
            user = new AppUser
            {
                Id = Guid.NewGuid(),
                UserName = emailAddress,
                Email = emailAddress,
                DisplayName = displayName.Trim(),
                CreatedDate = clock.GetUtcNow()
            };

            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                // Another request registered the same email first. Respond as usual.
                if (created.Errors.Any(e => e.Code is "DuplicateUserName" or "DuplicateEmail"))
                {
                    return AuthResult.Success;
                }

                ThrowIfFailed(created);
            }
        }
        else if (user.EmailConfirmed)
        {
            users.PasswordHasher.HashPassword(user, password);
            await email.SendAsync(
                emailAddress,
                "You already have a BudgetHub account",
                "Someone tried to register with this email address. If it was you, sign in or reset your password.",
                ct);
            return AuthResult.Success;
        }
        else
        {
            // Not confirmed yet: use the newest details. This also cancels older confirmation links.
            user.DisplayName = displayName.Trim();
            var resetToken = await users.GeneratePasswordResetTokenAsync(user);
            ThrowIfFailed(await users.ResetPasswordAsync(user, resetToken, password));
        }

        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        await email.SendAsync(
            emailAddress,
            "Confirm your BudgetHub account",
            $"Confirm your email: {CreateLink("confirm-email", user.Id, token)}\n"
            + "If you did not register, ignore this email.",
            ct);

        return AuthResult.Success;
    }

    public async Task<AuthResult> ConfirmEmailAsync(Guid userId, string token)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || DecodeToken(token) is not { } decoded)
        {
            return InvalidToken;
        }

        var confirmed = await users.ConfirmEmailAsync(user, decoded);
        if (!confirmed.Succeeded)
        {
            return InvalidToken;
        }

        if (!await users.IsInRoleAsync(user, AppRoles.User))
        {
            ThrowIfFailed(await users.AddToRoleAsync(user, AppRoles.User));
        }

        return AuthResult.Success;
    }

    public async Task<AuthResult> LoginAsync(
        string emailAddress, string password, string? ipAddress, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(emailAddress.Trim());

        if (user is null)
        {
            users.PasswordHasher.VerifyHashedPassword(new AppUser(), DummyHash, password);
            return InvalidCredentials;
        }

        if (await users.IsLockedOutAsync(user))
        {
            users.PasswordHasher.VerifyHashedPassword(user, DummyHash, password);
            return InvalidCredentials;
        }

        if (!await users.CheckPasswordAsync(user, password))
        {
            await users.AccessFailedAsync(user);
            return InvalidCredentials;
        }

        if (user.IsDisabled)
        {
            return InvalidCredentials;
        }

        // Only someone who knows the password can see this message.
        if (!user.EmailConfirmed)
        {
            return new AuthResult(AuthError.EmailNotConfirmed);
        }

        await users.ResetAccessFailedCountAsync(user);

        var refreshToken = await sessions.StartAsync(user.Id, ipAddress, ct);
        return await CreateResultAsync(user, refreshToken);
    }

    public async Task<AuthResult> RefreshAsync(string refreshToken, string? ipAddress, CancellationToken ct)
    {
        var rotation = await sessions.RotateAsync(refreshToken, ipAddress, ct);

        if (rotation.Status == RotationStatus.Conflict)
        {
            return new AuthResult(AuthError.RefreshConflict);
        }

        if (rotation.Status == RotationStatus.Invalid || rotation.Token is null)
        {
            return InvalidToken;
        }

        var user = await users.FindByIdAsync(rotation.UserId.ToString());
        if (user is null || user.IsDisabled)
        {
            await sessions.EndAllAsync(rotation.UserId, ct);
            return InvalidToken;
        }

        return await CreateResultAsync(user, rotation.Token);
    }

    public Task LogoutAsync(string refreshToken, CancellationToken ct) => sessions.EndAsync(refreshToken, ct);

    public async Task ForgotPasswordAsync(string emailAddress, CancellationToken ct)
    {
        var user = await users.FindByEmailAsync(emailAddress.Trim());
        if (user is null || !user.EmailConfirmed || user.IsDisabled)
        {
            return;
        }

        var token = await users.GeneratePasswordResetTokenAsync(user);
        await email.SendAsync(
            user.Email!,
            "Reset your BudgetHub password",
            $"Reset your password: {CreateLink("reset-password", user.Id, token)}\n"
            + "If you did not ask for this, ignore this email.",
            ct);
    }

    public async Task<AuthResult> ResetPasswordAsync(
        Guid userId, string token, string newPassword, CancellationToken ct)
    {
        var passwordErrors = await ValidatePasswordAsync(newPassword);
        if (passwordErrors.Count > 0)
        {
            return new AuthResult(AuthError.PasswordRejected, Messages: passwordErrors);
        }

        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || DecodeToken(token) is not { } decoded)
        {
            return InvalidToken;
        }

        var reset = await users.ResetPasswordAsync(user, decoded, newPassword);
        if (!reset.Succeeded)
        {
            return InvalidToken;
        }

        await users.SetLockoutEndDateAsync(user, null);
        await sessions.EndAllAsync(user.Id, ct);
        return AuthResult.Success;
    }

    public async Task<UserProfile?> GetProfileAsync(Guid userId)
    {
        var user = await users.FindByIdAsync(userId.ToString());
        if (user is null || user.IsDisabled)
        {
            return null;
        }

        var roles = await users.GetRolesAsync(user);
        return new UserProfile(user.Id, user.Email!, user.DisplayName, [.. roles]);
    }

    private async Task<AuthResult> CreateResultAsync(AppUser user, IssuedRefreshToken refreshToken)
    {
        var (accessToken, expires) = accessTokens.Create(
            user.Id, refreshToken.SessionId, await users.GetRolesAsync(user));

        return new AuthResult(
            AuthError.None,
            new AuthTokens(accessToken, expires, refreshToken.Value, refreshToken.Expires));
    }

    private async Task<List<string>> ValidatePasswordAsync(string password)
    {
        var errors = new List<string>();

        foreach (var validator in users.PasswordValidators)
        {
            var result = await validator.ValidateAsync(users, new AppUser(), password);
            errors.AddRange(result.Errors.Select(e => e.Description));
        }

        return errors;
    }

    // The token goes after '#', so browsers never send it to a server or write it to access logs.
    private string CreateLink(string page, Guid userId, string token)
    {
        var baseUrl = configuration["App:PublicUrl"]?.TrimEnd('/');
        return $"{baseUrl}/{page}#userId={userId}&token={Base64UrlEncoder.Encode(token)}";
    }

    private static string? DecodeToken(string token)
    {
        try
        {
            return Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(token));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static void ThrowIfFailed(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Identity operation failed: {string.Join(", ", result.Errors.Select(e => e.Code))}");
        }
    }
}