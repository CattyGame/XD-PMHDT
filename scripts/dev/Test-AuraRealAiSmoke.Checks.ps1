#requires -Version 7.3
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$helper = Join-Path $PSScriptRoot 'Test-AuraRealAiSmoke.ps1'
if (-not (Test-Path -LiteralPath $helper)) { throw 'Missing shared real-AI smoke helper.' }
$tempRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd([IO.Path]::DirectorySeparatorChar) + [IO.Path]::DirectorySeparatorChar
$fixture = [IO.Path]::GetFullPath((Join-Path $tempRoot ('aura-ai-smoke-controls-' + [guid]::NewGuid().ToString('N'))))
try {
    & $helper -Prepare -FixtureDirectory $fixture
    if (-not (Test-Path -LiteralPath (Join-Path $fixture 'public.pem'))) { throw 'SPKI public key missing.' }
    $private = [Security.Cryptography.RSA]::Create()
    $private.ImportFromPem([IO.File]::ReadAllText((Join-Path $fixture 'private.pem')))
    $public = [Security.Cryptography.RSA]::Create()
    $public.ImportFromPem([IO.File]::ReadAllText((Join-Path $fixture 'public.pem')))
    $bytes = [Text.Encoding]::UTF8.GetBytes('synthetic smoke control')
    $signed = $private.SignData($bytes, [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    if (-not $public.VerifyData($bytes, $signed, [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)) { throw 'Generated key pair differs.' }
    $private.Dispose(); $public.Dispose()
    $denied = $false
    try { & $helper -FixtureDirectory $fixture -BaseUrl 'https://untrusted.example' } catch { $denied = $true }
    if (-not $denied) { throw 'Non-loopback synthetic JWT target accepted.' }
    $denied = $false
    try { & $helper -Prepare -FixtureDirectory $fixture } catch { $denied = $true }
    if (-not $denied) { throw 'Existing signing fixture overwritten.' }
    foreach ($caller in @('.github/workflows/ci.yml', 'scripts/dev/Invoke-W7M604Regression.ps1')) {
        $text = [IO.File]::ReadAllText((Join-Path $repo $caller))
        if ($text -notmatch 'Test-AuraRealAiSmoke.ps1' -or $text -match 'AURA_AI_ENGINE[:=]\s*mock') { throw "Retired runtime still used in $caller" }
    }
    Write-Output 'PASS: shared real AI smoke key isolation, target guard and both callers.'
} finally {
    # Only the unique temporary signing fixture created above is removed.
    if (-not $fixture.StartsWith($tempRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Cleanup escaped the temporary directory.' }
    if (Test-Path -LiteralPath $fixture) { Remove-Item -LiteralPath $fixture -Recurse -Force }
}
