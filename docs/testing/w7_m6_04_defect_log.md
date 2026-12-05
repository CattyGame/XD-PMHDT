# Nhật ký Lỗi & Rào cản Kiểm thử — W7-M6-04 (Single-SHA E2E & Regression)

- **Task**: `W7-M6-04` (`TC-W7-M6-04`) & hậu kiểm Sprint 7 — Owner: **M6** (QA Lead)
- **Baseline `develop`**: `2b16db330e9592db0e2f74d83e6db27ffebca804` (kế thừa `dcfe566`, `ecb8606`, `c3d32ee` / `32988b5`)
- **Nhánh đối soát hiện tại**: `fix/w7-m6-03-privacy-restore-and-s7-audit`
- **Ngày cập nhật**: `2026-12-02 UTC+7`
- **Nguyên tắc**: Không ghép kết quả từ nhiều branch; ghi nhận trung thực các defect, race điều kiện tải cao, và giới hạn môi trường live theo đúng owner.

---

## Cập nhật retest M5 ngày 03/12/2026

- **DEFECT-W7-02 · Closed ở mức hồi quy frontend.** `3ed9ccb` giữ lựa chọn khi clinic refresh cùng scope và khóa form vào clinic đã mở. RTL điều khiển promise resolve muộn, đổi thứ tự, đổi clinic/account, 403 và discard phản hồi cũ. Playwright kiểm focus, Escape và lỗi 403 nằm trong hộp thoại.
- **DEFECT-W7-03 · RETEST_REQUIRED trên deployment tích hợp hiện hành.** Kết quả local cũ được giữ theo snapshot. Báo cáo TEST 29/11 xác nhận PDF/worklist trên candidate riêng. Chưa có lượt mới cùng artifact cho FCM thiết bị hoặc toàn bộ browser live. SCRUM-409 hoãn đo lại; ngưỡng 3 giây giữ nguyên.

## 1. Bảng Tổng hợp Defect & Rào cản theo Owner

| Mã Defect | Mô tả | Mức độ | Owner | Trạng thái | Tác động & Hướng xử lý |
|---|---|---|---|---|---|
| **DEFECT-W7-01** | Harness `AURA.Billing.ReservationChecks` gọi cứng `localhost:5002` (trong khi `aura-billing-api-1` trên host đang `Restarting (139)`), và `AURA.E2E.ReconciliationChecks` hardcode `127.0.0.1:5432` thay vì đọc `AURA_TEST_POSTGRES` | Medium | **M1 / M3** | Open | Chưa chạy được độc lập trên DB fixture cô lập; được thay thế hợp lệ trong pipeline bằng `AURA.Billing.Api.Tests` và `AURA.M1.RegressionTests` trỏ `AURA_TEST_POSTGRES` cô lập. M1 cần kiểm tra nguyên nhân exit `139` của container `aura-billing-api-1` trên host compose. |
| **DEFECT-W7-02** | Race condition ở `ClinicPatientPage.tsx` (`useEffect` theo `[context, selectedClinicId]` gọi `setShowRegisterModal(false)` khi `getActorClinics` vừa resolve) gây fail không ổn định tại `ClinicPatientPage.test.tsx:251` dưới tải CPU cao (`--maxWorkers=2`) | Low | **M5 / M6** | Closed | Đã sửa tại `src/web/aura-web/src/pages/ClinicPatientPage.tsx` (`previousScope` giữ nguyên modal đang mở khi `selectedClinicId` lần đầu resolve từ rỗng); `ClinicPatientPage.test.tsx` (3/3) và Vitest (`58/59` files, `567/572` tests, 5 skipped tại `aptosIntegration.test.ts`) PASS. |
| **DEFECT-W7-03** | Khoảng trống luồng live toàn cụm (`SCRUM-410` / `SCRUM-409` trên local stack): tải PDF trả `HTTP 503`, Doctor Worklist thiếu ca seed, Result p95 > 3s, và chưa xác minh receipt/click thông báo FCM trên thiết bị thật (`S7-CLUSTER-E2E-GAP` P1) | High (`P1` Gate) | **M1 / M2 / M5 / M6** | Open | Các contract & unit/integration cô lập đã PASS; còn thiếu xác nhận end-to-end trên cụm Docker build đủ 10 service images với tài khoản Firebase TEST. Được theo dõi là P1 mở trong `sprint7-entry-gate.json`. |
| **DEFECT-W7-04** | Release Gate `SCRUM-397` (`sprint7-entry-gate.json`) còn chưa đạt `PASS` do thiếu `--candidate-manifest` gắn 9+1 image digests trên cùng SHA và còn 1 defect P1 mở (`S7-CLUSTER-E2E-GAP`) | High (`P1` Gate) | **M1, M2, M4, M5, M6** | Open (Gate) | Cần build & inspect đủ 9 required service images + `postgres` trên cùng một SHA ứng viên (`create_candidate_manifest.py`) kèm bằng chứng live toàn cụm (`S7-CLUSTER-E2E-GAP`), rồi kiểm định lại qua `verify_sprint7_entry_gate.py`. |
| **S7-PRIVACY-DB-RETEST** | Kiểm định lại PostgreSQL 17 cho `W7-M6-03` (`025_privacy_durable_lease_and_progress.sql`, `analysis/015_analysis_privacy_hardening.sql`, unlink FK `audit_events`, tombstones, `PrivacyDbChecks`) | High (`P1` Gate) | **M6** | Closed (Verified on CI `e97241c`) | Đã chạy và **PASS toàn bộ** trên PostgreSQL 17 cô lập tại GitHub Actions `ADR005 PostgreSQL acceptance` Run [`46832319013`](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319013) (`e97241c`): `MultiTenantChecks --database` (`W7M603PrivacyDbChecks`), `AnalysisPrivacyPostgresTests`, `BillingPrivacyPostgresTests`, `Notification.InboxChecks`, và `ConsultationChecks --database` (`PrivacyDbChecks`). |
| **S7-PRIVACY-RESTORE-CLEANUP** | Post-restore `Reconcile-PrivacyTombstones.ps1` trước đây chỉ chạy SQL purge, chưa drain `analysis.privacy_blob_deletions` / Redis cache / `notification.device_registrations`, và `NotificationPrivacyService` trả `Retained=false` nếu UID null (`SCRUM-414`) | Medium (`P2`) | **M1 / M2 / M6** | Local Verified (CI pending) | Đã bổ sung `026_privacy_restore_cleanup.sql`, `analysis/016_analysis_privacy_restore_cleanup.sql`, `ReconcilePendingAsync` / `ReconcilePendingTokenDeletionsAsync`, `DEVICE_TOKEN_CLEANUP_PENDING`, `--privacy-reconcile`, drain workers, pending counters tại `Reconcile-PrivacyTombstones.ps1`, và `Test-PrivacyRestoreReconcile.ps1`. Bổ sung 05/12: owner xóa legacy/hash/set; restore thật kiểm 9 khóa và 2 drain PASS local, CI mới chưa chạy ([biên bản](m2_m4_m6_completion_20261205.md)). |
| **S7-RESOLVER-SLO-DEFERRED** | `W7-M6-02` (`SCRUM-413`) warm resolver live dưới tải M1 đo `6.5139 ms` (1 worker) / `5.8304 ms` (4 worker) `> 5 ms` (`docs/testing/m1_sprint7_acceptance_20261202.md`); `W7M602ResolverBenchmark` HTTP chỉ là microbenchmark `FastIdentityHandler` trong process | Medium (`P2`) | **M1 / M6** | Known Limitation (`DEFERRED_REMEASUREMENT`) | Đã cập nhật RTM/báo cáo tách rõ in-process microbenchmark với số liệu live M1; hoãn đo lại khi hoàn thiện triển khai, không sửa ngưỡng hay cache quyết định quyền. |

