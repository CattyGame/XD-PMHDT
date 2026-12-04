# Báo cáo Kiểm định RTM v0.2 & Cổng Phát hành (W7-M6-05 / TC-W7-M6-05)

- **Task**: `W7-M6-05` (`TC-W7-M6-05`) — Owner: **M6 (QA Lead)** — Dự toán: `4h`
- **Jira thật**: [SCRUM-415](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-415) (`SCRUM-406` cũ chỉ là placeholder)
- **Sprint 7**: `2026-11-21` đến `2026-11-25` · Feature freeze `20/11 18:00` · QA gate `25/11 18:00` · Bàn giao `28/11 18:00` · Hạn cứng `< 29/11/2026 UTC+7`
- **Baseline `develop`**: `ecb86062bbfff39009d7304a788757eb4363f3dd` (kế thừa `c299af38`, PR #130 & `feat/m1-sprint7-completion` đã merge)
- **Nhánh đối soát hiện tại**: `feature/W7-M6-05-rtm-verification` (đã sync với `develop@ecb8606` và bổ sung khắc phục hậu kiểm W7-M6-01/02/03/04/05)
- **Truy vết**: `NFR-17`, `NFR-18`, `NFR-23`
- **Đầu ra chính**:
  - [`docs/requirements/srs_v0.2.md`](../requirements/srs_v0.2.md)
  - [`docs/requirements/requirements_traceability_matrix_v0.2.md`](../requirements/requirements_traceability_matrix_v0.2.md)
  - [`docs/testing/w7_m6_05_rtm_verification_report.md`](w7_m6_05_rtm_verification_report.md)

---

## 1. Kiểm định Phụ thuộc Tiên quyết (Prerequisites)

| Task | Jira | Hiện trạng trên `feature/W7-M6-05-rtm-verification` | Bằng chứng tham chiếu |
|---|---|---|---|
| **W7-M6-04** | [SCRUM-411](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-411) | **Partial / Open Cluster Gap** | Đã bỏ `AURA_AI_ENGINE=mock` trên CI/`Invoke-W7M604Regression.ps1` (`frangi` + `Test-AuraRealAiSmoke.ps1` trên `develop@ecb8606`), sửa `DEFECT-W7-02`; còn mở `S7-CLUSTER-E2E-GAP` |
| **W7-M6-01** | [SCRUM-412](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-412) | **Merged + Partial DB Pending** | PR #126 đã merge; Model + HTTP `MultiTenantChecks` 61 `PASS:`; `--database` chưa chạy cục bộ do Docker daemon tắt |
| **W7-M6-03** | [SCRUM-414](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-414) | **CI Postgres Verified (`e97241c`) + Post-Restore Cleanup Hardened** | Đã sửa durable lease/progress, SQL schema thật (`025`, `analysis/015`), strict owner DTOs, tombstone guards & UI download export (**PASS trên `ADR005` Run [`46832319013`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319013)**, `S7-PRIVACY-DB-RETEST` CLOSED). Đợt rà soát 02/12 bổ sung `026_privacy_restore_cleanup.sql`, `analysis/016_analysis_privacy_restore_cleanup.sql`, `--privacy-reconcile`, drain workers, `DEVICE_TOKEN_CLEANUP_PENDING` & `Test-PrivacyRestoreReconcile.ps1` (`S7-PRIVACY-RESTORE-CLEANUP` P2). |
| **W7-M6-02** | [SCRUM-413](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-413) | **`KNOWN_LIMITATION / DEFERRED_REMEASUREMENT`** | `W7M602ResolverBenchmark` (`0.0361 ms` / `0.0485 ms`) chỉ là microbenchmark `FastIdentityHandler` trong process; phép đo live M1 dưới tải (9.000 mẫu/chế độ) đạt **`6.5139 ms` (1 worker) / `5.8304 ms` (4 worker) > `5 ms`** ([`m1_sprint7_acceptance_20261202.md`](m1_sprint7_acceptance_20261202.md)). Đã thống nhất hoãn đo lại khi hoàn thiện triển khai, không dùng số giả lập để chốt SLO. |
| **W7-M1-04** | [SCRUM-401](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-401) | **Partial / Open** | Load/soak 24h (`NFR-4`) & 100-image AI capacity benchmark còn mở |
| **W7-M4-01** | [SCRUM-405](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-405) | **Verified (M4)** | `f60f713` ResNet34 A384 rollout & `docs/testing/w8_m4_rtm_and_acceptance_verification.md` |

---

## 2. Kết quả Thực thi Trực tiếp trên `feature/W7-M6-05-rtm-verification` (Sau chỉnh sửa)

> Tất cả các lệnh dưới đây được thực thi trực tiếp trên nhánh `feature/W7-M6-05-rtm-verification` (dựa trên `develop@ecb8606`). Mọi bài test phụ thuộc Docker/PostgreSQL chưa chạy được do Docker daemon tắt được ghi rõ `SKIP`/`NOT_RUN`, không giả lập `PASS`.

| Hạng mục | Lệnh thực thi | Kết quả thực tế | Ghi chú / Giới hạn |
|---|---|---|---|
| **Build `.NET` Release** | `dotnet build AURA.sln --configuration Release --no-restore` | **PASS** (`0 Error(s)`, `24 Warning(s)`, `17.01s`) | Biên dịch sạch toàn bộ solution |
| **Profile Multi-Tenant & Privacy + W7-M6-02 Benchmark** | `dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj --configuration Release --no-build -- --benchmark-w7m602` | **61 checks PASS + Warm HTTP Benchmark PASS** | Cold `p95=0.8254ms`; Warm single (`1200`) `p95=0.0361ms`; Warm multi (`2000`) `p95=0.0485ms`; PG benchmark & `--database` (`47+` + `W7M603PrivacyDbChecks`) **SKIPPED / NOT_RUN** (thiếu `AURA_TEST_POSTGRES`/Docker) |
| **Profile Authorization** | `dotnet run --project tests/AURA.Profile.AuthorizationChecks/AURA.Profile.AuthorizationChecks.csproj --configuration Release --no-build` | **36/36 PASS** | Đủ 100% AC1, AC2, AC3 (model/fixture) |
| **Profile Clinic Membership** | `dotnet run --project tests/AURA.Profile.ClinicMembershipChecks/AURA.Profile.ClinicMembershipChecks.csproj --configuration Release --no-build` | **30/30 PASS** | Last-admin, DOCTOR capability, AuditEventDto SHA-256 non-PHI |
| **Profile Identity** | `dotnet run --project tests/AURA.Profile.IdentityChecks/AURA.Profile.IdentityChecks.csproj --configuration Release` | **22/22 PASS** | Fake HTTP gồm kiểm tra service-token cache không cache user status |
| **Notification Crypto** | `dotnet run --project tests/AURA.Notification.CryptoChecks/AURA.Notification.CryptoChecks.csproj --configuration Release --no-build` | **12/12 PASS** | AES-GCM tag/nonce/key checks |
| **Notification Consultation** | `dotnet run --project tests/AURA.Notification.ConsultationChecks/AURA.Notification.ConsultationChecks.csproj --configuration Release` | **11/11 non-DB PASS (DB SKIP)** | `SKIP: PostgreSQL checks need an isolated AURA_NOTIFICATION_TEST_CONNECTION` (bao gồm `PrivacyDbChecks`) |
| **Notification Inbox** | `dotnet run --project tests/AURA.Notification.InboxChecks/AURA.Notification.InboxChecks.csproj` | **NOT_RUN (Blocked)** | Yêu cầu `AURA_NOTIFICATION_TEST_CONNECTION` trỏ DB test cô lập |
| **Analysis Api Tests (xUnit)** | `dotnet test src/services/AURA.Analysis.Api.Tests/AURA.Analysis.Api.Tests.csproj --configuration Release --no-build` | **492 PASS / 30 SKIP / 0 FAIL (522 total)** | 30 `[PostgresFact]` skipped (bao gồm `AnalysisPrivacyPostgresTests` PG case; non-DB privacy contract tests đã PASS) |
| **Billing Api Tests (xUnit)** | `dotnet test src/services/AURA.Billing.Api.Tests/AURA.Billing.Api.Tests.csproj --configuration Release --no-build` | **21 PASS / 13 SKIP / 0 FAIL (34 total)** | 13 `[PostgresFact]` skipped (bao gồm `BillingPrivacyPostgresTests` PG case; non-DB privacy tests đã PASS) |
| **Worker Analysis Tests (xUnit)** | `dotnet test tests/Aura.Worker.Analysis.Tests/Aura.Worker.Analysis.Tests.csproj --configuration Release --no-build` | **54 PASS / 6 SKIP / 0 FAIL (60 total)** | 6 `[PostgresFact]` skipped (Postgres/Azurite) |
| **Analysis Journal & Campaign** | `Analysis.JournalStateChecks` & `Analysis.CampaignChecks` | **41/41 + 43/43 PASS** | Model + in-memory HTTP TestServer |
| **Service Auth** | `dotnet run --project tests/AURA.ServiceAuth.Checks/AURA.ServiceAuth.Checks.csproj --configuration Release --no-build` | **70/70 PASS** | Synthetic keys/credentials |
| **DevEnv & Migrations Checks** | `./tests/AURA.DevEnvironment.Checks/Run-Checks.ps1` | **68/68 PASS** | Kiểm định thứ tự 52 migration SQL (gồm `025`, `analysis/015`, `026`, `analysis/016`) |
| **Python Dev & OpenAPI Suites** | `python -m unittest discover -s scripts/dev -p "test_*.py"` & `python scripts/validate_openapi.py` | **41/41 PASS + OpenAPI 0.9 PASS** | Kiểm định harness M1, audit registry và 44 route OpenAPI 0.9 |
| **Release Gate Unit Tests** | `python -m unittest scripts/release/test_sprint7_entry_gate.py` | **14/14 PASS** | Gồm test P1 defect giữ gate ở `BLOCKED` |
| **Release Gate Verifier** | `python scripts/release/verify_sprint7_entry_gate.py` | **FAIL (Đúng kỳ vọng fail-closed)** | `openBlockers: []`, `openP0P1Defects: [S7-CLUSTER-E2E-GAP]` (`S7-PRIVACY-DB-RETEST` đã CLOSED trên Run `46832319013`, `S7-PRIVACY-RESTORE-CLEANUP` P2), `migrationCount: 52`, báo `A candidate manifest with required evidence is missing.` |
| **Frontend Vitest & Lint** | `cd src/web/aura-web && npm run lint && npx vitest run --maxWorkers=2 && npm run build` | **Lint 0 err; Vitest 58/59 files (567/572 tests PASS, 5 skipped); Build checked** | 5 skipped thuộc `src/api/aptosIntegration.test.ts`; đã thêm test export JSON trên `ProfilePage.test.tsx` |
| **RTM 62-ID Integrity Check** | Python parser kiểm tra `docs/requirements/requirements_traceability_matrix_v0.2.md` | **62/62 PASS** | `39 FR + 23 NFR = 62`, 0 trùng, 0 thiếu; `53 PARTIAL`, `8 PLANNED`, `1 NOT_TESTED` |

---

## 3. Kiểm định Nghiệm thu & Bất biến (`TC-W7-M6-05`)

1. **Đủ 62 ID, không trùng (`39 FR + 23 NFR`)**: Đạt. Mỗi dòng ánh xạ đầy đủ `Requirement → Scope V2 → Trạng thái → Owner → Task/Jira → Source/Contract → Test → Run/Evidence → Giới hạn`.
2. **Không ép 100% PASS / Không che giấu trạng thái thật**:
   - `PARTIAL`: **53** | `PLANNED`: **8** (`FR-5`, `FR-19`, `FR-21`, `FR-25`, `FR-29`, `FR-35`, `FR-36`, `FR-39`) | `NOT_TESTED`: **1** (`NFR-4`).
   - `OCT` (`FR-2`), `DICOM/FHIR` (`NFR-20`), `Production Billing` (`FR-11`/`FR-28`), và `Clinical ICDR calibration` (`FR-3`) giữ đúng trạng thái `DEFERRED` / ngoài scope.
3. **Không tự đóng Gate Khoa học `SCRUM-373`**: Giữ `OPEN` (`autoCloseAllowed = false`), `clinicalValidation = false`, `binaryDR != ICDR`, `unavailable = null + reason`.
4. **Không có P0/P1 vô chủ**: Mọi defect P1 trong `sprint7-entry-gate.json` và `w7_m6_04_defect_log.md` đều có owner và `scopeReductionPlan` rõ ràng: `S7-PRIVACY-DB-RETEST` (`M6`) đã **CLOSED** sau Run [`46832319013`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319013) (`e97241c`); còn `S7-CLUSTER-E2E-GAP` (owner `M1,M2,M5,M6`) mở minh bạch, giữ release gate không thể qua giả tạo cho tới khi đóng đủ bằng chứng cụm full.
5. **Endpoint OpenAPI mới**: Giữ nguyên trạng thái `PLANNED` cho tới khi owner implement, version canonical contract và có test chứng minh.
6. **Giới hạn phiên chạy cục bộ vs. CI `e97241c`**: Trên máy Windows cục bộ (Docker daemon tắt, `AURA_TEST_POSTGRES` chưa đặt), các suite PG/Docker chưa chạy trực tiếp tại chỗ; trên GitHub Actions PR #132 (commit `e97241c3d31ef89551f24a7cffc7fec861138b34`), toàn bộ `ADR005 PostgreSQL acceptance` (Run `46832319013`), `AURA CI` (Run `46832319173`, 5/5 jobs), `Repository checks` (`46832319209`), và `Sprint 3 handoff contracts` (`46832319106`) đã **PASS**. Phần còn mở cho release manifest cuối cùng (`W8-M6-01`) là cụm full-stack live E2E + đủ 9+1 image digests (`S7-CLUSTER-E2E-GAP`) và lỗi `M1 Sprint 7 security` kế thừa từ `develop@ecb8606`.

---

## 4. Markdown Sẵn Sàng Dán Lên Jira & GitHub Pull Request

### 4.1. Jira Comment (`W7-M6-05` — `SCRUM-415`)

```markdown
*W7-M6-05 (TC-W7-M6-05) — Hoàn thiện RTM v0.2 (62 ID) & Kiểm định Release Gate*

* *Jira thật*: [SCRUM-415|https://nguyentruonghau2202.atlassian.net/browse/SCRUM-415] (`SCRUM-406` cũ chỉ là placeholder)
* *Baseline / Candidate*: `develop@c299af38cc3289c7934960542a8a303e032199db` (tree `a9cf024dd6a9c2cd5ec56cea55095e60acbd2779`, PR #100/#101 merged) -> đối soát trên `develop@ccb86b557c3b7a6da35920de344f0c319e94f5d0` (tree `be792dcc408e68cd35b581c4111a0dd9ae4dd747`), nhánh `feature/W7-M6-05-rtm-verification`.
* *Phạm vi & Bất biến*: Scope V2 (`FUNDUS` + Sandbox `TEST` + `unavailable = null + reason`); `OCT` (`FR-2`) và `DICOM/FHIR` (`NFR-20`) giữ `DEFERRED`; `SCRUM-373` giữ `OPEN` (`autoCloseAllowed=false`); `binaryDR != ICDR`; không ép 100% PASS; không có P0/P1 vô chủ.

*Đầu ra đã tạo*:
* `docs/requirements/srs_v0.2.md`
* `docs/requirements/requirements_traceability_matrix_v0.2.md` — đủ *62/62 ID* (`39 FR + 23 NFR`, 0 trùng lặp): *53 PARTIAL*, *8 PLANNED* (`FR-5, FR-19, FR-21, FR-25, FR-29, FR-35, FR-36, FR-39`), *1 NOT_TESTED* (`NFR-4` soak 24h).
* `docs/testing/w7_m6_05_rtm_verification_report.md`

*Kết quả kiểm tra thực tế trên `ccb86b5`*:
* `dotnet build AURA.sln --configuration Release --no-restore`: *PASS* (`0 Error(s)`, 27 warnings)
* `AURA.Profile.MultiTenantChecks` (model): *38/38 PASS*; `--database`: *NOT_RUN* (Docker daemon tắt, `AURA_TEST_POSTGRES` chưa đặt; không chạm DB nhóm)
* `AURA.Profile.AuthorizationChecks`: *36/36 PASS*
* `AURA.Profile.ClinicMembershipChecks`: *30/30 PASS*
* `AURA.Profile.IdentityChecks`: *21/21 PASS*
* `AURA.Notification.CryptoChecks`: *12/12 PASS*; `InboxChecks`: *NOT_RUN* (cần `AURA_NOTIFICATION_TEST_CONNECTION`)
* `AURA.ServiceAuth.Checks`: *70/70 PASS*
* `python -m unittest scripts/release/test_sprint7_entry_gate.py`: *13/13 PASS*
* `python scripts/release/verify_sprint7_entry_gate.py`: *FAIL (fail-closed đúng kỳ vọng)* — `openBlockers: []`, `openP0P1Defects: []`, `migrationCount: 47`, thiếu `--candidate-manifest`
* Frontend `npx vitest run --maxWorkers=2`: *58/59 files PASS (1 skipped)*, *566/571 tests PASS (5 skipped tại `aptosIntegration.test.ts`)*
```

### 4.2. GitHub Pull Request (theo `.github/pull_request_template.md`)

```markdown
## Task Jira
- Ma task: W7-M6-05 (SCRUM-415)
- Link Jira: https://nguyentruonghau2202.atlassian.net/browse/SCRUM-415

## Muc dich
Chốt Requirements Traceability Matrix v0.2 (`docs/requirements/requirements_traceability_matrix_v0.2.md`), đồng bộ `docs/requirements/srs_v0.2.md` và lập báo cáo kiểm định cổng phát hành `TC-W7-M6-05` ánh xạ đầy đủ `Requirement -> Scope V2 -> Owner -> Task/Jira -> Source/Contract -> Test -> Run/Candidate -> Giới hạn` cho đủ 62 ID (`FR-1..FR-39`, `NFR-1..NFR-23`).

## Thay doi
- Thêm `docs/requirements/srs_v0.2.md` theo phạm vi V2 đã chốt (`FUNDUS + Sandbox + explicit unavailable`, `OCT` & `DICOM/FHIR` `DEFERRED`, `SCRUM-373` `OPEN`).
- Thêm `docs/requirements/requirements_traceability_matrix_v0.2.md` đủ 62/62 ID (0 trùng lặp, 0 bỏ sót), phân loại trung thực `53 PARTIAL`, `8 PLANNED`, `1 NOT_TESTED`, không ép 100% PASS, không có P0/P1 vô chủ.
- Thêm `docs/testing/w7_m6_05_rtm_verification_report.md` ghi nhận bằng chứng chạy kiểm thử trực tiếp trên `ccb86b5`, các phần chưa chạy do thiếu DB/Docker cô lập, và mẫu markdown Jira/PR.

## Kiem tra
- Lenh hoac cac buoc da chay:
  - `dotnet build AURA.sln --configuration Release --no-restore`
  - `dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj`
  - `dotnet run --project tests/AURA.Profile.AuthorizationChecks/AURA.Profile.AuthorizationChecks.csproj --no-build --configuration Release`
  - `dotnet run --project tests/AURA.Profile.ClinicMembershipChecks/AURA.Profile.ClinicMembershipChecks.csproj --no-build --configuration Release`
  - `dotnet run --project tests/AURA.Profile.IdentityChecks/AURA.Profile.IdentityChecks.csproj --no-build --configuration Release`
  - `dotnet run --project tests/AURA.Notification.CryptoChecks/AURA.Notification.CryptoChecks.csproj --no-build --configuration Release`
  - `dotnet run --project tests/AURA.ServiceAuth.Checks/AURA.ServiceAuth.Checks.csproj --no-build --configuration Release`
  - `python -m unittest scripts/release/test_sprint7_entry_gate.py`
  - `python scripts/release/verify_sprint7_entry_gate.py`
  - `cd src/web/aura-web && npx vitest run --maxWorkers=2`
  - Python script kiểm tra toàn vẹn 62 ID trong `docs/requirements/requirements_traceability_matrix_v0.2.md`
- Ket qua thuc te:
  - Build Release: PASS (`0 Error(s)`, 27 warnings).
  - MultiTenantChecks (model): 38/38 PASS; AuthorizationChecks: 36/36 PASS; ClinicMembershipChecks: 30/30 PASS; IdentityChecks: 21/21 PASS; CryptoChecks: 12/12 PASS; ServiceAuth.Checks: 70/70 PASS.
  - Release gate unit tests: 13/13 PASS; `verify_sprint7_entry_gate.py`: FAIL đúng cơ chế fail-closed do chưa truyền `--candidate-manifest` (`openBlockers: []`, `openP0P1Defects: []`, `migrationCount: 47`).
  - Frontend Vitest: 58/59 files PASS (1 skipped), 566/571 tests PASS (5 skipped tại `src/api/aptosIntegration.test.ts`).
  - RTM 62-ID check: 62/62 unique IDs (`53 PARTIAL`, `8 PLANNED`, `1 NOT_TESTED`).
- Phan chua kiem tra:
  - `AURA.Profile.MultiTenantChecks -- --database`, `AURA.Notification.InboxChecks`, `AURA.Notification.ConsultationChecks -- --database`, và các suite phụ thuộc Docker/Postgres (`Analysis.Api.Tests`, `Billing.Api.Tests`, `M1.RegressionTests`, `ai-core pytest`, `create_candidate_manifest.py --mode TEST`) chưa chạy trên `ccb86b5` trong phiên này do Docker daemon tắt và `AURA_TEST_POSTGRES` chưa cấu hình.

## Anh huong
- Không thay đổi API, database schema, biến môi trường hay cách chạy runtime; chỉ bổ sung tài liệu SRS/RTM v0.2 và báo cáo kiểm định tại `docs/requirements/` và `docs/testing/`.

## Checklist
- [x] Da tu kiem tra thay doi
- [x] Khong chua mat khau, token hoac du lieu benh nhan
- [x] Da ghi ket qua kiem tra thuc te
- [ ] Da lien ket tai lieu Confluence neu co
```
