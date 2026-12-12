# M2 — Rà soát và hướng hoàn thiện từng task Sprint 7

**Thành viên:** Võ Hữu Duy. **Cập nhật:** 02/12/2026, UTC+7.  
**Snapshot:** `develop@dcfe5667ec3de3591b8f989b804b1a8897109981`. Jira: SCRUM-402–404 đều **In Review**. Báo cáo thay bản 01/12, chỉ cập nhật tài liệu.

## 1. Tổng quan

| Task | Kết luận sau kiểm lại | Phần cần hoàn thiện |
|---|---|---|
| [SCRUM-402 — Query/pagination](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-402) | Có scope trước query/cache, bounded pagination, test PostgreSQL/performance; chưa xác định lỗi query mới | Gắn evidence đúng candidate; tách DB/service fixture với live UI. Đo lại hiệu năng để sau theo quyết định chung |
| [SCRUM-403 — Concurrency/replay/report](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-403) | Review khóa row và version; snapshot pin result/review/assets; có DB/replay controls | Live worklist → review → PDF/private bytes trên artifact tích hợp; phối hợp privacy restore |
| [SCRUM-404 — Backend/OOP](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-404) | Có thiết kế và test theo source; lỗi privacy SQL/DTO cũ đã được M6 sửa | Cập nhật defect/evidence/ERD theo 50 migrations, chốt phạm vi thiếu E2E, không ghi “mọi lỗi đã hết” |

**Không yêu cầu M2 sửa lại các lỗi privacy đã khắc phục.** Không có bằng chứng mới không đồng nghĩa source đang sai. Các lỗi live PDF503/worklist của 25/11 là ca lịch sử cần retest, chưa được xác nhận còn tái hiện trên develop hôm nay.

## 2. Các thay đổi so với báo cáo cũ

