#Requires -Modules Az.Accounts, Az.Aks

param(
    [Parameter(Mandatory)]
    [ValidateSet('Start', 'Stop')]
    [string]$Action,

    # Only dev, so production can never be stopped by accident.
    [ValidateSet('dev')]
    [string]$Environment = 'dev'
)

$ErrorActionPreference = 'Stop'
$cluster = @{ ResourceGroupName = "rg-budgethub-$Environment"; Name = "aks-budgethub-$Environment" }

if ($Action -eq 'Start') { Start-AzAksCluster @cluster | Out-Null }
else { Stop-AzAksCluster @cluster | Out-Null }

Write-Host "$Action completed for $($cluster.Name)."