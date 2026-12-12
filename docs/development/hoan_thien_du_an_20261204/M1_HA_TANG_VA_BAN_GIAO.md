# M1 — Hoàn thiện hạ tầng và bàn giao AURA

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Các checkbox là công việc đề xuất, chưa phải kết quả đã thực thi.

**Ngày đối soát:** 04/12/2026, Asia/Saigon.  
**Người phụ trách:** M1 — Nguyễn Trương Hậu.  
**Baseline:** develop@ae2da136d297d4f37f949fbbcfec2043f897ba6a.  
**Goal:** Bàn giao một bản phần mềm nghiên cứu chạy được, dựng lại được và truy vết đúng source, image, model, dữ liệu và kiểm thử.  
**Architecture:** Giữ kiến trúc hiện có. M1 chuẩn bị TEST từ đầu, hỗ trợ recovery tài chính với M2, rồi khóa candidate sau khi các luồng sản phẩm và kiểm thử tích hợp ổn định.  
**Tech Stack:** Docker Compose, PowerShell/Python release tooling, PostgreSQL, Redis, RabbitMQ, Azurite, .NET, Nginx/HTTPS.  
**Spec:** [SRS v0.2](../../requirements/srs_v0.2.md), [ADR-005](../../adr/ADR-005-shared-design-decisions-d1-d6.md).

> Tiến độ thực thi local: [báo cáo M1 ngày04/12](../m1_project_readiness_20261204.md) đã kiểm privacy restore với Redis, sửa key cleanup và bổ sung regression ledger. Các checkbox dưới đây giữ vai trò checklist kế hoạch; không tự coi phần ký nhận của M6/người nhận khác đã hoàn tất.

## 1. Thứ tự làm việc chung

| Đợt | Người chủ trì | Đầu ra cần bàn giao |
|---|---|---|
| A — bắt đầu ngay | M2 + M6 | Backend worklist/recovery/history và contract/quyền ổn định. |
| A — làm song song | M5, M4, M1 | M5 làm màn đã có API; M4 sửa hồ sơ AI; M1 chuẩn bị TEST và bộ bằng chứng. |
| B — sau API M2 | M5, M6 hỗ trợ | Nối lịch sử cá nhân, phân trang worklist và hoàn tất các hành trình web. |
| C — sau tích hợp | M6, cả nhóm sửa lỗi thuộc phần mình | E2E bốn vai trò, hai clinic, recovery, privacy và báo cáo trên cùng bản tích hợp. |
| D — chốt cuối | M1 + M6, người nhận khác | Build/gói cuối, kiểm máy sạch, diễn lại, ký nhận phạm vi và hạn chế. |

**M1 chuẩn bị từ đợt A, nhưng đóng bản bàn giao sau cùng.** Không chờ đến cuối mới chuẩn bị secrets, registry hoặc môi trường; cũng không khóa candidate trước các thay đổi chức năng.

## 2. Ràng buộc chung

- Phạm vi: FUNDUS, AI nghiên cứu có thể thiếu AVR, doctor review, clinic/campaign, báo cáo, Sandbox, Chat/FCM.
- Giữ ResNet34 A, RRWNet RITE, LU-Net và descriptor hiện hành; không tự promote checkpoint Kaggle.
- XTS-AES 128 tối thiểu theo sửa đổi đã chốt; TLS 1.2+. Không yêu cầu lại AES-256.
- Kết quả thiếu giữ null + reason; UNKNOWN không tự release/refund; quyền phải được kiểm hiện hành.
- Mọi bằng chứng ghi đúng SHA/tree/config và ranh giới phép đo. Không cộng test từ nhiều snapshot thành một lần chạy.
- Hiệu năng đang DEFERRED_BY_USER; không tự chạy lại benchmark hoặc đổi ngưỡng. SCRUM-373/clinical validation tiếp tục mở.
- Tài liệu này không cho phép dừng bộ dùng chung, đổi máy, xóa volume hoặc sửa ledger. Kiểm thử gây gián đoạn phải dùng fixture riêng và phối hợp chủ môi trường.
- Nhánh tính năng mới dùng feat/; sửa lỗi dùng fix/; không dùng codex/. Tài liệu bàn giao chưa đồng nghĩa cho phép merge/push.

## 3. Những phần đã có — giữ lại bằng chứng

