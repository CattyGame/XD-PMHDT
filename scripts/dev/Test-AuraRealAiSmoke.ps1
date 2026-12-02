#requires -Version 7.3
param(
    [switch]$Prepare,
    [Parameter(Mandatory)][string]$FixtureDirectory,
    [string]$BaseUrl = 'http://127.0.0.1:8000',
    [string]$OutputFile
)
$ErrorActionPreference = 'Stop'
$fixture = [IO.Path]::GetFullPath($FixtureDirectory)
if ($Prepare) {
    if (Test-Path -LiteralPath $fixture) { throw 'Signing fixture must be a new directory.' }
    New-Item -ItemType Directory -Path $fixture | Out-Null
    $rsa = [Security.Cryptography.RSA]::Create(2048)
    try {
        [IO.File]::WriteAllText((Join-Path $fixture 'private.pem'), $rsa.ExportPkcs8PrivateKeyPem())
        [IO.File]::WriteAllText((Join-Path $fixture 'public.pem'), $rsa.ExportSubjectPublicKeyInfoPem())
        if (-not $IsWindows) {
            & chmod 700 $fixture
            & chmod 600 (Join-Path $fixture 'private.pem')
            & chmod 644 (Join-Path $fixture 'public.pem')
            if ($LASTEXITCODE -ne 0) { throw 'Cannot restrict signing fixture permissions.' }
        }
    } finally { $rsa.Dispose() }
    return
}
$target = [uri]$BaseUrl
if (-not $target.IsLoopback -or $target.Scheme -notin @('http', 'https') -or $target.UserInfo) {
    throw 'Synthetic privileged tokens may only be sent to a loopback HTTP(S) target.'
}
function Base64Url([byte[]]$Bytes) { [Convert]::ToBase64String($Bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_') }
$rsa = [Security.Cryptography.RSA]::Create()
try {
    $rsa.ImportFromPem([IO.File]::ReadAllText((Join-Path $fixture 'private.pem')))
    $kid = 'aura-local-' + [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($rsa.ExportSubjectPublicKeyInfo())).Substring(0, 16).ToLowerInvariant()
    function Token([string]$Scope) {
        $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
        $header = @{ alg = 'RS256'; typ = 'JWT'; kid = $kid } | ConvertTo-Json -Compress
        $claims = @{ iss = 'aura-identity-s3-v1'; aud = 'aura-ai'; sub = '39800000-0000-4000-8000-000000000001'; client_id = 'analysis-worker'; scope = $Scope; iat = $now; nbf = $now; exp = $now + 120 } | ConvertTo-Json -Compress
        $unsigned = (Base64Url ([Text.Encoding]::UTF8.GetBytes($header))) + '.' + (Base64Url ([Text.Encoding]::UTF8.GetBytes($claims)))
        $signature = $rsa.SignData([Text.Encoding]::UTF8.GetBytes($unsigned), [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
        $unsigned + '.' + (Base64Url $signature)
    }
    $repo = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
    $image = [IO.File]::ReadAllBytes((Join-Path $repo 'data-assets/synthetic-fundus-smoke.png'))
    $payload = @{ request_id = '39800000-0000-4000-8000-000000000002'; modality = 'FUNDUS'; image_base64 = [Convert]::ToBase64String($image); include_mask = $true; include_overlay = $true }
    $ready = Invoke-RestMethod -Uri "$($BaseUrl.TrimEnd('/'))/ready" -TimeoutSec 30
    if ($ready.engine -ne 'frangi' -or -not $ready.jwt_verification_ready) { throw 'Real Frangi and JWT verifier must be ready.' }
    $controls = [ordered]@{}
    function Check([string]$Name, [string]$Bearer, [int]$Expected) {
        $headers = @{}
        if ($Bearer) { $headers.Authorization = "Bearer $Bearer" }
        $response = Invoke-WebRequest -Uri "$($BaseUrl.TrimEnd('/'))/api/v1/analyze" -Method Post -Headers $headers -ContentType 'application/json' -Body ($payload | ConvertTo-Json -Compress) -TimeoutSec 60 -SkipHttpErrorCheck -MaximumRedirection 0
        if ([int]$response.StatusCode -ne $Expected) {
            $errorBody = $response.Content | ConvertFrom-Json
            throw "$Name returned HTTP $($response.StatusCode), expected $Expected; $($errorBody.error_code): $($errorBody.message)"
        }
        $controls[$Name] = [int]$response.StatusCode
        $response.Content | ConvertFrom-Json
    }
    # A working authorized call precedes denial controls, so an outage cannot fake a pass.
    $valid = Token 'ai:analyze'
    $result = Check 'authorized_fundus' $valid 200
    if ($result.status -ne 'WARNING' -or $result.is_mock -ne $false -or $result.risk_available -ne $false -or $null -ne $result.risk_assessment -or 'RISK_UNAVAILABLE' -notin $result.warnings.code -or $result.model_version -ne 'frangi-v0.2' -or $result.metrics.vessel_density -le 0) {
        throw 'Real inference must return vessel measurements and explicit unavailable clinical risk.'
    }
    $null = Check 'missing_token' '' 401
    $null = Check 'wrong_scope' (Token 'ai:config') 403
    $payload.modality = 'OCT'
    $null = Check 'unsupported_oct' $valid 422
    $payload.modality = 'FUNDUS'
    $payload.image_base64 = [Convert]::ToBase64String([IO.File]::ReadAllBytes((Join-Path $repo 'data-assets/synthetic-black-smoke.png')))
    $null = Check 'low_quality_fundus' $valid 422
    $report = @{ status = 'PASS'; engine = 'frangi'; scope = 'Synthetic transport/JWT/Frangi control; not CNN accuracy or clinical acceptance'; collectedAtUtc = [DateTimeOffset]::UtcNow.ToString('o'); imageSha256 = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($image)).ToLowerInvariant(); controls = $controls }
    $json = $report | ConvertTo-Json -Depth 5
    if ($OutputFile) { [IO.File]::WriteAllText([IO.Path]::GetFullPath($OutputFile), $json) }
    Write-Output $json
} finally { $rsa.Dispose() }
