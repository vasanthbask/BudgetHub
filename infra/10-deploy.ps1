#Requires -Modules Az.Accounts

param(
    # The image tag: the first 12 characters of the commit.
    [Parameter(Mandatory)]
    [ValidatePattern('^[0-9a-f]{12}$')]
    [string]$Tag,

    # Let's Encrypt uses this address for certificate problems.
    [Parameter(Mandatory)]
    [string]$CertificateEmail,

    [string]$Location = 'centralus',
    [ValidateSet('dev', 'stg', 'prod')]
    [string]$Environment = 'dev'
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

$subscriptionId = (Get-AzContext).Subscription.Id
$suffix = $subscriptionId.Substring(0, 6)
$group = "/subscriptions/$subscriptionId/resourceGroups/rg-budgethub-$Environment"
$clusterName = "aks-budgethub-$Environment"
$dnsLabel = "budgethub-$Environment-$suffix"
$hostName = "$dnsLabel.$Location.cloudapp.azure.com"
$chart = Join-Path $PSScriptRoot '../deploy/helm/budgethub'

# Stops a deployment from going to whichever cluster you used last.
if ((kubectl config current-context) -notlike "$clusterName*") {
    throw "kubectl is not connected to $clusterName. Run Import-AzAksCredential first."
}

function Get-Property([string]$Path, [string]$ApiVersion, [string]$Name) {
    $response = Invoke-AzRestMethod -Method GET -Path "$group/providers/${Path}?api-version=$ApiVersion"
    if ($response.StatusCode -ne 200) { throw "Could not read $Path (status $($response.StatusCode))." }
    ($response.Content | ConvertFrom-Json).properties.$Name
}

$identities = 'Microsoft.ManagedIdentity/userAssignedIdentities'
$senderDomain = Get-Property "Microsoft.Communication/emailServices/email-budgethub-$Environment-$suffix/domains/AzureManagedDomain" '2023-04-01' 'fromSenderDomain'
$emailHost = Get-Property "Microsoft.Communication/communicationServices/acs-budgethub-$Environment-$suffix" '2023-04-01' 'hostName'

$values = @{
    'image.registry'             = "acrbudgethub$suffix.azurecr.io"
    'image.tag'                  = $Tag
    'host'                       = $hostName
    'dnsLabel'                   = $dnsLabel
    'certificateEmail'           = $CertificateEmail
    'api.identityClientId'       = Get-Property "$identities/id-budgethub-api-$Environment" '2023-01-31' 'clientId'
    'api.keyVaultUri'            = "https://kv-budgethub-$Environment-$suffix.vault.azure.net/"
    'api.emailEndpoint'          = "https://$emailHost"
    'api.emailSender'            = "DoNotReply@$senderDomain"
    'migration.identityClientId' = Get-Property "$identities/id-budgethub-migrate-$Environment" '2023-01-31' 'clientId'
    'migration.sqlServer'        = "sql-budgethub-$Environment-$suffix.database.windows.net"
}

$arguments = @(
    'upgrade', '--install', 'budgethub', $chart
    '--namespace', 'budgethub', '--create-namespace'
    '--rollback-on-failure', '--wait', '--timeout', '15m'
)

# Without a file of its own, an environment uses the production defaults in values.yaml.
$valuesFile = Join-Path $chart "values-$Environment.yaml"
if (Test-Path $valuesFile) { $arguments += '--values', $valuesFile }

foreach ($name in $values.Keys) {
    $arguments += '--set-string', "$name=$($values[$name])"
}

helm @arguments
$failed = $LASTEXITCODE -ne 0

Write-Host "`nDatabase migration log:"
kubectl logs job/budgethub-migrate --namespace budgethub
if ($failed) { throw 'The release failed, so the previous version was put back. The reason is in the messages above.' }

# Checks the public address, the certificate, the gateway and the API in one request.
$url = "https://$hostName/api/v1/system/info"
Write-Host "`nChecking $url..."
for ($attempt = 1; ; $attempt++) {
    try {
        Invoke-RestMethod -Uri $url -TimeoutSec 15 | Out-Null
        break
    }
    catch {
        if ($attempt -ge 30) { throw "The release was installed, but $url does not respond: $($_.Exception.Message)" }
        Start-Sleep -Seconds 10
    }
}

Write-Host "Deployed $Tag to https://$hostName"