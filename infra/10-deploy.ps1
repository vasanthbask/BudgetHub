#Requires -Modules Az.Accounts, Az.Resources, Az.Communication

param(
    # The image tag printed by 07-push-images.ps1.
    [Parameter(Mandatory)]
    [string]$Tag,

    # Let's Encrypt uses this address for certificate problems.
    [Parameter(Mandatory)]
    [string]$CertificateEmail,

    [string]$Location = 'centralus',
    [ValidateSet('dev', 'stg', 'prod')]
    [string]$Environment = 'dev'
)

$ErrorActionPreference = 'Stop'

$suffix = (Get-AzContext).Subscription.Id.Substring(0, 6)
$resourceGroup = "rg-budgethub-$Environment"
$clusterName = "aks-budgethub-$Environment"
$dnsLabel = "budgethub-$Environment-$suffix"
$hostName = "$dnsLabel.$Location.cloudapp.azure.com"
$chart = Join-Path $PSScriptRoot '../deploy/helm/budgethub'

# Stops a deployment from going to whichever cluster you used last.
if ((kubectl config current-context) -notlike "$clusterName*") {
    throw "kubectl is not connected to $clusterName. Run Import-AzAksCredential first."
}

$identity = Get-AzResource -ResourceGroupName $resourceGroup -ResourceType Microsoft.ManagedIdentity/userAssignedIdentities -Name "id-budgethub-api-$Environment" -ExpandProperties
$service = Get-AzCommunicationService -ResourceGroupName $resourceGroup -Name "acs-budgethub-$Environment-$suffix"
$domain = Get-AzEmailServiceDomain -ResourceGroupName $resourceGroup -EmailServiceName "email-budgethub-$Environment-$suffix" -Name AzureManagedDomain

$values = @{
    'image.registry'       = "acrbudgethub$suffix.azurecr.io"
    'image.tag'            = $Tag
    'host'                 = $hostName
    'dnsLabel'             = $dnsLabel
    'certificateEmail'     = $CertificateEmail
    'api.identityClientId' = $identity.Properties.clientId
    'api.keyVaultUri'      = "https://kv-budgethub-$Environment-$suffix.vault.azure.net/"
    'api.emailEndpoint'    = "https://$($service.HostName)"
    'api.emailSender'      = "DoNotReply@$($domain.FromSenderDomain)"
}

$arguments = @(
    'upgrade', '--install', 'budgethub', $chart
    '--namespace', 'budgethub', '--create-namespace'
    '--values', (Join-Path $chart "values-$Environment.yaml")
    '--wait', '--timeout', '10m'
)
foreach ($name in $values.Keys) {
    $arguments += '--set-string', "$name=$($values[$name])"
}

helm @arguments
if ($LASTEXITCODE -ne 0) { throw 'The deployment failed. Check: kubectl get pods,events --namespace budgethub' }

Write-Host "Deployed $Tag to https://$hostName"