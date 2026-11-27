<#
.SYNOPSIS
    Orchestrate W7-M6-04 (TC-W7-M6-04) full-stack 4-role regression on ONE candidate Git SHA/tree.
.DESCRIPTION
    Spins up isolated disposable Docker fixtures (PostgreSQL 17, RabbitMQ 4, Redis 7.4, Azurite 3.33.0,
    and AI Core container from the candidate tree) on dedicated loopback ports so the team's running
    database on 5432 is never touched. Executes all required .NET, AI Python, OpenAPI/Contract,
    Frontend Vitest/Playwright suites, and emits a candidate manifest JSON + summary.
#>
[CmdletBinding()]
param(
    [string]$OutputDir = "",
    [switch]$AllowDirty,
    [switch]$KeepFixtures
)

$ErrorActionPreference = "Stop"
$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path ([System.IO.Path]::GetTempPath()) "aura-w7-m6-04-run"
}
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null
$OutputDir = (Resolve-Path $OutputDir).Path

$gitSha = (git -C $repoRoot rev-parse HEAD).Trim()
$treeSha = (git -C $repoRoot rev-parse "HEAD^{tree}").Trim()
$dirty = git -C $repoRoot status --porcelain=v1
if (-not $AllowDirty -and -not [string]::IsNullOrWhiteSpace(($dirty -join ""))) {
    throw "Working tree is dirty. Commit or stash changes first (or pass -AllowDirty for pre-commit verification)."
}

Write-Host "=== W7-M6-04 Single-SHA Regression ==="
Write-Host "HEAD SHA : $gitSha"
Write-Host "Tree SHA : $treeSha"
Write-Host "Output   : $OutputDir"

$prefix = "aura-w7qa-$([Guid]::NewGuid().ToString('N').Substring(0,8))"
$pgName = "$prefix-pg"
$rmqName = "$prefix-rmq"
$redisName = "$prefix-redis"
$azName = "$prefix-azurite"
$aiImg = "$prefix-ai-core:candidate"

$pgPort = 55432
$rmqPort = 56739
$redisPort = 56379
$azPort = 10039
$pgPass = "w7qa-isolated-pg-only"
$rmqPass = "guest"
$redisPass = "w7qa-isolated-redis"
$azConn = "DefaultEndpointsProtocol=http;AccountName=devstoreaccount1;AccountKey=Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==;BlobEndpoint=http://127.0.0.1:${azPort}/devstoreaccount1"
$pgConn = "Host=127.0.0.1;Port=${pgPort};Database=aura_dev;Username=aura_dev;Password=${pgPass};Timeout=5;Command Timeout=30"

function Invoke-Checked {
    param([string]$Name, [scriptblock]$Action)
    Write-Host "`n--- [$Name] ---" -ForegroundColor Cyan
    $global:LASTEXITCODE = 0
    $prevPref = $ErrorActionPreference
    $ErrorActionPreference = "Continue"
    try {
        & $Action
    }
    finally {
        $ErrorActionPreference = $prevPref
    }
    if ($LASTEXITCODE -ne 0) {
        throw "Step '$Name' failed with exit code $LASTEXITCODE."
    }
    Write-Host "PASS: $Name" -ForegroundColor Green
}

