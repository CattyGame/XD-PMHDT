# Báo cáo Kiểm định RTM v0.2 & Cổng Phát hành (W7-M6-05 / TC-W7-M6-05)

- **Task**: `W7-M6-05` (`TC-W7-M6-05`) — Owner: **M6 (QA Lead)** — Dự toán: `4h`
- **Jira thật**: [SCRUM-415](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-415) (`SCRUM-406` cũ chỉ là placeholder)
- **Sprint 7**: `2026-11-21` đến `2026-11-25` · Feature freeze `20/11 18:00` · QA gate `25/11 18:00` · Bàn giao `28/11 18:00` · Hạn cứng `< 29/11/2026 UTC+7`
- **Baseline `develop`**: `c299af38cc3289c7934960542a8a303e032199db` (tree `a9cf024dd6a9c2cd5ec56cea55095e60acbd2779`, PR #100/#101 đã merge)
- **Code SHA đối soát**: `ccb86b557c3b7a6da35920de344f0c319e94f5d0` (tree `be792dcc408e68cd35b581c4111a0dd9ae4dd747`, nhánh `feature/W7-M6-05-rtm-verification`)
- **Truy vết**: `NFR-17`, `NFR-18`, `NFR-23`
- **Đầu ra chính**:
  - [`docs/requirements/srs_v0.2.md`](../requirements/srs_v0.2.md)
  - [`docs/requirements/requirements_traceability_matrix_v0.2.md`](../requirements/requirements_traceability_matrix_v0.2.md)
  - [`docs/testing/w7_m6_05_rtm_verification_report.md`](w7_m6_05_rtm_verification_report.md)

---

## 1. Kiểm định Phụ thuộc Tiên quyết (Prerequisites)

| Task | Jira | Hiện trạng trên `develop@ccb86b5` | Bằng chứng tham chiếu |
|---|---|---|---|
| **W7-M6-04** | [SCRUM-411](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-411) | **Merged** (PR #125) | `docs/testing/w7_m6_04_verification_report.md`, `w7_m6_04_defect_log.md` |
| **W7-M6-01** | [SCRUM-412](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-412) | **Merged** (PR #126) | 5-clinic multi-tenant, fail-closed 503, no-wildcard-PHI audit tests |
| **W7-M6-03** | [SCRUM-414](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-414) | **Merged** (PR #128) | Privacy export/erase orchestration, OpenAPI 0.9, `TC-W7-M6-03` |
| **W7-M6-02** | [SCRUM-413](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-413) | **Partial / Open** | Role/permission checks ở `MultiTenantChecks` & `ClinicMembershipChecks` |
| **W7-M1-04** | [SCRUM-401](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-401) | **Partial / Open** | Load/soak 24h (`NFR-4`) & 100-image AI capacity benchmark còn mở |
| **W7-M4-01** | [SCRUM-405](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-405) | **Verified (M4)** | `f60f713` ResNet34 A rollout & `docs/testing/w8_m4_rtm_and_acceptance_verification.md` |

---

## 2. Kết quả Thực thi Trực tiếp trên `ccb86b5` (Phiên kiểm định hiện tại)

> Tất cả các lệnh dưới đây được thực thi trực tiếp trên nhánh `feature/W7-M6-05-rtm-verification` tại `ccb86b5`. Không giả lập hoặc bỏ qua kết quả `SKIP`/`FAIL`.

| Hạng mục | Lệnh thực thi | Kết quả thực tế | Ghi chú / Giới hạn |
|---|---|---|---|
| **Build `.NET` Release** | `dotnet build AURA.sln --configuration Release --no-restore` | **PASS** (`0 Error(s)`, `27 Warning(s)`, `28.75s`) | Biên dịch sạch toàn bộ solution |
| **Profile Multi-Tenant (Model)** | `dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj` | **38/38 PASS** | Bao gồm `TC-AC1..AC3` và `TC-W7-M6-03` privacy HTTP checks; không thay thế `--database` |
| **Profile Multi-Tenant (DB)** | `dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj -- --database` | **NOT_RUN (Blocked)** | `AURA_TEST_POSTGRES` chưa cấu hình và Docker daemon trên máy hiện đang tắt (không chạm DB nhóm) |
| **Profile Authorization** | `dotnet run --project tests/AURA.Profile.AuthorizationChecks/AURA.Profile.AuthorizationChecks.csproj --no-build --configuration Release` | **36/36 PASS** | Đủ 100% AC1, AC2, AC3 (model/fixture) |
| **Profile Clinic Membership** | `dotnet run --project tests/AURA.Profile.ClinicMembershipChecks/AURA.Profile.ClinicMembershipChecks.csproj --no-build --configuration Release` | **30/30 PASS** | Last-admin, DOCTOR capability, AuditEventDto SHA-256 non-PHI |
| **Profile Identity** | `dotnet run --project tests/AURA.Profile.IdentityChecks/AURA.Profile.IdentityChecks.csproj --no-build --configuration Release` | **21/21 PASS** | Fake HTTP; không phải Firebase live |
| **Notification Crypto** | `dotnet run --project tests/AURA.Notification.CryptoChecks/AURA.Notification.CryptoChecks.csproj --no-build --configuration Release` | **12/12 PASS** | AES-GCM tag/nonce/key checks |
| **Notification Inbox** | `dotnet run --project tests/AURA.Notification.InboxChecks/AURA.Notification.InboxChecks.csproj --no-build --configuration Release` | **NOT_RUN (Blocked)** | Yêu cầu `AURA_NOTIFICATION_TEST_CONNECTION` trỏ DB test cô lập |
| **Service Auth** | `dotnet run --project tests/AURA.ServiceAuth.Checks/AURA.ServiceAuth.Checks.csproj --no-build --configuration Release` | **70/70 PASS** | Synthetic keys/credentials |
| **Release Gate Unit Tests** | `python -m unittest scripts/release/test_sprint7_entry_gate.py` | **13/13 PASS** | `5.267s` |
| **Release Gate Verifier** | `python scripts/release/verify_sprint7_entry_gate.py` | **FAIL (Đúng kỳ vọng fail-closed)** | `openBlockers: []`, `openP0P1Defects: []`, `migrationCount: 47`, báo `A candidate manifest with required evidence is missing.` do chưa truyền `--candidate-manifest` |
| **Frontend Vitest** | `cd src/web/aura-web && npx vitest run --maxWorkers=2` | **58/59 files PASS (1 skipped); 566/571 tests PASS (5 skipped)** | 5 skipped thuộc `src/api/aptosIntegration.test.ts` |
| **RTM 62-ID Integrity Check** | Python parser kiểm tra `docs/requirements/requirements_traceability_matrix_v0.2.md` | **62/62 PASS** | `39 FR + 23 NFR = 62`, 0 trùng, 0 thiếu; `53 PARTIAL`, `8 PLANNED`, `1 NOT_TESTED` |

---

## 3. Kiểm định Nghiệm thu & Bất biến (`TC-W7-M6-05`)

1. **Đủ 62 ID, không trùng (`39 FR + 23 NFR`)**: Đạt. Mỗi dòng ánh xạ đầy đủ `Requirement → Scope V2 → Trạng thái → Owner → Task/Jira → Source/Contract → Test → Run/Evidence → Giới hạn`.
2. **Không ép 100% PASS / Không che giấu trạng thái thật**:
   - `PARTIAL`: **53** | `PLANNED`: **8** (`FR-5`, `FR-19`, `FR-21`, `FR-25`, `FR-29`, `FR-35`, `FR-36`, `FR-39`) | `NOT_TESTED`: **1** (`NFR-4`).
   - `OCT` (`FR-2`), `DICOM/FHIR` (`NFR-20`), `Production Billing` (`FR-11`/`FR-28`), và `Clinical ICDR calibration` (`FR-3`) giữ đúng trạng thái `DEFERRED` / ngoài scope.
3. **Không tự đóng Gate Khoa học `SCRUM-373`**: Giữ `OPEN` (`autoCloseAllowed = false`), `clinicalValidation = false`, `binaryDR != ICDR`, `unavailable = null + reason`.
4. **Không có P0/P1 vô chủ**: `openP0P1Defects: []` trong `sprint7-entry-gate.json`; các defect mở ở `w7_m6_04_defect_log.md` đều có owner rõ (`M1`, `M2`, `M5`, `M6`).
5. **Endpoint OpenAPI mới**: Giữ nguyên trạng thái `PLANNED` cho tới khi owner implement, version canonical contract và có test chứng minh.
6. **Giới hạn phiên chạy cục bộ**: Vì Docker daemon tắt và `AURA_TEST_POSTGRES` chưa thiết lập trên máy này, các suite cần PostgreSQL/RabbitMQ/Docker (`--database`, `Analysis.Api.Tests`, `Billing.Api.Tests`, `M1.RegressionTests`, `ConsultationChecks`, `ai-core pytest`, `create_candidate_manifest.py --mode TEST`) **chưa được chạy lại trên `ccb86b5`** và phải được kích hoạt lại trên môi trường Docker cô lập hoặc CI trước khi ký release manifest cuối cùng (`W8-M6-01`/`W8-M6-02`).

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
