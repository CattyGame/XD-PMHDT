# M1 Sprint 8 — trạng thái bàn giao hiện hành, 02/12/2026

> Hồ sơ lịch sử của candidate 02/12. [Trạng thái hiện hành ngày 04/12](m1_sprint8_handoff_status_20261204.md) bổ sung source, 52 migrations và kết quả browser/FCM; không chuyển các số đo dưới đây sang candidate mới.

Nhánh `fix/m1-sprint8-completion` tích hợp develop5ce676a, giữ công việc M2/M4/M5/M6. Các key là Jira thật; thứ tự khác placeholder của kế hoạch cũ.

## Theo từng task

| Task | Source/tooling hiện hành | Điều kiện còn cần bằng chứng |
|---|---|---|
| [SCRUM-416](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-416) | Candidate R2 khóa13 image/4 model/50 migrations; scan0 blocker, rollback33,938s giữ dữ liệu/schema | Required release acceptance/TRX chưa gom đủ; capacity/performance đo lại được hoãn. Giữ DRAFT; rollback chưa thử thay đổi phiên bản nghiệp vụ |
| [SCRUM-417](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-417) | SAD4+1/ADR/release notes/runbooks A384/AI1.4/50 migrations/SRS-RTMv0.2 và report/hash runtime đã cập nhật | Review/chốt nhóm và prerequisite416 |
| [SCRUM-427](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-427) | Installer191,250s PASS trên volume mới; đã xuất archive image, candidate và hash | Máy/VM sạch/người nhận khác, transfer/download/load đo riêng; chưa kiểm cold import trên máy khác |
| [SCRUM-428](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-428) | Smoke60,406s PASS: native result/PDF/private access, ảnh lỗi, Worker recovery, settlement/inbox và replay | Nghiệm thu phạm vi task/prerequisite416; smoke không thay benchmark hoặc toàn bộ UI journeys |
| [SCRUM-422](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-422) | Sandbox API success/replay/failure PASS, runbook và receipt template đã có | Hai account/browser, chat/reconnect/revoke và FCM foreground/background/click; fixture web chưa có VAPID key |

Jira được đọc ngày02/12: cả5task **To Do**; không tự chuyển trạng thái từ báo cáo này. Source có triển khai, trạng thái Jira không thay thế kiểm source hoặc acceptance.

## Việc đã kiểm trong lượt hoàn thiện

- **69 release controls PASS**, contract validator9 OpenAPI PASS, volume policy test doubles PASS; CI6 workflow của PR head `ce69ef7` thành công.
- RED/GREEN cho AI1.4/profileA384, HTTPS web probe, TEST-only rollback và xác minh phục hồi sau deadline; review độc lập đã kiểm ba lỗi sửa bổ sung.
- Runtime R2 cài đặt/smoke/Sandbox/rollback PASS; scan source và13 image có0 blocker/0 exception. [Báo cáo đầy đủ](../testing/m1_sprint8_runtime_rehearsal_20261202.md) và [SUMMARY/hash](../testing/evidence/m1_sprint8_20261202/SUMMARY.json) giữ đúng phạm vi từng phép thử.
- R1 có lỗi HTTP khi smoke chạy cùng scan và web dùng cache OpenSSL cũ; giữ nguyên bằng chứng FAIL. Rebuild không cache, scan lại và chạy tuần tự trên project/volume R2 mới; không sửa report cũ.

[Release notes hiện hành](../releases/m1_sprint8_research_candidate_20261202.md) khóa artifact serving; [bộ báo cáo30/11](m1_sprint8_handoff_status_20261130.md) giữ historical identity.

## Ràng buộc thực thi

Máy hiện có12GB RAM. Theo phép dừng/khởi động lại đã được người vận hành chấp thuận, bộ AURA dùng chung đã được khôi phục13/13 container với cùng IDs/image/mounts; không xóa volume. Hai fixture R1/R2 đã dừng, volume và report được giữ. Mọi lượt sau vẫn cần ownership/prefix riêng và không chạy scan/build nặng đồng thời smoke.

Hiệu năng resolver <5ms còn known limitation, **đo lại được hoãn**. Không đổi SRS hoặc dùng fake handler timing làm live SLO. SCRUM-373 OPEN, clinicalValidation=false; XTS-AES128 amendment đã chốt, không yêu cầu Windows Pro/AES256.

## Người nhận làm gì

1. Nhận exact candidate/source/image/model/config/migration hashes, vật liệu private qua kênh riêng.
2. Làm theo [fresh-install runbook](m1_sprint8_fresh_install_runbook.md); ghi phần cứng/cache/download/load/setup, health/readiness/native sample/private PDF, artifact/hash báo cáo.
3. Thực hiện [demo runbook](../testing/m1_sprint8_demo_runbook.md) với hai phiên thật; điền [receipt template](../testing/m1_sprint8_demo_receipts.template.json) chỉ theo quan sát, không sửa operatorReplayConfirmed/realDeviceFcmVerified trước khi làm.
4. Phân biệt kết quả source, unit, CI, runtime và operator. Khi thiếu evidence, giữ PENDING/NOT_TESTED hoặc known limitation, không đổi cờ để vượt gate.

Không tự merge develop, thay model bằng checkpoint Kaggle, ký thay bác sĩ/người nghiệm thu hoặc gọi video là live.
