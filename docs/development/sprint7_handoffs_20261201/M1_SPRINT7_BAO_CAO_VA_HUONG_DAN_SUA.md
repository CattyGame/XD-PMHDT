# M1 — Rà soát và bàn giao từng task Sprint 7

**Thành viên:** Nguyễn Trương Hậu. **Cập nhật:** 02/12/2026, UTC+7.  
**Snapshot:** `develop@dcfe5667ec3de3591b8f989b804b1a8897109981`. Jira đọc lại ngày 02/12: SCRUM-398–401 đều **In Progress**. Báo cáo này thay nội dung rà soát ngày 01/12; không sửa source hoặc trạng thái Jira.

## 1. Kết luận từng task

| Task | Phần đã xác minh | Phần còn lại |
|---|---|---|
| [SCRUM-398 — Security](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-398) | Có sửa TLS/harness, dependency và image bảo mật; bằng chứng XTS-AES 128 C/D; security CI cây tích hợp đạt | Rebuild/scan artifact sau tích hợp trước rollout; không dùng image lock cũ thay source mới |
| [SCRUM-399 — Backup/restore](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-399) | Restore DB + 1.274 private objects + một PDF vào target mới/có dữ liệu; kiểm hash và lỗi khóa/tamper/target | Kiểm thêm erase → restore snapshot cũ → áp journal; có khoảng trống dọn blob/token nêu mục 3 |
| [SCRUM-400 — Capacity/resolver](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-400) | Có tải đọc, pool/resource budget, resolver thật và số đo cold/warm | Resolver dưới tải **6,5139 / 5,8304 ms**, chưa đạt warm p95 <5 ms; **đã thống nhất hoãn đo lại** |
| [SCRUM-401 — Load/fault/recovery](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-401) | Hai batch 100 ảnh, một/bốn worker; finance/replay/recovery có bằng chứng TEST | Chưa phải live bốn vai trò trên artifact cuối; FCM transport giả không chứng minh thiết bị nhận; không có soak dài hạn |

**Quyết định đã chốt:** bàn giao source trên develop để thành viên làm tiếp; giữ hạn chế hiệu năng, đo lại khi hoàn thiện dự án. Không đổi SRS <5 ms, không cache quyền hiện hành để làm đẹp benchmark, không tự chuyển cả bốn task Done.

## 2. SCRUM-398 — Phần đã sửa và việc cần làm trước rollout

### Đã có bằng chứng

