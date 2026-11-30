# Release notes — AURA M1 Sprint 8, research candidate

**Ngày 30/11/2026 · nhánh `feat/m1-sprint8` · draft [PR124](https://github.com/CattyGame/XD-PMHDT/pull/124).** Chưa merge `develop`, chưa là release production/clinical. Lịch bàn giao trước 29/11 trong Jira là mốc kế hoạch đã qua; ngày tài liệu này không thay đổi mốc đó.

## Định danh và phạm vi

| Artifact | Identity / trạng thái |
|---|---|
| App đã chạy TEST | SHA `1f559e8a7f1e7403a42e4798800e38b3e58b07d0`, tree `160838239f9d02df6f58d9b740b0faaf0ffe68f3` |
| Installer tooling đã kiểm | `32c33e636ad64aa00bf2596bdcec509f7bc15729`; commit tài liệu tiếp theo không thay runtime app |
| Candidate ZIP đã thử | SHA-256 `7b219feca41d38ef15fa873389f9dfba3c0f0e3cc300879c18377993be3f5975`, 423.488.420 bytes, `releaseReady=false` |
| Offline image archive | `AURA_IMAGES_1f559e8_linux-amd64.tar`, SHA-256 `78af97e3da72be5926139f2a88f74da476d87660bcd0ff03958e9e8cc61fb4fc`, 1.227.672.064 bytes |

FUNDUS + Sandbox/TEST + explicit unavailable. UI/batch/review/report phục vụ quy trình nghiên cứu môn học; các kết quả tự động không được gắn duyệt bác sĩ nếu chưa có quyết định thực. Binary DR không là phân độ ICDR; OCT chưa được hỗ trợ. Kaggle APTOS ResNet34/RRWNet V4 là luồng đánh giá artifact khác, không được tự thay vào candidate này.

## Đã bổ sung trong nhánh

- Đóng gói source/contracts/model/config/migration/image inventory; preflight hash/ownership/profile trước mutation. [Release runbook](../development/m1_sprint8_release_runbook.md).
- Rollback TEST dừng/restart app images và kiểm actual identity, readiness, protected DB fingerprints; giữ volumes/ledger/history. [Evidence SCRUM-416](../development/m1_sprint8_scrum416_rollback_20261129.md).
- Cài TEST vào volumes mới; runtime roles, broker topology, private Blob, Firebase Identity/Profile, native upload/AI/PDF. Không nhận ngầm volume cũ; không log token/private config. [Evidence SCRUM-427](../development/m1_sprint8_scrum427_rehearsal_20261130.md), [operator runbook](../development/m1_sprint8_fresh_install_runbook.md).
- [SAD 4+1](../design/sad_v1.0.md), [ADR-005](../adr/ADR-005-shared-design-decisions-d1-d6.md) và OOP/source mapping thay các mô tả framework/kiến trúc cũ trong README.
- [Smoke SCRUM-428](../testing/m1_sprint8_scrum428_rehearsal_20261130.md): driver khóa candidate của fixture đã cài, ảnh lỗi không có tác dụng tài chính, Worker stop/start recovery, protected PDF/Blob và durable settlement/inbox; xem [runbook](../testing/m1_sprint8_smoke_runbook.md). Không rebuild application images hoặc coi đây là fresh-machine proof.
- [Demo SCRUM-422](../testing/m1_sprint8_scrum422_rehearsal_20261130.md): real Firebase/Sandbox API success/replay/failure và ledger đã đối soát; [runbook hai phiên](../testing/m1_sprint8_demo_runbook.md) tách DEV diagnostic, FCM accepted/device receipt/click và recording. Hai phiên/thiết bị và operator replay chưa xác nhận; [handoff status](../development/m1_sprint8_handoff_status_20261130.md) giữ các gate chưa đạt.

## Model/config đã đóng băng cho phép thử

| Artifact | SHA-256 |
|---|---|
| HRF binary ResNet34 `model.pt` | `fa7a72d4019d340de5a92c2ed94a4194f7a8acb38c1cc203f26a9d0dedc01bab` |
| RITE RRWNet `model.safetensors` | `32d93fa770f2f1c52359cc30ae524346043443b972b108974dbf524db8104485` |
| LUNetV2 OD `lunetv2_odc.onnx` | `f72f6c9ea2ade798b80539de77fa610bb6553bb0fd7fcb78d1e841982cae0b5f` |
| `runtime.json` | `a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa` |

Source version/hash trong kết quả và manifest mới là identity; tên model/card khác không thay cho kiểm bytes. Grad-CAM dùng crop 224×224; các chỉ số AVR native-pixel là kết quả nghiên cứu, không được biến ca thiếu số đo thành `0` hoặc `LOW`.

## Kết quả thực đo và giới hạn

| Phép thử | Kết quả đã ghi nhận | Chưa chứng minh |
|---|---|---|
| Rollback | 32,671 giây; tám bảng bảo vệ và schema fingerprint không đổi; đọc kết quả có quyền | Thay đổi schema/behavior giữa hai phiên bản: `src/infra/contracts` của current/target giống nhau |
| Cài vào volumes mới trên host hiện có | 136,547 giây; 13 image đã cache; 45 migration; một ảnh `COMPLETED`, `isMock=false`; PDF authorized200/anonymous401 | Máy/VM sạch, người nhận khác, cold download/load và Google browser callback/FCM |
| Offline image export verification | 13 OCI index identities +161 blob hashes khớp | Recipient image load; classic image store có thể không giữ cùng identity như containerd |
| Local package/rollback/install/entry controls | 42 checks ở SCRUM-427 | Unit fixtures không thay tích hợp PostgreSQL/HTTP thật hoặc kiểm thử lâm sàng |

Chi tiết lỗi cài R1/R2, lần sửa và evidence đều giữ trong báo cáo SCRUM-427. Không dùng thời gian retry trên volume đã có thay cho phép đo cài mới. `downloadSeconds=null` nghĩa chưa quan sát, không là 0 giây.

## Gate còn mở và rollback

- **SCRUM-416 / SCRUM-427:** diễn tập có bằng chứng nhưng phụ thuộc/release acceptance chưa chốt; cần người nhận dùng [fresh-install runbook](../development/m1_sprint8_fresh_install_runbook.md).
- **At-rest:** [sửa đổi được người dùng chấp thuận 30/11](../requirements/nfr9_xts128_amendment_20261130.md) chuyển yêu cầu volume sang XTS-AES 128, chấp nhận XTS-AES 256. Output C/D cũ phù hợp cipher mới; collector mới vẫn `NOT_TESTED` vì thiếu quyền quản trị, cần mapping storage/evidence target. Không cần nâng Windows hoặc đổi cipher; backup/token AES-256 giữ nguyên.
- **Hiệu năng Sprint 7:** resolver p95 khoảng8,4–8,6ms so với mục tiêu5ms; lượt bốn worker khoảng22,37s so với20s là số đo trước đây, chưa có phép đo mới ở task này.
- **Security:** 143 finding High/Critical của image inventory trước chưa có waiver/closure; tài liệu này không thay một fresh vulnerability scan cho image candidate.
- **SCRUM-373:** Iowa bias/scientific acceptance độc lập còn mở; không gọi validation metric hoặc smoke inference là chứng nhận lâm sàng.
- **RTM:** xem [checklist M1](../testing/w8_m1_architecture_acceptance.md), [RTM v0.1](../requirements/requirements_traceability_matrix_v0.1.md), [M4 acceptance](../testing/w8_m4_rtm_and_acceptance_verification.md). Chưa có gói SRS/RTM v0.2 trong checkout để nghiệm thu toàn bộ yêu cầu.

Rollback phải dùng manifest target đã xác minh và điều kiện compatibility theo runbook; không xóa volume, rewrite ledger hoặc chạy down migration tùy ý. Thay model/config cần artifact verification và bằng chứng riêng, không chép đè weights để “nâng phiên bản” trong im lặng.