- Luồng privacy Analysis/Billing đã có migration/owner-controlled SQL và DTO khớp schema thật. `S7-PRIVACY-DB-RETEST` đã đóng trong gate, có [ADR005 run 46832319013 tại e97241c](https://github.com/CattyGame/XD-PMHDT/actions/runs/46832319013).
- Cây tích hợp `e81f3e9` đạt [ADR005 PostgreSQL run 46839474660](https://github.com/CattyGame/XD-PMHDT/actions/runs/46839474660). Workflow đặt các DB fixture riêng và từ chối required TRX bị skip. Runtime source e81f3e9→dcfe566 không đổi; không gọi đây là rerun DB cục bộ hôm nay.
- Bằng chứng M1 hai batch native, finance/replay và restore đã có. Không tiếp tục ghi chung “Docker tắt nên tất cả DB/broker chưa chạy”. Tuy nhiên bằng chứng tải cũ không bao phủ toàn bộ luồng browser cùng artifact cuối.
- Đã thống nhất hoãn đo lại hiệu năng đến giai đoạn hoàn thiện dự án; giữ các target của task.

## 3. SCRUM-402 — Query/pagination và quyền

### Đã đối chiếu source

- `Upload/PostgresAnalysisQueryRepository.cs:14–19`: history ràng buộc tenant/owner/patient; cursor/order theo created_at + id và giới hạn trang.
- `Analytics/AnalyticsService.cs:86–103`: resolve current grant **trước** đọc cache; key gồm scope/permissionVersion/data revision.
- `Analytics/AnalyticsRepository.cs`: scope SQL trước aggregate; UNIQUE_ANALYSIS, UTC [from,to), risk unavailable/unreviewed tách riêng.
- `AnalyticsServiceTests.cs`: revoke sau cache warm, dependency fail-closed, trends không nối khác model/config/units.
- `Scrum402AnalyticsPerformanceTests.cs:26–60`: 10.000 analyses, 2.000 accounts, 20 readers, runtime DB role; authority là **ProfileFixture** trong process.

### Thiếu bằng chứng nào

Performance test có PostgreSQL thật nhưng authority fixture không đại diện network tới Profile thật. Kết quả query/service không phải navigation→decoded image trong browser. Số Result p95 5.207 ms ngày 25/11 không đủ để quy nguyên nhân cho query M2.

### Cách hoàn thiện

1. Giữ repository/Npgsql hiện hành. Không đổi sang EF hoặc thêm index khi chưa có EXPLAIN chứng minh.
2. Cùng M6 kiểm positive rồi cross-tenant/assignment revoke, cả list/count/search/trends/export; authority outage trả 503, không đọc cache sau deny.
3. Kiểm hai trang có cùng timestamp và cursor ngoài scope; không trùng/mất dòng, limit có upper bound. Không lọc quyền ở client sau pagination.
4. Giữ nullable AVR và unavailable reason; chart không nối các point khác model/config/units như cùng chuỗi.
5. Thu current candidate manifest và evidence CI có executed/fail/skip. Khi nhóm mở lại performance, đo query-only, service có current authority, Gateway và UI riêng; không cộng percentile các hop.
6. Dùng fixture disposable theo env trong workflow, không seed 10.000 record vào DB nhóm.

Lệnh tái lập sau khi có fixture đã migrate và env ngoài Git:

```powershell
dotnet test src/services/AURA.Analysis.Api.Tests/AURA.Analysis.Api.Tests.csproj --configuration Release --filter FullyQualifiedName~Scrum402AnalyticsPerformanceTests --logger 'console;verbosity=detailed'
```

Biến test là `AURA_SCRUM402_TEST_CONNECTION_STRING`; đây là lệnh cho giai đoạn đo lại, **không phải yêu cầu chạy tải ngay**. SKIP vì thiếu env không phải PASS performance.

**Chốt task:** scope/pagination đúng và evidence đúng boundary/candidate; nếu hiệu năng được hoãn thì ghi thiếu gate đó, không chuyển số cũ thành phép đo mới.

## 4. SCRUM-403 — Review, version và replay

### Đã đối chiếu source/test

- `PostgresDoctorReviewRepository.cs:16–47`: khóa `FOR UPDATE OF i`, so BaseVersion, stale trả 409.
- Cùng repository, dòng 55–74: review gắn analysis_result_id và AI result version, không ghi đè kết quả AI.
- `DoctorReviewTests.cs`: 20 concurrent HTTP reviews và concurrent DB commit, chỉ một winner, AI bất biến.
- `ReportSnapshotPostgresTests.cs:61`: persisted snapshot pin result/review/assets, kiểm lại authority/expiry.
- Billing/Worker giữ idempotency, inbox/outbox và financial invariants. CI ADR005 có DB/broker/storage fixture; khác với browser E2E thật.

### Khoảng trống cần xử lý

1. **E2E còn mở:** báo cáo browser cũ ghi worklist thiếu seed/PDF503. Chưa được kết luận backend vẫn lỗi từ log cũ; phối hợp M5 lấy request/correlation ID và tái hiện trên đúng artifact.
2. **P2 phối hợp privacy restore:** `Reconcile-PrivacyTombstones.ps1:143` chỉ gọi SQL purge. Xóa bytes/cache nằm ở `AnalysisPrivacyService.cs:255–305`; không có consumer C# độc lập khác được tìm thấy cho `privacy_blob_deletions`. Restore snapshot trước ERASE có thể giữ lại bytes sau khi đã xóa metadata. Chưa kiểm restore live mới, chưa chứng minh bytes truy cập trái phép.

### Sửa/kiểm đúng hướng

1. Dựng cùng candidate với M1/M6. Tạo ca mới thật, kiểm assignment/worklist trước review; nếu không có row, đối chiếu authority/query và dữ liệu thực, không bypass filter tenant.
2. Hai clinician cùng BaseVersion: một thành công, một 409; reload recovery giữ draft của bên conflict để người dùng quyết định.
3. AIv1/reviewv1 → AIv2 chưa review → tạo report: không gắn reviewv1 như review của AIv2. Sau reviewv2, report mới pin đúng result/review/assets; report cũ giữ bất biến.
4. Private PDF/ảnh tải positive trước; anonymous/cross-tenant/expired/revoked bị chặn. Kiểm bytes/hash/caption, không chỉ HTTP200.
5. Replay event/key cũ không double charge; payload khác cùng key phải conflict. UNKNOWN vào reconciliation, không refund/release chỉ vì timeout.
6. Với privacy restore, tái dùng owner erase/cleanup idempotent để drain deletion outbox và invalidate cache sau áp journal; kiểm blob thật và apply hai lần. Giữ quyền immutability runtime; không GRANT DELETE toàn schema để giải quyết.
7. Owner/storage lỗi phải giữ pending/retention/error minh bạch, không báo physical erase hoàn tất chỉ từ DB commit.

Các suite khi chạy acceptance:

```powershell
dotnet test src/services/AURA.Analysis.Api.Tests/AURA.Analysis.Api.Tests.csproj --configuration Release
dotnet test src/services/AURA.Billing.Api.Tests/AURA.Billing.Api.Tests.csproj --configuration Release
dotnet test tests/Aura.Worker.Analysis.Tests/Aura.Worker.Analysis.Tests.csproj --configuration Release
```

Env fixture theo `.github/workflows/adr005-postgres.yml`; không chép credentials vào MD/Jira. Required integration không skip. Không dùng `tests/AURA.E2E.ReconciliationChecks` cũ khi còn hardcode DB local.

**Chốt task:** version/snapshot/replay controls được chứng minh đúng, luồng thật report/bytes có candidate binding, không gộp unit/mock và live thành một bằng chứng.

## 5. SCRUM-404 — Defect backend và OOP

File chính: `docs/design/scrum404_backend_oop_design.md`, canonical `contracts/analysis-openapi-0.9.yaml`, services/repositories/tests tương ứng.

1. Cập nhật defect log: privacy SQL/DTO cũ là FIXED/CI VERIFIED, không OPEN; live PDF/worklist ghi RETEST_REQUIRED theo ngày/SHA cũ. Khoảng trống restore mới ghi owner M6/M1/M2 và reproducer.
2. ERD lấy đúng 50 migrations từ initializer hiện hành; phân biệt FK nội schema với logical reference giữa service. Worker là writer thuộc Analysis.
3. Class/state/sequence phản ánh BaseVersion/409, immutable report, UNKNOWN/reconciliation, tombstone/retention/cleanup. Mỗi pattern cần source/test thực tế, không thêm interface/layer chỉ để khớp sơ đồ.
4. Defect mới phải có expected/actual, source/test/caller, severity và SHA fix; test tái hiện trước khi sửa.
5. Giữ migration forward-only, fresh/upgrade/idempotent với runtime privileges; không sửa migration đã áp hoặc mở quyền rộng để che lỗi.
6. Không tự chốt SCRUM-373 hoặc tuyên bố binary DR là ICDR.

## 6. Nội dung M2 gửi lại QA

- SHA/tree + image/model/config/migration manifest của bản triển khai.
- TRX/log CI đúng suite và DB thật; giữ executed/pass/fail/skip.
- Các ca review409, version-bound PDF/bytes, authority/revoke, replay/finance và privacy restore.
- Defect/OOP cập nhật, các performance gate hoãn đo lại nêu rõ.
- Phối hợp M1 dựng artifact, M5 browser waterfall/report, M6 authority/retention/RTM, M4 contract AI hiện hành 1.4 và lịch sử 1.3.

**Giới hạn:** lượt này đọc source và đối chiếu CI đã lưu, không chạy lại PostgreSQL/broker/browser E2E hoặc performance; chưa xác định defect query/concurrency mới ngoài khoảng trống cleanup sau restore.
