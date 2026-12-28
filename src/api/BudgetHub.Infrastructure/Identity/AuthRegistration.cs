using BudgetHub.Application.Auth;
using BudgetHub.Infrastructure.Email;
using BudgetHub.Infrastructure.KeyVault;
using BudgetHub.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BudgetHub.Infrastructure.Identity;

public static class AuthRegistration
{
    public static IServiceCollection AddAuth(
        this IServiceCollection services, bool isDevelopment, KeyVaultAccess? keyVault)
    {
        services.AddOptions<JwtOptions>()
            .BindConfiguration("Jwt")
            .Validate(o => !string.IsNullOrWhiteSpace(o.SigningKey), "Jwt:SigningKey is not configured.")
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.Issuer) && !string.IsNullOrWhiteSpace(o.Audience),
                "Jwt:Issuer and Jwt:Audience are required.")
            .ValidateOnStart();

        // These keys sign the links in emails. Every pod must share them.
        // Without a vault, they stay in the local user profile.
        var dataProtection = services.AddDataProtection().SetApplicationName("BudgetHub");
        if (keyVault is not null)
        {
            dataProtection
                .PersistKeysToDbContext<AppDbContext>()
                .ProtectKeysWithAzureKeyVault(keyVault.DataProtectionKeyUri, keyVault.Credential);
        }

        services.AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.User.AllowedUserNameCharacters = string.Empty;

                // Length matters more than symbols and digits.
                options.Password.RequiredLength = 12;
                options.Password.RequiredUniqueChars = 5;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        // Lifetime of email confirmation and password reset links.
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(2));

        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AccessTokenService>();
        services.AddScoped<IRefreshTokenStore, RefreshTokenStore>();
        services.AddScoped<SessionService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IProfileService, ProfileService>();
        services.AddScoped<IUserAdminService, UserAdminService>();

        // A real email service is added before the first Azure deployment.
        if (!isDevelopment)
        {
            throw new InvalidOperationException("No email sender is configured for this environment.");
        }

        services.AddSingleton<IEmailSender, LogEmailSender>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<AccessTokenService>((options, tokens) =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = tokens.CreateValidationParameters();
            });
        services.AddAuthorization();

        return services;
    }
}