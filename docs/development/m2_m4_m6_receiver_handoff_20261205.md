# Bàn giao kiểm tra M2/M4/M6 sau sửa — 05/12/2026

Phối hợp: **M1** dựng candidate; **M2** kiểm upload/history/worklist/review; **M4** kiểm model/protocol; **M6** thu receipt và RTM; **M5** kiểm browser. Người nhận máy sạch xác nhận riêng, không dùng người chuẩn bị gói tự ký thay.

## 1. Khóa đúng nguồn và môi trường

- Nhận commit của nhánh `fix/m2-m4-m6-completion` sau khi hợp nhất theo quy trình nhóm. Checkout sạch, ghi commit/tree, không trộn image từ các lần build khác.
- Dùng TEST riêng, volumes riêng và tài khoản Firebase thử nghiệm. Không chạy erase/revoke hoặc fixture SQL trên dữ liệu dùng chung.
- Giữ nguyên models đã chọn. Chuẩn bị đủ năm artifact, kể cả weights license; chạy [runbook M4](../data_cards/w8_artifact_reproducibility_guide.md), xác minh strict trước serving.
- Dùng canonical initializer đủ 54 migration. Với database đã có dữ liệu, backup trước và chạy initializer idempotent; không sửa hoặc bỏ migration cũ.

## 2. Kiểm tra source/database và restore

CI [.github/workflows/adr005-postgres.yml](../../.github/workflows/adr005-postgres.yml) đã có PostgreSQL, Redis và lệnh restore. Yêu cầu job mới trên đúng commit; giữ log/trx của từng suite.

Để chạy restore trên fixture riêng đã migrate, dùng PowerShell 7 và truyền cả container Redis lẫn connection loopback **của cùng fixture**:

```powershell
./scripts/backup/Test-PrivacyRestoreReconcile.Checks.ps1
# $env:PGPASSWORD là mật khẩu PostgreSQL fixture; không ghi vào receipt.
./scripts/backup/Test-PrivacyRestoreReconcile.ps1 `
  -Container '<postgres-fixture>' -User aura_dev -PostgresPort <port-fixture> `
  -ConfigureTestRoleLogins `
  -RedisContainer '<redis-fixture>' -RedisConnection '127.0.0.1:<redis-port>,abortConnect=true' `
  -Output '<evidence-dir>/privacy-restore.json'
```

Script tạo database clone và tài sản tổng hợp riêng, backup → erase → restore → apply journal hai lần → owner drain hai lần. Chỉ chấp nhận PASS khi ba khóa erased còn 0, sáu khóa unrelated còn đủ, pending blobs/cache/token đều 0 và dữ liệu clinic/ledger vẫn đúng. `-ConfigureTestRoleLogins` đổi login của role trên **server fixture**; tuyệt đối không dùng server nhóm.

## 3. Kiểm tra hành trình cùng candidate

| Vai trò/phạm vi | Kết quả cần ghi |
|---|---|
| PATIENT | Login/session, own PENDING/history, F5/cursor, upload hợp lệ/lỗi, không đọc tài nguyên người khác. |
| DOCTOR được phân công clinic A | Thấy worklist đủ pagination (có patient 201), lịch sử/ảnh/PDF được cấp quyền, review version mới thành công và version cũ bị conflict. |
| CLINIC_ADMIN A | Quản lý đúng clinic A; clinic B bị chặn; revoke có hiệu lực ngay ở lần truy cập kế tiếp. |
| SYSTEM_ADMIN | Audit và quản trị đúng scope; không có wildcard đọc PHI. Header tự khai vai trò không cấp thêm quyền. |
| Upload/recovery | Mất ACK rồi replay không reserve/capture/release trùng; child ABORTED + mất staging làm parent về terminal REJECTED, không polling vô hạn. |
| AI/browser | Đo được hiển thị đúng; không đo được hiện `null + reason`; LOW_QUALITY có lỗi tường minh; không đổi thành 0/nguy cơ thấp. |
| Chat/FCM | Thu receipt thiết bị thật, click khi đã logout mở login; revoke assignment/membership/account chặn reconnect/send/push. FCM accepted không đủ làm receipt. |

Các harness `scripts/dev/Invoke-W7M604Regression.ps1`, `Invoke-W8M603DemoReplay.ps1` và e2e frontend chỉ là công cụ hỗ trợ: `VerifyContractOnly`, TestServer hoặc browser route mock không thay cho hành trình live. Giữ loại môi trường trong receipt.

## 4. Biên nhận cần gửi lại

Ghi commit/tree và image digests, migration/initializer digest, mode TEST, thời gian/loại máy, phiên bản công cụ, tên từng kiểm tra, PASS/FAIL/SKIP, log/TRX/screenshots đã bỏ thông tin nhạy cảm và SHA-256 của chúng. Không gửi token, refresh token, mật khẩu, service-account key, ảnh bệnh nhân hoặc recovery key.

M6 cập nhật [RTM](../requirements/requirements_traceability_matrix_v0.2.md) và [evidence index](../testing/w8_m6_01_coursework_report_and_evidence_index.md) theo receipt thực. Khi chưa đủ candidate chung/người nhận độc lập thì giữ gate OPEN; phần mềm local PASS không tự xác lập nghiệm thu toàn dự án.
