# M1 Sprint 8 — trạng thái bàn giao hiện hành, 02/12/2026

Nhánh `fix/m1-sprint8-completion` tích hợp develop5ce676a, giữ công việc M2/M4/M5/M6. Các key là Jira thật; thứ tự khác placeholder của kế hoạch cũ.

## Theo từng task

| Task | Source/tooling hiện hành | Điều kiện còn cần bằng chứng |
|---|---|---|
| [SCRUM-416](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-416) | Candidate/rollback guards, A384/AI1.4/current contracts/migrations đã đồng bộ | Build/pin artifact mới, scan/required gates và rollback trên candidate tương thích; historical32,671s không chuyển SHA |
| [SCRUM-417](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-417) | SAD4+1/ADR/release notes/runbooks cập nhật A384,50 migrations, SRS/RTMv0.2, privacy và current scope | Review nhóm, identity artifact cuối và prerequisite416; không cần tái tạo tài liệu v0.2 bên ngoài repo |
| [SCRUM-427](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-427) | Installer kiểm version1.4/auth/profileA, archive/model/ownership, TLS; bộ hướng dẫn người nhận đã có | Diễn tập candidate mới; máy/VM sạch/người nhận khác, đo transfer/load/setup riêng. New volumes trên host cũ không là clean machine |
| [SCRUM-428](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-428) | Business smoke bind A384/hash, real native result/PDF, invalid image, Worker recovery và settlement/replay | Runtime trên cùng candidate cuối, scopes/bytes/recovery thực; không lấy unit fixture làm live evidence |
| [SCRUM-422](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-422) | Runbook hai phiên, Sandbox/chat/revoke/FCM và receipt template, fallback có nhãn | Receipt đúng candidate của hai session/account và device foreground/background/click; người khác diễn lại |

Jira được đọc ngày02/12: cả5task **To Do**; không tự chuyển trạng thái từ báo cáo này. Source có triển khai, trạng thái Jira không thay thế kiểm source hoặc acceptance.

## Việc đã kiểm trong lượt hoàn thiện

- 62 release/entry/report controls baseline sau merge đã đạt trước các thay đổi mới.
- RED đã tái hiện installer API1.3 cũ, profile HRF/implicit và geometry224 có thể qua guard; sửa tối thiểu và các ca mục tiêu GREEN.
- RED/GREEN riêng cho HTTPS loopback, giữ origin và certificate verification.
- Kết quả suite cuối và runtime sẽ bổ sung theo run thật; đoạn này không tạo PASS cho việc chưa chạy.

[Release notes hiện hành](../releases/m1_sprint8_research_candidate_20261202.md) khóa artifact serving; [bộ báo cáo30/11](m1_sprint8_handoff_status_20261130.md) giữ historical identity.

## Ràng buộc thực thi

Máy hiện có12GB RAM, bộ AURA dùng chung đang chạy. Không chạy thêm full stack/build nặng khi thiếu headroom; chỉ dừng/khởi động lại bộ dùng chung theo phạm vi được người vận hành chấp thuận, giữ volumes/dữ liệu. Mọi fixture cần ownership labels và prefix riêng.

Hiệu năng resolver <5ms còn known limitation, **đo lại được hoãn**. Không đổi SRS hoặc dùng fake handler timing làm live SLO. SCRUM-373 OPEN, clinicalValidation=false; XTS-AES128 amendment đã chốt, không yêu cầu Windows Pro/AES256.

## Người nhận làm gì

1. Nhận exact candidate/source/image/model/config/migration hashes, vật liệu private qua kênh riêng.
2. Làm theo [fresh-install runbook](m1_sprint8_fresh_install_runbook.md); ghi phần cứng/cache/download/load/setup, health/readiness/native sample/private PDF, artifact/hash báo cáo.
3. Thực hiện [demo runbook](../testing/m1_sprint8_demo_runbook.md) với hai phiên thật; điền [receipt template](../testing/m1_sprint8_demo_receipts.template.json) chỉ theo quan sát, không sửa operatorReplayConfirmed/realDeviceFcmVerified trước khi làm.
4. Phân biệt kết quả source, unit, CI, runtime và operator. Khi thiếu evidence, giữ PENDING/NOT_TESTED hoặc known limitation, không đổi cờ để vượt gate.

Không tự merge develop, thay model bằng checkpoint Kaggle, ký thay bác sĩ/người nghiệm thu hoặc gọi video là live.
