<#
.SYNOPSIS
    Export or replay durable privacy tombstones across backup/restore boundaries (W7-M6-03).
.DESCRIPTION
    A database backup taken before a privacy ERASE does not contain tombstones written after the snapshot.
    Export tombstones out-of-band before maintenance or periodically, then run -Mode Apply against a restored
    database before opening service traffic so erased profiles, grants, personal analyses, and device tokens
    cannot be resurrected.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Export', 'Apply')][string]$Mode,
    [Parameter(Mandatory)][string]$JournalPath,
    [string]$PostgresHost = '127.0.0.1',
    [int]$PostgresPort = 5432,
    [string]$Database = 'aura_dev',
    [string]$User = 'aura_dev',
    [string]$Password = $env:PGPASSWORD,
    [string]$Container = '',
    [switch]$InvokeOwnerCleanup,
    [switch]$RequireZeroPending,
    [string]$AnalysisPostgresConnection = $env:AURA_ANALYSIS_PRIVACY_CONNECTION,
    [string]$AnalysisStorageProvider = $env:AURA_PRIVACY_STORAGE_PROVIDER,
    [string]$AnalysisLocalStorageRoot = $env:AURA_PRIVACY_LOCAL_STORAGE_ROOT,
    [string]$AnalysisStorageConnection = $env:AURA_STORAGE_CONNECTION_STRING,
    [string]$AnalysisPublicBlobEndpoint = $env:AURA_STORAGE_PUBLIC_BLOB_ENDPOINT,
    [string]$AnalysisRedisConnection = $env:AURA_ANALYSIS_REDIS_CONNECTION,
    [string]$NotificationAppUser = 'aura_notification_app',
    [string]$NotificationAppPassword = $env:NOTIFICATION_DB_PASSWORD,
    [string]$IdentityBaseUrl = $env:AURA_IDENTITY_BASE_URL,
    [string]$NotificationServiceClientId = $env:NOTIFICATION_SERVICE_CLIENT_ID,
    [string]$NotificationServiceClientSecret = $env:NOTIFICATION_SERVICE_CLIENT_SECRET
)

$ErrorActionPreference = 'Stop'

function Invoke-PsqlQuery {
    param([string]$Sql)
    $saved = $env:PGPASSWORD
    $env:PGPASSWORD = $Password
    try {
        if ($Container) {
            $out = $Sql | docker exec -i --env PGPASSWORD $Container psql -X -t -A -v ON_ERROR_STOP=1 -U $User -d $Database
        }
        else {
            if (!(Get-Command psql -ErrorAction SilentlyContinue)) {
                throw 'psql is required when Container is not specified.'
            }
            $out = $Sql | psql -X -t -A -v ON_ERROR_STOP=1 -h $PostgresHost -p "$PostgresPort" -U $User -d $Database
        }
        if ($LASTEXITCODE -ne 0) { throw "psql exited with code $LASTEXITCODE" }
        return ($out -join "`n").Trim()
    }
    finally {
        $env:PGPASSWORD = $saved
    }
}

if ($Mode -eq 'Export') {
    $sql = @'
SELECT json_build_object(
    'schemaVersion', 1,
    'exportedAtUtc', to_char(clock_timestamp() AT TIME ZONE 'UTC', 'YYYY-MM-DD"T"HH24:MI:SS"Z"'),
    'profileTombstones', COALESCE((
        SELECT json_agg(json_build_object(
            'tombstoneId', tombstone_id,
            'accountId', account_id,
            'subjectKind', subject_kind,
            'subjectId', subject_id,
            'requestId', request_id,
            'reason', reason,
            'erasedAt', erased_at
        ) ORDER BY erased_at ASC)
        FROM profile.privacy_tombstones
    ), '[]'::json),
    'analysisTombstones', COALESCE((
        SELECT json_agg(json_build_object(
            'accountId', account_id,
            'requestId', request_id,
            'erasedAt', erased_at
        ) ORDER BY erased_at ASC)
        FROM analysis.privacy_tombstones
    ), '[]'::json),
    'billingTombstones', COALESCE((
        SELECT json_agg(json_build_object(
            'accountId', account_id,
            'requestId', request_id,
            'retentionReason', retention_reason,
            'erasedAt', erased_at
        ) ORDER BY erased_at ASC)
        FROM billing.privacy_tombstones
    ), '[]'::json),
    'notificationTombstones', COALESCE((
        SELECT json_agg(json_build_object(
            'accountId', account_id,
            'requestId', request_id,
            'erasedAt', erased_at
        ) ORDER BY erased_at ASC)
        FROM notification.privacy_tombstones
    ), '[]'::json)
)::text;
'@
    $json = Invoke-PsqlQuery -Sql $sql
    $parent = [IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($JournalPath))
    if ($parent) { [IO.Directory]::CreateDirectory($parent) | Out-Null }
    $json | Set-Content -LiteralPath $JournalPath -Encoding utf8
    Write-Output "TOMBSTONE_JOURNAL_EXPORTED: $JournalPath"
    return
}