try {
    Invoke-Checked "Start isolated Docker fixtures" {
        docker run -d --name $pgName -e POSTGRES_USER=aura_dev -e POSTGRES_PASSWORD=$pgPass -e POSTGRES_DB=aura_dev -p "127.0.0.1:${pgPort}:5432" postgres:17-alpine | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Failed to start $pgName" }
        docker run -d --name $rmqName -p "127.0.0.1:${rmqPort}:5672" rabbitmq:4-management-alpine | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Failed to start $rmqName" }
        docker run -d --name $redisName -p "127.0.0.1:${redisPort}:6379" redis:7.4-alpine redis-server --requirepass $redisPass | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Failed to start $redisName" }
        docker run -d --name $azName -p "127.0.0.1:${azPort}:10000" mcr.microsoft.com/azure-storage/azurite:3.33.0 azurite-blob --blobHost 0.0.0.0 --skipApiVersionCheck | Out-Null
        if ($LASTEXITCODE -ne 0) { throw "Failed to start $azName" }

        $prevPref = $ErrorActionPreference
        $ErrorActionPreference = "Continue"
        try {
            for ($i = 0; $i -lt 45; $i++) {
                $null = docker exec $pgName pg_isready -U aura_dev -d aura_dev 2>&1
                $pgReady = $LASTEXITCODE -eq 0
                $null = docker exec $redisName redis-cli -a $redisPass ping 2>&1
                $redisReady = $LASTEXITCODE -eq 0
                # Probe TCP port before execing rabbitmq-diagnostics so we don't race .erlang.cookie creation.
                $rmqTcpOpen = $false
                try {
                    $tcp = New-Object System.Net.Sockets.TcpClient
                    $iar = $tcp.BeginConnect("127.0.0.1", $rmqPort, $null, $null)
                    if ($iar.AsyncWaitHandle.WaitOne(500, $false)) {
                        $tcp.EndConnect($iar)
                        $rmqTcpOpen = $true
                    }
                    $tcp.Close()
                } catch {}
                $rmqReady = $false
                if ($rmqTcpOpen) {
                    $rmqOut = docker exec --user rabbitmq $rmqName rabbitmq-diagnostics -q ping 2>&1
                    $rmqReady = $LASTEXITCODE -eq 0
                }
                if ($pgReady -and $rmqReady -and $redisReady) { break }
                if ($i % 5 -eq 0) { Write-Host "Waiting fixtures (attempt $i): pg=$pgReady rmq=$rmqReady redis=$redisReady" }
                Start-Sleep -Seconds 2
            }
        }
        finally {
            $ErrorActionPreference = $prevPref
        }
        if (-not ($pgReady -and $rmqReady -and $redisReady)) {
            $rmqLogs = (docker logs $rmqName --tail 25 2>&1) -join "`n"
            throw "Isolated Docker fixtures failed readiness checks (pg=$pgReady, rmq=$rmqReady, redis=$redisReady). RMQ logs:`n$rmqLogs"
        }
    }

    Invoke-Checked "Apply 43 PostgreSQL migrations (Pass 1 fresh + Pass 2 idempotent)" {
        $migrations = & (Join-Path $repoRoot "scripts/dev/Initialize-AuraDevDatabase.ps1") -PlanOnly
        $migLog = Join-Path $OutputDir "migrations.log"
        "" | Set-Content -Path $migLog -Encoding utf8
        foreach ($pass in 1, 2) {
            "=== Migration Pass $pass ===" | Add-Content -Path $migLog -Encoding utf8
            foreach ($m in $migrations) {
                $sqlPath = Join-Path $repoRoot $m
                Get-Content -LiteralPath $sqlPath -Raw -Encoding UTF8 |
                    docker exec -i $pgName psql -X -v ON_ERROR_STOP=1 -U aura_dev -d aura_dev 2>&1 |
                    Add-Content -Path $migLog -Encoding utf8
                if ($LASTEXITCODE -ne 0) { throw "Migration failed on pass ${pass}: $m" }
            }
        }
    }

    Invoke-Checked "Provision isolated RabbitMQ /aura-s3 topology" {
        foreach ($u in @('s3-publisher','s3-worker','s3-billing','s3-notification','s3-audit','s3-operator')) {
            docker exec $rmqName rabbitmqctl add_user $u guest | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "Failed to add RabbitMQ user $u" }
        }
        & (Join-Path $repoRoot "scripts/dev/Initialize-M1RabbitTopology.ps1") -Container $rmqName
        docker exec $rmqName rabbitmqctl set_permissions -p /aura-s3 guest '.*' '.*' '.*' | Out-Null
    }

    $env:AURA_TEST_ALLOW_DATABASE = "aura_dev"
    $env:AURA_TEST_POSTGRES = $pgConn
    $env:ADR005_TEST_POSTGRES = $pgConn
    $env:AURA_SCRUM345_TEST_CONNECTION_STRING = $pgConn
    $env:AURA_SCRUM370_TEST_CONNECTION_STRING = $pgConn
    $env:AURA_SCRUM402_TEST_CONNECTION_STRING = $pgConn
    $env:AURA_NOTIFICATION_TEST_CONNECTION = $pgConn
    $env:AURA_ADR005_PROFILE_TEST_CONNECTION = $pgConn
    $env:AURA_ANALYSIS_PERSISTENCE_TEST_CONNECTION = $pgConn
    $env:AURA_ANALYSIS_JOURNAL_TEST_CONNECTION = $pgConn
    $env:AURA_ANALYSIS_BATCH_TEST_CONNECTION = $pgConn
    $env:AURA_TEST_RABBITMQ_PASSWORD = $rmqPass
    $env:AURA_TEST_RABBITMQ_PORT = "$rmqPort"
    $env:AURA_TEST_AZURITE_CONNECTION = $azConn
    $env:AURA_M2_ARTIFACTS = Join-Path $OutputDir "m2-responses"
    $env:AURA_M1_ARTIFACTS = Join-Path $OutputDir "m1-responses"

    Invoke-Checked "dotnet build AURA.sln (Release)" {
        dotnet build (Join-Path $repoRoot "AURA.sln") --configuration Release 2>&1 |
            Tee-Object -FilePath (Join-Path $OutputDir "dotnet-build.log")
    }

    $trxRoot = Join-Path $OutputDir "trx"
    foreach ($suite in @(
        @{ name = "analysis"; proj = "src/services/AURA.Analysis.Api.Tests/AURA.Analysis.Api.Tests.csproj" },
        @{ name = "billing"; proj = "src/services/AURA.Billing.Api.Tests/AURA.Billing.Api.Tests.csproj" },
        @{ name = "worker"; proj = "tests/Aura.Worker.Analysis.Tests/Aura.Worker.Analysis.Tests.csproj" },
        @{ name = "m1"; proj = "tests/AURA.M1.RegressionTests/AURA.M1.RegressionTests.csproj" }
    )) {
        $suiteDir = Join-Path $trxRoot $suite.name
        Invoke-Checked "dotnet test $($suite.name)" {
            dotnet test (Join-Path $repoRoot $suite.proj) --configuration Release --no-build --logger trx --results-directory $suiteDir 2>&1 |
                Tee-Object -FilePath (Join-Path $OutputDir "$($suite.name)-tests.log")
        }
    }

    Invoke-Checked "Reject skipped or missing TRX tests" {
        python (Join-Path $repoRoot "scripts/release/create_candidate_manifest.py") --verify-trx $trxRoot
    }

    foreach ($check in @(
        @{ name = "profile-security"; args = @("tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj", "--", "--database") },
        @{ name = "profile-membership"; args = @("tests/AURA.Profile.ClinicMembershipChecks/AURA.Profile.ClinicMembershipChecks.csproj") },
        @{ name = "profile-auth"; args = @("tests/AURA.Profile.AuthorizationChecks/AURA.Profile.AuthorizationChecks.csproj") },
        @{ name = "profile-identity"; args = @("tests/AURA.Profile.IdentityChecks/AURA.Profile.IdentityChecks.csproj") },
        @{ name = "notification-inbox"; args = @("tests/AURA.Notification.InboxChecks/AURA.Notification.InboxChecks.csproj") },
        @{ name = "notification-crypto"; args = @("tests/AURA.Notification.CryptoChecks/AURA.Notification.CryptoChecks.csproj") },
        @{ name = "consultation-cross"; args = @("tests/AURA.Notification.ConsultationChecks/AURA.Notification.ConsultationChecks.csproj", "--", "--database") },
        @{ name = "service-auth"; args = @("tests/AURA.ServiceAuth.Checks/AURA.ServiceAuth.Checks.csproj") },
        @{ name = "journal-state"; args = @("tests/AURA.Analysis.JournalStateChecks/AURA.Analysis.JournalStateChecks.csproj") },
        @{ name = "campaign-checks"; args = @("tests/AURA.Analysis.CampaignChecks/AURA.Analysis.CampaignChecks.csproj") }
    )) {
        $proj = $check.args[0]
        $extra = if ($check.args.Length -gt 1) { $check.args[1..($check.args.Length - 1)] } else { @() }
        Invoke-Checked "dotnet run $($check.name)" {
            dotnet run --project (Join-Path $repoRoot $proj) --configuration Release --no-launch-profile @extra 2>&1 |
                Tee-Object -FilePath (Join-Path $OutputDir "$($check.name).log")
        }
    }

    Invoke-Checked "Contract, DevEnvironment & Gate verifiers" {
        python (Join-Path $repoRoot "scripts/validate_openapi.py") 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "contracts.log")
        if ($LASTEXITCODE -ne 0) { throw "validate_openapi failed" }
        node (Join-Path $repoRoot "tests/research/m4_compose_checks.cjs") 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "contracts.log") -Append
        if ($LASTEXITCODE -ne 0) { throw "m4_compose_checks failed" }
        node (Join-Path $repoRoot "scripts/validate_analysis_responses.cjs") --self-test 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "contracts.log") -Append
        if ($LASTEXITCODE -ne 0) { throw "validate_analysis_responses self-test failed" }
        node (Join-Path $repoRoot "scripts/validate_analysis_responses.cjs") (Join-Path $env:AURA_M2_ARTIFACTS "analysis-responses.json") 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "contracts.log") -Append
        if ($LASTEXITCODE -ne 0) { throw "validate_analysis_responses failed" }
        node (Join-Path $repoRoot "scripts/validate_billing_responses.cjs") $env:AURA_M1_ARTIFACTS 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "contracts.log") -Append
        if ($LASTEXITCODE -ne 0) { throw "validate_billing_responses failed" }
        python -m unittest discover -s (Join-Path $repoRoot "scripts/dev") -p "test_m1_harnesses.py"
        if ($LASTEXITCODE -ne 0) { throw "test_m1_harnesses failed" }
        python -m unittest discover -s (Join-Path $repoRoot "scripts/dev") -p "test_audit_registry.py"
        if ($LASTEXITCODE -ne 0) { throw "test_audit_registry failed" }
        python -m unittest discover -s (Join-Path $repoRoot "scripts/dev") -p "test_camera_flow.py"
        if ($LASTEXITCODE -ne 0) { throw "test_camera_flow failed" }
        & (Join-Path $repoRoot "tests/AURA.DevEnvironment.Checks/Run-Checks.ps1")
        if ($LASTEXITCODE -ne 0) { throw "DevEnvironment checks failed" }
        $composePlaceholderVars = @{
            AURA_SERVICE_AUTH_HOME = Join-Path $OutputDir "ci-placeholder-service-auth"
            IDENTITY_SERVICE_CLIENT_SECRET = "ci-placeholder-only"
            BILLING_SERVICE_CLIENT_SECRET = "ci-placeholder-only"
            PROFILE_SERVICE_CLIENT_SECRET = "ci-placeholder-only"
            ANALYSIS_SERVICE_CLIENT_SECRET = "ci-placeholder-only"
        }
        $savedComposeVars = @{}
        foreach ($k in $composePlaceholderVars.Keys) {
            $savedComposeVars[$k] = [Environment]::GetEnvironmentVariable($k, "Process")
            [Environment]::SetEnvironmentVariable($k, $composePlaceholderVars[$k], "Process")
        }
        try {
            docker compose --env-file (Join-Path $repoRoot ".env.example") -f (Join-Path $repoRoot "compose.yaml") config -q
            if ($LASTEXITCODE -ne 0) { throw "compose.yaml config failed" }
        }
        finally {
            foreach ($k in $composePlaceholderVars.Keys) {
                [Environment]::SetEnvironmentVariable($k, $savedComposeVars[$k], "Process")
            }
        }
        python (Join-Path $repoRoot "scripts/release/test_sprint7_entry_gate.py")
        if ($LASTEXITCODE -ne 0) { throw "test_sprint7_entry_gate failed" }
        python (Join-Path $repoRoot "scripts/release/verify_sprint7_entry_gate.py") --output (Join-Path $OutputDir "sprint7-entry-gate-report.json")
    }

    Invoke-Checked "AI Core container build + pytest + Fundus/OCT runtime checks" {
        docker build -t $aiImg (Join-Path $repoRoot "src/ai-core") 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "ai-build.log")
        if ($LASTEXITCODE -ne 0) { throw "AI Core docker build failed" }
        docker run --rm --user root -v "$($repoRoot):/repo:ro" $aiImg sh -c "pip install --no-cache-dir -r /repo/src/ai-core/requirements-dev.txt >/dev/null && mkdir -p /tmp/repo/src/services /tmp/repo/src/web/aura-web && cp -r /repo/src/ai-core /tmp/repo/src/ && cp -r /repo/src/services/AURA.Analysis.Api /tmp/repo/src/services/ && cp -r /repo/src/web/aura-web/src /tmp/repo/src/web/aura-web/ && cp -r /repo/docs /repo/contracts /repo/scripts /repo/data-assets /repo/compose.yaml /tmp/repo/ && cd /tmp/repo/src/ai-core && unset AURA_RUNTIME_STATE_PATH && PYTHONPATH=/tmp/repo/src/ai-core python -m pytest tests -q" 2>&1 |
            Tee-Object -FilePath (Join-Path $OutputDir "ai-tests.log")
        if ($LASTEXITCODE -ne 0) { throw "AI Core pytest failed" }

        $aiSmokeName = "$prefix-ai-smoke"
        try {
            docker run -d --name $aiSmokeName -e AURA_AI_ENGINE=mock -e AURA_ALLOW_MOCK=true -e AURA_RUNTIME_MODE=TEST -p "127.0.0.1::8000" $aiImg | Out-Null
            if ($LASTEXITCODE -ne 0) { throw "Failed to start AI Core smoke container" }
            $aiPortBinding = (docker port $aiSmokeName 8000/tcp | Select-Object -First 1).Trim()
            $aiPort = ($aiPortBinding -split ':')[-1]
            $aiHealthy = $false
            for ($k = 0; $k -lt 20; $k++) {
                try {
                    $h = Invoke-RestMethod -Uri "http://127.0.0.1:${aiPort}/health" -TimeoutSec 3
                    if ($h.status -eq "ok") { $aiHealthy = $true; break }
                } catch {}
                Start-Sleep -Seconds 1
            }
            if (-not $aiHealthy) { throw "AI Core smoke container did not become healthy" }

            $aiSmokePy = @"
import base64, json, struct, urllib.error, urllib.request, zlib
def chunk(kind, data):
    return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data) & 0xffffffff)
