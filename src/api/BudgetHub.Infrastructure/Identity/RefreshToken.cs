namespace BudgetHub.Infrastructure.Identity;

public sealed class RefreshToken
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }

    // SHA-256 hash. The token itself is never stored.
    public byte[] TokenHash { get; init; } = [];

    // Shared by every token that comes from the same login.
    public Guid SessionId { get; init; }
    public DateTimeOffset SessionExpiresDate { get; init; }

    public DateTimeOffset CreatedDate { get; init; }
    public DateTimeOffset ExpiresDate { get; init; }
    public DateTimeOffset? RevokedDate { get; set; }
    public Guid? ReplacedByTokenId { get; set; }
    public string? CreatedByIp { get; init; }

    public byte[] RowVersion { get; init; } = [];
}