[Báo cáo local R2](../m1_sprint8_local_completion_20261204_r2.md) đã ghi Chat hai tài khoản Firebase TEST thật, reconnect/revoke/regrant, Profile outage, FCM foreground/background/click thật, PDF được bảo vệ, security và rollback.

Các receipt đó có phạm vi riêng: native ở R2 là đọc lại kết quả cũ và tạo PDF mới, không phải inference mới. Hai tài khoản và một clinic không thay nghiệm thu bốn vai trò/hai clinic.

CI trên develop baseline đạt. Không mở lại lỗi Chat/FCM/PDF lịch sử đã được sửa chỉ vì báo cáo cũ còn dòng FAIL.

## 4. Công việc A — chuẩn bị TEST và hỗ trợ recovery

**Đọc trước:**

- [DurableUploadService.cs](../../../src/services/AURA.Analysis.Api/Upload/DurableUploadService.cs)
- [CreditSettlementService.cs](../../../src/services/AURA.Billing.Api/Services/CreditSettlementService.cs)
- [AnalysisSettlementWorker.cs](../../../src/services/AURA.Billing.Api/Services/AnalysisSettlementWorker.cs)
- [Runbook release](../m1_sprint8_release_runbook.md)

**Nhận từ M2:** danh sách tình huống reserve/Blob trước acceptance bị HOLD, transaction/fencing và quyết định authoritative cần có để kết thúc.

**Bàn giao cho M2:** cách truy vấn và đối soát reservation đúng tenant/analysis/generation/idempotency key; quy tắc CAPTURE/RELEASE và receipt có thể dùng trong test.

- [ ] Chuẩn bị fixture TEST riêng, secrets ngoài Git; ghi tài nguyên và phiên bản.
- [ ] Giữ credit khi outcome còn UNKNOWN; không sửa trực tiếp số dư để làm test qua.
- [ ] Cùng M2 kiểm crash trước acceptance, mất ACK, dedupe đổi và replay; mỗi tình huống phải có kết quả tài chính kiểm chứng được.
- [ ] Nếu UNKNOWN chưa phân giải được, ghi trạng thái vận hành cần xử lý và lý do; không báo đã hội tụ hoặc tự hoàn tiền.

**Đạt khi:** retry/reconciliation không double charge/refund; accepted data được bảo toàn; các ca có đủ bằng chứng kết thúc chỉ phát sinh một hiệu ứng tài chính.

## 5. Công việc B — kiểm privacy restore cùng M6

**Files:**

- [Restore-AuraDatabase.ps1](../../../scripts/backup/Restore-AuraDatabase.ps1)
- [Reconcile-PrivacyTombstones.ps1](../../../scripts/backup/Reconcile-PrivacyTombstones.ps1)
- [Test-PrivacyRestoreReconcile.ps1](../../../scripts/backup/Test-PrivacyRestoreReconcile.ps1)

Source cleanup Blob/token sau restore và CI PostgreSQL đã có. Phần cần thêm là integration với Redis thật; test restore hiện mặc định RedisConnection rỗng.

- [ ] Chuẩn bị cache có dữ liệu thuộc account sẽ xóa trong Redis fixture.
- [ ] Restore snapshot cũ, áp tombstone journal và owner cleanup trước khi mở traffic.
- [ ] Xác nhận Blob/token/cache đúng chủ thể được dọn; dữ liệu clinic/người khác và ledger retention không bị xóa nhầm.
- [ ] Chạy cleanup lần hai để xác nhận idempotency; ghi pending từng loại, không chỉ một cờ PASS.
- [ ] Thu lại bằng chứng storage thực tế của profile bàn giao nếu vị trí dữ liệu thay đổi. Không xuất recovery key.

**Đạt khi:** mở traffic sau restore không làm lộ hoặc tái xuất dữ liệu đã xóa; mọi pending có disposition rõ. M6 ký nhận phạm vi kiểm thử.

## 6. Công việc C — khóa candidate sau khi M2/M5/M4 tích hợp

**Files:**

- [create_candidate_manifest.py](../../../scripts/release/create_candidate_manifest.py)
- [release_candidate.py](../../../scripts/release/release_candidate.py)
- [install_candidate.py](../../../scripts/release/install_candidate.py)
- [rollback_candidate.py](../../../scripts/release/rollback_candidate.py)
- [Fresh-install runbook](../m1_sprint8_fresh_install_runbook.md)

