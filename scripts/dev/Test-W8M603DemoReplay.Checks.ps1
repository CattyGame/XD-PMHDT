[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$sourcePath = Join-Path $PSScriptRoot 'Invoke-W8M603DemoReplay.ps1'
$parseErrors = $null
$tokens = $null
$ast = [Management.Automation.Language.Parser]::ParseFile($sourcePath, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count) { throw 'Replay script has syntax errors' }
$definition = $ast.Find({ param($node) $node -is [Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq 'Invoke-ApiCheck' }, $true)
. ([scriptblock]::Create($definition.Extent.Text))
$GatewayBaseUrl = 'https://fixture.invalid'
$script:FixtureStatus = 200
$script:NetworkFailure = $false
function Invoke-WebRequest {
    if ($script:NetworkFailure) { throw [Net.Http.HttpRequestException]::new('Synthetic connection failure') }
    if ($script:FixtureStatus -eq 200) { return [pscustomobject]@{StatusCode=200;Content='{"ok":true}'} }
    $response = [Net.Http.HttpResponseMessage]::new([Net.HttpStatusCode]$script:FixtureStatus)
    $response.Content = [Net.Http.StringContent]::new('{"error":{"code":"EXPECTED_FIXTURE_DENIAL"}}')
    throw [Microsoft.PowerShell.Commands.HttpResponseException]::new('Synthetic HTTP response', $response)
}
foreach ($expected in @(200,401,403,404,503)) {
    $script:FixtureStatus = $expected
    $result = Invoke-ApiCheck -Name "expected-$expected" -Method GET -Path '/fixture' -ExpectedStatuses @($expected)
    if ($result.StatusCode -ne $expected -or [string]::IsNullOrEmpty($result.Content)) { throw "Missing status/body for $expected" }
}
$script:FixtureStatus = 403
$unexpectedRejected = $false
try { Invoke-ApiCheck -Name 'unexpected-denial' -Method GET -Path '/fixture' -ExpectedStatuses @(200) | Out-Null }
catch { $unexpectedRejected = $_.Exception.Message -like '*returned HTTP 403*' }
if (-not $unexpectedRejected) { throw 'Unexpected status was not rejected correctly' }
$script:NetworkFailure = $true
$networkRejected = $false
try { Invoke-ApiCheck -Name 'network-failure' -Method GET -Path '/fixture' -ExpectedStatuses @(403) | Out-Null }
catch { $networkRejected = $_.Exception.Message -like '*Synthetic connection failure*' }
if (-not $networkRejected) { throw 'Network failure was confused with authority denial' }
Write-Output 'PASS: replay HTTP success/denial/status mismatch/network handling (7 checks, native PowerShell7 HTTP response doubles)'
