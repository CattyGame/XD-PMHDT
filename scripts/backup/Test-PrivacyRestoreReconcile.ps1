[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Container,
    [string]$User = 'aura_dev',
    [string]$Password = $env:PGPASSWORD,
    [string]$TemplateDatabase = 'aura_dev',
    [string]$PostgresHost = '127.0.0.1',
    [int]$PostgresPort = 5432,
    [string]$RedisConnection = '',
    [string]$RedisContainer = '',
    [switch]$ConfigureTestRoleLogins,
    [string]$Output = ''
)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($RedisConnection) -or [string]::IsNullOrWhiteSpace($RedisContainer)) {
    throw 'Redis verification requires both -RedisContainer and -RedisConnection for the same isolated fixture.'
}
. (Join-Path $PSScriptRoot 'Backup.Common.ps1')

$root = Join-Path ([IO.Path]::GetTempPath()) ('.stage-aura-privacy-restore-' + [Guid]::NewGuid().ToString('N'))
$database = 'aura_privacy_restore_test_' + [Guid]::NewGuid().ToString('N')
$oldKey = $env:AURA_BACKUP_KEY
$oldPassword = $env:PGPASSWORD
$listener = $null
$redisKeys = @()

$evidence = [ordered]@{
    status = 'FAIL'
    startedAt = [DateTimeOffset]::UtcNow.ToString('O')
    scope = 'Isolated PostgreSQL snapshot + private local storage + Redis fixture + loopback Identity directory stub; no shared volume or DB mutation'
    sourceCommit = (& git -C (Join-Path $PSScriptRoot '../..') rev-parse HEAD)
}

function Invoke-DbSql([string]$Sql, [string]$TargetDb = $database) {
    $out = $Sql | & docker exec -i --env PGPASSWORD $Container psql -X -t -A -v ON_ERROR_STOP=1 -U $User -d $TargetDb
    if ($LASTEXITCODE -ne 0) { throw "psql failed on $TargetDb" }
    return ($out -join "`n").Trim()
}

function Invoke-RedisCli([string[]]$Command) {
    $out = & docker exec $RedisContainer redis-cli --raw @Command
    if ($LASTEXITCODE -ne 0 -or ($out -join '') -match '^(ERR|NOAUTH|WRONGTYPE)') { throw 'Redis fixture command failed.' }
    return ($out -join "`n").Trim()
}

