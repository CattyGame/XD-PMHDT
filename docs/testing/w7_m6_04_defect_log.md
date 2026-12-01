# Nhật ký Lỗi & Rào cản Kiểm thử — W7-M6-04 (Single-SHA E2E & Regression)

- **Task**: `W7-M6-04` (`TC-W7-M6-04`) — Owner: **M6** (QA Lead)
- **Candidate Code SHA**: `32988b533a6476bafe625377968f777722e3c68a`
- **Candidate Tree SHA**: `7222c317e98b11558721e2b66441df37505e7f7f`
- **Baseline `develop`**: `c3d32ee` (`Merge pull request #118` sau `c299af38cc3289c7934960542a8a303e032199db`, PR #100/#101 đã merge)
- **Ngày ghi nhận**: `2026-11-27 UTC+7`
- **Nguyên tắc**: Không ghép kết quả từ nhiều branch; ghi nhận trung thực các defect, race điều kiện tải cao, và giới hạn môi trường live theo đúng owner.

---

## 1. Bảng Tổng hợp Defect & Rào cản theo Owner

| Mã Defect | Mô tả | Mức độ | Owner | Trạng thái | Tác động & Hướng xử lý |
|---|---|---|---|---|---|
| **DEFECT-W7-01** | Harness `AURA.Billing.ReservationChecks` gọi cứng `localhost:5002` (trong khi `aura-billing-api-1` trên host đang `Restarting (139)`), và `AURA.E2E.ReconciliationChecks` hardcode `127.0.0.1:5432` thay vì đọc `AURA_TEST_POSTGRES` | Medium | **M1 / M3** | Open | Chưa chạy được độc lập trên DB fixture cô lập; được thay thế hợp lệ trong pipeline bằng `AURA.Billing.Api.Tests` (31/31 PASS) và `AURA.M1.RegressionTests` (48/48 PASS) trỏ `AURA_TEST_POSTGRES` cô lập. M1 cần kiểm tra nguyên nhân exit `139` của container `aura-billing-api-1` trên host compose. |
| **DEFECT-W7-02** | Race condition ở `ClinicPatientPage.tsx` (`useEffect` theo `[context, selectedClinicId]` gọi `setShowRegisterModal(false)` khi `getActorClinics` vừa resolve) gây fail không ổn định `1/569` tại `ClinicPatientPage.test.tsx:251` dưới tải CPU cao (`--maxWorkers=2`) | Low | **M5 / M6** | Open (Intermittent) | Chạy lại riêng `ClinicPatientPage.test.tsx` (3/3 PASS) và chạy lại toàn bộ `--maxWorkers=2` đạt `58/58` files / `569/569` tests PASS. M5 cần tránh đóng modal đang mở khi `selectedClinicId` lần đầu tự chọn, hoặc test chờ `combobox` có giá trị trước khi bấm mở modal. |
| **DEFECT-W7-03** | Khoảng trống luồng live toàn cụm (`SCRUM-410` / `SCRUM-409` trên local stack): tải PDF trả `HTTP 503`, Doctor Worklist thiếu ca seed, Result p95 > 3s, và chưa xác minh receipt/click thông báo FCM trên thiết bị thật | High | **M1 / M2 / M5** | Open | Các contract & unit/integration cô lập đã PASS (`Analysis.Api.Tests` 487/487, `ConsultationChecks` 17/17, Playwright mock E2E 20/20); còn thiếu xác nhận end-to-end trên cụm Docker build đủ 10 service images với tài khoản Firebase TEST. |
| **DEFECT-W7-04** | Release Gate `SCRUM-397` (`sprint7-entry-gate.json`) còn `BLOCKED` (4 nhóm việc `W6-M1-01/02/04`, `W6-M2-03`, `W6-M4-02/03`, `W6-M5-01/03` ở `PENDING_VERIFICATION`) và `create_candidate_manifest.py` báo `releaseReady: false` (`8/10` component images `NOT_BUILT`) | High | **M1, M2, M4, M5, M6** | Open (Gate) | Cần từng owner chốt SHA trên `develop`, build & inspect đủ 9 required service images + `postgres` trên cùng một SHA ứng viên, rồi cập nhật `sprint7-entry-gate.json` (`W6-M6-03` / `SCRUM-397`). |

---

## 2. Chi tiết Tái hiện & Ranh giới Bất biến

### DEFECT-W7-01 (Owner: M1)
- **Tái hiện**:
  1. Quan sát `docker ps -a`: container `aura-billing-api-1` ở trạng thái `Restarting (139)`.
  2. Chạy `dotnet run --project tests/AURA.Billing.ReservationChecks/AURA.Billing.ReservationChecks.csproj` kết nối cứng `http://localhost:5002` -> `No connection could be made because the target machine actively refused it. (localhost:5002)` tại `Program.cs:528`.
  3. Kiểm tra `tests/AURA.E2E.ReconciliationChecks/Program.cs:20`: `ConnStr` hardcode `Host=127.0.0.1;Port=5432;Database=aura_dev;...` (không đọc `AURA_TEST_POSTGRES`), không an toàn để chạy vì có nguy cơ ghi đè DB làm việc của nhóm.
- **Khuyến nghị**: Cấu hình `AURA_TEST_POSTGRES` / `AURA_BILLING_BASE_URL` cho 2 console runner cũ hoặc giữ chuẩn CI `adr005-postgres.yml` dùng `AURA.Billing.Api.Tests` + `AURA.M1.RegressionTests`.

### DEFECT-W7-02 (Owner: M5 / M6)
- **Tái hiện**:
  1. Trong `src/web/aura-web/src/pages/ClinicPatientPage.tsx:45-57`, `useEffect` phụ thuộc `[context, selectedClinicId]` gọi `setShowRegisterModal(false)`.
  2. Trong `ClinicPatientPage.test.tsx:247-251`, nút `+ Đăng ký Bệnh nhân mới` được click ngay khi render trước khi `getActorClinics` hoàn tất cập nhật `selectedClinicId`; khi CPU bận, `useEffect` chạy sau click và đóng modal trước `screen.getByLabelText('Họ và tên bệnh nhân (*):')`.
- **Trạng thái**: Xác nhận trên `32988b5` khi chạy lại toàn bộ `vitest --maxWorkers=2` đạt `58/58` files (`569/569` tests PASS), nhưng cần theo dõi để tránh flaky CI.

### Ràng buộc Bất biến Được Bảo Toàn (Không phải defect)
- **`SCRUM-373` (Scientific Gate)**: Giữ `OPEN`, `autoCloseAllowed = false`, `clinicalValidation = false`.
- **`OCT` Inference**: Giữ `DEFERRED`; AI Core từ chối `OCT` bằng `HTTP 422`.
- **AI V2 Research**: Giữ `unavailable = null + reason`, không chế số đo hay duyệt chuyên gia giả; `binaryDR` không phải `ICDR`.
- **Billing Sandbox & FCM**: Thanh toán Sandbox (`TEST`) tách biệt production; `FCM accepted != actual device receipt`.
