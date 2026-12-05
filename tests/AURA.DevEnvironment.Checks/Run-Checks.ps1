$ErrorActionPreference = "Stop"
$repositoryRoot = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
$setup = Join-Path $repositoryRoot "scripts/dev/Set-AuraDevEnvironment.ps1"
$initialize = Join-Path $repositoryRoot "scripts/dev/Initialize-AuraDevDatabase.ps1"
$temporary = Join-Path ([System.IO.Path]::GetTempPath()) ("aura-env-check-" + [Guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $temporary | Out-Null
$credential = Join-Path $temporary "service-account.json"
$key = Join-Path $temporary "token-key.txt"
$variables = @(
    "AURA_DOCKER_NETWORK", "FIREBASE_PROJECT_ID", "FIREBASE_SERVICE_ACCOUNT_PATH",
    "NOTIFICATION_ENCRYPTION_KEY_ID", "NOTIFICATION_ENCRYPTION_KEY",
    "IDENTITY_DB_PASSWORD", "PROFILE_DB_PASSWORD", "ANALYSIS_DB_PASSWORD",
    "BILLING_DB_PASSWORD", "NOTIFICATION_DB_PASSWORD",
    "IDENTITY_SERVICE_CLIENT_SECRET", "BILLING_SERVICE_CLIENT_SECRET", "PROFILE_SERVICE_CLIENT_SECRET", "ANALYSIS_SERVICE_CLIENT_SECRET", "ANALYSIS_WORKER_CLIENT_SECRET", "NOTIFICATION_SERVICE_CLIENT_SECRET"
)
$original = @{}
foreach ($name in $variables) { $original[$name] = [Environment]::GetEnvironmentVariable($name, "Process") }
$previousExitCode = $global:LASTEXITCODE
$previousState = Get-Variable AuraM1EnvironmentCheckState -Scope Global -ErrorAction SilentlyContinue
$previousStateValue = if ($previousState) { $previousState.Value } else { $null }
$global:AuraM1EnvironmentCheckState = @{}
$global:AuraM1EnvironmentCheckState.passed = 0
$global:AuraM1EnvironmentCheckState.password = 'test-only-password"with-quote'
$global:AuraM1EnvironmentCheckState.emptyAt = -1
$global:AuraM1EnvironmentCheckState.promptCount = 0

# Exercise script input without using any real credentials or interactive prompts.
function Read-Host {
    param([string]$Prompt, [switch]$AsSecureString)
    $global:AuraM1EnvironmentCheckState.promptCount++
    if ($global:AuraM1EnvironmentCheckState.promptCount -eq $global:AuraM1EnvironmentCheckState.emptyAt) { return (New-Object System.Security.SecureString) }
    return (ConvertTo-SecureString $global:AuraM1EnvironmentCheckState.password -AsPlainText -Force)
}

function Assert-Check {
    param([bool]$Condition, [string]$Name)
    if (-not $Condition) { throw "FAIL: $Name" }
    $global:AuraM1EnvironmentCheckState.passed++
    Write-Host "PASS: $Name"
}

function Assert-SetupRejected {
    param([hashtable]$Arguments, [string]$Name)
    $before = [Environment]::GetEnvironmentVariable("FIREBASE_PROJECT_ID", "Process")
    $failed = $false
    try { & $setup @Arguments }
    catch { $failed = $true }
    Assert-Check $failed $Name
    Assert-Check ([Environment]::GetEnvironmentVariable("FIREBASE_PROJECT_ID", "Process") -eq $before) ($Name + " preserves existing configuration")
}

try {
    $gateway = Get-Content -LiteralPath (Join-Path $repositoryRoot 'src/gateway/AURA.ApiGateway/appsettings.json') -Raw | ConvertFrom-Json
    $clinicApproval = $gateway.ReverseProxy.Routes.'clinic-admin-status'
    Assert-Check ($clinicApproval.ClusterId -eq 'profile-cluster' -and $clinicApproval.Match.Path -eq '/api/v1/admin/clinics/{clinicId}/status' -and $clinicApproval.Match.Methods -contains 'PATCH') 'Clinic approval is routed through the authenticated Gateway to Profile'
    $adminAccounts = $gateway.ReverseProxy.Routes.'identity-admin-accounts'
    Assert-Check ($adminAccounts.ClusterId -eq 'identity-cluster' -and $adminAccounts.Match.Path -eq '/api/v1/admin/accounts' -and $adminAccounts.Match.Methods -contains 'GET') 'Admin account listing is routed through Gateway to Identity'
    $adminAccountStatus = $gateway.ReverseProxy.Routes.'identity-admin-account-status'
    Assert-Check ($adminAccountStatus.ClusterId -eq 'identity-cluster' -and $adminAccountStatus.Match.Path -eq '/api/v1/admin/accounts/{accountId}/status' -and $adminAccountStatus.Match.Methods -contains 'PATCH') 'Admin account status update is routed through Gateway to Identity'
    $adminAccountRoles = $gateway.ReverseProxy.Routes.'identity-admin-account-roles'
    Assert-Check ($adminAccountRoles.ClusterId -eq 'identity-cluster' -and $adminAccountRoles.Match.Path -eq '/api/v1/admin/accounts/{accountId}/roles' -and $adminAccountRoles.Match.Methods -contains 'PATCH') 'Admin account role update is routed through Gateway to Identity'
    $adminClinics = $gateway.ReverseProxy.Routes.'profile-admin-clinics'
    Assert-Check ($adminClinics.ClusterId -eq 'profile-cluster' -and $adminClinics.Match.Path -eq '/api/v1/admin/clinics' -and $adminClinics.Match.Methods -contains 'GET') 'Admin clinic listing is routed through Gateway to Profile'
    $adminAudit = $gateway.ReverseProxy.Routes.'profile-admin-audit'
    $adminAuditRoutes = @($gateway.ReverseProxy.Routes.PSObject.Properties.Value | Where-Object {
        $_.Match.Path -eq '/api/v1/admin/audit-events' -and (-not $_.Match.Methods -or $_.Match.Methods -contains 'GET')
    })
    Assert-Check ($adminAuditRoutes.Count -eq 1 -and $adminAudit.ClusterId -eq 'profile-cluster' -and $adminAudit.Match.Path -eq '/api/v1/admin/audit-events' -and $adminAudit.Match.Methods -contains 'GET') 'Exactly one Gateway route forwards admin audit reads to Profile'
    $profileProgram = Get-Content -LiteralPath (Join-Path $repositoryRoot 'src/services/AURA.Profile.Api/Program.cs') -Raw
    Assert-Check ($profileProgram.Contains('app.MapAuditEndpoints();') -and -not $profileProgram.Contains('app.MapGet("/api/v1/admin/audit-events"')) 'One canonical shared audit handler replaces the legacy route'
    $consultationDoctors = $gateway.ReverseProxy.Routes.'profile-consultation-doctors'
    Assert-Check ($consultationDoctors.ClusterId -eq 'profile-cluster' -and $consultationDoctors.Match.Path -eq '/api/v1/analyses/{analysisId}/consultation-doctors' -and $consultationDoctors.Match.Methods -contains 'GET') 'Consultation doctors route is routed through Gateway to Profile'
    foreach ($service in @('AURA.Profile.Api', 'AURA.Identity.Api')) {
        foreach ($file in @('appsettings.json', 'appsettings.Development.json')) {
            $settings = Get-Content -LiteralPath (Join-Path $repositoryRoot "src/services/$service/$file") -Raw | ConvertFrom-Json
            Assert-Check ([string]::IsNullOrWhiteSpace($settings.ServiceAuth.ClientSecret)) "$service/$file requires externally provisioned client secret"
        }
    }
    # Deliberately not a signing credential: this fixture only tests configuration validation.
    [IO.File]::WriteAllText($credential, '{"type":"service_account","project_id":"aura-dev-97716"}')
    [IO.File]::WriteAllText($key, [Convert]::ToBase64String((New-Object byte[] 32)))
    $serviceAuthDirectory = Join-Path $temporary "service-auth"
    $clientsDirectory = Join-Path $serviceAuthDirectory "clients"
    New-Item -ItemType Directory -Path $clientsDirectory -Force | Out-Null
    [IO.File]::WriteAllText((Join-Path $clientsDirectory "identity-api.json"), '{"clientId":"identity-api","clientSecret":"test-identity-client-secret"}')
    [IO.File]::WriteAllText((Join-Path $clientsDirectory "billing-api.json"), '{"clientId":"billing-api","clientSecret":"test-billing-client-secret"}')
    [IO.File]::WriteAllText((Join-Path $clientsDirectory "profile-api.json"), '{"clientId":"profile-api","clientSecret":"test-profile-client-secret"}')
    [IO.File]::WriteAllText((Join-Path $clientsDirectory "analysis-api.json"), '{"clientId":"analysis-api","clientSecret":"test-analysis-client-secret"}')
    $arguments = @{ CredentialPath = $credential; NotificationKeyPath = $key; ServiceAuthDirectory = $serviceAuthDirectory }

    & $setup @arguments -DockerNetwork "existing-aura-network" -NotificationKeyId "existing-key-id"
    Assert-Check ($global:AuraM1EnvironmentCheckState.promptCount -eq 5) "All five runtime database accounts are prompted"
    Assert-Check ($env:AURA_DOCKER_NETWORK -eq "existing-aura-network") "Existing network can be retained"
    Assert-Check ($env:NOTIFICATION_ENCRYPTION_KEY_ID -eq "existing-key-id") "Existing notification key ID can be retained"
    Assert-Check ($env:FIREBASE_SERVICE_ACCOUNT_PATH -eq $credential.Replace('\', '/')) "Credential path is normalized for Docker"
    foreach ($name in @("IDENTITY_DB_PASSWORD", "PROFILE_DB_PASSWORD", "ANALYSIS_DB_PASSWORD", "BILLING_DB_PASSWORD")) {
        Assert-Check ([Environment]::GetEnvironmentVariable($name) -eq $global:AuraM1EnvironmentCheckState.password.Replace('"', '""')) ($name + " supports quoted Npgsql passwords")
    }
    Assert-Check ($env:NOTIFICATION_DB_PASSWORD -eq $global:AuraM1EnvironmentCheckState.password) "Notification separate password field remains unchanged"
    Assert-Check ($env:IDENTITY_SERVICE_CLIENT_SECRET -eq "test-identity-client-secret") "Identity service secret is loaded from its client credentials file"
    Assert-Check ($env:BILLING_SERVICE_CLIENT_SECRET -eq "test-billing-client-secret") "Billing service secret is loaded from its client credentials file"
    Assert-Check ($env:PROFILE_SERVICE_CLIENT_SECRET -eq "test-profile-client-secret") "Profile service secret is loaded from its own client credentials file"

    Assert-Check ($env:ANALYSIS_SERVICE_CLIENT_SECRET -eq "test-analysis-client-secret") "Analysis service secret is loaded from its own client credentials file"

    [IO.File]::WriteAllText($credential, '{"type":"service_account","project_id":"wrong-project"}')
    Assert-SetupRejected $arguments "Mismatched Firebase project is rejected"
    [IO.File]::WriteAllText($credential, '{"type":"service_account","project_id":"aura-dev-97716"}')
    [IO.File]::WriteAllText($key, "invalid-base64")
    Assert-SetupRejected $arguments "Invalid Base64 is rejected"
    [IO.File]::WriteAllText($key, [Convert]::ToBase64String((New-Object byte[] 16)))
    Assert-SetupRejected $arguments "Wrong encryption-key length is rejected"
    [IO.File]::WriteAllText($key, [Convert]::ToBase64String((New-Object byte[] 32)))
    Assert-SetupRejected @{ CredentialPath = (Join-Path $temporary "absent.json"); NotificationKeyPath = $key } "Missing credential file is rejected"
    $global:AuraM1EnvironmentCheckState.emptyAt = $global:AuraM1EnvironmentCheckState.promptCount + 3
    Assert-SetupRejected $arguments "Empty runtime password is rejected before environment mutation"
    $global:AuraM1EnvironmentCheckState.emptyAt = -1

    $plan = @(& $initialize -PlanOnly)
    Assert-Check ($plan.Count -eq 54) "Migration plan includes versioned catalog, admin decision notifications, privacy hardening/restore cleanup and forward-only audit hardening"
    $uploadRecovery = [Array]::IndexOf($plan, "infra/postgres/migrations/analysis/002_upload_recovery.sql")
    $uploadHold = [Array]::IndexOf($plan, "infra/postgres/migrations/analysis/017_upload_recovery_hold.sql")
    $uploadHoldProvenance = [Array]::IndexOf($plan, "infra/postgres/migrations/analysis/018_upload_recovery_hold_provenance.sql")
    $sharedAudit = [Array]::IndexOf($plan, "infra/postgres/migrations/019_shared_audit.sql")
    Assert-Check ($uploadRecovery -ge 0 -and $uploadHold -gt $uploadRecovery -and
        $uploadHoldProvenance -gt $uploadHold -and $sharedAudit -gt $uploadHoldProvenance) "Upload recovery, HOLD and abort provenance migrations run in order before shared audit"
    Assert-Check (($plan -contains "infra/postgres/migrations/024_privacy_requests_and_tombstones.sql") -and ($plan -contains "infra/postgres/migrations/analysis/014_analysis_privacy_tombstones.sql") -and ($plan -contains "infra/postgres/migrations/025_privacy_durable_lease_and_progress.sql") -and ($plan -contains "infra/postgres/migrations/analysis/015_analysis_privacy_hardening.sql") -and ($plan -contains "infra/postgres/migrations/026_privacy_restore_cleanup.sql") -and ($plan -contains "infra/postgres/migrations/analysis/016_analysis_privacy_restore_cleanup.sql")) "Privacy requests, tombstones, hardening and restore cleanup migrations are included"
    Assert-Check ($plan -contains "infra/postgres/migrations/020_notification_consultations.sql") "Integrated consultation persistence is provisioned before shared audit grants"
    Assert-Check ($plan[0] -eq "infra/postgres/migrations/001_notification_devices.sql") "Notification schema is bootstrapped first"
    Assert-Check ($plan[2] -eq "infra/postgres/migrations/002_identity_and_profile.sql") "Identity/Profile migration is included"
    Assert-Check ($plan[3] -eq "infra/postgres/migrations/003_doctor_assignments.sql") "Doctor assignments follow Profile schema"
    Assert-Check ($plan[4] -eq "infra/postgres/migrations/003_billing_poc_packages.sql") "Legacy Billing PoC migration is included"
    Assert-Check ($plan[5] -eq "infra/postgres/migrations/004_billing_business_schema.sql") "Billing business migration follows Billing PoC schema"
    Assert-Check ($plan[7] -eq "infra/postgres/migrations/analysis/002_upload_recovery.sql") "Upload recovery follows Analysis core and precedes final grants"
    Assert-Check ($plan[10] -eq "infra/postgres/migrations/analysis/004_batch_processing.sql") "Batch processing follows upload recovery"
    Assert-Check ($plan[11] -eq "infra/postgres/migrations/analysis/005_doctor_review_concurrency.sql") "Doctor review concurrency follows Analysis core"
    Assert-Check ($plan[12] -eq "infra/postgres/migrations/analysis/006_screening_campaigns.sql") "Screening campaigns follows doctor review concurrency"
    Assert-Check ($plan[13] -eq "infra/postgres/migrations/analysis/007_batch_engine_progress.sql") "Batch progress cache reconstruction follows campaign schema"
    Assert-Check ($plan[14] -eq "infra/postgres/migrations/analysis/008_doctor_review_icdr.sql") "Doctor-approved ICDR grade follows the review schema"
    Assert-Check ($plan[19] -eq "infra/postgres/migrations/analysis/011_research_annotations.sql") "Research annotation types follow report snapshots"
    Assert-Check ($plan[21] -eq "infra/postgres/migrations/005_camera_grants.sql") "Camera delegation grants follow Analysis core"
    Assert-Check ($plan[22] -eq "infra/postgres/migrations/005_notification_inbox.sql") "Notification inbox follows camera grants"
    Assert-Check ($plan[23] -eq "infra/postgres/migrations/006_billing_settlement_inbox.sql") "Billing settlement inbox follows notification inbox"
    Assert-Check ($plan[24] -eq "infra/postgres/migrations/008_billing_payments.sql") "Billing payments follows settlement inbox"
    Assert-Check ($plan[25] -eq "infra/postgres/migrations/009_billing_clinic_and_reconciliation.sql") "Billing clinic packages and reconciliation follow payments"
    Assert-Check ($plan[27] -eq "infra/postgres/migrations/010_clinic_lifecycle_and_memberships.sql") "Clinic lifecycle and memberships follow billing clinic reconciliation"
    Assert-Check ($plan[28] -eq "infra/postgres/migrations/011_clinic_patients_and_assignments.sql") "Clinic patients and doctor assignments extension follow clinic lifecycle"
    Assert-Check ($plan[33] -eq "infra/postgres/migrations/002_service_database_roles.sql" -and $plan[34] -eq "infra/postgres/migrations/015_runtime_boundary_hardening.sql" -and $plan[35] -eq "infra/postgres/migrations/016_billing_event_compatibility.sql") "Final blanket grants are followed by ADR005 append-only and runtime boundary hardening"
    Assert-Check ($plan[36] -eq "infra/postgres/migrations/017_notification_payment_and_delivery_jobs.sql" -and $plan[37] -eq "infra/postgres/migrations/018_billing_payment_outbox.sql") "Durable notification delivery precedes the canonical payment outbox"
    Assert-Check ($plan[-6] -eq "infra/postgres/migrations/019_shared_audit.sql" -and
        $plan[-5] -eq "infra/postgres/migrations/020_camera_clinic_binding.sql" -and
        $plan[-4] -eq "infra/postgres/migrations/021_versioned_catalog_and_push_templates.sql" -and
        $plan[-3] -eq "infra/postgres/migrations/023_admin_decision_notifications.sql" -and
        $plan[-2] -eq "infra/postgres/migrations/022_outbox_publisher_role.sql" -and
        $plan[-1] -eq "infra/postgres/migrations/022_release_runtime_audit_hardening.sql") "Audit, camera, catalog and forward-only audit hardening follow all legacy blanket grants"

    $global:AuraM1EnvironmentCheckState.dockerCalls = New-Object System.Collections.Generic.List[string]
    $global:AuraM1EnvironmentCheckState.failOnCall = -1
    function docker {
        [CmdletBinding(PositionalBinding = $false)]
        param(
            [Parameter(ValueFromPipeline = $true)]$InputObject,
            [Parameter(ValueFromRemainingArguments = $true)][object[]]$DockerArguments
        )
        process { }
        end {
            $global:AuraM1EnvironmentCheckState.dockerCalls.Add(($DockerArguments -join " "))
            $global:LASTEXITCODE = if ($global:AuraM1EnvironmentCheckState.dockerCalls.Count -eq $global:AuraM1EnvironmentCheckState.failOnCall) { 1 } else { 0 }
        }
    }
    $originalEncoding = $OutputEncoding
    & $initialize -EnvFile ".env.example"
    Assert-Check ($global:AuraM1EnvironmentCheckState.dockerCalls.Count -eq $plan.Count + 1) "Migration runner invokes config validation and every planned migration"
    Assert-Check ($OutputEncoding -eq $originalEncoding) "Migration runner restores pipeline encoding"
    Assert-Check (@($global:AuraM1EnvironmentCheckState.dockerCalls | Where-Object { $_ -like '*ALTER ROLE*' }).Count -eq 0) "Default migration run preserves existing passwords/logins"
    $global:AuraM1EnvironmentCheckState.dockerCalls.Clear()
    & $initialize -EnvFile ".env.example" -ConfigureRuntimeLogins
    $loginCalls = @($global:AuraM1EnvironmentCheckState.dockerCalls | Where-Object { $_ -like '*ALTER ROLE*LOGIN*' })
    Assert-Check ($loginCalls.Count -eq 6) "Runtime login setup includes all five service roles and the dedicated publisher"
    Assert-Check (@($loginCalls | Where-Object { $_ -like '*aura_analysis_publisher LOGIN*' }).Count -eq 1) "Fresh outbox publisher can be enabled for login"
    $global:AuraM1EnvironmentCheckState.dockerCalls.Clear()
    $global:AuraM1EnvironmentCheckState.failOnCall = 4
    $failed = $false
    try { & $initialize -EnvFile ".env.example" }
    catch { $failed = $true }
    Assert-Check ($failed -and $global:AuraM1EnvironmentCheckState.dockerCalls.Count -eq 4) "A failed migration stops later migrations"
    Assert-Check ($OutputEncoding -eq $originalEncoding) "Failed migration also restores pipeline encoding"
    $global:AuraM1EnvironmentCheckState.dockerCalls.Clear()
    $global:AuraM1EnvironmentCheckState.failOnCall = 1
    $failed = $false
    try { & $initialize -EnvFile ".env.example" }
    catch { $failed = $true }
    Assert-Check ($failed -and $global:AuraM1EnvironmentCheckState.dockerCalls.Count -eq 1) "Invalid Compose configuration runs no migration"

    Write-Host "PASS: $($global:AuraM1EnvironmentCheckState.passed) development-configuration checks. Docker/HTTP/database runtime were not exercised by this suite."
}
finally {
    $global:LASTEXITCODE = $previousExitCode
    foreach ($name in $variables) { [Environment]::SetEnvironmentVariable($name, $original[$name], "Process") }
    Remove-Item -LiteralPath $temporary -Recurse -Force
    if ($previousState) {
        $global:AuraM1EnvironmentCheckState = $previousStateValue
    }
    else {
        Remove-Variable AuraM1EnvironmentCheckState -Scope Global
    }
}
