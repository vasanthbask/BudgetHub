#Requires -Modules Az.Accounts, Az.Resources, Az.KeyVault

param(
    [string]$Location = 'centralus',
    [ValidateSet('dev', 'stg', 'prod')]
    [string]$Environment = 'dev'
)

$ErrorActionPreference = 'Stop'

$context = Get-AzContext
if (-not $context) { throw 'Run Connect-AzAccount -DeviceCode first.' }

$suffix = $context.Subscription.Id.Substring(0, 6)
$resourceGroup = "rg-budgethub-$Environment"
$serverName = "sql-budgethub-$Environment-$suffix"
$vaultName = "kv-budgethub-$Environment-$suffix"

Write-Host "Subscription: $($context.Subscription.Name)"
Write-Host "Key vault:    $vaultName"

if ((Get-AzResourceProvider -ProviderNamespace Microsoft.KeyVault).RegistrationState -contains 'NotRegistered') {
    Register-AzResourceProvider -ProviderNamespace Microsoft.KeyVault | Out-Null
}

$vault = Get-AzKeyVault -VaultName $vaultName -ResourceGroupName $resourceGroup -ErrorAction SilentlyContinue
if (-not $vault) {
    Write-Host 'Creating the key vault...'
    $vaultSettings = @{
        Name              = $vaultName
        ResourceGroupName = $resourceGroup
        Location          = $Location
    }

    # Purge protection can never be turned off again, so dev leaves it out.
    if ($Environment -ne 'dev') { $vaultSettings.EnablePurgeProtection = $true }
    $vault = New-AzKeyVault @vaultSettings
}

# Creating a vault does not give you access to its contents. These roles do.
$me = Get-AzADUser -SignedIn
foreach ($role in 'Key Vault Secrets Officer', 'Key Vault Crypto Officer') {
    $assignment = @{ ObjectId = $me.Id; RoleDefinitionName = $role; Scope = $vault.ResourceId }
    if (-not (Get-AzRoleAssignment @assignment)) {
        New-AzRoleAssignment @assignment | Out-Null
    }
}

Write-Host 'Waiting for the roles to take effect...'
for ($attempt = 1; ; $attempt++) {
    try {
        Get-AzKeyVaultSecret -VaultName $vaultName -ErrorAction Stop | Out-Null
        Get-AzKeyVaultKey -VaultName $vaultName -ErrorAction Stop | Out-Null
        break
    }
    catch {
        if ($attempt -ge 30) { throw }
        Start-Sleep -Seconds 10
    }
}

function Add-SecretIfMissing([string]$Name, [scriptblock]$CreateValue) {
    if (Get-AzKeyVaultSecret -VaultName $vaultName -Name $Name) {
        Write-Host "Kept:    $Name"
        return
    }

    $value = ConvertTo-SecureString (& $CreateValue) -AsPlainText -Force
    Set-AzKeyVaultSecret -VaultName $vaultName -Name $Name -SecretValue $value | Out-Null
    Write-Host "Created: $Name"
}

# '--' in a secret name becomes ':' in .NET configuration.
Add-SecretIfMissing 'ConnectionStrings--BudgetDb' {
    "Server=tcp:$serverName.database.windows.net,1433;Database=BudgetHub;Authentication=Active Directory Default;Encrypt=True;Connect Timeout=60"
}

Add-SecretIfMissing 'Jwt--SigningKey' {
    $key = [System.Security.Cryptography.ECDsa]::Create([System.Security.Cryptography.ECCurve+NamedCurves]::nistP256)
    [Convert]::ToBase64String($key.ExportPkcs8PrivateKey())
}

# New roles can work on one Azure server before another, so keep trying for up to 10 minutes.
for ($attempt = 1; ; $attempt++) {
    try {
        # Lists the keys first, because asking for a missing key by name is an error.
        $keys = @(Get-AzKeyVaultKey -VaultName $vaultName -ErrorAction Stop)
        if ($keys.Name -contains 'data-protection') {
            Write-Host 'Kept:    data-protection key'
        }
        else {
            Add-AzKeyVaultKey -VaultName $vaultName -Name 'data-protection' -Destination Software -KeyType RSA -Size 3072 -KeyOps wrapKey, unwrapKey -ErrorAction Stop | Out-Null
            Write-Host 'Created: data-protection key'
        }
        break
    }
    catch {
        if ($attempt -ge 40 -or $_.Exception.Message -notmatch 'Forbidden|not authorized') { throw }
        Start-Sleep -Seconds 15
    }
}

Write-Host ''
Write-Host "Vault address: $($vault.VaultUri)"