try {
    if ($TemplateDatabase -notmatch '^[a-z][a-z0-9_]*$') { throw 'Invalid template database name.' }
    $env:PGPASSWORD = $Password
    $keyBytes = New-Object byte[] 32
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($keyBytes) } finally { $rng.Dispose() }
    $env:AURA_BACKUP_KEY = [Convert]::ToBase64String($keyBytes)

    $assets = Join-Path $root 'source-assets'
    $restore = Join-Path $root 'restored-assets'
    $backups = Join-Path $root 'backups'
    $journalPath = Join-Path $root 'tombstone-journal.json'
    [IO.Directory]::CreateDirectory($assets) | Out-Null
    [IO.Directory]::CreateDirectory($restore) | Out-Null
    [IO.Directory]::CreateDirectory($backups) | Out-Null

    Invoke-BackupProcess docker @('exec', '--env', 'PGPASSWORD', $Container, 'createdb', '-U', $User, '-T', $TemplateDatabase, $database)

    $analysisPass = [Guid]::NewGuid().ToString('N')
    $notifPass = [Guid]::NewGuid().ToString('N')
    $svcSecret = [Guid]::NewGuid().ToString('N')
    if ($ConfigureTestRoleLogins) {
        $null = Invoke-DbSql "ALTER ROLE aura_analysis_app WITH LOGIN PASSWORD '$analysisPass'; ALTER ROLE aura_notification_app WITH LOGIN PASSWORD '$notifPass';" $database
    }

    $accountA = [Guid]::NewGuid().ToString('D')
    $accountB = [Guid]::NewGuid().ToString('D')
    $clinicId = [Guid]::NewGuid().ToString('D')
    $tenantA = [Guid]::NewGuid().ToString('D')
    $tenantB = [Guid]::NewGuid().ToString('D')
    $tenantClinic = [Guid]::NewGuid().ToString('D')
    $patientA = [Guid]::NewGuid().ToString('D')
    $patientB = [Guid]::NewGuid().ToString('D')
    $patientClinic = [Guid]::NewGuid().ToString('D')
    $batchA = [Guid]::NewGuid().ToString('D')
    $imageA = [Guid]::NewGuid().ToString('D')
    $reportA = [Guid]::NewGuid().ToString('D')
    $batchClinic = [Guid]::NewGuid().ToString('D')
    $imageClinic = [Guid]::NewGuid().ToString('D')
    $batchB = [Guid]::NewGuid().ToString('D')
    $imageB = [Guid]::NewGuid().ToString('D')
    $convId = [Guid]::NewGuid().ToString('D')
    $msgId = [Guid]::NewGuid().ToString('D')
    $eraseReqId = [Guid]::NewGuid().ToString('D')
    $tombId = [Guid]::NewGuid().ToString('D')
    $firebaseUidA = "fb-restore-$($accountA.Replace('-', ''))"
    $firebaseUidB = "fb-restore-$($accountB.Replace('-', ''))"
    $projectId = 'aura-dev-97716'

    $origKeyA = "restore/orig-$($imageA.Replace('-', '')).png"
    $repKeyA = "restore/report-$($reportA.Replace('-', '')).pdf"
    $clinicKey = "restore/clinic-$($imageClinic.Replace('-', '')).png"
    $otherKey = "restore/other-$($imageB.Replace('-', '')).png"

    foreach ($pair in @(
        @{ Container = 'aura-originals'; Key = $origKeyA; Bytes = [Text.Encoding]::UTF8.GetBytes('origA') },
        @{ Container = 'aura-reports'; Key = $repKeyA; Bytes = [Text.Encoding]::UTF8.GetBytes('reportA') },
        @{ Container = 'aura-originals'; Key = $clinicKey; Bytes = [Text.Encoding]::UTF8.GetBytes('clinic') },
        @{ Container = 'aura-originals'; Key = $otherKey; Bytes = [Text.Encoding]::UTF8.GetBytes('other') }
    )) {
        $p = Join-Path (Join-Path $assets $pair.Container) $pair.Key
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($p)) | Out-Null
        [IO.File]::WriteAllBytes($p, $pair.Bytes)
    }

    # Seed pre-erase snapshot across profile, analysis, billing, and notification schemas.
    $seedSql = @"
BEGIN;
DELETE FROM profile.privacy_tombstones;
DELETE FROM profile.privacy_requests;
DELETE FROM analysis.privacy_tombstones;
DELETE FROM analysis.privacy_blob_deletions;
DELETE FROM analysis.privacy_cache_invalidations;
DELETE FROM billing.privacy_tombstones;
DELETE FROM notification.privacy_tombstones;
DELETE FROM notification.privacy_token_deletions;
INSERT INTO profile.tenants(tenant_id, tenant_kind, owner_principal_id) VALUES
    ('$tenantA', 'PERSONAL', '$accountA'),
    ('$tenantB', 'PERSONAL', '$accountB'),
    ('$tenantClinic', 'CLINIC', '$clinicId');
INSERT INTO profile.clinics(clinic_id, tenant_id, name, status) VALUES ('$clinicId', '$tenantClinic', 'Restore Clinic', 'ACTIVE');
INSERT INTO profile.profiles(account_id, display_name, email, personal_tenant_id, profile_version) VALUES
    ('$accountA', 'Pre-Erase User', 'erase@restore.test', '$tenantA', 1),
    ('$accountB', 'Other User', 'other@restore.test', '$tenantB', 1);
INSERT INTO profile.patients(patient_id, tenant_id, linked_account_id, owner_principal_id, patient_type, full_name, status) VALUES
    ('$patientA', '$tenantA', '$accountA', '$accountA', 'PERSONAL', 'Pre-Erase Patient', 'ACTIVE'),
    ('$patientClinic', '$tenantClinic', '$accountA', '$clinicId', 'CLINIC_MANAGED', 'Clinic Patient', 'ACTIVE'),
    ('$patientB', '$tenantB', '$accountB', '$accountB', 'PERSONAL', 'Other Patient', 'ACTIVE');

