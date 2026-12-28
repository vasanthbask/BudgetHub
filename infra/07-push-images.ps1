#Requires -Modules Az.Accounts, Az.ContainerRegistry

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')

function Invoke-Checked([scriptblock]$Command) {
    & $Command
    if ($LASTEXITCODE -ne 0) { throw "Command failed: $Command" }
}

Push-Location $root
try {
    # The tag names the exact commit, so it must match what is committed.
    if (git status --porcelain) { throw 'Commit your changes first.' }
    $tag = git rev-parse --short=12 HEAD

    $registryName = "acrbudgethub$((Get-AzContext).Subscription.Id.Substring(0, 6))"
    $server = "$registryName.azurecr.io"
    Connect-AzContainerRegistry -Name $registryName | Out-Null

    # AKS nodes use amd64, even when this Mac does not.
    Invoke-Checked { docker buildx build --platform linux/amd64 --file src/api/Dockerfile --tag "$server/budgethub-api:$tag" --push . }
    Invoke-Checked { docker buildx build --platform linux/amd64 --tag "$server/budgethub-web:$tag" --push src/web }

    Write-Host "Pushed budgethub-api:$tag and budgethub-web:$tag"
}
finally {
    Pop-Location
}