# M1 Sprint 8 — đối soát local ngày 04/12/2026

> Bổ sung R2: [bản sửa và xác minh local mới](m1_sprint8_local_completion_20261204_r2.md) đã kiểm Chat/reconnect/revoke/regrant và FCM click thật trên7ba86b1. Các FAIL, hash và giới hạn của lượt fbe1151 dưới đây giữ nguyên lịch sử.

Runtime được thử là `fbe11516b456ff92c7cb2e508cd3580f4a1c4a9f`, tree `76767f6f3db6606241f3bb364755ff3e86f0377f`, tích hợp `develop@c7af78bc9e36d3abe1b061360ae9f7f54d66e680`. Commit tài liệu sau đó không được coi là một lượt build runtime mới. [Draft PR #135](https://github.com/CattyGame/XD-PMHDT/pull/135) chưa merge; báo cáo này không chuyển Jira sang Done.

## Các sửa đổi đã triển khai

- Gateway và Notification đặt `UseWebSockets()` trước xử lý xác thực query token của SignalR. Nginx bỏ query khỏi access log, tắt buffering và error log riêng cho `/hubs/` để bearer không lọt vào log của đường này. Bộ kiểm tra transport được đưa vào CI.
- Nâng `websocket-driver` từ 0.8.1 lên 0.8.2 để xử lý HIGH `CVE-2026-140000`; không thêm waiver để vượt gate.
- FCM chờ đúng service worker của registration chuyển sang `activated` trước khi đăng ký push. Có giới hạn chờ, xử lý worker bị loại và dọn listener/timer; không dùng `serviceWorker.ready` của scope khác.
- Fixture HTTPS khai báo đúng `Notification__PublicBaseUrl=https://localhost:5198`. Lượt dùng nhầm HTTP đã tạo delivery job lỗi và được giữ lại, không gọi provider accepted là thiết bị đã nhận.

## Trạng thái từng task

| Task | Đã có bằng chứng | Chưa đủ để Done |
|---|---|---|
| SCRUM-416 | Khóa source/tree, 13 image, 4 model, 52 migration; 6 workflow CI đạt, 678 test PostgreSQL đạt/0 bỏ qua; scan source/13 image có 0 blocker/0 waiver; rollback 36,453s giữ dữ liệu/schema | Gói vẫn DRAFT; acceptance và hiệu năng theo phạm vi đầy đủ chưa nghiệm thu |
| SCRUM-417 | SAD, trạng thái bàn giao và runbook cập nhật đúng bản đã thử; không thay các hash lịch sử | Review/chốt nhóm và prerequisite 416 |
| SCRUM-427 | Migration mới trên DB cô lập và nâng cấp DB fixture; ảnh native/PDF thật trên local | Chưa có máy/VM sạch và người nhận khác; dùng lại volume R2 không phải máy sạch. Chưa có phép đo cold download/load/setup của bản mới trên máy khác |
| SCRUM-428 | Source mới: native IM000004, Worker dừng/tiếp tục, kết quả `isMock=false`, ResNet34 A/FOV384; một result/capture/inbox; replay không nhân đôi; PDF thật và anonymous401 | Phạm vi smoke không thay toàn bộ journeys/benchmark; phụ thuộc nghiệm thu 416/427 |
| SCRUM-422 | Sandbox success/replay/failure/ownership; Chat hai tài khoản Firebase thật gửi hai chiều/đọc/dedup; FCM thật foreground và SW nhận khi đóng tab AURA | Click toast Windows chưa xác minh; user không thấy/mở được. Lượt Chat mới chưa hoàn tất reconnect/revoke do đóng stream khi không xác minh được authority; người nhận khác chưa diễn lại |

Jira đọc ngày 04/12: cả năm task vẫn **To Do**. Phân biệt triển khai mã nguồn, kiểm thử local và nghiệm thu task; không tự ký nhận thay người vận hành.

## Bằng chứng và giới hạn

[Bộ receipt đã lọc](../testing/evidence/m1_sprint8_20261204/SUMMARY.json) ghi đúng SHA và loại kiểm thử. CI checkout merge `5300d04db603c80a1870bfe3d1fc6eb6305e3c1a` có cùng tree với runtime; không đổi tên merge SHA thành head SHA. Bốn bộ TRX: Analysis523, Billing34, M1Regression61, Worker60. Các cờ `NOT_RUN` của những gate khác được giữ nguyên.

- Native thành công mất 124,062 giây, không phải phép đo SLO. Ảnh dùng lại trong một hồ sơ phần mềm TEST mới; không tuyên bố đó là bệnh nhân lâm sàng độc lập. IM000023/IM001031 bị quality gate từ chối; giữ kết quả `LOW_QUALITY`, không sửa pixel/ngưỡng hoặc gán kết quả giả. Lượt ví hết credit bị từ chối trước admission cũng được giữ.
- Chat dùng SDK Firebase custom-token thật của hai tài khoản TEST có sẵn, không dùng authority mock và không phải thao tác đăng nhập Google popup. Lượt đầy đủ trước đó trên source `004db66` đã đạt; thay đổi sang `fbe1151` chỉ ở worker FCM và test. Tuy nhiên lượt mới có timeout authority và fail-closed nên **không dùng phép tương đương source để đổi receipt FAIL thành PASS**. Không nới timeout/bỏ kiểm quyền để demo chạy qua.
- FCM foreground có `onMessage` thật; background được quan sát bằng `getNotifications()` của service worker sau khi đóng mọi tab AURA, trình duyệt vẫn mở. Điều này không chứng minh banner Windows hoặc click. `realDeviceFcmVerified=false`, `operatorReplayConfirmed=false`; device TEST đã unregister204.
- Vitest toàn bộ sau vá dependency: 567 đạt, 5 bỏ qua là các kiểm thử phụ thuộc artifact lịch sử; không gọi đây là lượt zero-skip. Bộ kiểm tra service worker mới: 4/4; nhóm focused15/15 và build web đạt. CI của runtime fbe1151 là bằng chứng mới riêng.
- Giữ ResNet34 A, RRWNet RITE, LU-Net và AVR descriptor serving hiện hành; không đưa checkpoint RRWNet Kaggle vào serving. `clinicalValidation=false`, SCRUM-373/Iowa còn mở. Resolver <5ms còn hạn chế; đo lại được người dùng hoãn.

## Artifact và khôi phục môi trường

Gói local mới: `.review-evidence/m1-sprint8-local-20261204/bundle-evidenced/candidate.zip`, **423.680.956 bytes**, SHA-256 `ccffc2bc373dbbf5df4bd2d7d449c8995c763ae04832779bdd208e3fb185b5b3`. Gói nhúng model bytes, manifest và TRX thực; **không chứa source archive hoặc Docker image archive**, không chứa secrets. Người nhận phải nhận đúng source commit và vận chuyển image riêng. Không lấy archive image cũ ngày02/12 cho runtime này.

`releaseReady=false` vẫn đúng: các gate `ai-tests`, `ai-validation`, `end-to-end`, `frontend-journeys`, `frontend-tests` chưa được gắn đầy đủ vào gói, acceptance chưa được ký. Một smoke local hoặc CI workflow xanh không tự điền các gate này. Không sửa cờ trong manifest để vượt kiểm tra.

Rollback thử từ fbe1151 về 004db66 với migration/contract/model/config tương thích, sau đó khôi phục đúng 13 image fbe1151; không downgrade schema. Đây là rollback ứng dụng TEST, không chứng minh mọi thay đổi nghiệp vụ tương lai đều tương thích.

Sau kiểm thử, fixture riêng đã dừng đủ13 container, không còn job active và không xóa volume. Bộ dùng chung `aura-resnet34-a` đã được khởi động lại13/13, xác minh cùng container IDs/image IDs/mounts. CA `AURA M1 isolated transport fixture CA` đã được gỡ khỏi `CurrentUser/Root`, còn0 bản theo thumbprint đã duyệt; không sửa chứng chỉ khác. Receipt khôi phục và gỡ CA có trong bộ bằng chứng.

## Người nhận cần thực hiện tiếp

1. Theo [fresh-install runbook](m1_sprint8_fresh_install_runbook.md) trên máy/VM sạch, nhận secrets qua kênh riêng; ghi phần cứng, cache, thời gian tải/load/setup riêng và đối chiếu đúng artifact hashes.
2. Theo [demo runbook](../testing/m1_sprint8_demo_runbook.md), diễn lại Chat reconnect/revoke; ghi rõ dependency timeout nếu có, không hiểu thông báo fail-closed là quyết định thu hồi assignment đã commit.
3. Bằng trình duyệt bình thường có quyền thông báo Windows, kiểm foreground, background và **bấm toast thật** khi đã logout: mở đường được bảo vệ và yêu cầu đăng nhập; kiểm thêm sai tài khoản/quyền đã thu hồi. Không thay việc click bằng mở URL trực tiếp rồi ký PASS.
4. Chốt review nhóm, prerequisite và hạn chế được chấp nhận trước khi chuyển Jira/merge. Các receipt DRAFT không phải quyết định release production.