INSERT INTO analysis.batches(id, tenant_id, owner_id, requester_id, patient_id, clinic_id, total_images, completed_images, status)
VALUES ('$batchA', '$tenantA', '$accountA', '$accountA', '$patientA', NULL, 1, 1, 'COMPLETED');
INSERT INTO analysis.analysis_requests(id, tenant_id, owner_id, requester_id, patient_id, idempotency_key, request_fingerprint, request_schema_version, accepted_response, correlation_id, clinic_context_id) VALUES
    ('$batchA', '$tenantA', '$accountA', '$accountA', '$patientA', gen_random_uuid(), repeat('a', 64), '0.9', '{}', 'seed-a', NULL),
    ('$batchClinic', '$tenantClinic', '$clinicId', '$accountA', '$patientClinic', gen_random_uuid(), repeat('c', 64), '0.9', '{}', 'seed-clinic', '$clinicId'),
    ('$batchB', '$tenantB', '$accountB', '$accountB', '$patientB', gen_random_uuid(), repeat('b', 64), '0.9', '{}', 'seed-b', NULL);
INSERT INTO analysis.images(id, tenant_id, analysis_request_id, batch_id, file_id, modality, eye_side, object_key, mime_type, size_bytes, width, height, sha256, processing_status, review_status) VALUES
    ('$imageA', '$tenantA', '$batchA', '$batchA', gen_random_uuid(), 'FUNDUS', 'left', '$origKeyA', 'image/png', 5, 10, 10, repeat('1', 64), 'COMPLETED', 'PENDING'),
    ('$imageClinic', '$tenantClinic', '$batchClinic', NULL, gen_random_uuid(), 'FUNDUS', 'right', '$clinicKey', 'image/png', 6, 10, 10, repeat('2', 64), 'COMPLETED', 'PENDING'),
    ('$imageB', '$tenantB', '$batchB', NULL, gen_random_uuid(), 'FUNDUS', 'left', '$otherKey', 'image/png', 5, 10, 10, repeat('3', 64), 'COMPLETED', 'PENDING');
INSERT INTO analysis.report_snapshots(id, tenant_id, batch_id, analysis_id, requester_id, clinic_id, format, object_key, content_type, snapshot, snapshot_sha256, expires_at)
VALUES ('$reportA', '$tenantA', '$batchA', '$imageA', '$accountA', NULL, 'pdf', '$repKeyA', 'application/pdf', '{}'::jsonb, repeat('4', 64), now() + interval '1 day');

INSERT INTO billing.credit_wallets(owner_type, owner_id, environment, balance) VALUES ('ACCOUNT', '$accountA', 'TEST', 25);

INSERT INTO notification.device_registrations(project_id, device_id, firebase_uid, token_hash, token_ciphertext, token_nonce, token_tag, encryption_key_id, platform) VALUES
    ('$projectId', gen_random_uuid(), '$firebaseUidA', decode(repeat('aa', 32), 'hex'), decode('01020304', 'hex'), decode(repeat('11', 12), 'hex'), decode(repeat('22', 16), 'hex'), 'k1', 'web'),
    ('$projectId', gen_random_uuid(), '$firebaseUidB', decode(repeat('bb', 32), 'hex'), decode('01020304', 'hex'), decode(repeat('33', 12), 'hex'), decode(repeat('44', 16), 'hex'), 'k1', 'web');
