# Creates or updates the local Docker database. It never touches Azure SQL.
$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '../..')
$password = (Get-Content (Join-Path $PSScriptRoot '.env') | Where-Object { $_ -like 'SQL_PASSWORD=*' }) -replace '^SQL_PASSWORD=', ''
$connection = "Server=localhost,14333;Database=BudgetHub;User Id=sa;Password=$password;Encrypt=True;TrustServerCertificate=True;Connect Timeout=60"

Push-Location $root
try {
    dotnet ef database update --project src/api/BudgetHub.Infrastructure --startup-project src/api/BudgetHub.Api --connection $connection
    if ($LASTEXITCODE -ne 0) { throw 'The migration failed. If SQL Server is still starting, wait a minute and try again.' }
}
finally {
    Pop-Location
}