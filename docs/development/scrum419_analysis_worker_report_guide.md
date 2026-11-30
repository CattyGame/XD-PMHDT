# SCRUM-419 — Hướng dẫn Analysis, Worker và Report

**Candidate tham chiếu:** `develop` tại `c50988b1795310c1d00aedb01155fc199b53bc15`<br>
**Sơ đồ chi tiết:** [Analysis/Worker/Report Architecture](../design/analysis_worker_report_architecture.md)<br>
**Jira:** [SCRUM-419](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-419)

## Luồng tổng thể

1. Analysis API lưu công việc và dữ liệu cần thiết vào PostgreSQL. Hàng đợi chỉ chuyển thông điệp; PostgreSQL mới là trạng thái bền vững.
2. Worker nhận `jobId`, kiểm tra tenant/analysis/attempt có khớp DB, rồi lấy lease có fencing token. Heartbeat gia hạn lease trong khi xử lý.
3. Worker hỏi Profile quyền `ANALYSIS_READ` trước khi tải ảnh, rồi hỏi lại ngay trước khi commit kết quả. Không thể dùng clinic selector hoặc quyền cũ để vượt qua kiểm tra hiện hành.
4. Worker gọi AI cho ảnh FUNDUS, kiểm tra schema, hình học, provenance và giới hạn metric. Kết quả hợp lệ cùng annotation refs, trạng thái processing và event outbox được commit trong cùng transaction PostgreSQL.
5. Outbox publisher gửi event/command sang broker sau khi claim bằng lease. Chỉ broker confirm không bị return mới cho phép đánh dấu published.
6. Report API đọc nguồn đã được authorize, pin result/review versions và hash ảnh nguồn vào report snapshot, lưu output ở private Blob, rồi trả về route tải của AURA.
7. Khi download, API kiểm tra lại requester, clinic, hạn dùng và quyền hiện hành trước khi đọc Blob. Một URL còn hạn không bỏ qua authorization.

## Ba khái niệm trạng thái cần phân biệt

- **Job:** `QUEUED`, `RUNNING`, `RETRY_READY`, `SUCCEEDED` hoặc `FAILED` mô tả lần chạy của Worker.
- **Analysis processing:** `PENDING`, `QUEUED`, `PROCESSING`, `COMPLETED`, `LOW_QUALITY`, `RETRY_READY`, `FAILED` hoặc `REJECTED` mô tả xử lý ảnh.
- **Doctor review:** `PENDING`, `IN_REVIEW`, `REVIEWED` hoặc `CORRECTION_REQUIRED` là luồng riêng. Analysis `COMPLETED` không có nghĩa bác sĩ đã duyệt.

Khi AI trả lỗi ảnh chất lượng thấp, Worker ghi analysis `LOW_QUALITY` và kết thúc job; đây không phải lỗi tạm thời để gọi lại AI. Lỗi tạm thời như timeout/503 mới được lên lịch retry nếu còn lượt. Mock result bị giữ để điều tra, không được ghi thành kết quả thật.

## Null, quality và nghiên cứu

Giá trị không đo được giữ `null` kèm lý do. Ví dụ AVR không khả dụng phải có `measurement_available=false`, AVR/CRAE/CRVE là null và có `unavailable_reason`; không thay bằng 0. Nếu risk không khả dụng, risk assessment là null và có warning tương ứng. Binary DR probability là output nghiên cứu, không được trình bày như ICDR hoặc quyết định lâm sàng. Những quy tắc này giữ cho report không tạo ra một kết luận mà model không cung cấp.

## Vì sao cần lease và outbox

Lease/fencing ngăn một Worker cũ ghi đè trạng thái sau khi quyền xử lý đã chuyển sang Worker khác. Retry tạo attempt kế tiếp và command outbox trong cùng transaction để tránh tình trạng DB nói “đã retry” nhưng không có message tương ứng.

Outbox đảm bảo trạng thái nghiệp vụ và event được lưu bền cùng nhau trước khi phát sang RabbitMQ. Broker có thể đã nhận message trong lúc publisher mất kết nối hoặc tiến trình crash; vì vậy cùng một ID có thể được publish lại. Cơ chế này là at-least-once và yêu cầu consumer idempotent, không phải exactly-once.

Redis chỉ giữ batch progress có thể tái dựng. Nếu update Redis lỗi sau DB commit, Worker log lỗi cache nhưng không chạy lại AI cho kết quả đã commit.

## Report snapshot và quyền tải

Snapshot giữ bản dữ liệu được dùng để tạo report: analysis, result/version, review/version, metadata và hash ảnh nguồn. Report đã lưu dùng snapshot riêng; thay đổi review/result sau đó không tự động tạo lại file report đó. Với ZIP batch, manifest giữ cả case chưa hoàn tất/thất bại thay vì loại khỏi danh sách; nguồn đổi giữa lúc export sẽ khiến request bị từ chối để tạo snapshot mới.

`DownloadUrl` là endpoint API được bảo vệ. Dịch vụ lưu report trong private Blob và chỉ mở Blob sau khi kiểm ownership/requester, clinic context, expiry và quyền đọc hiện tại. Quyền bị thu hồi sẽ chặn lượt tải mới.

## Source map

| Thành phần | File nguồn |
|---|---|
| Điều phối job, quyền và kết quả AI | [JobProcessor.cs](../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs) |
| Lease và fencing token | [JobRepository.cs](../../src/services/Aura.Worker.Analysis/Data/Repositories/JobRepository.cs), [LeaseHeartbeat.cs](../../src/services/Aura.Worker.Analysis/Processing/LeaseHeartbeat.cs) |
| Transaction result/status/outbox | [AnalysisRepository.cs](../../src/services/Aura.Worker.Analysis/Data/Repositories/AnalysisRepository.cs) |
| AI response invariants | [AiResultValidator.cs](../../src/services/Aura.Worker.Analysis/Processing/AiResultValidator.cs) |
| Claim/publish/confirm/backoff | [OutboxPublisher.cs](../../src/services/AURA.Analysis.Api/Outbox/OutboxPublisher.cs), [OutboxSql.cs](../../src/services/AURA.Analysis.Api/Outbox/OutboxSql.cs) |
| Report create/read and authorization | [AnalysisReportService.cs](../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs), [AnalysisQueryService.cs](../../src/services/AURA.Analysis.Api/Upload/AnalysisQueryService.cs) |
| Snapshot digest and PDF rendering | [ReportSnapshotDigest.cs](../../src/services/AURA.Analysis.Api/Upload/ReportSnapshotDigest.cs), [MedicalReportPdfRenderer.cs](../../src/services/AURA.Analysis.Api/Upload/MedicalReportPdfRenderer.cs) |
| HTTP routes and download audit | [AnalysisEndpoints.cs](../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs) |

Existing regression-test references are listed in the [architecture/UML document](../design/analysis_worker_report_architecture.md#patterns-and-regression-test-references). **This documentation change did not execute those tests.** The Jira-planned test IDs are requirements for verification, not evidence of a completed run. No statement here claims scientific validation, release approval, or that a test gate passed.
