namespace BudgetHub.Infrastructure.Identity;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;

    // Base64 PKCS#8 EC P-256 private keys. The previous key is only set during rotation.
    public string SigningKey { get; set; } = string.Empty;
    public string? PreviousSigningKey { get; set; }

    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 7;
    public int SessionDays { get; set; } = 30;
}