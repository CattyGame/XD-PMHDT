# Báo cáo Kiểm thử E2E & Hồi quy 4 Vai trò trên Một SHA (W7-M6-04 / TC-W7-M6-04)

- **Task**: `W7-M6-04` (`TC-W7-M6-04`) — Owner: **M6** (QA Lead)
- **Jira**: `<JIRA_KEY>` (lưu ý: `SCRUM-404` trong kế hoạch cũ chỉ là placeholder; thay bằng key thật của issue khi comment)
- **Phụ thuộc tiên quyết**: `W6-M6-03` ([SCRUM-397](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-397))
- **Candidate Code SHA**: `32988b533a6476bafe625377968f777722e3c68a` (`dirty: false`)
- **Candidate Tree SHA**: `7222c317e98b11558721e2b66441df37505e7f7f`
- **Baseline `develop`**: `c3d32ee` (`Merge pull request #118` sau baseline `c299af38cc3289c7934960542a8a303e032199db` / tree `a9cf024dd6a9c2cd5ec56cea55095e60acbd2779`, PR #100/#101 đã merge)
- **Phạm vi**: Kế hoạch môn học (`not clinical/production acceptance`); `Scope V2: FUNDUS + Sandbox + explicit unavailable`; `SCRUM-373` giữ `OPEN` (`autoCloseAllowed: false`); `OCT` giữ `DEFERRED`.

> **Cập nhật đối soát 02/12/2026 (`develop@2b16db3`, tách `COMPONENT / MOCK` vs `CI_VERIFIED` vs `LIVE_PENDING`)**:
> - Các số liệu bảng Mục 2 bên dưới thuộc snapshot lịch sử `32988b5` (`43` SQL migrations khi đó; `Invoke-W7M604Regression.ps1` và `.github/workflows/ci.yml` đã gỡ hoàn toàn `AURA_AI_ENGINE=mock` từ `0098480` và chạy `frangi` thật qua `Test-AuraRealAiSmoke.ps1`, đạt `CI_VERIFIED` ở GH Actions `AURA CI` Run [`46832319173`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319173)).
> - Suite `w7-m6-04-four-role-regression.mock.e2e.ts` là bằng chứng **`COMPONENT / MOCK`** (`SYNTHETIC FIXTURE` trên `dist/`), không thay thế live full-cluster.
> - Hạng mục **`LIVE_PENDING` (`S7-CLUSTER-E2E-GAP`, P1 OPEN)**: chưa có một candidate manifest đủ 9+1 image digests chạy live Web/Firebase/Gateway/API/PG/RabbitMQ/AI/private storage cùng lúc (xem [`w7_m6_04_defect_log.md`](w7_m6_04_defect_log.md)).

---

## 1. Thành phần Bổ sung cho `TC-W7-M6-04`

1. **`src/web/aura-web/e2e/w7-m6-04-four-role-regression.mock.e2e.ts`** & **`src/web/aura-web/playwright.w7-m6-04.config.ts`**:
   - Bộ Playwright E2E tổng hợp 4 vai trò (`PATIENT`, `DOCTOR`, `CLINIC_ADMIN`, `SYSTEM_ADMIN`) chạy trên production build (`dist/` qua Vite preview), gắn nhãn rõ **`SYNTHETIC FIXTURE`**.
   - Kiểm soát **positive trước negative**, ràng buộc đúng resource & tenant:
     - **PATIENT**: `measured` AVR (`0.68`, CRAE `136`, CRVE `200`), `binaryDR != ICDR`, ảnh Blob riêng tư, tải PDF (`aura-{reportId}.pdf`), Inbox `CONSULTATION_MESSAGE` -> deep-link `/consultations/{id}`, gửi chat lỗi -> retry cùng `clientMessageId` (replay dedup = 1), offline/F5 recovery, chặn `/admin` (`403`) và xóa PHI khi bị revoke (`403`).
     - **DOCTOR**: `unavailable + LOW_QUALITY` (`avr: null`, `riskAvailable: false`, không hiển thị `AVR: 0`), review `201`, phục hồi `UNKNOWN` (giữ nguyên bản nháp), xung đột `409 Conflict` (không ghi đè), thu hồi `403` (xóa chi tiết & ảnh), chặn cross-clinic (`403`).
     - **CLINIC_ADMIN**: thành viên phòng khám, bulk upload loại tệp hỏng (`NFR-5`) + rớt `PUT` phục hồi qua retry/inventory, thanh toán Clinic Sandbox (`TEST`) gặp `UNKNOWN` -> khóa nút gửi lặp -> phục hồi `GET` -> thành công và giữ số dư sau `F5`, chặn cross-clinic (`403`).
     - **SYSTEM_ADMIN**: duyệt & tạm ngưng clinic (`FR-38`), khóa tài khoản, audit log không PHI (`resourceIdHash` SHA-256), `409 Version Conflict`, chặn `ERR_SELF_LOCKOUT`.
2. **`scripts/dev/Invoke-W7M604Regression.ps1`**:
   - Script điều phối hồi quy một SHA fail-closed trên cụm Docker cô lập (`postgres:17-alpine` cổng `55432`, `rabbitmq:4-management-alpine` cổng `56739`, `redis:7.4-alpine` cổng `56379`, `azurite:3.33.0` cổng `10039`, `ai-core` build từ candidate tree) — tuyệt đối không đụng DB làm việc tại `5432`.
   - Xuất `candidate-<sha>.json` qua `scripts/release/create_candidate_manifest.py` và chặn bất kỳ skipped/failed TRX test nào qua `--verify-trx`.
3. **`.github/workflows/ci.yml`**: Gắn chạy `playwright.w7-m6-04.config.ts` vào job `m5-browser`.

---

## 2. Kết quả Thực thi trên Một Candidate SHA (`32988b533a6476bafe625377968f777722e3c68a`)

> Tất cả lệnh bên dưới đều chạy cùng trên SHA `32988b533a6476bafe625377968f777722e3c68a` (`tree: 7222c317e98b11558721e2b66441df37505e7f7f`, `dirty: false`) bằng cụm Docker cô lập.

| Hạng mục | Thực thi / Môi trường | Kết quả | Chi tiết quan sát |
|---|---|---|---|
| Migrations (43 SQL) | `Initialize-AuraDevDatabase.ps1 -PlanOnly` trên `postgres:17-alpine` (`55432`) | **PASS** | Pass 1 fresh + Pass 2 idempotent (43/43 files) |
| RabbitMQ Topology | `Initialize-M1RabbitTopology.ps1` (`/aura-s3`) | **PASS** | 6 service users + exchanges/queues/DLQ |
| Build `.NET` | `dotnet build AURA.sln --configuration Release` | **PASS** | 0 errors |
| Analysis Tests (TRX) | `AURA.Analysis.Api.Tests` (`AURA_SCRUM345_TEST_CONNECTION_STRING`) | **487/487 PASS** | Failed: 0, Skipped: 0 (`--verify-trx` PASS) |
| Billing Tests (TRX) | `AURA.Billing.Api.Tests` (`AURA_SCRUM370_TEST_CONNECTION_STRING`) | **31/31 PASS** | Failed: 0, Skipped: 0 (`--verify-trx` PASS) |
| Worker Tests (TRX) | `Aura.Worker.Analysis.Tests` | **37/37 PASS** | Failed: 0, Skipped: 0 (`--verify-trx` PASS) |
| M1 Regression (TRX) | `AURA.M1.RegressionTests` (PG17 + RabbitMQ 4 + Azurite) | **48/48 PASS** | Failed: 0, Skipped: 0 (`--verify-trx` PASS) |
| Profile Multi-Tenant | `AURA.Profile.MultiTenantChecks -- --database` (`aura_profile_app`) | **PASS** | 38/38 model + 47/47 DB + 21/21 HTTP PASS |
| Profile Auth/Member/ID | `ClinicMembershipChecks` (30), `AuthorizationChecks` (36), `IdentityChecks` (21) | **87/87 PASS** | 0 failed |
| Notification Inbox/Crypto | `InboxChecks` (27/27) + `CryptoChecks` (12/12) | **39/39 PASS** | Account isolation, dedup, AES-GCM tag checks |
| Consultation Cross/Revoke | `AURA.Notification.ConsultationChecks -- --database` | **17/17 PASS** | 0 skipped; socket close: assign `42ms`, member `843ms`, account `861ms` (`<= 5000ms`), `FCM accepted != actual receipt` |
| ServiceAuth / Journal / Campaign | `ServiceAuth.Checks` (70) + `JournalStateChecks` (41) + `CampaignChecks` (43) | **154/154 PASS** | 0 failed |
| Contracts & DevEnv | `validate_openapi.py`, `m4_compose_checks.cjs`, `validate_analysis_responses.cjs` (13), `validate_billing_responses.cjs` (8), `test_m1_harnesses.py`, `test_audit_registry.py`, `test_camera_flow.py`, `DevEnvironment.Checks` (65), `compose.yaml` | **PASS** | 0 errors |
| Release Gate (`SCRUM-397`) | `test_sprint7_entry_gate.py` (4/4) + `verify_sprint7_entry_gate.py` | **OK (`BLOCKED`)** | `errors: []`; còn 4 open blockers (`W6-M1-01/02/04`, `W6-M2-03`, `W6-M4-02/03`, `W6-M5-01/03`) |
| AI Core Python (`pytest`) | Docker `python:3.12-slim` từ `src/ai-core` (`unset AURA_RUNTIME_STATE_PATH`) | **269 passed, 4 skipped** | 4 skipped đều là test dataset ngoài (`INSPIRE_AVR`, `HRF`) không lưu trong Git |
| AI Core Runtime Smoke | Container `aura-w7qa-*-ai-core:candidate` *(lịch sử `32988b5` trước commit `0098480` gỡ mock)* | **PASS (Historical)** | `/health` OK, `FUNDUS` -> `SUCCESS`, `OCT` -> `HTTP 422` *(từ `0098480` / `develop@ecb8606`, `AURA_AI_ENGINE=mock` đã bị gỡ, CI dùng `frangi` thật qua `Test-AuraRealAiSmoke.ps1`)* |
| Frontend Lint & Vitest | `npm run lint` + `npx vitest run --maxWorkers=2` | **58/58 files (569/569) PASS** | Lint 0 errors (17 pre-existing warnings); Vitest 0 skipped (xem `DEFECT-W7-02` cho race từng gặp lần đầu) |
| Frontend Build | `npm run build` (`tsc -b` + SW + Vite) | **PASS** | `public/firebase-messaging-sw.js` + `dist/` |
| Playwright M5 Mock | `npx playwright test --config playwright.m5-mock.config.ts` | **16/16 PASS** | 0 failed, 0 skipped (synthetic fixture) |
| Playwright 4-Role `TC-W7-M6-04` | `npx playwright test --config playwright.w7-m6-04.config.ts` | **4/4 PASS** | 0 failed, 0 skipped (`PATIENT`, `DOCTOR`, `CLINIC_ADMIN`, `SYSTEM_ADMIN` synthetic fixture) |
| Candidate Manifest | `create_candidate_manifest.py --mode TEST` | **13/13 checks PASS** | `releaseReady: false` do `8/10` component images `NOT_BUILT` (`postgres` và `ai-core` đã inspect) |

---

## 3. Truy vết Yêu cầu (`TC-W7-M6-04` — RTM Trung thực)

| ID | Yêu cầu | Trạng thái | Bằng chứng trên SHA `32988b5` | Phần còn mở / Giới hạn |
|---|---|---|---|---|
| **FR-1** | Đăng nhập/bootstrap & phiên hết hạn | `PARTIAL` | `Profile.IdentityChecks` (21/21), `ServiceAuth.Checks` (70/70), Playwright `TC-W7-M6-04` | Cần tài khoản Firebase TEST live trên cụm build đủ 9 service images |
| **FR-2** | Upload Fundus, từ chối OCT | `PARTIAL` | `Analysis.Api.Tests` (487/487), `ai-validation.log` (`FUNDUS` 200 / `OCT` 422), Playwright `TC-W7-M6-04` | `OCT` giữ `DEFERRED` theo Scope V2 |
| **FR-7** | Báo cáo PDF/CSV | `PARTIAL` | `Analysis.Api.Tests` (`ExportServiceTests`, `MedicalReportPdfRendererTests`, `ReportSnapshotPostgresTests`), Playwright `PATIENT` tải PDF | Smoke live trên local compose từng ghi nhận HTTP 503 (`DEFECT-W7-03`) |
| **FR-9** | Thông báo Inbox & FCM non-PHI | `PARTIAL` | `Notification.InboxChecks` (27/27), `Notification.CryptoChecks` (12/12), `ConsultationChecks` (17/17), Playwright `PATIENT` | `FCM accepted != actual device receipt` |
| **FR-10** | Nhắn tin tư vấn & thu hồi | `PARTIAL` | `ConsultationChecks -- --database` (17/17; revoke 42ms/843ms/861ms), Playwright `PATIENT` | Phụ thuộc live deployment đủ container cho đa tab thực |
| **FR-13** | Đăng nhập Doctor & bệnh nhân được phân công | `PARTIAL` | `Profile.MultiTenantChecks -- --database` (47 DB + 21 HTTP), `Profile.AuthorizationChecks` (36/36), Playwright `DOCTOR` | Smoke live worklist thiếu ca seed (`DEFECT-W7-03`) |
| **FR-15** | Review AI, giữ AI gốc & `409 Conflict` | `PARTIAL` | `Analysis.Api.Tests` (`DoctorReviewTests`, `DoctorReviewServiceTests`), Playwright `DOCTOR` (201 + 409 + UNKNOWN + 403) | Chưa chạy 2 trình duyệt concurrent trực tiếp vào Gateway live |
| **FR-22** | Đăng ký/xác minh & thành viên Clinic | `PARTIAL` | `Profile.MultiTenantChecks -- --database`, `ClinicMembershipChecks` (30/30), Playwright `CLINIC_ADMIN` | Chờ xác nhận live end-to-end cùng Gateway |
| **FR-24** | Bulk upload & xử lý từng ảnh | `PARTIAL` | `Analysis.Api.Tests` (`ItemUploadPostgresTests`), `JournalStateChecks` (41/41), `m5-mock` (100 ảnh), `TC-W7-M6-04` | — |
| **FR-28** | Mua/gia hạn gói Clinic Sandbox | `PARTIAL` | `Billing.Api.Tests` (31/31), `M1.RegressionTests` (48/48), Playwright `CLINIC_ADMIN` Sandbox `UNKNOWN` -> `GET` -> `COMPLETED` | Sandbox không phải thanh toán production; `aura-billing-api-1` host `Restarting (139)` (`DEFECT-W7-01`) |
| **FR-38** | Approve/suspend Clinic & audit | `PARTIAL` | `Profile.MultiTenantChecks -- --database`, Playwright `SYSTEM_ADMIN` (`PENDING -> ACTIVE -> SUSPENDED`, `409`, `ERR_SELF_LOCKOUT`) | Chờ live Gateway smoke đủ 4 vai trò |
| **NFR-5** | Graceful failure & bảo toàn ảnh hợp lệ | `VERIFIED (Fixture/PG17)` | `JournalStateChecks` (41/41), `Worker.Analysis.Tests` (37/37), `Analysis.Api.Tests` (`DurableUploadTests`), Playwright `CLINIC_ADMIN` | — |
| **NFR-12** | RBAC 4 vai trò, cross-tenant, revoke tức thời | `VERIFIED (DB/HTTP/UI)` | `Profile.MultiTenantChecks -- --database` (47 DB + 21 HTTP), `ConsultationChecks` (17/17), `CampaignChecks` (43/43), Playwright 4 vai trò | Chờ kiểm định lại sau khi build đủ 9 service images |
| **NFR-21** | AI REST API theo OpenAPI & contract | `VERIFIED (Container/Tests)` | `ai-tests` (269 passed, 4 external-dataset skipped), `ai-validation.log`, `m4_compose_checks.cjs` | — |
| **NFR-23** | Truy vết AI version, config, threshold, SHA-256 & audit | `VERIFIED (Tests/Manifest)` | `candidate-32988b533a6476bafe625377968f777722e3c68a.json`, `m4_compose_checks.cjs`, `Analysis.Api.Tests`, Playwright `PATIENT`/`DOCTOR`/`SYSTEM_ADMIN` | — |

---

## 4. Markdown Sẵn Sàng Dán Lên Jira Comment & Pull Request

### 4.1. Jira Comment (`W7-M6-04`)

```markdown
*W7-M6-04 (TC-W7-M6-04) — Kết quả E2E & Hồi quy 4 vai trò trên một Candidate SHA*

* *Candidate SHA / Tree*: `32988b533a6476bafe625377968f777722e3c68a` / `7222c317e98b11558721e2b66441df37505e7f7f` (`dirty: false`, nhánh `feature/W7-M6-04-four-role-e2e-regression` từ `origin/develop@c3d32ee`)
* *Phạm vi & Bất biến*: Scope V2 (`FUNDUS` + Sandbox Billing + `unavailable = null + reason`); `OCT` giữ `DEFERRED` (HTTP 422); `SCRUM-373` giữ `OPEN` (`autoCloseAllowed=false`); `binaryDR != ICDR`; `FCM accepted != actual device receipt`.

*Kết quả thực thi (trên cụm Docker cô lập `postgres:17-alpine` / `rabbitmq:4` / `redis:7.4` / `azurite:3.33.0`, không chạm DB nhóm)*:
* PostgreSQL Migrations: *PASS* — 43/43 SQL files (Pass 1 fresh + Pass 2 idempotent)
* `.NET Build & TRX (--verify-trx, 0 skipped)`:
  * `AURA.Analysis.Api.Tests`: *487/487 PASS*
  * `AURA.Billing.Api.Tests`: *31/31 PASS*
  * `Aura.Worker.Analysis.Tests`: *37/37 PASS*
  * `AURA.M1.RegressionTests` (PG17 + RabbitMQ + Azurite): *48/48 PASS*
* Security / Auth / Cross-Service: `Profile.MultiTenantChecks -- --database` (*38 model + 47 DB + 21 HTTP PASS*), `ClinicMembershipChecks` (*30/30*), `AuthorizationChecks` (*36/36*), `IdentityChecks` (*21/21*), `Notification.InboxChecks` (*27/27*), `Notification.CryptoChecks` (*12/12*), `Notification.ConsultationChecks -- --database` (*17/17*, revoke socket `42ms`/`843ms`/`861ms` <= 5000ms), `ServiceAuth.Checks` (*70/70*), `JournalStateChecks` (*41/41*), `CampaignChecks` (*43/43*).
* AI Core (`python:3.12-slim`): *269 passed, 4 skipped* (chỉ 4 test dataset ngoài `HRF`/`INSPIRE_AVR` không nằm trong Git); runtime smoke `FUNDUS` -> `SUCCESS`, `OCT` -> `HTTP 422`.
* Contracts & Gates: `validate_openapi.py`, `m4_compose_checks.cjs`, `validate_analysis_responses.cjs` (13 mẫu), `validate_billing_responses.cjs` (8 mẫu), `DevEnvironment.Checks` (65/65), `test_sprint7_entry_gate.py` (*4/4 PASS*).
* Frontend (`src/web/aura-web`): `oxlint` (*0 errors*), `vitest` (*58/58 files, 569/569 PASS*), `build` (*PASS*), Playwright `m5-mock` (*16/16 PASS*), Playwright mới `TC-W7-M6-04` 4 vai trò (`PATIENT`, `DOCTOR`, `CLINIC_ADMIN`, `SYSTEM_ADMIN` synthetic fixture, *4/4 PASS*).

*Defect Log & Release Gate còn mở (chi tiết trong `docs/testing/w7_m6_04_defect_log.md`)*:
* *DEFECT-W7-01 (Medium · M1/M3)*: `AURA.Billing.ReservationChecks` (`localhost:5002`) và `AURA.E2E.ReconciliationChecks` (`5432`) còn hardcode host/port; `aura-billing-api-1` trên host đang `Restarting (139)`.
* *DEFECT-W7-02 (Low · M5/M6)*: Race condition `ClinicPatientPage.tsx` (`setShowRegisterModal(false)` khi `selectedClinicId` resolve) gây flaky 1 lần ở `ClinicPatientPage.test.tsx:251` dưới tải cao (rerun đạt 569/569 PASS).
* *DEFECT-W7-03 (High · M1/M2/M5)*: Live full-cluster smoke còn tồn đọng PDF `503`, worklist thiếu ca seed, Result p95 > 3s, và FCM real-device receipt.
* *DEFECT-W7-04 (Gate · SCRUM-397)*: `sprint7-entry-gate.json` giữ `BLOCKED` (4 mục `W6-M1/M2/M4/M5` ở `PENDING_VERIFICATION`) và `candidate-32988b533a6476bafe625377968f777722e3c68a.json` báo `releaseReady: false` do 8/10 component images `NOT_BUILT` trong đợt cô lập.

*Tài liệu & Code*:
* `src/web/aura-web/e2e/w7-m6-04-four-role-regression.mock.e2e.ts`
* `src/web/aura-web/playwright.w7-m6-04.config.ts`
* `scripts/dev/Invoke-W7M604Regression.ps1`
* `docs/testing/w7_m6_04_verification_report.md`
* `docs/testing/w7_m6_04_defect_log.md`
```

### 4.2. Pull Request Description (`W7-M6-04`)

```markdown
## Summary
Thực hiện điều phối kiểm thử E2E & hồi quy 4 vai trò trên **một Candidate SHA duy nhất** cho **W7-M6-04 (`TC-W7-M6-04`)**:
- Bổ sung bộ Playwright E2E 4 vai trò (`PATIENT`, `DOCTOR`, `CLINIC_ADMIN`, `SYSTEM_ADMIN`) với nhãn `SYNTHETIC FIXTURE`, positive controls trước negative controls, kiểm tra `measured` vs `unavailable (LOW_QUALITY)`, `binaryDR != ICDR`, PDF download, Inbox/FCM `CONSULTATION_MESSAGE` deep-link, Chat retry/replay dedup, `409 Conflict`, `UNKNOWN` recovery, offline/F5, revoke tức thì và guard `ERR_SELF_LOCKOUT`.
- Bổ sung script điều phối đơn SHA `scripts/dev/Invoke-W7M604Regression.ps1` chạy trên cụm Docker cô lập (`postgres:17-alpine`, `rabbitmq:4`, `redis:7.4`, `azurite:3.33.0`, `ai-core`) không chạm DB nhóm, xác minh 0 skipped TRX gates và xuất candidate manifest.
- Gắn chạy `playwright.w7-m6-04.config.ts` vào workflow `.github/workflows/ci.yml` (job `m5-browser`).
- Công bố báo cáo kiểm chứng (`docs/testing/w7_m6_04_verification_report.md`) và defect log phân owner (`docs/testing/w7_m6_04_defect_log.md`), giữ trung thực trạng thái `SCRUM-397` (`BLOCKED`), `SCRUM-373` (`OPEN`), và `OCT` (`DEFERRED`).

## Verification Evidence (Candidate Code SHA `32988b533a6476bafe625377968f777722e3c68a`, Tree `7222c317e98b11558721e2b66441df37505e7f7f`)
- **PostgreSQL 17 Migrations**: 43/43 files PASS (Pass 1 fresh + Pass 2 idempotent)
- **Solution & TRX (`--verify-trx`, 0 skipped)**: `dotnet build` PASS (0 errors); `AURA.Analysis.Api.Tests` **487/487 PASS**; `AURA.Billing.Api.Tests` **31/31 PASS**; `Aura.Worker.Analysis.Tests` **37/37 PASS**; `AURA.M1.RegressionTests` **48/48 PASS**
- **Security / Cross-Service**: `Profile.MultiTenantChecks -- --database` (**38 model + 47 DB + 21 HTTP PASS**); `ClinicMembershipChecks` (**30/30**); `AuthorizationChecks` (**36/36**); `IdentityChecks` (**21/21**); `Notification.InboxChecks` (**27/27**); `Notification.CryptoChecks` (**12/12**); `Notification.ConsultationChecks -- --database` (**17/17**, socket revoke `42ms`/`843ms`/`861ms`); `ServiceAuth.Checks` (**70/70**); `JournalStateChecks` (**41/41**); `CampaignChecks` (**43/43**)
- **AI Core (`python:3.12-slim`)**: `pytest` **269 passed, 4 skipped** (4 test dataset ngoài `HRF`/`INSPIRE_AVR`); container runtime smoke `FUNDUS` -> `SUCCESS`, `OCT` -> `HTTP 422`
- **Contracts & Gates**: `validate_openapi.py`, `m4_compose_checks.cjs`, `validate_analysis_responses.cjs` (13), `validate_billing_responses.cjs` (8), `DevEnvironment.Checks` (65), `test_sprint7_entry_gate.py` (**4/4 PASS**), `verify_sprint7_entry_gate.py` (`BLOCKED`, `errors: []`)
- **Frontend**: `oxlint` (0 errors), `vitest` (**58/58 files, 569/569 PASS**), `npm run build` PASS, Playwright `m5-mock` (**16/16 PASS**), Playwright `w7-m6-04` (**4/4 PASS**)
```
