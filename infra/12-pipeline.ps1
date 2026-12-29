#Requires -Modules Az.Accounts, Az.Resources, Az.ManagedServiceIdentity

param(
    # Let's Encrypt uses this address for certificate problems.
    [Parameter(Mandatory)]
    [string]$CertificateEmail,

    [string]$Location = 'centralus',
    [ValidateSet('dev', 'stg', 'prod')]
    [string]$Environment = 'dev'
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

$context = Get-AzContext
if (-not $context) { throw 'Run Connect-AzAccount -DeviceCode first.' }

$subscription = "/subscriptions/$($context.Subscription.Id)"
$suffix = $context.Subscription.Id.Substring(0, 6)
$sharedGroup = 'rg-budgethub-shared'
$resourceGroup = "rg-budgethub-$Environment"
$clusterName = "aks-budgethub-$Environment"
$clusterId = "$subscription/resourceGroups/$resourceGroup/providers/Microsoft.ContainerService/managedClusters/$clusterName"

$repository = gh repo view --json nameWithOwner --jq .nameWithOwner
Write-Host "Repository:  $repository"
Write-Host "Environment: $Environment"

# --- GitHub environment ---

# Only code on main can be deployed.
$settings = @{ deployment_branch_policy = @{ protected_branches = $false; custom_branch_policies = $true } }

# GitHub offers approvals for public repositories, or for private ones on the Enterprise plan.
if ($Environment -eq 'prod' -and (gh repo view --json visibility --jq .visibility) -eq 'PUBLIC') {
    $settings.reviewers = @(@{ type = 'User'; id = [int](gh api user --jq .id) })
}
try {
    $settings | ConvertTo-Json -Depth 5 | gh api --method PUT "repos/$repository/environments/$Environment" --input - | Out-Null
}
catch {
    throw 'GitHub refused to create the environment. A private repository needs GitHub Pro or Team, or make the repository public.'
}

$policies = "repos/$repository/environments/$Environment/deployment-branch-policies"
if (@(gh api $policies --jq '.branch_policies[].name') -notcontains 'main') {
    gh api --method POST $policies -f name=main | Out-Null
}

# --- Azure identities. None of them has a password. ---

# GitHub decides how it names this repository to Azure. New repositories include ID numbers.
$gitHubSubject = gh api "repos/$repository/actions/oidc/customization/sub" --jq .sub_claim_prefix
if (-not $gitHubSubject) { $gitHubSubject = "repo:$repository" }
$gitHub = 'https://token.actions.githubusercontent.com'
$cluster = (Get-AzResource -ResourceId $clusterId -ExpandProperties).Properties.oidcIssuerProfile.issuerURL

function Set-Identity([string]$Group, [string]$Name, [string]$Issuer, [string]$Subject) {
    $identity = New-AzUserAssignedIdentity -ResourceGroupName $Group -Name $Name -Location $Location
    New-AzFederatedIdentityCredential -ResourceGroupName $Group -IdentityName $Name -Name 'trust' -Issuer $Issuer -Subject $Subject -Audience 'api://AzureADTokenExchange' | Out-Null
    Write-Host "Ready: $Name"
    $identity
}

$build = Set-Identity $sharedGroup   'id-budgethub-build'                $gitHub  "${gitHubSubject}:ref:refs/heads/main"
$deploy = Set-Identity $resourceGroup "id-budgethub-deploy-$Environment"  $gitHub  "${gitHubSubject}:environment:$Environment"
$migrate = Set-Identity $resourceGroup "id-budgethub-migrate-$Environment" $cluster 'system:serviceaccount:budgethub:budgethub-migrate'

$grants = @(
    @{ ObjectId = $build.PrincipalId; RoleDefinitionName = 'AcrPush'
        Scope = "$subscription/resourceGroups/$sharedGroup/providers/Microsoft.ContainerRegistry/registries/acrbudgethub$suffix" 
    }
    @{ ObjectId = $deploy.PrincipalId; RoleDefinitionName = 'Reader'
        Scope = "$subscription/resourceGroups/$resourceGroup" 
    }
    @{ ObjectId = $deploy.PrincipalId; RoleDefinitionName = 'Azure Kubernetes Service Cluster User Role'
        Scope = $clusterId 
    }
    # Full control inside the budgethub namespace, and nowhere else in the cluster.
    @{ ObjectId = $deploy.PrincipalId; RoleDefinitionName = 'Azure Kubernetes Service RBAC Admin'
        Scope = "$clusterId/namespaces/budgethub" 
    }
)
foreach ($grant in $grants) {
    if (-not (Get-AzRoleAssignment @grant)) {
        New-AzRoleAssignment @grant -ObjectType ServicePrincipal | Out-Null
        Write-Host "Granted: $($grant.RoleDefinitionName)"
    }
}

# --- GitHub settings. These are names and IDs, not secrets. ---

gh variable set AZURE_TENANT_ID       --body $context.Tenant.Id       --repo $repository
gh variable set AZURE_SUBSCRIPTION_ID --body $context.Subscription.Id --repo $repository
gh variable set AZURE_BUILD_CLIENT_ID --body $build.ClientId          --repo $repository
gh variable set CERTIFICATE_EMAIL     --body $CertificateEmail        --repo $repository
gh variable set AZURE_CLIENT_ID       --body $deploy.ClientId         --repo $repository --env $Environment

Write-Host ''
Write-Host "Migration identity: id-budgethub-migrate-$Environment"
Write-Host "Object ID:          $($migrate.PrincipalId)"