INSERT INTO notification.inbox_items(id, account_id, tenant_id, event_id, analysis_id, type, title, is_read, target_path)
VALUES (gen_random_uuid(), '$accountA', '$tenantA', gen_random_uuid(), '$imageA', 'ANALYSIS_COMPLETED', 'Done', false, '/analyses/$imageA');
INSERT INTO notification.consultation_conversations(conversation_id, analysis_id, clinic_context_id, tenant_id, patient_id, patient_account_id, doctor_account_id, assignment_id, status)
VALUES ('$convId', '$imageA', '$clinicId', '$tenantClinic', '$patientClinic', '$accountA', '$accountB', gen_random_uuid(), 'OPEN');
INSERT INTO notification.consultation_messages(message_id, conversation_id, client_message_id, sender_account_id, body_text, payload_fingerprint)
VALUES ('$msgId', '$convId', gen_random_uuid(), '$accountA', 'Sensitive before erase', repeat('d', 64));
COMMIT;
"@
    $null = Invoke-DbSql $seedSql
    # Seed the legacy cache and both representations written by BatchRedisProgressService.
    foreach ($id in @($batchA, $batchClinic, $batchB)) {
        $legacy = "analysis:batch:$id"
        $progress = "batch:${id}:progress"
        $completed = "batch:${id}:completed-images"
        $redisKeys += @($legacy, $progress, $completed)
        $null = Invoke-RedisCli @('SET', $legacy, 'fixture')
        $null = Invoke-RedisCli @('HSET', $progress, 'total', '1', 'completed', '1')
        $null = Invoke-RedisCli @('SADD', $completed, $imageA)
    }

    # 1. Backup pre-erase snapshot
    & "$PSScriptRoot/Backup-AuraDatabase.ps1" -Database $database -Container $Container -User $User -Password $Password -AssetRoot $assets -BackupDir $backups
    $archive = (Get-ChildItem -LiteralPath $backups -Filter '*.enc').FullName

    # 2. Post-snapshot privacy ERASE + export tombstone journal
    $postSnapshotEraseSql = @"