if (-not (Test-Path -LiteralPath $JournalPath -PathType Leaf)) {
    throw "Tombstone journal not found: $JournalPath"
}

$doc = Get-Content -LiteralPath $JournalPath -Raw -Encoding utf8 | ConvertFrom-Json
if ($doc.schemaVersion -ne 1) { throw 'Unsupported tombstone journal schemaVersion.' }

$guidPattern = '^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$'
function Assert-Guid([string]$val, [string]$label) {
    if ($val -notmatch $guidPattern) { throw "Invalid GUID for ${label}: $val" }
    return $val.ToLowerInvariant()
}

$sb = [System.Text.StringBuilder]::new()
[void]$sb.AppendLine('BEGIN;')

foreach ($row in @($doc.profileTombstones)) {
    $tid = Assert-Guid $row.tombstoneId 'tombstoneId'
    $aid = Assert-Guid $row.accountId 'accountId'
    $sid = Assert-Guid $row.subjectId 'subjectId'
    $rid = Assert-Guid $row.requestId 'requestId'
    $kind = [string]$row.subjectKind
    if ($kind -notin @('ACCOUNT', 'CAMERA_GRANT', 'PATIENT')) { throw "Invalid subjectKind: $kind" }
    $reason = ([string]$row.reason) -replace "'", "''"
    if ($reason.Length -gt 64) { $reason = $reason.Substring(0, 64) }
    [void]$sb.AppendLine("INSERT INTO profile.privacy_tombstones (tombstone_id, account_id, subject_kind, subject_id, request_id, reason) VALUES ('$tid'::uuid, '$aid'::uuid, '$kind', '$sid'::uuid, '$rid'::uuid, '$reason') ON CONFLICT (subject_kind, subject_id) DO NOTHING;")
    if ($kind -eq 'ACCOUNT') {
        [void]$sb.AppendLine("UPDATE profile.profiles SET display_name = 'ERASED_USER', phone = NULL, email = NULL, profile_version = profile_version + 1, updated_at = now() WHERE account_id = '$aid'::uuid AND display_name <> 'ERASED_USER';")
        [void]$sb.AppendLine("UPDATE profile.memberships SET status = 'REVOKED', invited_email = NULL, updated_at = now() WHERE account_id = '$aid'::uuid AND status <> 'REVOKED';")
        [void]$sb.AppendLine("UPDATE profile.doctor_assignments SET status = 'REVOKED', revoked_at = now(), updated_at = now() WHERE doctor_account_id = '$aid'::uuid AND status = 'ACTIVE';")
        [void]$sb.AppendLine("UPDATE profile.patients SET full_name = 'ERASED_USER', date_of_birth = NULL, gender = NULL, phone = NULL, health_insurance_number = NULL, medical_history = NULL, status = 'ERASED', updated_at = now() WHERE owner_principal_id = '$aid'::uuid AND status <> 'ERASED';")
        [void]$sb.AppendLine("UPDATE profile.patients SET linked_account_id = NULL, updated_at = now() WHERE linked_account_id = '$aid'::uuid AND owner_principal_id <> '$aid'::uuid;")
        [void]$sb.AppendLine("UPDATE profile.privacy_requests SET export_bundle = NULL, export_expires_at = now(), updated_at = now() WHERE account_id = '$aid'::uuid AND kind = 'ACCESS_EXPORT' AND export_bundle IS NOT NULL;")
    }
    elseif ($kind -eq 'CAMERA_GRANT') {
        [void]$sb.AppendLine("UPDATE profile.camera_grants SET status = 'REVOKED', updated_at = now() WHERE grant_id = '$sid'::uuid AND status <> 'REVOKED';")
    }
    elseif ($kind -eq 'PATIENT') {
        [void]$sb.AppendLine("UPDATE profile.patients SET full_name = 'ERASED_USER', date_of_birth = NULL, gender = NULL, phone = NULL, health_insurance_number = NULL, medical_history = NULL, status = 'ERASED', updated_at = now() WHERE patient_id = '$sid'::uuid AND owner_principal_id = '$aid'::uuid AND status <> 'ERASED';")
    }
}

