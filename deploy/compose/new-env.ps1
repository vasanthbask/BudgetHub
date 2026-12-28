# Creates the local passwords for Docker Compose. Git ignores the .env file.
$ErrorActionPreference = 'Stop'
$path = Join-Path $PSScriptRoot '.env'

if (Test-Path $path) {
    Write-Host 'Kept the existing .env file.'
    return
}

$bytes = [System.Security.Cryptography.RandomNumberGenerator]::GetBytes(24)
$key = [System.Security.Cryptography.ECDsa]::Create([System.Security.Cryptography.ECCurve+NamedCurves]::nistP256)

@(
    "SQL_PASSWORD=Aa1-$([Convert]::ToHexString($bytes))"
    "JWT_SIGNING_KEY=$([Convert]::ToBase64String($key.ExportPkcs8PrivateKey()))"
) | Set-Content $path

Write-Host "Created $path"