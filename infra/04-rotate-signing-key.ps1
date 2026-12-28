#Requires -Modules Az.Accounts, Az.KeyVault

param(
    [ValidateSet('dev', 'stg', 'prod')]
    [string]$Environment = 'dev',

    # Use this if the current key may have leaked. It signs nobody out for good,
    # but every access token issued so far stops working.
    [switch]$Compromised
)

$ErrorActionPreference = 'Stop'

$vaultName = "kv-budgethub-$Environment-$((Get-AzContext).Subscription.Id.Substring(0, 6))"
$current = Get-AzKeyVaultSecret -VaultName $vaultName -Name 'Jwt--SigningKey'
if (-not $current) { throw "No signing key found in $vaultName." }

if ($Compromised) {
    $previous = Get-AzKeyVaultSecret -VaultName $vaultName -Name 'Jwt--PreviousSigningKey'
    if ($previous) {
        Update-AzKeyVaultSecret -VaultName $vaultName -Name 'Jwt--PreviousSigningKey' -Version $previous.Version -Enable $false | Out-Null
    }
}
else {
    # The old key stays valid for checking, so signed-in users notice nothing.
    Set-AzKeyVaultSecret -VaultName $vaultName -Name 'Jwt--PreviousSigningKey' -SecretValue $current.SecretValue | Out-Null
}

$key = [System.Security.Cryptography.ECDsa]::Create([System.Security.Cryptography.ECCurve+NamedCurves]::nistP256)
$value = ConvertTo-SecureString ([Convert]::ToBase64String($key.ExportPkcs8PrivateKey())) -AsPlainText -Force
Set-AzKeyVaultSecret -VaultName $vaultName -Name 'Jwt--SigningKey' -SecretValue $value | Out-Null

Write-Host 'Signing key replaced. Restart the API to use it.'