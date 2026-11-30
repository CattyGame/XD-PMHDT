[CmdletBinding()]
param(
    [string]$ComposeFile = (Join-Path $env:USERPROFILE '.aura/integration-workspaces/resnet34-a-rollout/compose.json'),
    [ValidateSet('aptos_a', 'hrf')][string]$DrModel = 'aptos_a'
)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $ComposeFile -PathType Leaf)) {
    throw 'Missing reviewed deployment. Supply -ComposeFile; do not restart legacy containers with stale AI/worker images.'
}
$ComposeFile = (Resolve-Path -LiteralPath $ComposeFile).Path
$rendered = & docker compose -f $ComposeFile config --format json
if ($LASTEXITCODE -ne 0) { throw 'Deployment configuration could not be resolved.' }
$config = $rendered | ConvertFrom-Json
$ai = $config.services.'ai-core'
if ($ai.environment.AURA_INTEGRATED_RESEARCH_ENABLED -ne 'true' -or $ai.environment.AURA_ALLOW_MOCK -ne 'false') {
    throw 'The demo must use integrated real inference with mock disabled.'
}
if ($DrModel -eq 'aptos_a' -and $ai.environment.AURA_DR_APTOS_SHA256 -ne '25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494') {
    throw 'Deployment does not pin the selected ResNet34 A checkpoint.'
}
if ($DrModel -eq 'hrf' -and $ai.environment.AURA_DR_CNN_SHA256 -notmatch '^[a-f0-9]{64}$') {
    throw 'Explicit rollback requires the verified HRF artifact.'
}
# A reviewed Compose deployment upgrades AI and consumers together; never start stale named containers.
$override = @{ services = @{ 'ai-core' = @{ environment = @{ AURA_INTEGRATED_DR_MODEL = $DrModel } } } } | ConvertTo-Json -Depth 6
$override | & docker compose -p $config.name -f $ComposeFile -f - up -d --no-build --wait --wait-timeout 300
if ($LASTEXITCODE -ne 0) { throw 'Deployment did not become healthy; inspect Compose logs before retrying.' }
Write-Host "Deployment started with DR profile: $DrModel. Historical results and rollback weights are retained."
& docker compose -p $config.name -f $ComposeFile ps
