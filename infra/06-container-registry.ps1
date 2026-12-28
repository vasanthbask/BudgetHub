#Requires -Modules Az.Accounts, Az.Resources, Az.ContainerRegistry

param(
    [string]$Location = 'centralus',

    # Production needs Premium for a private endpoint. You can upgrade later without downtime.
    [ValidateSet('Basic', 'Standard', 'Premium')]
    [string]$Sku = 'Basic'
)

$ErrorActionPreference = 'Stop'

$context = Get-AzContext
if (-not $context) { throw 'Run Connect-AzAccount -DeviceCode first.' }

# One registry for all environments, so production runs exactly the image that was tested.
$resourceGroup = 'rg-budgethub-shared'
$registryName = "acrbudgethub$($context.Subscription.Id.Substring(0, 6))"

if ((Get-AzResourceProvider -ProviderNamespace Microsoft.ContainerRegistry).RegistrationState -contains 'NotRegistered') {
    Register-AzResourceProvider -ProviderNamespace Microsoft.ContainerRegistry | Out-Null
    Write-Host 'Registering Microsoft.ContainerRegistry...'
    while ((Get-AzResourceProvider -ProviderNamespace Microsoft.ContainerRegistry).RegistrationState -contains 'Registering') {
        Start-Sleep -Seconds 10
    }
}

New-AzResourceGroup -Name $resourceGroup -Location $Location -Force | Out-Null

if ((Get-AzContainerRegistry -ResourceGroupName $resourceGroup).Name -notcontains $registryName) {
    Write-Host "Creating $registryName..."
    New-AzContainerRegistry -ResourceGroupName $resourceGroup -Name $registryName -Location $Location -Sku $Sku | Out-Null
}

$registry = Get-AzContainerRegistry -ResourceGroupName $resourceGroup -Name $registryName
Write-Host "Registry: $($registry.LoginServer)"