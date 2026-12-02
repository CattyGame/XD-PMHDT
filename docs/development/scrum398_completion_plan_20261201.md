# SCRUM-398 — kế hoạch hoàn thiện ngày01/12/2026

Mục tiêu: hoàn thiện security/TLS/secret/at-rest theo Jira398 và quyết định người dùng XTS-AES128/256, giữ current AI A-only. Nhánh `fix/m1-scrum398-completion`, nền develop `ecda195`; không nhập toàn bộ capacity/resilience400/401 hoặc sửa privacy414.

Thực hiện inline; reuse các file bảo mật đã kiểm ở nhánh `fix/m1-sprint7-integration`. Kế hoạch đặt docs/development theo repo vì đường dẫn superpowers bị ignore. Không thay Docker live/volumes/Cipher để tạo PASS.

- [x] Tái hiện mock smoke503; RED/GREEN cho helper smoke dùng realFrangi+RS256, cả CI và W7M604 gọi chung, missing-auth/wrong-scope/OCT/quality controls.
- [x] Đồng bộ SRSv0.2/RTM với amendment128/256; reuse collector/tests và thu evidence Administrator nếu được cấp.
- [x] Đưa đúng security artifacts vào nhánh; loại workflow phụ thuộc capacity chưa có; giữ image/source pin và scan errors fail closed. Đánh giá/patch dependency findings mà không đổi serving model.
- [x] Chạy fixture smoke/relevant suites và source/dependency/exact-image scan; thu storage mapping/TLS riêng. Ghi source/hash/date/scope, không kế thừa PASS của image khác.
- [x] Review và commit phần đã kiểm; báo rõ gate nào đủ/thiếu. Không tự chuyển JiraDone hoặc merge khi thiếu acceptance.

Biên kiểm: `.github/workflows/ci.yml`, `scripts/dev/Invoke-W7M604Regression.ps1`, shared smoke/test, `scripts/release/security_gate.py`, collector/controls, security images/profile, Python/web dependency inputs và SRS/RTM. Không chạm logic privacy hoặc training.

Environment: Docker đọc được ngoài sandbox nhưng nhiều service TEST đang exited/restarting; không dùng stack đó làm bằng chứng healthy. CIM BitLocker vẫn denied ngoài sandbox; chỉ operator Administrator thu không chứa recovery key. Thời gian/cipher thật là điều kiện acceptance, không giả output.

Kết quả local và giới hạn bàn giao: [báo cáo](../testing/scrum398_security_completion_20261201.md). Các phép thử setup thất bại được giữ riêng; bộ AI cuối 281 pass/4 optional skips, Worker43/43 không skip. Không áp dụng security profile lên deployment dùng chung.