---

## 2. Chi tiết Tái hiện & Ranh giới Bất biến

### DEFECT-W7-01 (Owner: M1)
- **Tái hiện**:
  1. Quan sát `docker ps -a`: container `aura-billing-api-1` ở trạng thái `Restarting (139)`.
  2. Chạy `dotnet run --project tests/AURA.Billing.ReservationChecks/AURA.Billing.ReservationChecks.csproj` kết nối cứng `http://localhost:5002` -> `No connection could be made because the target machine actively refused it. (localhost:5002)` tại `Program.cs:528`.
  3. Kiểm tra `tests/AURA.E2E.ReconciliationChecks/Program.cs:20`: `ConnStr` hardcode `Host=127.0.0.1;Port=5432;Database=aura_dev;...` (không đọc `AURA_TEST_POSTGRES`), không an toàn để chạy vì có nguy cơ ghi đè DB làm việc của nhóm.
- **Khuyến nghị**: Cấu hình `AURA_TEST_POSTGRES` / `AURA_BILLING_BASE_URL` cho 2 console runner cũ hoặc giữ chuẩn CI `adr005-postgres.yml` dùng `AURA.Billing.Api.Tests` + `AURA.M1.RegressionTests`.

### DEFECT-W7-02 (Owner: M5 / M6 — Đã sửa trên nhánh đối soát)
- **Tái hiện ban đầu**:
  1. Trong `src/web/aura-web/src/pages/ClinicPatientPage.tsx`, `useEffect` phụ thuộc `[context, selectedClinicId]` trước đây luôn gọi `setShowRegisterModal(false)`.
  2. Khi `getActorClinics` hoàn tất cập nhật `selectedClinicId` từ rỗng sang phòng khám đầu tiên, modal vừa mở có thể bị đóng bất ngờ.
- **Cách khắc phục & xác minh**: Theo dõi `previousScope` (`context`, `clinicId`); chỉ reset `showRegisterModal`/`formData` khi chuyển phòng khám khác hoặc đổi `context`, giữ nguyên modal khi `selectedClinicId` vừa tự động khởi tạo từ `""`. Đã chạy `npx vitest run --maxWorkers=2`: `58 passed | 1 skipped (59 files)`, `567 passed | 5 skipped (572 tests)`.

### Ràng buộc Bất biến Được Bảo Toàn (Không phải defect)
- **`SCRUM-373` (Scientific Gate)**: Giữ `OPEN`, `autoCloseAllowed = false`, `clinicalValidation = false`.
- **`OCT` Inference**: Giữ `DEFERRED`; AI Core từ chối `OCT` bằng `HTTP 422`.
- **AI V2 Research**: Giữ `unavailable = null + reason`, không chế số đo hay duyệt chuyên gia giả; `binaryDR` không phải `ICDR`.
- **Billing Sandbox & FCM**: Thanh toán Sandbox (`TEST`) tách biệt production; `FCM accepted != actual device receipt`.
