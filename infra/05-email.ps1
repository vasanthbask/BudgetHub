#Requires -Modules Az.Accounts, Az.Resources, Az.Communication

param(
    [ValidateSet('dev', 'stg', 'prod')]
    [string]$Environment = 'dev'
)

$ErrorActionPreference = 'Stop'

$context = Get-AzContext
if (-not $context) { throw 'Run Connect-AzAccount -DeviceCode first.' }

$suffix = $context.Subscription.Id.Substring(0, 6)
$resourceGroup = "rg-budgethub-$Environment"
$emailName = "email-budgethub-$Environment-$suffix"
$serviceName = "acs-budgethub-$Environment-$suffix"

if ((Get-AzResourceProvider -ProviderNamespace Microsoft.Communication).RegistrationState -contains 'NotRegistered') {
    Register-AzResourceProvider -ProviderNamespace Microsoft.Communication | Out-Null
    Write-Host 'Registering Microsoft.Communication...'
    while ((Get-AzResourceProvider -ProviderNamespace Microsoft.Communication).RegistrationState -contains 'Registering') {
        Start-Sleep -Seconds 10
    }
}

# Lists first, because asking for a missing resource by name can be an error.
if ((Get-AzEmailService -ResourceGroupName $resourceGroup).Name -notcontains $emailName) {
    Write-Host "Creating $emailName..."
    New-AzEmailService -ResourceGroupName $resourceGroup -Name $emailName -DataLocation UnitedStates | Out-Null
}

if ((Get-AzEmailServiceDomain -ResourceGroupName $resourceGroup -EmailServiceName $emailName).Name -notcontains 'AzureManagedDomain') {
    Write-Host 'Creating the sender domain...'
    New-AzEmailServiceDomain -ResourceGroupName $resourceGroup -EmailServiceName $emailName -Name AzureManagedDomain -DomainManagement AzureManaged | Out-Null
}
$domain = Get-AzEmailServiceDomain -ResourceGroupName $resourceGroup -EmailServiceName $emailName -Name AzureManagedDomain

if ((Get-AzCommunicationService -ResourceGroupName $resourceGroup).Name -notcontains $serviceName) {
    Write-Host "Creating $serviceName..."
    New-AzCommunicationService -ResourceGroupName $resourceGroup -Name $serviceName -DataLocation UnitedStates -Location Global -LinkedDomain @($domain.Id) | Out-Null
}
$service = Get-AzCommunicationService -ResourceGroupName $resourceGroup -Name $serviceName

Write-Host ''
Write-Host "Email:Endpoint = https://$($service.HostName)"
Write-Host "Email:Sender   = DoNotReply@$($domain.FromSenderDomain)"