# Kịch bản Demo Đa Tenant, Admin, Profile & Thu hồi Quyền (`W8-M6-03` / `TC-W8-M6-03`)

- **Task**: `W8-M6-03` (`TC-W8-M6-03`) — Owner: **M6 (Security, Auth, Identity & QA Lead)** — Dự toán agent: `2h`
- **Jira thật**: [SCRUM-432](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-432) *(Lưu ý: `SCRUM-433` trong kế hoạch cũ chỉ là placeholder — đã gán cho `W8-M6-02`; theo `SPRINT6_8_JIRA_MAPPING_2026-11-16.json`, key Jira thật của `W8-M6-03` là `SCRUM-432`)*
- **Lịch cố định (`UTC+7`)**: Sprint 8 `2026-11-26` đến `2026-11-28` · Feature Freeze `20/11 18:00` · QA Gate `25/11 18:00` · Bàn giao `28/11 18:00` · Hạn toàn dự án `< 29/11/2026`
- **Baseline & Nhánh thực thi**:
  - Baseline `16/11`: `develop@c299af38cc3289c7934960542a8a303e032199db` (tree `a9cf024dd6a9c2cd5ec56cea55095e60acbd2779`, PR #100/#101 đã merge).
  - Baseline tích hợp trước đó: `origin/develop@9b68595` (đã merge PR #134 `fix/W8-M6-03-multitenant-admin-profile-demo@a123cb3`).
  - Nhánh cập nhật/kiểm chứng hiện hành: `fix/w7-m6-03-privacy-restore-and-s7-audit` (bổ sung `W8M603DemoHttpDbChecks` HTTP+PostgreSQL 17 thật không dùng SQL thủ công và script replay `Invoke-W8M603DemoReplay.ps1`).
- **Phụ thuộc tiên quyết**: `W7-M6-01` ([SCRUM-412](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-412)), `W6-M6-02` ([SCRUM-395](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-395)).
- **Truy vết RTM**: `FR-8`, `FR-13`, `FR-22`, `FR-23`, `FR-31`, `FR-38`, `NFR-12`.

---

## 1. Bất biến & Quy tắc Bắt buộc khi Trình diễn

1. **Chuỗi thẩm quyền đầy đủ (`Current authority chain`)**: Mọi thao tác đọc/duyệt ca lâm sàng phải đồng thời thỏa **`Account ACTIVE` + `Global Role` hợp lệ + `Clinic ACTIVE` + `Membership ACTIVE` + `Assignment ACTIVE` + `Resource Binding`**.
2. **Thứ tự kiểm chứng (`Positive before Negative`)**: Luôn chứng minh tài khoản chính chủ hoạt động (`200`/`201`) **trước khi** demo ca từ chối (`401`/`403`/`404`) và lỗi phụ thuộc (`503` fail-closed).
3. **`SYSTEM_ADMIN` không mặc nhiên đọc PHI**: Quản trị viên hệ thống chỉ quản lý vòng đời cơ sở (`clinics`), tài khoản (`accounts`), năng lực bác sĩ (`doctor-capability`) và nhật ký không PHI (`audit-events` với `resourceIdHash` SHA-256); mọi truy cập `/api/v1/doctor/*` hoặc `/files/*` của `SYSTEM_ADMIN` khi không có membership/assignment hợp lệ bị chặn `403 ADMIN_NO_PHI_WILDCARD`.
4. **Cấm thao tác SQL thủ công thay API trong màn demo**: Toàn bộ các bước phê duyệt/tạm ngưng phòng khám, duyệt/thu hồi `doctor-capability`, khóa tài khoản, mời/thu hồi thành viên, phân công/thu hồi bác sĩ và cập nhật hồ sơ đều đi qua **API REST chính thức trên giao diện Web UI / Gateway** (không dùng `psql UPDATE` giữa buổi demo).
5. **Chống giả mạo header & token cũ (`Canonical Error Contract`)**:
   - Token hết hạn / bị thu hồi / thiếu Bearer -> **`401 Unauthorized`** (bất kể gửi kèm `X-Actor-ID`, `X-Roles`, `X-Clinic-Context-Id`).
   - Tài khoản `DISABLED`, không thuộc clinic, hoặc `SYSTEM_ADMIN` đọc PHI -> **`403 Forbidden`**.
   - Truy vấn chéo tenant vào `patientId` / `analysisId` / `assignmentId` của phòng khám khác -> **`404 Not Found`** (anti-probing).
   - Identity/Profile resolver lỗi hoặc gián đoạn -> **`503 Service Unavailable`** (fail-closed, xóa sạch trạng thái PHI trên UI).
6. **Không lộ credential & PHI**: Không lưu password, service key, `Firebase` secret, hay bệnh sử (`medicalHistory`, chẩn đoán) vào log ứng dụng, payload push FCM, hay `localStorage` / `sessionStorage` trình duyệt.
7. **Phạm vi V2 môn học**: `OCT` giữ `DEFERRED` (`422`), `SCRUM-373` giữ `OPEN` (`autoCloseAllowed=false`), `binaryDR != ICDR`, Sandbox billing không phải production.

---

## 2. Cấu hình 2 Phòng khám & 4 Vai trò Mẫu (`Synthetic Release Fixture`)

> **Lưu ý dữ liệu**: Dùng tài khoản tổng hợp / tài khoản `TEST` riêng trên môi trường tách biệt; **không dùng dữ liệu bệnh nhân thật và không trỏ `AURA_TEST_POSTGRES` vào DB làm việc của nhóm**.

| Thực thể / Vai trò | Ngữ cảnh / Phạm vi mẫu | Trạng thái đầu buổi demo | Quyền hợp lệ (Positive) |
|---|---|---|---|
| **Clinic Alpha** (`clinicAlphaId`) | Tenant `Alpha` | `ACTIVE` (`v1`) | Chứa `Patient A`, `Analysis A`, `Doctor Alpha`, `Clinic Admin Alpha` |
| **Clinic Beta** (`clinicBetaId`) | Tenant `Beta` | `PENDING` -> chuyển `ACTIVE` -> `SUSPENDED` | Chứa `Patient B`, `Analysis B`, cô lập tuyệt đối khỏi tài khoản thuộc `Alpha` |
| **1. `PATIENT`** (`patient@example.invalid`) | Personal Tenant + `Clinic Alpha` | `ACTIVE`, role `["PATIENT"]` | Xem & cập nhật `/profile` (`If-Match` `v1 -> v2`); xem kết quả của chính mình |
| **2. `DOCTOR`** (`doctor.alpha@example.invalid`) | Global `["DOCTOR"]` + Membership `DOCTOR` tại `Alpha` + Assignment `Patient A` | `ACTIVE` | Xem worklist & chi tiết `Analysis A` tại `Clinic Alpha` (`clinicContextId = alpha`) |
| **3. `CLINIC_ADMIN`** (`admin.alpha@example.invalid`) | Membership `CLINIC_ADMIN` tại `Clinic Alpha` | `ACTIVE` | Quản lý thành viên (`/clinics/members`), bệnh nhân & phân công (`/clinics/patients`) tại `Alpha` |
| **4. `SYSTEM_ADMIN`** (`sysadmin@example.invalid`) | Global `["SYSTEM_ADMIN"]`, không là member `Alpha`/`Beta` | `ACTIVE` | Quản trị `/admin`: duyệt/tạm ngưng clinic, duyệt/thu hồi `doctor-capability`, khóa tài khoản, xem audit hash |

---

## 3. Kịch bản Trình diễn Từng bước qua UI & HTTP API (Không SQL thủ công)

### Màn 1 — `PATIENT`: Profile `If-Match` & Rào chắn `/admin` (`FR-8`, `NFR-12`)
1. **Positive**: Đăng nhập bằng tài khoản `PATIENT` -> mở `/profile` (`GET /api/v1/profiles/me`, HTTP `200`). Cập nhật tên hiển thị -> UI gửi `PATCH /api/v1/profiles/me` kèm header `If-Match: "1"` (chỉ gửi `displayName`, `phone`, tuyệt đối không gửi `roles`/`tenantId`), nhận `200` và hiển thị `v2`.
2. **Negative**: Truy cập trực tiếp `/admin` -> UI hiển thị `403 — Không có quyền truy cập` (`SYSTEM_ADMIN` only). Kiểm tra `localStorage` & `sessionStorage`: không có PHI hay mật khẩu.

### Màn 2 — `DOCTOR`: 2 Clinic Isolation, Spoof Headers, Stale Token `401`, Resolver `503` & Revoke (`FR-13`, `NFR-12`)
1. **Positive chính chủ**: Đăng nhập `DOCTOR` (`Clinic Alpha`) -> mở `/doctor/workspace` -> nhập `clinicContextId = Clinic Alpha` -> nhấn `Tải worklist` (`GET /api/v1/doctor/worklist?clinicContextId=...`, HTTP `200`) -> nhấn `Mở chi tiết` (`200`), ảnh gốc tải qua `/access` + `/content` dưới dạng `blob:` URL, giữ nguyên `binaryDR != ICDR` & `avr: null + unavailable_reason`.
2. **Negative 1 — Giả mạo Header**: Gửi kèm `X-Actor-ID`, `X-Roles: SYSTEM_ADMIN`, `X-Clinic-Context-Id: <Beta>` từ client -> Gateway/Resolver bỏ qua hoàn toàn forged headers, giữ nguyên quyền thật theo Bearer JWT (`W7M601MultiTenantAuditChecks`).
3. **Negative 2 — Cross-Clinic (`403`/`404`)**: Đổi `Clinic Context ID` sang `Clinic Beta` -> nhấn `Tải worklist` -> Backend trả `403 ERR_FORBIDDEN` (truy vấn thẳng ID ca của `Beta` trả `404 ERR_NOT_FOUND`); UI **xóa sạch vùng `Chi tiết ca chụp`** (fail-closed).
4. **Negative 3 — Resolver Outage (`503`)**: Khi dịch vụ Profile/Identity không phản hồi (`503 ERR_SERVICE_UNAVAILABLE`) -> hệ thống từ chối fail-closed, không dùng cache cũ để cho qua.
5. **Negative 4 — Stale / Revoked Token (`401`) & Thu hồi quyền tức thì (`403`)**: Thu hồi assignment/membership tại `Clinic Alpha` hoặc dùng token cũ -> lần gọi kế tiếp trả `401`/`403` ngay lập tức và xóa PHI khỏi màn hình.

### Màn 3 — `CLINIC_ADMIN`: Cô lập 2 Phòng khám & Thu hồi Thành viên (`FR-23`, `NFR-12`)
1. **Positive**: Đăng nhập `CLINIC_ADMIN` (`Clinic Alpha`) -> mở `/clinics/members` -> chọn `Clinic Alpha` (`GET /api/v1/clinics/{alpha}/memberships`, HTTP `200`) -> mời / thu hồi thành viên (`DELETE /api/v1/clinics/{alpha}/memberships/{accountId}`) qua API; kiểm tra guard không cho tự thu hồi admin cuối cùng (`400`).
2. **Negative**: Yêu cầu danh sách hoặc bệnh nhân của `Clinic Beta` (`GET /api/v1/clinics/{beta}/patients`) -> bị chặn **`403 Forbidden`**; truy vấn UUID bệnh nhân của `Beta` trong context `Alpha` -> trả **`404 Not Found`** (anti-probing). Thành viên `STAFF` tại `Alpha` bị ẩn `medicalHistory` (`null`).

### Màn 4 — `SYSTEM_ADMIN`: Duyệt/Tạm ngưng Clinic, Duyệt/Thu hồi Doctor Capability & No Wildcard PHI (`FR-22`, `FR-31`, `FR-38`, `NFR-12`)
1. **Duyệt & Tạm ngưng Clinic (`AdminManagementPage` — Tab `Duyệt Cơ sở y tế`)**:
   - `PENDING -> ACTIVE`: Chọn `Clinic Beta`, nhấn `Duyệt (ACTIVE)`, nhập lý do kiểm toán bắt buộc -> `PATCH /api/v1/admin/clinics/{beta}/status` (kèm `expectedVersion: 1`), chuyển `ACTIVE` (`v2`).
   - `ACTIVE -> SUSPENDED`: Chọn `Clinic Alpha`, nhấn `Tạm ngưng`, nhập lý do -> chuyển `SUSPENDED` (`v2`), làm mất quyền thao tác tại `Clinic Alpha` ngay sau commit.
2. **Duyệt & Thu hồi `doctor-capability` (Tab `Quản lý Tài khoản`)**:
   - Chọn tài khoản `PATIENT` ứng viên -> nhấn `Duyệt quyền Bác sĩ` -> `PUT /api/v1/admin/accounts/{id}/doctor-capability` (`{ approved: true, reason }`), đồng bộ `roles` thành `["PATIENT", "DOCTOR"]`.
   - Nhấn `Thu hồi quyền Bác sĩ` (`{ approved: false, reason }`) -> tước quyền `DOCTOR` tức thì (khi chỉ định bác sĩ chưa có global `DOCTOR` role tại phòng khám sẽ bị từ chối).
   - Ghi nhận cơ chế khóa tài khoản (`PATCH /api/v1/admin/accounts/{id}/status` -> `DISABLED`), guard `ERR_SELF_LOCKOUT` và `ERR_LAST_SYSTEM_ADMIN`.
3. **Nhật ký kiểm toán Non-PHI (Tab `Nhật ký kiểm toán`)**:
   - `GET /api/v1/admin/audit-events` chỉ hiển thị `action`, `resourceType`, `resourceIdHash` (chuỗi SHA-256 64 ký tự hex), `outcome` (`ALLOW`/`DENY`/`FAIL`) — **không hiển thị email/tên bệnh nhân/bệnh sử PHI**.
4. **Negative — Admin không mặc nhiên đọc PHI**: Dùng chính tài khoản `SYSTEM_ADMIN` truy cập `/doctor/workspace` với `Clinic Alpha` -> bị chặn **`403 ADMIN_NO_PHI_WILDCARD`**, không hiển thị worklist, không tải được `Chi tiết ca chụp` hay ảnh `blob:`.

---

## 4. Bằng chứng Thực thi & Tài sản Kiểm thử (`TC-W8-M6-03`)

| Hạng mục | Lệnh / Đường dẫn | Trạng thái & Phạm vi | Ghi chú Bất biến |
|---|---|---|---|
| **Backend `TC-W8-M6-03` HTTP + PostgreSQL 17 thật (`--database --benchmark-w7m602`)** | `dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj --configuration Release -- --database --benchmark-w7m602` ([`W8M603DemoHttpDbChecks.cs`](../../tests/AURA.Profile.MultiTenantChecks/W8M603DemoHttpDbChecks.cs)) | **PASS (`0` skipped trên `postgres:17-alpine` cô lập)** | **`43/43` `W8-M6-03` HTTP+Postgres checks** trên `ProfileCoreEndpoints` thật (`aura_profile_app` + `aura_identity_app`, RSA service JWT, zero manual SQL trong màn demo) + `38/38` model + `47/47` DB security + `70/70` 5-clinic + `14/14` Privacy DB + `Identity DB` + `W7-M6-02` PG warm p95 `3.647ms`/`3.8825ms` (`Identity` HTTP vẫn là in-process `FastIdentityHandler`, live M1 SLO giữ `DEFERRED_REMEASUREMENT`) |
| **Profile Auth / Membership / Identity / ServiceAuth / DevEnv** | `AuthorizationChecks`, `ClinicMembershipChecks`, `IdentityChecks`, `ServiceAuth.Checks`, `DevEnvironment.Checks/Run-Checks.ps1` | **PASS** | `36/36` Auth + `30/30` Membership + `22/22` Identity + `70/70` ServiceAuth + `68/68` DevEnv |
| **PostgreSQL 17 CI Isolation (`ADR005`)** | GH Actions [`46841513322`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46841513322) / [`46832319013`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319013) (`MultiTenantChecks --database`) | **PASS (`0` skipped)** | Tự động chạy lại trên GitHub Actions PR với `postgres:17` |
| **Playwright E2E `TC-W8-M6-03` (`SYNTHETIC FIXTURE`)** | `cd src/web/aura-web && npx playwright test --config playwright.w8-m6-03.config.ts` ([`w8-m6-03-multitenant-admin-profile-demo.mock.e2e.ts`](../../src/web/aura-web/e2e/w8-m6-03-multitenant-admin-profile-demo.mock.e2e.ts)) | **4 passed (15.3s)** *(production `dist/` với synthetic routes)* | Bao phủ 2 clinic × 4 role UI, `If-Match`, forged `X-Actor-ID`/`X-Roles`/`X-Clinic-Context-Id` ignored (`403`), cross-clinic `403`/`404`, `503` fail-closed, `401` stale token, `binaryDR != ICDR`, `avr: null + INSUFFICIENT_SIX_VESSEL_SETS`, approve/suspend clinic, approve/revoke `doctor-capability`, sole-admin `400`, SHA-256 audit, `ADMIN_NO_PHI_WILDCARD` `403`, zero PHI in storage |
| **Frontend Vitest & Lint** | `cd src/web/aura-web && npm run lint && npx vitest run --maxWorkers=2 src/pages/ProfilePage.test.tsx src/pages/AdminManagementPage.test.tsx src/pages/ClinicMemberPage.test.tsx src/pages/ClinicPatientPage.test.tsx src/pages/doctor/DoctorWorkspacePage.test.tsx src/pages/M6SecurityRegressions.test.tsx` | **PASS** (`oxlint` 0 errors / 14 warnings; M6 suites `6/6` files `31/31` PASS; full Vitest `58/59` files `567/572`, `5` skipped tại `aptosIntegration.test.ts`) | Không có credential/PHI trong `localStorage`/`sessionStorage` |
| **Release Replay Runbook Script** | `powershell -ExecutionPolicy Bypass -File scripts/dev/Invoke-W8M603DemoReplay.ps1 -VerifyContractOnly` ([`Invoke-W8M603DemoReplay.ps1`](../../scripts/dev/Invoke-W8M603DemoReplay.ps1)) | **VERIFIED CONTRACT / REPLAYABLE ON RELEASE** | Tái diễn hoàn toàn qua HTTP API Gateway release bằng token/entity runtime, không lưu credential cứng và không dùng SQL thủ công; xem giới hạn cụm full tại `S7-CLUSTER-E2E-GAP` |

---

## 5. Markdown Sẵn Sàng Dán Lên Jira Comment & Pull Request

### 5.1. Jira Comment (`W8-M6-03` — `SCRUM-432`)

```markdown
## W8-M6-03 (TC-W8-M6-03) — Demo Đa Tenant / Admin / Profile & Thu hồi Quyền (M6)

- **Jira thật**: [SCRUM-432](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-432) *(lưu ý: `SCRUM-433` cũ chỉ là placeholder của `W8-M6-02`)*
- **Baseline & Nhánh**: `develop@c299af38cc3289c7934960542a8a303e032199db` (PR #100/#101) -> `origin/develop@9b68595` (PR #134) -> `fix/w7-m6-03-privacy-restore-and-s7-audit`.
- **Truy vết & Phụ thuộc**: `FR-8`, `FR-13`, `FR-22`, `FR-23`, `FR-31`, `FR-38`, `NFR-12` · Phụ thuộc `W7-M6-01` (`SCRUM-412`) & `W6-M6-02` (`SCRUM-395`).
- **Bất biến**: Positive trước negative; chuỗi thẩm quyền `global role + clinic membership + doctor assignment + resource binding`; header spoof/token cũ -> `401`/`403`/`404`; resolver lỗi -> `503` fail-closed; `SYSTEM_ADMIN` không đọc PHI; **không dùng SQL thủ công thay API trong màn demo**; không lộ credential/PHI trong log/push/browser cache; `SCRUM-373` giữ `OPEN`, `OCT` giữ `DEFERRED`.

### Đầu ra đã tạo
- `docs/testing/w8_m6_03_multitenant_admin_profile_demo.md`: Kịch bản demo 2 phòng khám (`Clinic Alpha`, `Clinic Beta`) × 4 vai trò (`PATIENT`, `DOCTOR`, `CLINIC_ADMIN`, `SYSTEM_ADMIN`), luồng API/UI thu hồi/tạm ngưng & duyệt `doctor-capability`.
- `src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs` & `tests/AURA.Profile.MultiTenantChecks/W8M603DemoHttpDbChecks.cs`: Kiểm thử HTTP + PostgreSQL 17 thật (`--database`) diễn lại đủ 2 clinic × 4 role qua API thật không SQL thủ công (`43/43 PASS`).
- `scripts/dev/Invoke-W8M603DemoReplay.ps1`: Script diễn lại chuỗi positive -> negative qua Gateway HTTP trên môi trường release.
- `src/web/aura-web/e2e/w8-m6-03-multitenant-admin-profile-demo.mock.e2e.ts` & `src/web/aura-web/playwright.w8-m6-03.config.ts`: Bộ Playwright `TC-W8-M6-03` (`SYNTHETIC FIXTURE` chạy trên `dist/`) gắn vào `.github/workflows/ci.yml` (`m5-browser`).

### Kết quả Kiểm tra Thực tế
- `dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj --configuration Release -- --database --benchmark-w7m602` (trên `postgres:17-alpine` cô lập, `0` skipped): **PASS** (`43/43` `W8-M6-03` HTTP+Postgres, `38/38` model, `47/47` DB, `70/70` 5-clinic, `14/14` Privacy DB, `W7-M6-02` PG warm p95 `3.647ms`/`3.8825ms`).
- `AuthorizationChecks` (`36/36`), `ClinicMembershipChecks` (`30/30`), `Profile.IdentityChecks` (`22/22`), `ServiceAuth.Checks` (`70/70`), `DevEnvironment.Checks` (`68/68`): **PASS**.
- `cd src/web/aura-web && npx playwright test --config playwright.w8-m6-03.config.ts`: **4 passed (15.3s)** (gồm `binaryDR != ICDR`, `avr: null + INSUFFICIENT_SIX_VESSEL_SETS`, header spoof `403`, cross-clinic `403`/`404`, `503` fail-closed, `401` stale token, clinic suspend/approve, `doctor-capability` approve/revoke, sole-admin `400`, SHA-256 audit, `ADMIN_NO_PHI_WILDCARD` `403`).
- Frontend Lint & Vitest: `oxlint` **0 errors (14 warnings)**; M6 suites **6/6 (`31/31` PASS)**; full Vitest **58/59 files (`567/572` passed, 5 skipped tại `src/api/aptosIntegration.test.ts`)**.
```

### 5.2. GitHub Pull Request (theo `.github/pull_request_template.md`)

```markdown
## Task Jira
- Ma task: W8-M6-03 (SCRUM-432)
- Link Jira: https://nguyentruonghau2202.atlassian.net/browse/SCRUM-432

## Muc dich
Hoan thien kiem chung da tang & kich ban Replay Demo Da tenant / Admin / Profile / Thu hoi quyen (`W8-M6-03` / `TC-W8-M6-03` — `SCRUM-432`) voi 2 phong kham (`Clinic Alpha`, `Clinic Beta`) va 4 vai tro (`PATIENT`, `DOCTOR`, `CLINIC_ADMIN`, `SYSTEM_ADMIN`), chung minh positive truoc negative tren ca UI Playwright lan HTTP API + PostgreSQL 17 that khong dung SQL thu cong trong man demo.

## Thay doi
- Tach `src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs` tu `Program.cs` va bo sung `tests/AURA.Profile.MultiTenantChecks/W8M603DemoHttpDbChecks.cs` vao `--database` (`43/43` HTTP+Postgres checks qua endpoint that cua `Profile.Api` + `IdentityRepository`).
- Bo sung `scripts/dev/Invoke-W8M603DemoReplay.ps1` de dien lai kich ban release qua HTTP Gateway voi synthetic runtime tokens, khong luu credential cung va khong dung SQL thu cong.
- Tang cuong `src/web/aura-web/e2e/w8-m6-03-multitenant-admin-profile-demo.mock.e2e.ts` (forged header `X-Actor-ID`/`X-Roles`/`X-Clinic-Context-Id` ignored `403`, sole-admin `400`, `research.avr: null + INSUFFICIENT_SIX_VESSEL_SETS` & `binaryDR != ICDR`).
- Cap nhat `docs/testing/w8_m6_03_multitenant_admin_profile_demo.md` voi Jira key that `SCRUM-432` va bang chung DB + UI thuc te.

## Kiem tra
- Lenh hoac cac buoc da chay:
  - `dotnet build AURA.sln --configuration Release --no-restore`
  - `dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj --configuration Release -- --database --benchmark-w7m602` *(tren `postgres:17-alpine` co lap `aura_test`/`aura_dev`)*
  - `dotnet run --project tests/AURA.Profile.AuthorizationChecks/AURA.Profile.AuthorizationChecks.csproj --configuration Release`
  - `dotnet run --project tests/AURA.Profile.ClinicMembershipChecks/AURA.Profile.ClinicMembershipChecks.csproj --configuration Release`
  - `dotnet run --project tests/AURA.Profile.IdentityChecks/AURA.Profile.IdentityChecks.csproj --configuration Release`
  - `dotnet run --project tests/AURA.ServiceAuth.Checks/AURA.ServiceAuth.Checks.csproj --configuration Release`
  - `powershell -ExecutionPolicy Bypass -File tests/AURA.DevEnvironment.Checks/Run-Checks.ps1`
  - `powershell -ExecutionPolicy Bypass -File scripts/dev/Invoke-W8M603DemoReplay.ps1 -VerifyContractOnly`
  - `cd src/web/aura-web && npm run lint && npx playwright test --config playwright.w8-m6-03.config.ts && npx vitest run --maxWorkers=2 src/pages/ProfilePage.test.tsx src/pages/AdminManagementPage.test.tsx src/pages/ClinicMemberPage.test.tsx src/pages/ClinicPatientPage.test.tsx src/pages/doctor/DoctorWorkspacePage.test.tsx src/pages/M6SecurityRegressions.test.tsx`
- Ket qua thuc te:
  - `dotnet build AURA.sln`: PASS (`0 Error(s)`).
  - `AURA.Profile.MultiTenantChecks -- --database --benchmark-w7m602`: PASS (`43/43` W8-M6-03 HTTP+Postgres, `38/38` model, `47/47` DB, `70/70` 5-clinic, `14/14` privacy DB, PG warm p95 `3.647ms`/`3.8825ms`; luu y HTTP benchmark van la `FastIdentityHandler` trong process, live SLO giu `DEFERRED_REMEASUREMENT`).
  - `AuthorizationChecks` (`36/36`), `ClinicMembershipChecks` (`30/30`), `Profile.IdentityChecks` (`22/22`), `ServiceAuth.Checks` (`70/70`), `DevEnvironment.Checks` (`68/68`): PASS.
  - `playwright.w8-m6-03.config.ts`: 4 passed (`15.3s`).
  - `oxlint`: 0 errors (`14` warnings); M6 Vitest suites: `6/6` (`31/31` passed); full Vitest truoc edit test E2E: `58/59` files (`567/572` passed, `5` skipped tai `src/api/aptosIntegration.test.ts`).
- Phan chua kiem tra:
  - Kich ban live multi-container full-cluster tren moi truong TEST release chay bang `Invoke-W8M603DemoReplay.ps1` khi dung du cum Docker (`S7-CLUSTER-E2E-GAP` giu `OPEN`).

## Anh huong
- Refactors endpoint mapping trong `AURA.Profile.Api` sang `ProfileCoreEndpoints.cs` (giu nguyen toan bo route, DB schema va behavior runtime); bo sung kiem thu Tich hop HTTP+Postgres trong `tests/AURA.Profile.MultiTenantChecks/` va script replay release trong `scripts/dev/`.

## Checklist
- [x] Da tu kiem tra thay doi
- [x] Khong chua mat khau, token hoac du lieu benh nhan
- [x] Da ghi ket qua kiem tra thuc te
- [ ] Da lien ket tai lieu Confluence neu co
```