foreach ($row in @($doc.analysisTombstones)) {
    $aid = Assert-Guid $row.accountId 'analysis.accountId'
    $rid = Assert-Guid $row.requestId 'analysis.requestId'
    [void]$sb.AppendLine("SELECT * FROM analysis.erase_personal_account_data('$aid'::uuid, '$rid'::uuid);")
}

foreach ($row in @($doc.billingTombstones)) {
    $aid = Assert-Guid $row.accountId 'billing.accountId'
    $rid = Assert-Guid $row.requestId 'billing.requestId'
    $rr = ([string]$row.retentionReason) -replace "'", "''"
    if ([string]::IsNullOrWhiteSpace($rr)) { $rr = 'BILLING_LEDGER_RETENTION' }
    if ($rr.Length -gt 64) { $rr = $rr.Substring(0, 64) }
    [void]$sb.AppendLine("INSERT INTO billing.privacy_tombstones (account_id, request_id, retention_reason) VALUES ('$aid'::uuid, '$rid'::uuid, '$rr') ON CONFLICT (account_id) DO NOTHING;")
}

foreach ($row in @($doc.notificationTombstones)) {
    $aid = Assert-Guid $row.accountId 'notification.accountId'
    $rid = Assert-Guid $row.requestId 'notification.requestId'
    [void]$sb.AppendLine("INSERT INTO notification.privacy_tombstones (account_id, request_id) VALUES ('$aid'::uuid, '$rid'::uuid) ON CONFLICT (account_id) DO NOTHING;")
    [void]$sb.AppendLine("DELETE FROM notification.delivery_jobs WHERE account_id = '$aid'::uuid;")
    [void]$sb.AppendLine("DELETE FROM notification.inbox_items WHERE account_id = '$aid'::uuid;")
    [void]$sb.AppendLine("DELETE FROM notification.consultation_read_cursors WHERE account_id = '$aid'::uuid;")
    [void]$sb.AppendLine("SELECT notification.erase_account_consultation_messages('$aid'::uuid);")
    [void]$sb.AppendLine("INSERT INTO notification.privacy_token_deletions (account_id, request_id) VALUES ('$aid'::uuid, '$rid'::uuid) ON CONFLICT (account_id) DO NOTHING;")
}

[void]$sb.AppendLine('COMMIT;')
$null = Invoke-PsqlQuery -Sql $sb.ToString()

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path