BEGIN;
INSERT INTO profile.privacy_tombstones(tombstone_id, account_id, subject_kind, subject_id, request_id, reason)
VALUES ('$tombId', '$accountA', 'ACCOUNT', '$accountA', '$eraseReqId', 'USER_ERASE');
SELECT * FROM analysis.erase_personal_account_data('$accountA'::uuid, '$eraseReqId'::uuid);
INSERT INTO billing.privacy_tombstones(account_id, request_id, retention_reason)
VALUES ('$accountA', '$eraseReqId', 'BILLING_LEDGER_RETENTION');
INSERT INTO notification.privacy_tombstones(account_id, request_id)
VALUES ('$accountA', '$eraseReqId');
COMMIT;
"@
    $null = Invoke-DbSql $postSnapshotEraseSql
    & "$PSScriptRoot/Reconcile-PrivacyTombstones.ps1" -Mode Export -JournalPath $journalPath -Container $Container -Database $database -User $User -Password $Password

    # 3. Restore pre-erase snapshot (DB + assets) without owner cleanup first -> confirm physical files/tokens reappear before reconcile
    & "$PSScriptRoot/Restore-AuraDatabase.ps1" -EncryptedBackupFile $archive -Database $database -Container $Container -User $User -Password $Password -AssetRoot $restore -ConfirmStorageTarget $restore -ConfirmTarget "docker:${Container}/$database"
    $restoredOrigA = Join-Path (Join-Path $restore 'aura-originals') $origKeyA
    $restoredRepA = Join-Path (Join-Path $restore 'aura-reports') $repKeyA
    $restoredClinic = Join-Path (Join-Path $restore 'aura-originals') $clinicKey
    $restoredOther = Join-Path (Join-Path $restore 'aura-originals') $otherKey
    if (-not (Test-Path -LiteralPath $restoredOrigA) -or -not (Test-Path -LiteralPath $restoredRepA)) {
        throw 'Expected pre-erase assets in restored snapshot before privacy reconcile.'
    }

    # 4. Apply tombstone journal TWICE without owner cleanup -> verify pending counters remain > 0 (never falsely COMPLETED)
    $null = & "$PSScriptRoot/Reconcile-PrivacyTombstones.ps1" -Mode Apply -JournalPath $journalPath -Container $Container -Database $database -User $User -Password $Password
    $applyOut = & "$PSScriptRoot/Reconcile-PrivacyTombstones.ps1" -Mode Apply -JournalPath $journalPath -Container $Container -Database $database -User $User -Password $Password
    $applyLine = ($applyOut | Where-Object { $_ -like 'TOMBSTONE_JOURNAL_APPLIED:*' } | Select-Object -Last 1)
    if ($applyLine -notmatch 'pendingAnalysisBlobs=2' -or $applyLine -notmatch 'pendingNotificationTokens=1') {
        throw "Expected pending counters after SQL-only journal apply, got: $applyLine"
    }

    # 5. Start loopback Identity owner directory stub (inactive erased account still resolves UID for privacy!)
    $tcp = [System.Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
    $tcp.Start()
    $stubPort = ([Net.IPEndPoint]$tcp.LocalEndpoint).Port
    $tcp.Stop()
    $stubPrefix = "http://127.0.0.1:$stubPort/"
    if (-not ('AuraPrivacyStubServer' -as [type])) {
        Add-Type -TypeDefinition @'
using System;
using System.Net;
using System.Text;
using System.Threading.Tasks;

public sealed class AuraPrivacyStubServer : IDisposable
{
    private readonly HttpListener _listener = new HttpListener();
    private readonly string _accountId;
    private readonly string _firebaseUid;

    public AuraPrivacyStubServer(string prefix, string accountId, string firebaseUid)
    {
        _accountId = accountId;
        _firebaseUid = firebaseUid;
        _listener.Prefixes.Add(prefix);
        _listener.Start();
        Task.Run(() => ServeLoop());
    }

    private void ServeLoop()
    {
        while (_listener.IsListening)
        {
            try
            {
                var ctx = _listener.GetContext();
                var path = ctx.Request.Url.AbsolutePath;
                string payload = null;
                if (path == "/internal/v1/identity/service-tokens")
                    payload = "{\"accessToken\":\"test-svc-token\",\"tokenType\":\"Bearer\",\"expiresIn\":300}";
                else if (path == "/internal/v1/identity/directory/resolve")
                    payload = "{\"accountId\":\"" + _accountId + "\",\"firebaseUid\":\"" + _firebaseUid + "\",\"accountStatus\":\"DISABLED\"}";
                if (payload == null)
                {
                    ctx.Response.StatusCode = 404;
                    ctx.Response.Close();
                    continue;
                }
                var bytes = Encoding.UTF8.GetBytes(payload);
                ctx.Response.StatusCode = 200;
                ctx.Response.ContentType = "application/json";
                ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
                ctx.Response.Close();
            }
            catch
            {
                break;
            }
        }
    }

    public void Dispose()
    {
        try { _listener.Stop(); _listener.Close(); } catch { }
    }
}
'@
    }
    $listener = [AuraPrivacyStubServer]::new($stubPrefix, $accountA, $firebaseUidA)
    if ((Invoke-RedisCli (@('EXISTS') + $redisKeys)) -ne '9') { throw 'Expected all nine restored fixture cache keys before owner drain.' }

    # 6. Run owner cleanup BEFORE opening traffic (with -RequireZeroPending) and verify idempotent re-run
    $analysisConn = "Host=$PostgresHost;Port=$PostgresPort;Database=$database;Username=aura_analysis_app;Password=$analysisPass;Timeout=5;Command Timeout=30"
    $cleanupLines = @()
    for ($drain = 0; $drain -lt 2; $drain++) {
      $cleanupOut = & "$PSScriptRoot/Reconcile-PrivacyTombstones.ps1" -Mode Apply -JournalPath $journalPath `
        -PostgresHost $PostgresHost -PostgresPort $PostgresPort -Database $database -User $User -Password $Password -Container $Container `
        -InvokeOwnerCleanup -RequireZeroPending `
        -AnalysisPostgresConnection $analysisConn -AnalysisStorageProvider 'Local' -AnalysisLocalStorageRoot $restore -AnalysisRedisConnection $RedisConnection `
        -NotificationAppPassword $notifPass -IdentityBaseUrl $stubPrefix -NotificationServiceClientSecret $svcSecret

    $cleanupLine = ($cleanupOut | Where-Object { $_ -like 'TOMBSTONE_JOURNAL_APPLIED:*' } | Select-Object -Last 1)
    if ($cleanupLine -notmatch 'pendingAnalysisBlobs=0' -or $cleanupLine -notmatch 'pendingAnalysisCaches=0' -or $cleanupLine -notmatch 'pendingNotificationTokens=0') {
        throw "Expected zero pending after owner cleanup, got: $cleanupLine"
    }
    $cleanupLines += $cleanupLine
    $erasedRemaining = Invoke-RedisCli (@('EXISTS') + $redisKeys[0..2])
    $unrelatedRemaining = Invoke-RedisCli (@('EXISTS') + $redisKeys[3..8])
    if ($erasedRemaining -ne '0' -or $unrelatedRemaining -ne '6') {
        throw "Redis cleanup mismatch after drain ${drain}: erased=$erasedRemaining unrelated=$unrelatedRemaining"
    }
    }

    if ((Test-Path -LiteralPath $restoredOrigA) -or (Test-Path -LiteralPath $restoredRepA)) {
        throw 'Erased personal blobs still exist on disk after owner cleanup.'
    }
    if (-not (Test-Path -LiteralPath $restoredClinic) -or -not (Test-Path -LiteralPath $restoredOther)) {
        throw 'Clinic or other-account assets were unexpectedly deleted.'
    }

    $verifySql = @"
SELECT json_build_object(
    'tokensA', (SELECT COUNT(*) FROM notification.device_registrations WHERE firebase_uid = '$firebaseUidA'),
    'tokensB', (SELECT COUNT(*) FROM notification.device_registrations WHERE firebase_uid = '$firebaseUidB'),
    'msgBody', (SELECT body_text FROM notification.consultation_messages WHERE message_id = '$msgId'),
    'walletBalance', (SELECT balance FROM billing.credit_wallets WHERE owner_type = 'ACCOUNT' AND owner_id = '$accountA'),
    'clinicImages', (SELECT COUNT(*) FROM analysis.images WHERE id = '$imageClinic'),
    'otherImages', (SELECT COUNT(*) FROM analysis.images WHERE id = '$imageB'),
    'tombstones', (
        (SELECT COUNT(*) FROM profile.privacy_tombstones WHERE account_id = '$accountA') +
        (SELECT COUNT(*) FROM analysis.privacy_tombstones WHERE account_id = '$accountA') +
        (SELECT COUNT(*) FROM billing.privacy_tombstones WHERE account_id = '$accountA') +
        (SELECT COUNT(*) FROM notification.privacy_tombstones WHERE account_id = '$accountA')
    )
)::text;
"@
    $verified = (Invoke-DbSql $verifySql) | ConvertFrom-Json
    if ($verified.tokensA -ne 0 -or $verified.tokensB -ne 1 -or $verified.msgBody -ne '[ERASED]' -or $verified.walletBalance -ne 25 -or $verified.clinicImages -ne 1 -or $verified.otherImages -ne 1 -or $verified.tombstones -ne 4) {
        throw "Post-cleanup DB state mismatch: $($verified | ConvertTo-Json -Compress)"
    }

    $evidence.status = 'PASS'
    $evidence.cleanupSummary = $cleanupLine
    $evidence.ownerDrainPasses = $cleanupLines.Count
    $evidence.redis = @{ legacyAndCurrentKeysVerified = $true; erasedKeysRemaining = 0; unrelatedKeysPreserved = 6 }
    Write-Output "PASS: Privacy restore + double journal apply + owner cleanup verified (personal blobs & tokens purged, clinic/billing/other preserved)."
    & docker exec --env PGPASSWORD $Container dropdb -U $User --if-exists --force $database 2>$null | Out-Null
}
finally {
    $ErrorActionPreference = 'Continue'
    if ($redisKeys.Count -gt 0) { $null = Invoke-RedisCli (@('DEL') + $redisKeys) }
    if ($listener) {
        try { $listener.Dispose() } catch {}
    }
    $evidence.completedAt = [DateTimeOffset]::UtcNow.ToString('O')
    if ($Output) {
        $fullOutput = [IO.Path]::GetFullPath($Output)
        [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($fullOutput)) | Out-Null
        $evidence | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $fullOutput -Encoding utf8
    }
    & docker exec --env PGPASSWORD $Container dropdb -U $User --if-exists --force $database 2>$null | Out-Null
    $env:AURA_BACKUP_KEY = $oldKey
    $env:PGPASSWORD = $oldPassword
    Remove-BackupStaging $root ([IO.Path]::GetTempPath())
}
