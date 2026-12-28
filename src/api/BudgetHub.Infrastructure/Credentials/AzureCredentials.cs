using Azure.Core;
using Azure.Identity;

namespace BudgetHub.Infrastructure.Credentials;

public static class AzureCredentials
{
    // Development uses your own sign-in. In AKS, the pod's workload identity is used.
    public static TokenCredential Create(bool isDevelopment) => isDevelopment
        ? new ChainedTokenCredential(
            new AzurePowerShellCredential(new AzurePowerShellCredentialOptions
            {
                ProcessTimeout = TimeSpan.FromSeconds(30)
            }),
            new AzureCliCredential())
        : new WorkloadIdentityCredential();
}