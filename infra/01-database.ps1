#Requires -Modules Az.Accounts, Az.Resources, Az.Sql

param(
    [string]$Location = 'centralus',
    [string]$Environment = 'dev'
)

$ErrorActionPreference = 'Stop'

$context = Get-AzContext
if (-not $context) { throw 'Run Connect-AzAccount first.' }

$suffix = $context.Subscription.Id.Substring(0, 6)
$resourceGroup = "rg-budgethub-$Environment"
$serverName = "sql-budgethub-$Environment-$suffix"
$databaseName = 'BudgetHub'

Write-Host "Subscription: $($context.Subscription.Name)"
Write-Host "Location:     $Location"

if ((Get-AzResourceProvider -ProviderNamespace Microsoft.Sql).RegistrationState -contains 'NotRegistered') {
    Register-AzResourceProvider -ProviderNamespace Microsoft.Sql | Out-Null
}

New-AzResourceGroup -Name $resourceGroup -Location $Location -Force | Out-Null

$server = Get-AzSqlServer -ResourceGroupName $resourceGroup -ServerName $serverName -ErrorAction SilentlyContinue
if (-not $server) {
    Write-Host "Creating server $serverName..."
    $me = Get-AzADUser -SignedIn
    $serverSettings = @{
        ResourceGroupName                       = $resourceGroup
        ServerName                              = $serverName
        Location                                = $Location
        ExternalAdminName                       = $me.DisplayName
        ExternalAdminSID                        = $me.Id
        EnableActiveDirectoryOnlyAuthentication = $true
        MinimalTlsVersion                       = '1.2'
    }
    New-AzSqlServer @serverSettings | Out-Null
}

# Allow this computer only. Production uses private endpoints instead.
$myIp = (Invoke-RestMethod -Uri 'https://api.ipify.org').Trim()
$rule = @{
    ResourceGroupName = $resourceGroup
    ServerName        = $serverName
    FirewallRuleName  = 'dev-machine'
    StartIpAddress    = $myIp
    EndIpAddress      = $myIp
}
if (Get-AzSqlServerFirewallRule -ResourceGroupName $resourceGroup -ServerName $serverName |
    Where-Object FirewallRuleName -eq 'dev-machine') {
    Set-AzSqlServerFirewallRule @rule | Out-Null
}
else {
    New-AzSqlServerFirewallRule @rule | Out-Null
}

$database = Get-AzSqlDatabase -ResourceGroupName $resourceGroup -ServerName $serverName |
Where-Object DatabaseName -eq $databaseName
if (-not $database) {
    Write-Host "Creating database $databaseName..."
    $databaseSettings = @{
        ResourceGroupName           = $resourceGroup
        ServerName                  = $serverName
        DatabaseName                = $databaseName
        Edition                     = 'GeneralPurpose'
        ComputeModel                = 'Serverless'
        ComputeGeneration           = 'Gen5'
        VCore                       = 2
        MinimumCapacity             = 0.5
        AutoPauseDelayInMinutes     = 60
        BackupStorageRedundancy     = 'Local'
        UseFreeLimit                = $true
        FreeLimitExhaustionBehavior = 'AutoPause'
    }
    New-AzSqlDatabase @databaseSettings | Out-Null
}

Write-Host ''
Write-Host 'Server:            ' "$serverName.database.windows.net"
Write-Host 'Database:          ' $databaseName
Write-Host 'Connection string:'
Write-Host "Server=tcp:$serverName.database.windows.net,1433;Database=$databaseName;Authentication=Active Directory Default;Encrypt=True;Connect Timeout=60"