if ($InvokeOwnerCleanup) {
    $savedEnv = @{}
    function Set-ScopedEnv([string]$Name, [string]$Value) {
        if (-not $savedEnv.ContainsKey($Name)) {
            $savedEnv[$Name] = [Environment]::GetEnvironmentVariable($Name, 'Process')
        }
        [Environment]::SetEnvironmentVariable($Name, $Value, 'Process')
    }

    try {
        if (-not [string]::IsNullOrWhiteSpace($AnalysisPostgresConnection)) {
            Set-ScopedEnv 'ConnectionStrings__Postgres' $AnalysisPostgresConnection
            if (-not [string]::IsNullOrWhiteSpace($AnalysisRedisConnection)) {
                Set-ScopedEnv 'ConnectionStrings__Redis' $AnalysisRedisConnection
            }
            if ([string]::Equals($AnalysisStorageProvider, 'Local', [StringComparison]::OrdinalIgnoreCase)) {
                Set-ScopedEnv 'Storage__Provider' 'Local'
                Set-ScopedEnv 'Storage__LocalRoot' $AnalysisLocalStorageRoot
            }
            else {
                Set-ScopedEnv 'Storage__Provider' 'AzureBlob'
                if (-not [string]::IsNullOrWhiteSpace($AnalysisStorageConnection)) {
                    Set-ScopedEnv 'Storage__ConnectionString' $AnalysisStorageConnection
                }
                if (-not [string]::IsNullOrWhiteSpace($AnalysisPublicBlobEndpoint)) {
                    Set-ScopedEnv 'Storage__PublicBlobEndpoint' $AnalysisPublicBlobEndpoint
                }
            }
            $analysisArgs = @('run', '--project', (Join-Path $repoRoot 'src/services/AURA.Analysis.Api/AURA.Analysis.Api.csproj'), '--no-launch-profile', '--', '--privacy-reconcile')
            $analysisOut = & dotnet @analysisArgs
            if ($LASTEXITCODE -ne 0) { throw "Analysis privacy owner reconcile failed with exit code $LASTEXITCODE" }
            Write-Output "ANALYSIS_OWNER_RECONCILE: $($analysisOut -join ' ')"
        }

        if (-not [string]::IsNullOrWhiteSpace($IdentityBaseUrl) -and -not [string]::IsNullOrWhiteSpace($NotificationAppPassword)) {
            Set-ScopedEnv 'NotificationDatabase__Host' $PostgresHost
            Set-ScopedEnv 'NotificationDatabase__Port' "$PostgresPort"
            Set-ScopedEnv 'NotificationDatabase__Database' $Database
            Set-ScopedEnv 'NotificationDatabase__Username' $NotificationAppUser
            Set-ScopedEnv 'NotificationDatabase__Password' $NotificationAppPassword
            Set-ScopedEnv 'Services__Identity__BaseUrl' $IdentityBaseUrl
            Set-ScopedEnv 'ServiceAuth__ClientId' $(if ([string]::IsNullOrWhiteSpace($NotificationServiceClientId)) { 'notification-api' } else { $NotificationServiceClientId })
            Set-ScopedEnv 'ServiceAuth__ClientSecret' $NotificationServiceClientSecret
            $notifArgs = @('run', '--project', (Join-Path $repoRoot 'src/services/AURA.Notification.Api/AURA.Notification.Api.csproj'), '--no-launch-profile', '--', '--privacy-reconcile')
            $notifOut = & dotnet @notifArgs
            if ($LASTEXITCODE -ne 0) { throw "Notification privacy owner reconcile failed with exit code $LASTEXITCODE" }
            Write-Output "NOTIFICATION_OWNER_RECONCILE: $($notifOut -join ' ')"
        }
    }
    finally {
        foreach ($entry in $savedEnv.GetEnumerator()) {
            [Environment]::SetEnvironmentVariable($entry.Key, $entry.Value, 'Process')
        }
    }
}

$pendingSql = @'
SELECT json_build_object(
    'pendingAnalysisBlobs', (SELECT COUNT(*) FROM analysis.privacy_blob_deletions WHERE deleted_at IS NULL),
    'pendingAnalysisCaches', (SELECT COUNT(*) FROM analysis.privacy_cache_invalidations WHERE invalidated_at IS NULL),
    'pendingNotificationTokens', (SELECT COUNT(*) FROM notification.privacy_token_deletions WHERE completed_at IS NULL)
)::text;
'@
$pendingRaw = Invoke-PsqlQuery -Sql $pendingSql
$pending = $pendingRaw | ConvertFrom-Json

Write-Output ("TOMBSTONE_JOURNAL_APPLIED: profile={0} analysis={1} billing={2} notification={3} pendingAnalysisBlobs={4} pendingAnalysisCaches={5} pendingNotificationTokens={6}" -f `
    @($doc.profileTombstones).Count, @($doc.analysisTombstones).Count, @($doc.billingTombstones).Count, @($doc.notificationTombstones).Count, `
    $pending.pendingAnalysisBlobs, $pending.pendingAnalysisCaches, $pending.pendingNotificationTokens)

if ($RequireZeroPending) {
    $cacheBlocking = (-not [string]::IsNullOrWhiteSpace($AnalysisRedisConnection)) -and ([int]$pending.pendingAnalysisCaches -gt 0)
    if ([int]$pending.pendingAnalysisBlobs -gt 0 -or [int]$pending.pendingNotificationTokens -gt 0 -or $cacheBlocking) {
        throw "Privacy restore cleanup still has pending physical deletions: blobs=$($pending.pendingAnalysisBlobs), caches=$($pending.pendingAnalysisCaches), tokens=$($pending.pendingNotificationTokens)"
    }
}
