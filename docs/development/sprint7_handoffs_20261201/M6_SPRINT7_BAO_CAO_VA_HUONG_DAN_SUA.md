# M6 — Rà soát và hướng hoàn thiện từng task Sprint 7

**Thành viên:** Dung Hoang. **Cập nhật:** 02/12/2026, UTC+7.  
**Snapshot:** `develop@dcfe5667ec3de3591b8f989b804b1a8897109981`. Jira: SCRUM-411–415 đều **In Review**. Báo cáo thay bản 01/12; chỉ sửa tài liệu bàn giao, không sửa source/Jira.

## 1. Tổng quan đúng theo key Jira

| Task | Công việc | Kết luận |
|---|---|---|
| [SCRUM-411](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-411) / W7-M6-04 | E2E bốn vai trò trên một candidate | Có harness/mock/CI component; **chưa chốt live toàn cụm** |
| [SCRUM-412](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-412) / W7-M6-01 | Multi-tenant audit ≥5 clinics | Current scope/tombstone và tests đã có; cần giữ evidence bytes/export/revoke đúng artifact |
| [SCRUM-413](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-413) / W7-M6-02 | Resolver benchmark | Fake HTTP timing không chứng minh live SLO; live M1 **6,5139 / 5,8304 ms >5 ms**, đã thống nhất hoãn đo lại |
| [SCRUM-414](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-414) / W7-M6-03 | Self export/erase và retention | SQL/DTO/lease/bootstrap cũ đã harden, CI PostgreSQL có PASS; **còn khoảng trống cleanup khi restore** |
| [SCRUM-415](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-415) / W7-M6-05 | RTM và release verification | Đủ62ID và verifier có controls; gate còn P1 E2E, không phải mọi FR/NFR PASS |

**Không nhầm thứ tự Jira:** 411 là E2E, 412 tenant, 413 resolver, 414 privacy, 415 RTM.

## 2. Các lỗi cũ không còn được ghi OPEN

Đã đối chiếu source mới:

- `Privacy/HttpPrivacyOwnerClient.cs` tách CacheOwnerEraseResponse của Analysis/Billing và TokenOwnerEraseResponse của Notification; trường bắt buộc có JsonRequired, kiểm đúng service/account/count/tombstone. Không còn đề nghị dùng một DTO sai cho cả ba owner.
- `Privacy/PostgresPrivacyStore.cs:143–181` có claim PROCESSING hết lease, FOR UPDATE SKIP LOCKED, leaseId và owner_progress bền vững; orchestrator có retry/release/tiếp tục theo owner. Không còn mô tả “PROCESSING sẽ treo vĩnh viễn” của bản cũ.
- Migrations `025_privacy_durable_lease_and_progress.sql`, `analysis/015_analysis_privacy_hardening.sql` xử lý schema/owner purge/retention; không cần Profile ghi chéo DB service hoặc mở DELETE toàn schema.
- Profile access/bootstrap và Notification registration/event consumer có tombstone guard; source có đường resolve UID cho privacy gồm tài khoản inactive.
- UI Profile có tải export, không chỉ hiển thị status.

