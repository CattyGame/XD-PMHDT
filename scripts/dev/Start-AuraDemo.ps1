[CmdletBinding()]
param(
    [string]$ComposeFile = (Join-Path $env:USERPROFILE '.aura/ops/systemic-v1/active.compose.private.json')
)
$ErrorActionPreference = 'Stop'
$docker = (Get-Command docker -ErrorAction SilentlyContinue).Source
if (-not $docker) { $docker = Join-Path $env:LOCALAPPDATA 'Programs/DockerDesktop/resources/bin/docker.exe' }
if (-not (Test-Path -LiteralPath $docker -PathType Leaf)) { throw 'Docker CLI is unavailable; start Docker Desktop and check its installation.' }
if (-not (Test-Path -LiteralPath $ComposeFile -PathType Leaf)) {
    throw 'Missing reviewed deployment. Supply -ComposeFile; do not restart legacy containers with stale AI/worker images.'
}
$ComposeFile = (Resolve-Path -LiteralPath $ComposeFile).Path
$rendered = & $docker compose -f $ComposeFile config --format json
if ($LASTEXITCODE -ne 0) { throw 'Deployment configuration could not be resolved.' }
$config = $rendered | ConvertFrom-Json
$ai = $config.services.'ai-core'
if ($ai.environment.AURA_INTEGRATED_RESEARCH_ENABLED -ne 'true' -or $ai.environment.AURA_ALLOW_MOCK -ne 'false') {
    throw 'The demo must use integrated real inference with mock disabled.'
}
if ($ai.environment.AURA_DR_APTOS_SHA256 -ne '25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494') {
    throw 'Deployment does not pin the selected ResNet34 A checkpoint.'
}
if ($ai.environment.AURA_SYSTEMIC_V1_ENABLED -ne 'true' -or
    $ai.environment.AURA_SYSTEMIC_V1_SHA256 -ne '867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d') {
    throw 'Deployment must include the selected systemic V1 model, API, worker and web together.'
}
# A reviewed Compose deployment upgrades AI and consumers together; never start stale named containers.
$override = @{ services = @{ 'ai-core' = @{ environment = @{ AURA_INTEGRATED_DR_MODEL = 'aptos_a' } } } } | ConvertTo-Json -Depth 6
$override | & $docker compose -p $config.name -f $ComposeFile -f - up -d --no-build --wait --wait-timeout 300
if ($LASTEXITCODE -ne 0) { throw 'Deployment did not become healthy; inspect Compose logs before retrying.' }
Write-Host "Deployment started with ResNet34 A, RRWNet RITE and systemic V1. Historical results retain their original evidence."
& $docker compose -p $config.name -f $ComposeFile ps
