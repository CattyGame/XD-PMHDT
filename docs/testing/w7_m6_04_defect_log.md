# Nhật ký Lỗi & Rào cản Kiểm thử — W7-M6-04 (Single-SHA E2E & Regression)

- **Task**: `W7-M6-04` (`TC-W7-M6-04`) & hậu kiểm Sprint 7 — Owner: **M6** (QA Lead)
- **Baseline `develop`**: `ecb86062bbfff39009d7304a788757eb4363f3dd` (kế thừa lịch sử `c3d32ee` / `32988b5`)
- **Nhánh đối soát hiện tại**: `feature/W7-M6-05-rtm-verification`
- **Ngày cập nhật**: `2026-12-02 UTC+7`
- **Nguyên tắc**: Không ghép kết quả từ nhiều branch; ghi nhận trung thực các defect, race điều kiện tải cao, và giới hạn môi trường live theo đúng owner.

---

## 1. Bảng Tổng hợp Defect & Rào cản theo Owner

| Mã Defect | Mô tả | Mức độ | Owner | Trạng thái | Tác động & Hướng xử lý |
|---|---|---|---|---|---|
| **DEFECT-W7-01** | Harness `AURA.Billing.ReservationChecks` gọi cứng `localhost:5002` (trong khi `aura-billing-api-1` trên host đang `Restarting (139)`), và `AURA.E2E.ReconciliationChecks` hardcode `127.0.0.1:5432` thay vì đọc `AURA_TEST_POSTGRES` | Medium | **M1 / M3** | Open | Chưa chạy được độc lập trên DB fixture cô lập; được thay thế hợp lệ trong pipeline bằng `AURA.Billing.Api.Tests` và `AURA.M1.RegressionTests` trỏ `AURA_TEST_POSTGRES` cô lập. M1 cần kiểm tra nguyên nhân exit `139` của container `aura-billing-api-1` trên host compose. |
| **DEFECT-W7-02** | Race condition ở `ClinicPatientPage.tsx` (`useEffect` theo `[context, selectedClinicId]` gọi `setShowRegisterModal(false)` khi `getActorClinics` vừa resolve) gây fail không ổn định tại `ClinicPatientPage.test.tsx:251` dưới tải CPU cao (`--maxWorkers=2`) | Low | **M5 / M6** | Closed | Đã sửa tại `src/web/aura-web/src/pages/ClinicPatientPage.tsx` (`previousScope` giữ nguyên modal đang mở khi `selectedClinicId` lần đầu resolve từ rỗng); `ClinicPatientPage.test.tsx` (3/3) và Vitest (`58/59` files, `567/572` tests, 5 skipped tại `aptosIntegration.test.ts`) PASS. |
| **DEFECT-W7-03** | Khoảng trống luồng live toàn cụm (`SCRUM-410` / `SCRUM-409` trên local stack): tải PDF trả `HTTP 503`, Doctor Worklist thiếu ca seed, Result p95 > 3s, và chưa xác minh receipt/click thông báo FCM trên thiết bị thật (`S7-CLUSTER-E2E-GAP` P1) | High (`P1` Gate) | **M1 / M2 / M5 / M6** | Open | Các contract & unit/integration cô lập đã PASS; còn thiếu xác nhận end-to-end trên cụm Docker build đủ 10 service images với tài khoản Firebase TEST. Được theo dõi là P1 mở trong `sprint7-entry-gate.json`. |
| **DEFECT-W7-04** | Release Gate `SCRUM-397` (`sprint7-entry-gate.json`) còn chưa đạt `PASS` do thiếu `--candidate-manifest` gắn 9+1 image digests trên cùng SHA và 2 defect P1 mở (`S7-PRIVACY-DB-RETEST`, `S7-CLUSTER-E2E-GAP`) | High (`P1` Gate) | **M1, M2, M4, M5, M6** | Open (Gate) | Cần chạy đủ DB/Docker tests trên môi trường có PostgreSQL cô lập, build & inspect đủ 9 required service images + `postgres` trên cùng một SHA ứng viên (`create_candidate_manifest.py`), rồi kiểm định lại qua `verify_sprint7_entry_gate.py`. |
| **S7-PRIVACY-DB-RETEST** | Đã sửa kiến trúc durable lease/progress, SQL schema thật + migrations (`025_privacy_durable_lease_and_progress.sql`, `analysis/015_analysis_privacy_hardening.sql`), strict owner DTOs và tombstone guards (`W7-M6-03` / `SCRUM-414`), nhưng toàn bộ kiểm tra Postgres (`--database` / `[PostgresFact]`) chưa chạy được cục bộ vì Docker daemon tắt | High (`P1` Gate) | **M6** | Open (`PENDING_DB_VERIFICATION`) | Model/HTTP/contract/orchestrator tests đã PASS (`MultiTenantChecks`, `Analysis.Api.Tests`, `Billing.Api.Tests`, `ConsultationChecks`); bắt buộc chạy `MultiTenantChecks --database`, `AnalysisPrivacyPostgresTests`, `BillingPrivacyPostgresTests`, `ConsultationChecks --database` trên CI/Docker runner trước khi đóng. |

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