Bằng chứng DB: [ADR005 run 46832319013, e97241c](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319013); gate đã ghi `S7-PRIVACY-DB-RETEST=CLOSED`. Cây tích hợp e81f3e9 đạt [ADR005 run 46839474660](https://github.com/CattyGame/XD-PMHDT/actions/runs/46839474660). Source runtime e81f3e9→dcfe566 không đổi.

**Không lấy bảng local SKIP cũ để phủ nhận CI DB mới.** Cũng không dùng CI DB này thay bằng chứng browser/FCM/restore privacy chưa chạy.

## 3. Kiểm tra mới ngày 02/12 và kết quả gate

- 14 tests `scripts/release/test_sprint7_entry_gate.py`: **PASS**.
- 4 tests `scripts/release/test_w8_m6_01_report.py`: **PASS**.
- `verify_w8_m6_01_report.py --verify`: **PASS** cho links/62ID/invariants; không tự PASS mọi yêu cầu.
- 7 tests ClinicPatientPage/ProfilePage: **PASS**, gồm privacy request/retention/download; đây là jsdom/fetch fixture.
- Chạy entry verifier **không truyền candidate manifest**: trả `entryGateStatus=FAIL`, lý do `A candidate manifest with required evidence is missing.`; migrationCount **50**. Đây là fail-closed đúng, không phải verifier hỏng.
- Config còn một P1 OPEN: **S7-CLUSTER-E2E-GAP**, owner M1/M2/M5/M6. Không đổi thành0 chỉ vì các unit tests xanh.
- RTM hiện ghi **39FR + 23NFR = 62**, **53 PARTIAL / 8 PLANNED / 1 NOT_TESTED**. Đủ dòng không có nghĩa đã verify đủ62 yêu cầu.

Raw kết quả audit lưu cục bộ ở `.review-evidence/s7-member-recheck-20261202/`; chỉ gửi file MD/ZIP được chọn, không nén thư mục evidence toàn dự án.

## 4. SCRUM-411 — E2E bốn vai trò

### Còn thiếu ở đâu

`w7_m6_04_verification_report.md`, `w7_m6_04_defect_log.md` và suite `w7-m6-04-four-role-regression.mock.e2e.ts` có bằng chứng component/mock. Gate live chưa có một manifest đủ để ghép Web/Firebase/Gateway/API/PG/broker/AI/private storage trên cùng bản triển khai.

Các báo cáo cũ còn câu “chat chưa merge”, “42/47 migrations”, “openDefects=[]” hoặc failure PDF/worklist theo snapshot cũ. Không dùng các câu đó làm hiện trạng mới; giữ lịch sử và thêm kết luận theo ngày/SHA.

### Hướng hoàn thiện

1. Chốt candidate thật: source revision/tree, 9 service images + PostgreSQL theo manifest; model/config/migration hashes và build config. Không build image khác SHA rồi chỉ đổi label.
2. Dùng harness `scripts/dev/Invoke-W7M604Regression.ps1` và workflow ADR005 với fixture riêng. Required DB cases không skip; kiểm TRX chứ không chỉ exit0 của console.
3. Browser live bốn vai trò không route-mock API nghiệp vụ. Mỗi resource có positive trước deny để 404/403 không che lỗi fixture.
4. Patient upload mới → real AI terminal measured/unavailable/LOW_QUALITY → private result/PDF; doctor worklist → review409/reload; clinicadmin batch/UNKNOWN/recovery; systemadmin lifecycle/non-PHI audit.
5. F5/offline/lost ACK/revoke/logout không tạo duplicate job/finalize/charge. Bytes không cache công khai; click thông báo reauthorize tài nguyên.
6. FCM tách accepted, foreground/background receipt và click thiết bị; fixture transport hoặc ảnh cũ không thay receipt của candidate mới.
7. Lập defect/retest theo owner và SHA. Hiệu năng/soak chưa làm ghi DEFERRED/NOT_TESTED theo quyết định phạm vi, không chèn PASS thủ công.

**Chốt411:** live evidence đủ trên cùng artifact, required gates không skip; nếu chỉ bàn giao môn học với hạn chế, ghi rõ chưa chốt release đầy đủ.

## 5. SCRUM-412 — Multi-tenant và current authority

### Phần triển khai đã đối chiếu

`ProfileRepository.Security.cs` kiểm active membership/assignment, current clinic status và actor/patient tombstones; STAFF không được hiểu thành clinician. `UserIdentityResolver` resolve current Identity context; service-token cache khác với cache quyết định quyền người dùng.

Tests: `W7M601MultiTenantAuditChecks.cs`, `W7M601MultiTenantAuditHttpTests.cs`, các privacy DB checks và consumer guards. Có kiểm PostgreSQL từ CI; không kết luận mọi resource đã được exhaustively kiểm chỉ vì suite này PASS.

### Cách hoàn thiện

1. Fixture ≥5clinics, actor khác accountId/patientId, role/member/assignment/status đa dạng; không dùng cùng principal rồi gọi là20 người dùng.
2. Chạy list/count/search/history, original/annotation/PDF bytes, export/chat/campaign/billing; chống leak qua aggregate và direct resource URL.
3. STAFF chỉ registry/intake đúng scope; không lộ medical_history. SYSTEM_ADMIN không wildcard đọc PHI.
4. Test revoke **sau commit** cho request kế tiếp và push/socket/bytes; deny trước dữ liệu hoặc cache. Anonymous401, deny403/404 theo contract, authority outage503.
5. Sau privacy erase, bootstrap/login/event replay không tạo lại profile/grant/notification. Khi Identity/service unavailable phải fail closed.
6. Lưu status và body/hash counts, không chỉ “HTTP403”; runtime role giống deployment.

**Chốt412:** đủ resource/action/tenant matrix và evidence gắn candidate; lỗi từ source mới phải có ca tái hiện trước khi sửa.

## 6. SCRUM-413 — Không nhầm benchmark giả lập với SLO thật

`tests/AURA.Profile.MultiTenantChecks/W7M602ResolverBenchmark.cs:28–65` dựng `FastIdentityHandler`, URL `identity.test` và HTTP client trong process. Warm single1200 p95≈0,0361ms, warm multi2000≈0,0485ms là **benchmark handler**, không có chi phí network/Identity thật.

Số live M1 dưới tải: 9.000 mẫu/chế độ, p95 **6,5139 / 5,8304ms**, cold riêng; chưa đạt <5ms. Cần cập nhật report đọc hai nguồn đúng phạm vi, không chọn số nhỏ để chốt task.

**Làm bây giờ:** ghi KNOWN_LIMITATION/DEFERRED_REMEASUREMENT và dẫn `docs/testing/m1_sprint7_acceptance_20261202.md`. Người dùng đã hoãn đo lại khi hoàn thiện dự án.

**Làm sau khi mở lại:** cùng artifact, ≥1.000 warm samples, p50/p95/p99/error, cold JWT/JIT/network riêng; profile20readers/10kmetadata/2kaccounts; current authority, revoke/outage vẫn đúng. Không cache positive authorization hoặc bỏ Identity hop để đạt SLO.

## 7. SCRUM-414 — P2 mới: cleanup sau restore chưa tương đương ERASE

### Vị trí và tình huống

- `Restore-AuraDatabase.ps1:84`: sau restore DB/assets mới apply tombstone journal.
- `Reconcile-PrivacyTombstones.ps1:143`: chỉ gọi SQL purge Analysis.
- `AnalysisPrivacyService.cs:255–305`: drain `privacy_blob_deletions`, DeleteAsync storage và invalidation cache; journal không chạy đoạn này. Rà C# chưa thấy consumer drain khác.
- Journal Notification dòng155–162 xóa inbox/jobs/cursors/chat nhưng không xóa `device_registrations`; owner erase ở `NotificationPrivacyService.cs:356` có xóa theo Firebase UID do Identity resolve.

**Reproducer cần kiểm:** snapshot trước erase có original/PDF/device token → erase → restore snapshot + journal. Tombstone có thể ngăn truy cập nhưng bytes/token cũ vẫn tồn tại nếu không có owner cleanup tiếp theo.

**Phạm vi kết luận:** đây là source-level gap về hoàn tất xóa sau phục hồi; audit chưa chạy DB/blob scenario mới, chưa chứng minh unauthorized access hoặc push xảy ra. Không gộp thành lỗi SQL/DTO cũ đã sửa.

### Hướng sửa nhỏ nhất, đúng owner

1. M6 chốt maintenance sequence và assertion; M1 điều phối restore, M2 thực hiện Analysis cleanup, Notification owner xử lý token.
2. Tái dùng erase/cleanup idempotent theo request/account của journal hoặc cơ chế drain rõ ràng, **sau restore và trước mở traffic**. Không tự sinh UID, không Profile truy cập DB Identity/Analysis.
3. Giữ deletion outbox/retry khi storage lỗi; đếm pending và retention, không báo physical erase COMPLETED chỉ từ tombstoneRecorded.
4. UID mapping cho inactive account dùng owner contract hiện có; resolver lỗi phải giữ pending, không coi null UID là đã xóa mọi token.
5. Test fixture: restore cũ → apply hai lần → cleanup → bytes biến mất/token bị xóa/cache invalidated; event replay/bootstrap không resurrect; account/clinic khác không bị ảnh hưởng.
6. Retain ledger/audit/clinic data theo lý do rõ; không xóa dữ liệu tài chính hoặc immutability controls để đạt assertion.

**Các regression cũ vẫn phải giữ:** worker chết sau owner1, owner timeout/5xx rồi retry, expired lease được reclaim, invalid DTO/count/service/account bị chặn, self-only export, export hết hạn, partial retention, tombstone bootstrap và revoke ngay.

## 8. SCRUM-415 — RTM, defect log và candidate

1. Giữ đủ62 ID duy nhất, mapping requirement→source/contract→test→run/candidate→status/limitation. PARTIAL/PLANNED là trạng thái thật, không ép100%PASS.
2. Cập nhật current index từ evidence mới thay vì thay nội dung raw run cũ: privacy DB đã CI VERIFIED, modal race CLOSED; performance được hoãn; restore cleanup là finding mới cần owner.
3. Release gate hiện còn P1 E2E; manifest thiếu phải FAIL. Không sửa config blocker/required checks để làm gate xanh.
4. Không lấy cùng script tự ghi PASS rồi dùng làm independent evidence; cần source/test/actual run/DB/bytes. Giữ negative controls sai SHA, skipped required suite, thiếu artifact và open defect.
5. NFR9 hiện theo amendment XTS-AES128; không lặp yêu cầu mua Windows Pro/AES256. Phạm vi ngoại lệ/môi trường môn học phải có tài liệu quyết định.
6. Giữ SCRUM-373 OPEN, OCT/DICOM/FHIR/clinical grading/production payment DEFERRED theo scope. BinaryDR không ICDR, Sandbox không production.
7. File đóng gói chỉ chứa tài liệu/evidence đã lọc; không commit raw private tokens/config/weights/ảnh hạn chế.

Lệnh kiểm metadata, không chạy tải hoặc thay DB:

```powershell
python -m unittest discover -s scripts/release -p test_sprint7_entry_gate.py -v
python -m unittest discover -s scripts/release -p test_w8_m6_01_report.py -v
python scripts/release/verify_w8_m6_01_report.py --verify
python scripts/release/verify_sprint7_entry_gate.py --candidate-manifest "<manifest-cua-candidate-thuc>" --strict --output "<bao-cao-moi>.json"
```

Manifest placeholder không dùng như đầu vào thật. Không có manifest/checks thì kết quả FAIL là đúng.

## 9. M6 gửi lại gì để chốt

- Báo cáo từng task tách SOURCE_FIXED / CI_VERIFIED / LIVE_VERIFIED / NOT_TESTED / DEFERRED.
- Role/resource matrix, TRX/log/bytes assertions, current candidate manifest, defect owners và retest.
- Kết quả privacy restore cleanup hoặc giữ pending có lý do; không claim đã chạy nếu mới có source/test.
- RTM đủ62ID đúng status; scientific/performance/soak limitations vẫn hiện.
- Không tự chuyển Jira Done trong lượt rà soát này.

**Giới hạn:** kiểm source/metadata, targeted web tests và đối chiếu CI; chưa chạy live bốn vai trò, restore privacy mới, device FCM hoặc benchmark lại. Gate toàn cụm vẫn chưa đạt.
