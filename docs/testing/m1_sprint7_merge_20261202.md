# M1 Sprint 7 — đối soát merge ngày 02/12/2026

Thứ tự người dùng yêu cầu: `fix/m1-scrum398-completion` (0190f09) → `feat/m1-sprint7-completion` (trước merge d642885) → `develop`. Giữ nguyên các báo cáo lịch sử, nhánh và dữ liệu làm việc khác.

## Giải quyết tích hợp

- Giữ ResNet34 A/APTOS384 và việc loại bỏ DR cũ/mock; ghép FairInferenceSlot của Sprint7 với warm cache và kiểm readiness hiện hành.
- Giữ đủ **48 migration**, thêm publisher trước forward-only audit hardening. Kiểm cả cài mới và chạy lại idempotent.
- Giữ bản vá security workflow, TLS guards và dependency lock mới; không ghi đè bằng bản security cũ trên feat.
- Khôi phục đủ6 runtime login roles, gồm aura_analysis_publisher. Hai assertion mới RED trước sửa, GREEN sau sửa.
- Ghép scope profile:notify của luồng admin decision vào cache token được giới hạn audience/scope. Test cache mới RED trước sửa; sau sửa giữ gọi owner từng request và token riêng theo scope.
- Fixture publisher dùng datasource tạo từ credentials ban đầu, giống các runtime role khác; không lấy lại mật khẩu đã được Npgsql che và không bật PersistSecurityInfo.

## Kiểm tra kết quả ghép fix vào feat

| Kiểm tra | Kết quả |
|---|---|
| Analysis .NET | 520/520,0 skip |
| Billing .NET | 32/32,0 skip |
| Worker .NET | 60/60,0 skip |
| M1 .NET | 61/61,0 skip |
| Tổng .NET | **673 pass,0 fail,0 skip**; DB/Rabbit/Azurite fixture riêng |
| AI | **290 pass,4 skip tùy chọn** cần datasets/artifact; không chứng nhận accuracy từ các skip |
| Web | 566 pass,5 skip; build pass |
| Script Python | 41 tests pass; security gate5 pass |
| Cấu hình | 68 PowerShell development checks; TLS6 tests; shared real-AI smoke controls pass |
| Migration | 48/48 cài mới và chạy lại pass |
| Review | Các vấn đề publisher login, scope notify, fixture credentials đã xử lý; không còn finding P1/P2 trong phạm vi review |

Raw logs/TRX ở `.review-evidence/s7-merge/`; các lần chạy sai fixture hoặc RED được giữ theo test/log riêng. Guard database không được nới để ép test pass: Billing dùng clone có tên test.

## Phạm vi bàn giao

Kết quả này là kiểm tích hợp source. Không tự chuyển Jira Done, không chứng nhận các gate hiệu năng/uptime còn thiếu, không triển khai runtime hoặc đổi BitLocker/model weights. `compose.security.yaml` và báo cáo SCRUM398 ngày01/12 ghim bộ image của candidate0190f09; chúng không tự chứng nhận image build từ merge mới. CI/release phải build/quét đúng artifact mới trước rollout.

Khi ghép tiếp develop phải giữ thay đổi mới của thành viên khác và kiểm lại phần giao nhau. Không xóa worktree chứa5 báo cáo handoff chưa commit; không force-push.

## Ghép tiếp vào develop

- Feature merge commit: **be1ce1e** (cha d642885 và0190f09).
- Develop trước bước2: **d2bd063**, giữ PR130 của M4 và tài liệu demo SCRUM420.
- So với feat đã kiểm, bước2 chỉ thêm12 tệp AI scripts/tests và tài liệu của develop; source .NET/web/migrations không đổi.
- AI trên staged tree develop: **293 pass,4 skip tùy chọn**. Script controls41 và PowerShell68 kiểm lại đều pass. Các673 test .NET/566 test web ở trên áp dụng cho cùng source .NET/web này.
- Đã xử lý lỗi ownership khi copy source vào container kiểm thử và giữ code modelA hiện hành. Không khôi phục dr_cnn_service/mock inference.
- Merge source không tự chứng nhận CI remote hoặc deployment. Các gate hiệu năng/uptime còn thiếu được giữ nguyên trạng thái, không tự chuyển Jira Done.
