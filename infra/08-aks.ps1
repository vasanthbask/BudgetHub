#Requires -Modules Az.Accounts, Az.Resources, Az.Sql, Az.KeyVault

param(
    [string]$Location = 'centralus',
    [ValidateSet('dev', 'stg', 'prod')]
    [string]$Environment = 'dev',
    [string]$NodeSize = 'Standard_B2s_v2',
    [int]$MaxNodes = 3
)

$ErrorActionPreference = 'Stop'

$context = Get-AzContext
if (-not $context) { throw 'Run Connect-AzAccount -DeviceCode first.' }

$subscription = "/subscriptions/$($context.Subscription.Id)"
$suffix = $context.Subscription.Id.Substring(0, 6)
$resourceGroup = "rg-budgethub-$Environment"
$clusterName = "aks-budgethub-$Environment"

foreach ($provider in 'Microsoft.ContainerService', 'Microsoft.ManagedIdentity', 'Microsoft.Network', 'Microsoft.Compute') {
    if ((Get-AzResourceProvider -ProviderNamespace $provider).RegistrationState -contains 'NotRegistered') {
        Write-Host "Registering $provider..."
        Register-AzResourceProvider -ProviderNamespace $provider | Out-Null
        while ((Get-AzResourceProvider -ProviderNamespace $provider).RegistrationState -contains 'Registering') {
            Start-Sleep -Seconds 10
        }
    }
}

Write-Host "Creating $clusterName. This usually takes 5 to 15 minutes..."
$deployment = New-AzResourceGroupDeployment -Name 'aks' -ResourceGroupName $resourceGroup -TemplateFile (Join-Path $PSScriptRoot 'aks.json') -TemplateParameterObject @{
    location             = $Location
    clusterName          = $clusterName
    identityName         = "id-budgethub-api-$Environment"
    nodeSize             = $NodeSize
    maxNodes             = $MaxNodes
    disableLocalAccounts = $Environment -ne 'dev'
}
$apiPrincipal = $deployment.Outputs.identityPrincipalId.Value
$kubeletPrincipal = $deployment.Outputs.kubeletPrincipalId.Value

# Each identity gets only what it needs.
$grants = @(
    @{ ObjectId = $kubeletPrincipal; RoleDefinitionName = 'AcrPull'
        Scope = "$subscription/resourceGroups/rg-budgethub-shared/providers/Microsoft.ContainerRegistry/registries/acrbudgethub$suffix" 
    }
    @{ ObjectId = $apiPrincipal; RoleDefinitionName = 'Key Vault Secrets User'
        Scope = "$subscription/resourceGroups/$resourceGroup/providers/Microsoft.KeyVault/vaults/kv-budgethub-$Environment-$suffix" 
    }
    @{ ObjectId = $apiPrincipal; RoleDefinitionName = 'Key Vault Crypto Service Encryption User'
        Scope = "$subscription/resourceGroups/$resourceGroup/providers/Microsoft.KeyVault/vaults/kv-budgethub-$Environment-$suffix" 
    }
    @{ ObjectId = $apiPrincipal; RoleDefinitionName = 'Communication and Email Service Owner'
        Scope = "$subscription/resourceGroups/$resourceGroup/providers/Microsoft.Communication/communicationServices/acs-budgethub-$Environment-$suffix" 
    }
)
foreach ($grant in $grants) {
    if (-not (Get-AzRoleAssignment @grant)) {
        New-AzRoleAssignment @grant -ObjectType ServicePrincipal | Out-Null
        Write-Host "Granted: $($grant.RoleDefinitionName)"
    }
}

# Lets the cluster reach the database. Production will use a private endpoint instead.
$outboundIp = (Get-AzResource -ResourceId $deployment.Outputs.outboundIpId.Value -ExpandProperties).Properties.ipAddress
$rule = @{
    ResourceGroupName = $resourceGroup
    ServerName        = "sql-budgethub-$Environment-$suffix"
    FirewallRuleName  = 'aks'
    StartIpAddress    = $outboundIp
    EndIpAddress      = $outboundIp
}
$rules = Get-AzSqlServerFirewallRule -ResourceGroupName $resourceGroup -ServerName $rule.ServerName
if ($rules.FirewallRuleName -contains 'aks') {
    Set-AzSqlServerFirewallRule @rule | Out-Null
}
else {
    New-AzSqlServerFirewallRule @rule | Out-Null
}

Write-Host ''
Write-Host "Cluster $clusterName is ready."