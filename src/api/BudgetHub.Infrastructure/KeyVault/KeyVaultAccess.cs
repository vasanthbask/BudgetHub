using Azure.Core;
using Azure.Identity;

namespace BudgetHub.Infrastructure.KeyVault;

public sealed record KeyVaultAccess(Uri Uri, TokenCredential Credential)
{
    // The key that encrypts the shared Data Protection keys. Without a version, rotation needs no change here.
    public Uri DataProtectionKeyUri => new(Uri, "keys/data-protection");

    // Returns null when no vault is configured, which is only allowed in development.
    public static KeyVaultAccess? Create(string? vaultUri, bool isDevelopment)
    {
        if (string.IsNullOrWhiteSpace(vaultUri))
        {
            return isDevelopment
                ? null
                : throw new InvalidOperationException("KeyVault:Uri is not configured.");
        }

        return new KeyVaultAccess(new Uri(vaultUri), CreateCredential(isDevelopment));
    }

    // Development uses your own sign-in. In AKS, the pod's workload identity is used.
    private static TokenCredential CreateCredential(bool isDevelopment) => isDevelopment
        ? new ChainedTokenCredential(
            new AzurePowerShellCredential(new AzurePowerShellCredentialOptions
            {
                ProcessTimeout = TimeSpan.FromSeconds(30)
            }),
            new AzureCliCredential())
        : new WorkloadIdentityCredential();
}