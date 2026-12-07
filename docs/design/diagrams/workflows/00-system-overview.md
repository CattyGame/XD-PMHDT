# 00. Toàn hệ thống: từ ảnh đến báo cáo

**Nhóm:** Tổng thể · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-1, FR-2, FR-3, FR-4, FR-5, FR-6, FR-7, FR-8, FR-9, FR-10, FR-11, FR-12, FR-13, FR-14, FR-15, FR-16, FR-17, FR-18, FR-19, FR-20, FR-21, FR-22, FR-23, FR-24, FR-25, FR-26, FR-27, FR-28, FR-29, FR-30, FR-31, FR-32, FR-33, FR-34, FR-35, FR-36, FR-37, FR-38, FR-39

## Activity

![Activity — Toàn hệ thống: từ ảnh đến báo cáo](../svg/00-system-overview-activity.svg)

[Mở HTML](../html/00-system-overview-activity.html) · [PlantUML](../plantuml/00-system-overview-activity.puml)

## Sequence

![Sequence — Toàn hệ thống: từ ảnh đến báo cáo](../svg/00-system-overview-sequence.svg)

[Mở HTML](../html/00-system-overview-sequence.html) · [PlantUML](../plantuml/00-system-overview-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Đủ quyền và credit?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Gateway / API + Outbox | Firebase ID token; Identity bootstrap và Profile |
| Trước điều kiện | Người dùng / Web → Gateway / API + Outbox | Manifest/item/finalize; clinicContextId và Idempotency-Key |
| CÓ | Gateway / API + Outbox → Dữ liệu riêng tư | Blob riêng tư, journal, reservation, job và outbox |
| CÓ | Gateway / API + Outbox → RabbitMQ | Publisher confirm; analysis.job.run |
| CÓ | RabbitMQ → Worker + AI Core | Giao at-least-once |
| CÓ | Worker + AI Core → Dữ liệu riêng tư | Fenced transaction: result, annotation và outbox |
| CÓ | Gateway / API + Outbox → RabbitMQ | Outbox Publisher phát analysis.completed/failed đã được Worker ghi trong DB; Billing/Notification xử lý riêng |
| CÓ | Người dùng / Web → Gateway / API + Outbox | Đọc lại quyền hiện hành và snapshot trước khi stream |
| KHÔNG | Gateway / API + Outbox → Người dùng / Web | 401/403/402/400 hoặc lỗi dependency; không ACK ảnh chưa bền vững |

## Ràng buộc và ngoại lệ

- Đây là sơ đồ tổng quan có nhóm lifeline; các hình tiếp theo tách dịch vụ và giao dịch. Không phải một transaction xuyên mọi microservice.
- Billing và Notification tiêu thụ terminal event độc lập; trả kết quả không chờ người nhận FCM.
- Phạm vi demo FUNDUS, thanh toán Sandbox và AI nghiên cứu. Sơ đồ không chứng nhận độ chính xác lâm sàng.
- Bản hiện hành có CDS DR tại Analysis API sau kết quả AI; bác sĩ xác nhận/chỉnh sửa bằng revision riêng. Không suy nguy cơ bệnh hệ thống từ NO_DR hoặc AVR thiếu.

## Truy vết mã nguồn

- [src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs:62](../../../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs#L62)
- [src/services/AURA.Analysis.Api/Upload/DurableUploadService.cs:17](../../../../src/services/AURA.Analysis.Api/Upload/DurableUploadService.cs#L17)
- [src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs:63](../../../../src/services/AURA.Analysis.Api/Upload/AnalysisReportService.cs#L63)
- [README.md:38](../../../../README.md#L38)

[Về danh mục](../README.md)
