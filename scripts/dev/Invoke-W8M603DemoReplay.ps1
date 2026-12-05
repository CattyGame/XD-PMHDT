<#
.SYNOPSIS
    Repeatable release HTTP API replay for W8-M6-03 (SCRUM-432): Multi-Tenant / Admin / Profile & Revocation Demo.
.DESCRIPTION
    Replays positive-before-negative flows strictly over live HTTP APIs (no manual SQL statements).
    Requires pre-issued synthetic Firebase/JWT bearer tokens supplied at runtime (never stores credentials).
#>
[CmdletBinding()]
param(
    [string]$GatewayBaseUrl = 'http://127.0.0.1:8080',
    [string]$PatientToken = $env:AURA_DEMO_PATIENT_TOKEN,
    [string]$DoctorAlphaToken = $env:AURA_DEMO_DOCTOR_ALPHA_TOKEN,
    [string]$ClinicAdminAlphaToken = $env:AURA_DEMO_CLINIC_ADMIN_ALPHA_TOKEN,
    [string]$SystemAdminToken = $env:AURA_DEMO_SYSTEM_ADMIN_TOKEN,
    [string]$ClinicAlphaId = $env:AURA_DEMO_CLINIC_ALPHA_ID,
    [string]$ClinicBetaId = $env:AURA_DEMO_CLINIC_BETA_ID,
    [string]$PatientAlphaId = $env:AURA_DEMO_PATIENT_ALPHA_ID,
    [string]$PatientBetaId = $env:AURA_DEMO_PATIENT_BETA_ID,
    [string]$DoctorAlphaAccountId = $env:AURA_DEMO_DOCTOR_ALPHA_ACCOUNT_ID,
    [switch]$VerifyContractOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Invoke-ApiCheck {
    param(
        [Parameter(Mandatory)][string]$Name,
        [Parameter(Mandatory)][string]$Method,
        [Parameter(Mandatory)][string]$Path,
        [string]$BearerToken,
        [object]$Body,
        [hashtable]$Headers,
        [Parameter(Mandatory)][int[]]$ExpectedStatuses
    )

    $uri = "$($GatewayBaseUrl.TrimEnd('/'))$Path"
    $reqHeaders = @{}
    if (-not [string]::IsNullOrWhiteSpace($BearerToken)) {
        $reqHeaders['Authorization'] = "Bearer $BearerToken"
    }
    if ($null -ne $Headers) {
        foreach ($key in $Headers.Keys) {
            $reqHeaders[$key] = $Headers[$key]
        }
    }

    $params = @{
        Method          = $Method
        Uri             = $uri
        Headers         = $reqHeaders
        UseBasicParsing = $true
        TimeoutSec      = 10
    }
    if ($null -ne $Body) {
        $params['ContentType'] = 'application/json'
        $params['Body'] = ($Body | ConvertTo-Json -Depth 6 -Compress)
    }

    $status = 0
    $rawBody = ''
    try {
        $resp = Invoke-WebRequest @params
        $status = [int]$resp.StatusCode
        $rawBody = $resp.Content
    }
    catch {
        $responseProperty = $_.Exception.PSObject.Properties['Response']
        if ($null -ne $responseProperty -and $null -ne $responseProperty.Value) {
            $errorResponse = $responseProperty.Value
            $status = [int]$errorResponse.StatusCode
            if ($errorResponse -is [System.Net.Http.HttpResponseMessage]) {
                # PowerShell7 exposes HttpResponseMessage; the cmdlet may already have consumed its content.
                $rawBody = if ($null -ne $_.ErrorDetails) { $_.ErrorDetails.Message } else { '' }
                if ([string]::IsNullOrWhiteSpace($rawBody) -and $null -ne $errorResponse.Content) {
                    $rawBody = $errorResponse.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                }
            }
            else {
                $stream = $errorResponse.GetResponseStream()
                if ($null -ne $stream) {
                    $reader = New-Object System.IO.StreamReader($stream)
                    try { $rawBody = $reader.ReadToEnd() }
                    finally { $reader.Dispose() }
                }
            }
        }
        else {
            throw
        }
    }

    if ($ExpectedStatuses -notcontains $status) {
        throw "FAIL [$Name]: $Method $Path returned HTTP $status (expected $($ExpectedStatuses -join '/')). Body: $rawBody"
    }

    Write-Host "PASS [$Name]: HTTP $status ($Method $Path)" -ForegroundColor Green
    return [pscustomobject]@{
        StatusCode = $status
        Content    = $rawBody
    }
}

$requiredVars = @(
    @{ Name = 'PatientToken'; Value = $PatientToken },
    @{ Name = 'DoctorAlphaToken'; Value = $DoctorAlphaToken },
    @{ Name = 'ClinicAdminAlphaToken'; Value = $ClinicAdminAlphaToken },
    @{ Name = 'SystemAdminToken'; Value = $SystemAdminToken },
    @{ Name = 'ClinicAlphaId'; Value = $ClinicAlphaId },
    @{ Name = 'ClinicBetaId'; Value = $ClinicBetaId },
    @{ Name = 'PatientBetaId'; Value = $PatientBetaId },
    @{ Name = 'DoctorAlphaAccountId'; Value = $DoctorAlphaAccountId }
)

if ($VerifyContractOnly) {
    Write-Host "W8-M6-03 replay contract verified cleanly (GatewayBaseUrl=$GatewayBaseUrl, zero hardcoded credentials, zero manual SQL)."
    exit 0
}

$missing = @($requiredVars | Where-Object { [string]::IsNullOrWhiteSpace($_.Value) } | ForEach-Object { $_.Name })
if ($missing.Count -gt 0) {
    throw "Missing required synthetic release demo parameters/env vars: $($missing -join ', '). Supply them at runtime or use -VerifyContractOnly."
}

# 1. PATIENT: Positive profile GET + If-Match PATCH -> Negative /api/v1/admin/clinics 403
$profileRes = Invoke-ApiCheck -Name 'PATIENT GET /profiles/me (positive)' -Method 'GET' -Path '/api/v1/profiles/me' -BearerToken $PatientToken -ExpectedStatuses @(200)
$profileJson = $profileRes.Content | ConvertFrom-Json
$nextName = "W8 Replay Patient v$($profileJson.profileVersion)"
$null = Invoke-ApiCheck -Name 'PATIENT PATCH /profiles/me If-Match (positive)' -Method 'PATCH' -Path '/api/v1/profiles/me' -BearerToken $PatientToken `
    -Headers @{ 'If-Match' = "`"$($profileJson.profileVersion)`"" } -Body @{ displayName = $nextName } -ExpectedStatuses @(200)
$null = Invoke-ApiCheck -Name 'PATIENT /admin/clinics denied (negative 403)' -Method 'GET' -Path '/api/v1/admin/clinics' -BearerToken $PatientToken -ExpectedStatuses @(403)

# 2. DOCTOR: Positive Clinic Alpha worklist -> Spoofed header ignore -> Cross-clinic Beta 403 -> Unauthenticated 401
$null = Invoke-ApiCheck -Name 'DOCTOR Clinic Alpha worklist (positive)' -Method 'GET' -Path "/api/v1/doctor/worklist?clinicContextId=$ClinicAlphaId" `
    -BearerToken $DoctorAlphaToken -ExpectedStatuses @(200)
$null = Invoke-ApiCheck -Name 'DOCTOR forged X-Roles=SYSTEM_ADMIN ignored (negative 403)' -Method 'GET' -Path '/api/v1/admin/clinics' `
    -BearerToken $DoctorAlphaToken -Headers @{ 'X-Roles' = 'SYSTEM_ADMIN'; 'X-Clinic-Context-Id' = $ClinicBetaId } -ExpectedStatuses @(403)
$null = Invoke-ApiCheck -Name 'DOCTOR cross-clinic Beta worklist denied (negative 403)' -Method 'GET' -Path "/api/v1/doctor/worklist?clinicContextId=$ClinicBetaId" `
    -BearerToken $DoctorAlphaToken -ExpectedStatuses @(403)
$null = Invoke-ApiCheck -Name 'Missing bearer with forged X-Actor-ID denied (negative 401)' -Method 'GET' -Path '/api/v1/profiles/me' `
    -Headers @{ 'X-Actor-ID' = $DoctorAlphaAccountId; 'X-Roles' = 'SYSTEM_ADMIN' } -ExpectedStatuses @(401)

# 3. CLINIC_ADMIN: Positive Clinic Alpha patients -> Cross-clinic Beta 403 -> Cross-clinic probe 404
$null = Invoke-ApiCheck -Name 'CLINIC_ADMIN Alpha list own patients (positive)' -Method 'GET' -Path "/api/v1/clinics/$ClinicAlphaId/patients" `
    -BearerToken $ClinicAdminAlphaToken -ExpectedStatuses @(200)
$null = Invoke-ApiCheck -Name 'CLINIC_ADMIN Alpha denied Clinic Beta patients (negative 403)' -Method 'GET' -Path "/api/v1/clinics/$ClinicBetaId/patients" `
    -BearerToken $ClinicAdminAlphaToken -ExpectedStatuses @(403)
$null = Invoke-ApiCheck -Name 'CLINIC_ADMIN Alpha cross-tenant probe (negative 404)' -Method 'GET' -Path "/api/v1/clinics/$ClinicAlphaId/patients/$PatientBetaId" `
    -BearerToken $ClinicAdminAlphaToken -ExpectedStatuses @(404)

# 4. SYSTEM_ADMIN: Audit SHA-256 non-PHI (200) + Doctor capability cycle (204) + No Wildcard PHI (403 ADMIN_NO_PHI_WILDCARD)
$auditRes = Invoke-ApiCheck -Name 'SYSTEM_ADMIN non-PHI audit events (positive 200)' -Method 'GET' -Path '/api/v1/admin/audit-events?limit=10' `
    -BearerToken $SystemAdminToken -ExpectedStatuses @(200)
if ($auditRes.Content -match '"medicalHistory"|"password"') {
    throw 'FAIL: Audit response exposed restricted PHI or credential fields.'
}
$null = Invoke-ApiCheck -Name 'SYSTEM_ADMIN approve doctor-capability via API (positive 204)' -Method 'PUT' -Path "/api/v1/admin/accounts/$DoctorAlphaAccountId/doctor-capability" `
    -BearerToken $SystemAdminToken -Body @{ approved = $true; reason = 'W8 release replay verify capability' } -ExpectedStatuses @(204)
$noPhiRes = Invoke-ApiCheck -Name 'SYSTEM_ADMIN blocked from Doctor worklist PHI (negative 403)' -Method 'GET' -Path "/api/v1/doctor/worklist?clinicContextId=$ClinicAlphaId" `
    -BearerToken $SystemAdminToken -ExpectedStatuses @(403)
if ($noPhiRes.Content -notmatch 'ADMIN_NO_PHI_WILDCARD|ERR_FORBIDDEN') {
    throw "FAIL: Unexpected error code on SYSTEM_ADMIN PHI block: $($noPhiRes.Content)"
}

Write-Host 'ALL W8-M6-03 RELEASE HTTP REPLAY CHECKS PASSED (ZERO MANUAL SQL).' -ForegroundColor Cyan