**Nhận:** M2 contract/migration và regression; M5 production web; M4 registry/model/config; M6 receipt E2E và danh sách hạn chế.

- [ ] Chọn một source SHA/tree đã review; build và khóa đúng image digests, contract/model/config/migration hashes.
- [ ] Chạy required CI trên candidate; phân biệt required integration với optional artifact tests.
- [ ] Gắn kết quả frontend/AI/integration đã có vào manifest đúng provenance; chỉ chạy thêm phần thiếu hoặc đã đổi.
- [ ] Kiểm fresh/upgrade migration; không sửa migration đã áp dụng và không downgrade schema tùy tiện.
- [ ] Scan source, dependency và đúng image candidate; findings phải có owner và kết quả xử lý.
- [ ] Thử rollback ứng dụng tương thích, kiểm dữ liệu/schema/ledger trước-sau. Ghi thời gian thực, không suy từ lượt cũ.
- [ ] Ghi rõ source và image archive được chuyển bằng cách nào; candidate ZIP hiện có không tự chứa mọi thứ.
- [ ] Chỉ chuyển releaseReady khi đủ điều kiện thật; nếu còn gate phải hoãn thì ghi hạn chế và quyết định chấp nhận của nhóm, không tự đổi FAIL thành PASS.

## 7. Công việc D — người nhận khác dựng và diễn lại

- [ ] Người nhận dùng máy/VM sạch, không dùng lại volumes và image cache của fixture rồi gọi đó là máy sạch.
- [ ] Ghi riêng thời gian tải, load image, cấu hình, migration và smoke; ghi phần cứng, mạng và cache.
- [ ] Dựng bằng runbook và artifact đã khóa; secrets được nhận riêng.
- [ ] Người nhận diễn lại login → upload → trạng thái cuối → Result/PDF và Sandbox/Chat/FCM trong phạm vi thống nhất.
- [ ] M6 kiểm receipt, hashes và hạn chế; M1 sửa runbook nếu người nhận phải hỏi thao tác không có trong hướng dẫn.

**Không được ký thay người nhận.** Chưa có máy/người nhận thì giữ NOT_TESTED, không gọi local rehearsal là fresh-machine acceptance.

## 8. Kiểm tra và đầu ra bàn giao

Các lệnh dưới đây là kế hoạch chạy, không phải kết quả mới:

~~~powershell
python -m unittest discover -s scripts/release -p "test_*.py"
~~~

Required PostgreSQL/Billing/Worker suites dùng cách dựng fixture tại [workflow ADR005](../../../.github/workflows/adr005-postgres.yml); thiếu DB hoặc test bị skip không là PASS. Không chạy script cài/rollback trên bộ dùng chung chỉ để kiểm câu lệnh.

**Review focus:** restore tái xuất dữ liệu đã xóa; UNKNOWN bị release; rollback mất ledger; gói thiếu model/image; bằng chứng mang SHA khác candidate. Các mục 4–7 phải có assertion/receipt tương ứng.

**Bàn giao cuối cho cả nhóm:**

- [ ] Manifest + source/tree/image/model/config/migration identity.
- [ ] Required test/scan/install/rollback/smoke receipts đã lọc bí mật.
- [ ] Runbook cài và vận hành dùng được bởi người nhận khác.
- [ ] Danh sách hạn chế được chấp nhận; tách hiệu năng hoãn và gate khoa học.
- [ ] Xác nhận hoàn trả môi trường, không xóa volume hoặc để CA/test token tạm không được xử lý.

## 9. Khi nào phần M1 hoàn thành?

Khi các hành trình sửa bởi M2/M5 đã tích hợp, M6 nghiệm thu đúng phạm vi, M4 khóa hồ sơ AI hiện hành và người nhận dựng/diễn lại được bộ bàn giao. M1 không cần chờ model mới để làm các bước này.

**Tài liệu phối hợp:** [M2](M2_BACKEND_VA_PHUC_HOI.md), [M4](M4_AI_VA_TAI_LAP.md), [M5](M5_GIAO_DIEN_VA_DEMO.md), [M6](M6_PHAN_QUYEN_VA_NGHIEM_THU.md).