png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", 1, 1, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(b"\x00\x00\x80\x00")) + chunk(b"IEND", b"")
def post(mod):
    req = urllib.request.Request("http://127.0.0.1:${aiPort}/api/v1/analyze",
        data=json.dumps({"request_id": f"w7qa-{mod}", "modality": mod, "image_base64": base64.b64encode(png).decode(), "include_mask": False, "include_overlay": False}).encode(),
        headers={"Content-Type": "application/json"}, method="POST")
    return urllib.request.urlopen(req, timeout=20)
with post("FUNDUS") as resp:
    res = json.load(resp)
assert res["status"] == "SUCCESS" and res["is_mock"] is True, res
try:
    with post("OCT"):
        raise AssertionError("OCT must be rejected with HTTP 422")
except urllib.error.HTTPError as err:
    assert err.code == 422, err.code
print("PASS: AI Core Fundus SUCCESS & OCT HTTP 422 rejection verified.")
"@
            $aiSmokePy | python - 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "ai-validation.log")
            if ($LASTEXITCODE -ne 0) { throw "AI Core Fundus/OCT smoke failed" }
        }
        finally {
            $prevPref2 = $ErrorActionPreference
            $ErrorActionPreference = "Continue"
            docker rm -f $aiSmokeName 2>$null | Out-Null
            $ErrorActionPreference = $prevPref2
        }
    }

    $webDir = Join-Path $repoRoot "src/web/aura-web"
    Invoke-Checked "Frontend lint, Vitest, build & Playwright (m5-mock + w7-m6-04)" {
        Push-Location $webDir
        try {
            npm run lint 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "frontend.log")
            if ($LASTEXITCODE -ne 0) { throw "npm run lint failed" }
            npx vitest run --maxWorkers=2 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "frontend.log") -Append
            if ($LASTEXITCODE -ne 0) { throw "vitest failed" }
            npm run build 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "frontend.log") -Append
            if ($LASTEXITCODE -ne 0) { throw "npm run build failed" }
            npx playwright test --config playwright.m5-mock.config.ts 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "e2e.log")
            if ($LASTEXITCODE -ne 0) { throw "playwright m5-mock failed" }
            npx playwright test --config playwright.w7-m6-04.config.ts 2>&1 | Tee-Object -FilePath (Join-Path $OutputDir "e2e.log") -Append
            if ($LASTEXITCODE -ne 0) { throw "playwright w7-m6-04 failed" }
        }
        finally {
            Pop-Location
        }
    }

    Invoke-Checked "Generate candidate manifest" {
        python (Join-Path $repoRoot "scripts/release/create_candidate_manifest.py") `
            --mode TEST --output (Join-Path $OutputDir "candidate-$gitSha.json") `
            --image "postgres=postgres:17-alpine" `
            --image "ai-core=$aiImg" `
            --evidence-run-id "local-w7-m6-04-$gitSha" `
            --trx "analysis-tests=$(Join-Path $trxRoot 'analysis')" `
            --trx "billing-tests=$(Join-Path $trxRoot 'billing')" `
            --trx "worker-tests=$(Join-Path $trxRoot 'worker')" `
            --check "dotnet-build=PASS" --evidence "dotnet-build=$(Join-Path $OutputDir 'dotnet-build.log')" `
            --check "migrations-fresh=PASS" --evidence "migrations-fresh=$(Join-Path $OutputDir 'migrations.log')" `
            --check "migrations-upgrade=PASS" --evidence "migrations-upgrade=$(Join-Path $OutputDir 'migrations.log')" `
            --check "contract-tests=PASS" --evidence "contract-tests=$(Join-Path $OutputDir 'contracts.log')" `
            --check "profile-security=PASS" --evidence "profile-security=$(Join-Path $OutputDir 'profile-security.log')" `
            --check "notification-tests=PASS" --evidence "notification-tests=$(Join-Path $OutputDir 'notification-inbox.log')" `
            --check "frontend-tests=PASS" --evidence "frontend-tests=$(Join-Path $OutputDir 'frontend.log')" `
            --check "ai-tests=PASS" --evidence "ai-tests=$(Join-Path $OutputDir 'ai-tests.log')" `
            --check "end-to-end=PASS" --evidence "end-to-end=$(Join-Path $OutputDir 'e2e.log')" `
            --check "ai-validation=PASS" --evidence "ai-validation=$(Join-Path $OutputDir 'ai-validation.log')"
    }

    Write-Host "`nALL W7-M6-04 CHECKS PASSED FOR SHA $gitSha (tree $treeSha)" -ForegroundColor Green
}
finally {
    if (-not $KeepFixtures) {
        $ErrorActionPreference = "Continue"
        docker rm -f $pgName $rmqName $redisName $azName 2>$null | Out-Null
        docker rmi -f $aiImg 2>$null | Out-Null
    }
}
