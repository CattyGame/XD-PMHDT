# M1 Sprint 8 — hoàn thiện và xác minh local, R2 ngày 04/12/2026

Các phần local còn thiếu của Chat/FCM đã được sửa và kiểm bằng dịch vụ thật. Runtime: `7ba86b1e30e2cb9aec69f5b5f7ff546ace72f3a0`, tree `c9e0ee87374340554cb6ad4ebc9f02e54e63db83`, 13 image được khóa ID, 9 image ứng dụng xác minh source labels. [Draft PR #135](https://github.com/CattyGame/XD-PMHDT/pull/135) chưa merge. Commit tài liệu sau runtime không phải lượt build mới.

## Bản sửa

Sau `AccessRevoked`, Workspace giữ cuộc trò chuyện trong `revokedIds` của phiên. Nút tải lại chỉ lấy danh sách, không gỡ trạng thái này, khiến người dùng không mở lại được dù quyền đã được cấp lại hoặc dịch vụ đã hồi phục.

Nút **Kiểm tra quyền lại** dọn view cũ, yêu cầu danh sách được máy chủ cấp quyền lại và tạo Thread mới. Nó không khôi phục bản nháp cũ và không cấp quyền từ client. API trả403/503 vẫn không mở lịch sử/composer. Không thay timeout2s của monitor, positive-cache authority hoặc chính sách chặn truy cập khi không xác minh được quyền.

TDD: ba test mới thất bại trước sửa; sau sửa **7/7 đạt**, build production web đạt. Review độc lập chạy lại7/7 và không phát hiện lỗi chặn. Test component dùng mock transport; các receipt browser dưới đây là kiểm thử riêng với dịch vụ thật.

## Kết quả thực tế

| Phép kiểm | Kết quả / giới hạn |
|---|---|
| Chat hai tài khoản | Hai phiên Firebase TEST thật, gửi hai chiều, peer read cursor, replay cùng intent chỉ lưu một tin: PASS |
| Offline/reconnect | Đồng bộ tin bỏ lỡ đúng một lần, giữ bản nháp RAM khi chỉ mất kết nối: PASS |
| Thu hồi quyền | Sau DELETE assignment thật, token cũ đọc/gửi403, composer/history bị dọn, assignment TEST được khôi phục: PASS |
| Nút kiểm tra quyền lại | Khi assignment vẫn bị thu hồi: không mở lại; sau grant thật và lấy danh sách mới: mở được, bản nháp cũ rỗng: PASS |
| Mất dịch vụ Profile | Dừng container Profile thật: đọc và gửi503; khởi động lại rồi đồng bộ được: PASS. Lượt này socket đóng mà không nhận được event revoke, nên bản nháp RAM được giữ như mất kết nối, không gọi đó là sự kiện thu hồi đã xác nhận |
| FCM foreground | SDK nhận push thật và UI hiện thông báo: PASS |
| FCM background/click | Đóng mọi tab AURA, trình duyệt vẫn chạy; SW nhận thông báo. Người dùng xác nhận bấm toast Windows; trang mở đúng same-origin và yêu cầu đăng nhập sau logout: PASS. Device TEST unregister204 |
| Native/PDF | Đọc lại kết quả non-mock đã xử lý trên fbe1151 bằng runtime mới, kiểm đúng ResNet34 A; tạo PDF snapshot mới, đọc có quyền200/anonymous401: PASS. Không gọi đây là lượt inference mới |
| CI | Cả6 workflow của7ba86b1 thành công; TRX thực: Analysis523 + Billing34 + M1Regression61 + Worker60 = **678 đạt, 0 bỏ qua** |
| Security | Source/Python constraints và13 image hiện hành:15 reports, **0 blocker, 0 exception**. NuGet thuộc CI riêng; receipt local không đổi `nugetAudit=NOT_TESTED` thành đã quét |
| Rollback |7ba86b1 → fbe1151: **27,453 giây**, cùng migration/contract/model/config, giữ8 bảng đối soát và schema. Sau thử đã khôi phục13 image7ba86b1 |

`uiRevokeElapsedMs=4519` là khoảng từ lúc driver bắt đầu gọi DELETE đến lúc thấy UI dọn, không phải phép đo độc lập từ timestamp transaction commit. Không dùng smoke này thay SLO hoặc benchmark.

[SUMMARY và hash từng receipt](../testing/evidence/m1_sprint8_20261204_r2/SUMMARY.json) phân biệt đúng loại kiểm thử. CI checkout merge `dec6729419a780bd13c96a74f3c1fd9636d1f91a` có cùng tree với runtime, không bị đổi tên thành head SHA. Các thay đổi từ fbe1151 chỉ thuộc docs và hai file trang/test Chat; backend, AI và52 migration entries không đổi bytes.

## Artifact và trạng thái task

Candidate local mới: `.review-evidence/m1-sprint8-local-20261204-r2/bundle-evidenced/candidate.zip`, **423.680.845 bytes**, SHA-256 `042d6e2900743cae07fc551484978710ec2481e4e8ccbef92860b5f66b0d6d71`. Nhúng model/manifest/TRX thực; source và Docker image archive phải vận chuyển riêng. Không dùng archive image cũ ngày02/12 cho bản này.

| Task | Phần trên local | Điều kiện nghiệm thu còn lại |
|---|---|---|
| SCRUM-416 | Candidate/tooling, source/image/model locks, CI/TRX, security, rollback đã kiểm | Vẫn DRAFT; chưa gom đủ mọi gate vào manifest và acceptance chưa ký |
| SCRUM-417 | SAD/runbook/trạng thái khớp runtime và bằng chứng mới | Review/chốt nhóm, prerequisite416 |
| SCRUM-427 | Bộ cài và gói DRAFT đã chuẩn bị; không gán lại phép đo máy sạch từ rehearsal cũ | Máy/VM sạch và người nhận khác, cold transfer/load/setup đo riêng |
| SCRUM-428 | Pipeline native/Worker/settlement đã kiểm trước; backend không đổi; readback/PDF trên runtime mới đạt | Nghiệm thu prerequisite416/427; không diễn giải thành toàn bộ business journeys đã ký |
| SCRUM-422 | Luồng local Sandbox baseline + Chat/reconnect/revoke/regrant và FCM foreground/background/click thật đã kiểm | Thành viên khác diễn lại toàn bộ và chốt receipt; một lần operator bấm toast không thay toàn bộ replay độc lập |

`releaseReady=false` giữ nguyên. Các gate `ai-tests`, `ai-validation`, `end-to-end`, `frontend-journeys`, `frontend-tests` chưa được gắn đầy đủ vào gói và acceptance chưa ký; CI xanh không tự biến chúng thành PASS. Bốn required PostgreSQL suites không skip; các optional artifact tests lịch sử của frontend đã ghi phạm vi ở [báo cáo trước](m1_sprint8_handoff_status_20261204.md). Không tự chuyển Jira Done hoặc merge develop.

Hiệu năng được chủ dự án hoãn đo lại, ngưỡng không đổi. SCRUM-373/Iowa còn mở, `clinicalValidation=false`; không đưa checkpoint Kaggle mới vào serving. Những việc này không được che bằng receipt local.

## Đã trả môi trường

Fixture riêng dừng13/13 sau khi xác minh không job active; mọi volume/dữ liệu được giữ. Bộ dùng chung `aura-resnet34-a` đã được mở lại13/13, cùng container IDs/images/mounts. CA AURA tạm đã gỡ, còn0 bản theo thumbprint đã duyệt; người dùng cũng xác nhận gỡ. Không tắt TLS, không sửa chứng chỉ khác.

Giữ receipt FAIL và hash cũ: harness outage đầu tiên đòi event `AccessRevoked` luôn được giao dù socket có thể bị abort; lần kiểm sau xác minh trực tiếp503 đọc/gửi và sự phục hồi, không giả phát event. Report download cũ đã hết hạn (đối soát DB) và trả404; snapshot mới được tạo qua API và kiểm quyền bình thường. Không sửa dữ liệu/snapshot cũ để làm test đạt.