- Người dùng đã chọn **XTS-AES 128** cho storage máy môn học; amendment ở `docs/requirements/nfr9_xts128_amendment_20261130.md`. Bằng chứng quản trị ngày 01/12: C/D 100%, Protection On; Docker VHDX nằm trên D, bind mounts trên ổ đã mã hóa. Không yêu cầu nâng Windows Pro/AES-256 theo báo cáo cũ nữa.
- `scripts/release/Test-AuraAtRestEncryption.ps1` chỉ đọc trạng thái; mã hóa backup giữ chính sách riêng. BitLocker host không tự chứng minh mọi storage bên ngoài được mã hóa.
- `websocket-driver` được nâng 0.8.1 qua override/lockfile. Recipe Azurite và các image nền đã cập nhật package OpenSSL; fresh scan đúng 13 image candidate trước tích hợp đạt 0 blocker, 0 exception.
- CI tại `e81f3e9`: [AURA CI](https://github.com/CattyGame/XD-PMHDT/actions/runs/46839470262), [ADR005 PostgreSQL](https://github.com/CattyGame/XD-PMHDT/actions/runs/46839474660), [Security](https://github.com/CattyGame/XD-PMHDT/actions/runs/46839479324) đều success. Runtime source từ e81f3e9 tới snapshot hiện tại không đổi; phần tài liệu/release verifier mới được kiểm riêng trong lượt này.

### Còn sai/thiếu ở đâu

`compose.security.yaml` đang pin image của snapshot M1 trước tích hợp M6. Đây là **cảnh báo artifact**, không phải chứng minh container hiện chạy đã được vá theo source mới. Analysis, Billing, Identity, Notification, Profile và web đã đổi sau snapshot image đó.

Hai console harness cũ còn hardcode endpoint/chuỗi DB:
`tests/AURA.Billing.ReservationChecks/Program.cs:524` và
`tests/AURA.E2E.ReconciliationChecks/Program.cs:20`.
Không chạy chúng lên DB nhóm. Thông tin tài khoản/chuỗi kết nối không được chép sang báo cáo gửi người khác.

### Hướng hoàn thiện

1. Pull baseline develop; tính năng mới dùng feat, sửa lỗi dùng fix; giữ phần việc của thành viên khác.
2. Trước rollout, build các service thay đổi, pin revision/tree và model/config/migration; scan **đúng image ID/digest mới** bằng DB scanner mới. Không chép kết quả scan cũ sang image mới.
3. Refresh image lock/candidate manifest sau kiểm; giữ rollback artifact đã biết tốt. Không rollout chỉ vì Compose config hợp lệ.
4. Với harness cũ: ưu tiên suite CI thay thế đã có. Nếu vẫn dùng console runner, đọc endpoint/DB từ env, thêm guard target disposable và bỏ credential hardcode; test thiếu env/wrong target phải dừng trước ghi.
5. Không kết luận lại container exit 139 từ log cũ nếu chưa tái hiện trên runtime mới.

**Điều kiện chốt:** đúng yêu cầu mã hóa đã sửa, TLS/secret/dependency/image gate có bằng chứng gắn artifact, không còn blocker bảo mật trong phạm vi chốt. CI PASS không đồng nghĩa đã rollout bộ AURA dùng chung.

## 3. SCRUM-399 — Restore và khoảng trống privacy mới cần phối hợp

### Bằng chứng được giữ

RTO fresh **289,76 s**, populated **232,71 s**, đều dưới 12 phút; snapshot đã bảo vệ không mất record. Một probe ghi sau snapshot bị mất là giới hạn RPO thực tế, không phải RPO0 vô điều kiện. Nguồn: `docs/testing/m1_sprint7_acceptance_20261202.md`.

### P2 — Journal chưa hoàn thành side effect sau restore

Đọc chuỗi caller:

- `scripts/backup/Restore-AuraDatabase.ps1:84` áp journal sau khi phục hồi private assets.
- `scripts/backup/Reconcile-PrivacyTombstones.ps1:143` gọi hàm SQL Analysis; hàm tạo hàng trong `analysis.privacy_blob_deletions`.
- Xóa bytes và invalidation cache thực tế nằm tại `AnalysisPrivacyService.cs:255–305`; journal không gọi đoạn này. Rà source C# chưa thấy consumer độc lập khác dọn bảng đó.
- Nhánh Notification của journal, dòng 155–162, xóa jobs/inbox/cursors và redact chat, **không xóa device_registrations** như owner erase ở `NotificationPrivacyService.cs:356`.

**Tình huống:** backup trước ERASE → ERASE thành công → restore backup và apply journal. Metadata/tombstone có thể được khôi phục đúng nhưng token/bytes cũ chưa được dọn tương đương ERASE. Đây là finding từ source; chưa chạy diễn tập DB/blob mới, chưa chứng minh unauthorized download/push.

### Sửa đúng

1. M6 chốt contract privacy; M2 phụ trách Analysis owner cleanup, M1 phụ trách thứ tự maintenance/restore.
2. Sau apply journal, chạy lại cleanup idempotent qua owner API hoặc cơ chế drain đã có; xử lý đúng container/key và UID do Identity cung cấp. Không cho Profile tự ghi chéo schema hay đoán Firebase UID từ accountId.
3. Nếu owner/storage unavailable, giữ maintenance và pending cleanup, ghi lý do; không báo hoàn tất xóa vật lý chỉ từ SQL commit.
4. Fixture riêng: seed ảnh/PDF/device token → backup → erase → restore + journal → drain → kiểm bytes/token/cache, revoke và replay. Apply hai lần phải an toàn; giữ ledger/audit theo retention.
5. Nếu có dữ liệu phải giữ, nêu retention cụ thể; không xóa ledger để làm assertion sạch.

**Điều kiện chốt bổ sung:** report phân biệt DB purge, physical deletion và retention; không mở traffic trước khi authority/tombstone đã có hiệu lực. RTO cũ không tự bao phủ privacy restore mới.

## 4. SCRUM-400 — Giữ hạn chế đã thống nhất

Bộ TEST đã có 20 concurrent readers, 2.000 request, 2.000 account và hơn 10.000 metadata tổng hợp. Reader dùng **một principal**, không trình bày thành 20 người dùng khác nhau hoặc 10.000 ảnh AI thật.

- Read p95 **1.399,32 ms**, không lỗi trong cửa sổ đã đo.
- Resolver thật: 9.000 mẫu/chế độ, warm p95 **6,5139 / 5,8304 ms** khi một/bốn worker chạy. Cold được ghi riêng.
- Thử prepared statements có lượt idle đạt nhưng dưới tải chưa đạt. Không promote cấu hình thử hoặc dùng riêng lượt nhanh nhất để ký PASS.
- Hai batch không OOM/restart; đỉnh RAM Docker quan sát **70,22% / 73,02% cap**.

Source: `tools/AURA.M1.ResolverBench`, production resolver DI, pool và Compose; hướng dẫn ở `docs/development/M1_SPRINT7_BAN_GIAO_DEVELOP_20261202.md`.

**Việc làm lúc này:** ghi DEFERRED_REMEASUREMENT/KNOWN_LIMITATION, giữ raw samples và profile; bàn giao để nhóm tiếp tục. Khi dự án hoàn thiện mới đo lại cùng hardware/model/image, ≥1.000 warm samples, cold riêng, authority hiện hành và controls revoke/outage. Không dùng fake HTTP resolver p95 của M6 thay số live này.

## 5. SCRUM-401 — Phạm vi thực sự đã kiểm

Mỗi lượt 100 ảnh native:

- 80 COMPLETED, 20 LOW_QUALITY, 0 lỗi hạ tầng, 0 DUPLICATE.
- 55 đo được AVR, 25 unavailable, 20 ảnh lỗi chất lượng; không null→0/LOW.
- 100 reservation đều đối soát, không tăng ledger/inbox khi replay.
- Stored AI processing p95 **13,27 / 13,22 s** trên 80 kết quả hoàn thành; queue/cold/network báo riêng, không phải latency toàn ảnh từ upload tới UI.
- Redis/broker/DB outage trong lúc còn công việc, worker crash/restart, cache rebuild và replay ba lần có bằng chứng.

Các phép tải/RTO trên snapshot trước tích hợp M6 và trước vá OS cuối. **Không đổi SHA cũ thành SHA hiện tại.** Ba kiểm thử FCM dùng PostgreSQL và production worker nhưng transport giả có kiểm soát; không phải cloud receipt. Chưa có cửa sổ đủ dài để suy uptime 99%.

## 6. Bàn giao và nghiệm thu tiếp

- M2: image/DB migration, canonical replay, restore privacy; không chạy console runner cũ lên DB dùng chung.
- M4: giữ ResNet34 A + RRWNet RITE, contract null/reason; kết quả Kaggle chưa được tự promote.
- M5/M6: cần live upload → review/report/bytes/push trên cùng candidate; current gate còn `S7-CLUSTER-E2E-GAP`.
- QA: giữ ba nhãn riêng **source đã tích hợp / kiểm định TEST đã có / gate còn mở**.

Lượt rà soát này chạy đạt **14 entry-gate tests + 4 report-verifier tests** trên dcfe566; không đo lại tải. Hướng dẫn đầy đủ: [Bàn giao develop](../M1_SPRINT7_BAN_GIAO_DEVELOP_20261202.md), [bằng chứng M1](../../testing/m1_sprint7_acceptance_20261202.md).

**Giới hạn:** chưa rollout artifact mới, chưa diễn tập privacy restore mới hoặc đo lại hiệu năng; không xác nhận toàn bộ M1 Sprint 7 Done.
