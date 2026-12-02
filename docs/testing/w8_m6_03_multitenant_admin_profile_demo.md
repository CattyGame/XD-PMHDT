# Kịch bản Demo Đa Tenant, Admin, Profile & Thu hồi Quyền (`W8-M6-03` / `TC-W8-M6-03`)

- **Task**: `W8-M6-03` (`TC-W8-M6-03`) — Owner: **M6 (Security, Auth, Identity & QA Lead)** — Dự toán agent: `2h`
- **Jira**: `<JIRA_KEY>` *(Lưu ý: `SCRUM-433` trong kế hoạch cũ chỉ là placeholder; thay bằng Jira key thật của issue `W8-M6-03` khi comment)*
- **Lịch cố định (`UTC+7`)**: Sprint 8 `2026-11-26` đến `2026-11-28` · Feature Freeze `20/11 18:00` · QA Gate `25/11 18:00` · Bàn giao `28/11 18:00` · Hạn toàn dự án `< 29/11/2026`
- **Baseline & Nhánh thực thi**:
  - Baseline `16/11`: `develop@c299af38cc3289c7934960542a8a303e032199db` (tree `a9cf024dd6a9c2cd5ec56cea55095e60acbd2779`, PR #100/#101 đã merge).
  - Baseline tích hợp hiện hành: `origin/develop@1291489bf10542dd86a53a9d755ac425fe311184` (đã merge PR #132 `feature/W7-M6-05-rtm-verification@e97241c`).
  - Nhánh thực thi: `fix/W8-M6-03-multitenant-admin-profile-demo` (tách từ `origin/develop@1291489`, không đẩy lên `develop`).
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
| **Backend Multi-Tenant Model + HTTP (`W7-M6-01` + `W6-M6-02`)** | `dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj --configuration Release -- --benchmark-w7m602` | **PASS** (`38/38` model + `HttpChecks` + `AuthorityChecks` + `W7-M6-01` HTTP `401/403/503` + `W7-M6-02` warm p95 < 5ms) | `--database` skipped khi Docker cục bộ tắt (`AURA_TEST_POSTGRES` chưa đặt; không chạm DB nhóm) |
| **PostgreSQL 17 CI Isolation (`ADR005`)** | GH Actions [`46841513322`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46841513322) / [`46832319013`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319013) (`MultiTenantChecks --database` gồm `W7M601MultiTenantAuditChecks` 5-clinic DB) | **PASS (`0` skipped)** | Chạy thật trên `postgres:17` cô lập, kiểm tra 5 clinic, staff redaction, `ADMIN_NO_PHI_WILDCARD`, doctor capability separation & immediate revoke |
| **Playwright E2E `TC-W8-M6-03` (`SYNTHETIC FIXTURE`)** | `cd src/web/aura-web && npx playwright test --config playwright.w8-m6-03.config.ts` ([`w8-m6-03-multitenant-admin-profile-demo.mock.e2e.ts`](../../src/web/aura-web/e2e/w8-m6-03-multitenant-admin-profile-demo.mock.e2e.ts)) | **PASS** *(Chạy trên `dist/` production build với synthetic Firebase/API routes)* | Chứng minh đầy đủ 2 clinic × 4 role UI flows, header spoof / 401 / 403 / 404 / 503 fail-closed, approve/suspend clinic, approve/revoke `doctor-capability`, SHA-256 audit & zero PHI in storage |
| **Playwright 4-Role & 5-Clinic Baseline** | `playwright.w7-m6-04.config.ts`, `w7-m6-01-multitenant-audit.mock.e2e.ts` | **PASS** | Chạy cùng trong job `m5-browser` của `.github/workflows/ci.yml` |
| **Frontend Vitest & Lint** | `cd src/web/aura-web && npm run lint && npx vitest run --maxWorkers=2` | **PASS** (`oxlint` 0 errors; Vitest `58/59` files, `567/572` tests, 5 skipped tại `aptosIntegration.test.ts`) | Bao phủ `AdminManagementPage.test.tsx`, `ProfilePage.test.tsx`, `ClinicMemberPage.test.tsx`, `ClinicPatientPage.test.tsx`, `DoctorWorkspacePage.test.tsx`, `M6SecurityRegressions.test.tsx` |
| **Live Release Replay Gate** | Kịch bản mục 3 trên cụm `compose` / TEST release (`Start-AuraDemo.ps1`) | **REPLAYABLE RUNBOOK (Chờ chạy trên host Docker release)** | Thực hiện hoàn toàn qua Web/HTTP API trên deployment đích, không dùng SQL thủ công; xem giới hạn cụm full-cluster ở `S7-CLUSTER-E2E-GAP` |

---

## 5. Markdown Sẵn Sàng Dán Lên Jira Comment & Pull Request

### 5.1. Jira Comment (`W8-M6-03` — Markdown)

> Lưu ý: `SCRUM-433` cũ chỉ là placeholder; thay `<JIRA_KEY>` bằng key thật trước khi gửi.

```markdown
## W8-M6-03 (TC-W8-M6-03) — Demo Đa Tenant / Admin / Profile & Thu hồi Quyền (M6)

- **Jira thật**: [`<JIRA_KEY>`](https://nguyentruonghau2202.atlassian.net/browse/<JIRA_KEY>) *(lưu ý: `SCRUM-433` cũ chỉ là placeholder)*
- **Baseline & Nhánh**: `develop@c299af38cc3289c7934960542a8a303e032199db` (PR #100/#101) -> `origin/develop@1291489bf10542dd86a53a9d755ac425fe311184` (PR #132 đã merge) -> nhánh `fix/W8-M6-03-multitenant-admin-profile-demo`.
- **Truy vết & Phụ thuộc**: `FR-8`, `FR-13`, `FR-22`, `FR-23`, `FR-31`, `FR-38`, `NFR-12` · Phụ thuộc `W7-M6-01` (`SCRUM-412`) & `W6-M6-02` (`SCRUM-395`).
- **Bất biến**: Positive trước negative; chuỗi thẩm quyền `global role + clinic membership + doctor assignment + resource binding`; header spoof/token cũ -> `401`/`403`/`404`; resolver lỗi -> `503` fail-closed; `SYSTEM_ADMIN` không đọc PHI; **không dùng SQL thủ công thay API trong màn demo**; không lộ credential/PHI trong log/push/browser cache; `SCRUM-373` giữ `OPEN`, `OCT` giữ `DEFERRED`.

### Đầu ra đã tạo
- `docs/testing/w8_m6_03_multitenant_admin_profile_demo.md`: Kịch bản demo 2 phòng khám (`Clinic Alpha`, `Clinic Beta`) × 4 vai trò (`PATIENT`, `DOCTOR`, `CLINIC_ADMIN`, `SYSTEM_ADMIN`), luồng API/UI thu hồi/tạm ngưng & duyệt `doctor-capability`.
- `src/web/aura-web/e2e/w8-m6-03-multitenant-admin-profile-demo.mock.e2e.ts` & `src/web/aura-web/playwright.w8-m6-03.config.ts`: Bộ Playwright `TC-W8-M6-03` (`SYNTHETIC FIXTURE` chạy trên production build `dist/`) gắn vào `.github/workflows/ci.yml` (`m5-browser`).

### Kết quả Kiểm tra Thực tế
- `dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj --configuration Release -- --benchmark-w7m602`: **PASS** (`38/38` model + HTTP `401/403/503` + `W7-M6-02` `cold p95=0.782ms`, `warm_single (1200) p95=0.049ms`, `warm_multi (2000) p95=0.0673ms` `< 5ms`; `--database` skipped cục bộ do Docker tắt, không chạm DB nhóm; DB 5-clinic checks đã **PASS** trên GH Actions `ADR005` `postgres:17`).
- `cd src/web/aura-web && npx playwright test --config playwright.w8-m6-03.config.ts`: **4 passed (13.2s)** (`PATIENT` `If-Match` + 403 `/admin`; `DOCTOR` 2-clinic + spoof/401/403/503 + revoke; `CLINIC_ADMIN` 2-clinic + member revoke + 404/403; `SYSTEM_ADMIN` approve/suspend clinic, approve/revoke `doctor-capability`, SHA-256 audit, `ADMIN_NO_PHI_WILDCARD` 403, zero PHI in storage).
- Frontend Vitest & Lint: `oxlint` **0 errors (14 pre-existing warnings)**, `npm run build` **PASS**, Vitest **58/59 files (`567/572` passed, 5 skipped tại `src/api/aptosIntegration.test.ts`)**.
```

### 5.2. GitHub Pull Request (theo `.github/pull_request_template.md`)

```markdown
## Task Jira
- Ma task: W8-M6-03 (`<JIRA_KEY>`, `SCRUM-433` cu chi la placeholder)
- Link Jira: https://nguyentruonghau2202.atlassian.net/browse/<JIRA_KEY>

## Muc dich
Chuan hoa kich ban Demo & hoi quy Da tenant / Admin / Profile / Thu hoi quyen (`W8-M6-03` / `TC-W8-M6-03`) voi 2 phong kham (`Clinic Alpha`, `Clinic Beta`) va 4 vai tro (`PATIENT`, `DOCTOR`, `CLINIC_ADMIN`, `SYSTEM_ADMIN`), chung minh positive truoc negative, chan gia mao header/token cu, fail-closed `401/403/404/503`, `SYSTEM_ADMIN` khong mac nhien doc PHI, duyet/thu hoi `doctor-capability`, va khong dung SQL thu cong thay API trong man demo.

## Thay doi
- Tao `docs/testing/w8_m6_03_multitenant_admin_profile_demo.md` chi tiet hoa ma tran 2 clinic x 4 role, kich ban API/UI lap lai duoc tren release, anh xa `FR-8, FR-13, FR-22, FR-23, FR-31, FR-38, NFR-12`, va mau comment Jira/PR.
- Tao `src/web/aura-web/e2e/w8-m6-03-multitenant-admin-profile-demo.mock.e2e.ts` va `src/web/aura-web/playwright.w8-m6-03.config.ts` kiem thu E2E (`SYNTHETIC FIXTURE` tren production `dist/`).
- Gan chay `playwright.w8-m6-03.config.ts` vao job `m5-browser` trong `.github/workflows/ci.yml`.

## Kiem tra
- Lenh hoac cac buoc da chay:
  - `dotnet run --project tests/AURA.Profile.MultiTenantChecks/AURA.Profile.MultiTenantChecks.csproj --configuration Release -- --benchmark-w7m602`
  - `cd src/web/aura-web && npm run lint && npm run build && npx playwright test --config playwright.w8-m6-03.config.ts && npx vitest run --maxWorkers=2`
  - `git -c core.autocrlf=false diff --check origin/develop HEAD`
- Ket qua thuc te:
  - `AURA.Profile.MultiTenantChecks -- --benchmark-w7m602`: PASS (38/38 model + HTTP 401/403/503 + `W7-M6-02` `cold p95=0.782ms`, `warm_single p95=0.049ms`, `warm_multi p95=0.0673ms` < 5ms).
  - `playwright.w8-m6-03.config.ts`: 4 passed (13.2s).
  - `oxlint`: 0 errors (14 pre-existing warnings); `npm run build`: PASS; Vitest: 58/59 files (567/572 passed, 5 skipped tai `src/api/aptosIntegration.test.ts`).
  - `git -c core.autocrlf=false diff --check origin/develop HEAD`: exited 0.
- Phan chua kiem tra:
  - `AURA.Profile.MultiTenantChecks -- --database` khong chay truc tiep tren may Windows cuc bo do Docker daemon tat (`AURA_TEST_POSTGRES` khong tro vao DB nhom); se chay tu dong qua `ADR005 PostgreSQL acceptance` tren GitHub Actions PR.
  - Kich ban live multi-container end-to-end tren moi truong TEST release thuc hien theo runbook khi dung cum Docker release (`S7-CLUSTER-E2E-GAP`).

## Anh huong
- Khong thay doi API, database schema hay bien moi truong; chi bo sung runbook demo trong `docs/testing/`, bo kiem thu Playwright E2E `TC-W8-M6-03` trong `src/web/aura-web/` va buoc chay CI tuong ung.

## Checklist
- [x] Da tu kiem tra thay doi
- [x] Khong chua mat khau, token hoac du lieu benh nhan
- [x] Da ghi ket qua kiem tra thuc te
- [ ] Da lien ket tai lieu Confluence neu co
```
