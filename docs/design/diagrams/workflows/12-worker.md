# 12. Worker: claim, gọi AI và commit kết quả

**Nhóm:** Phân tích · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-2, FR-3, FR-4, FR-24

## Activity

![Activity — Worker: claim, gọi AI và commit kết quả](../svg/12-worker-activity.svg)

[Mở HTML](../html/12-worker-activity.html) · [PlantUML](../plantuml/12-worker-activity.puml)

## Sequence

![Sequence — Worker: claim, gọi AI và commit kết quả](../svg/12-worker-sequence.svg)

[Mở HTML](../html/12-worker-sequence.html) · [PlantUML](../plantuml/12-worker-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Lần kiểm quyền đầu cho phép?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | RabbitMQ → Analysis Worker | analysis.job.run; tenant/analysis/attempt binding |
| Trước điều kiện | Analysis Worker → DB + Private Blob | Live lease + fencing token; terminal job không chạy lại |
| Trước điều kiện | Analysis Worker → Profile API | ANALYSIS_READ trước tải original |
| CÓ | Analysis Worker → DB + Private Blob | Private object đã được tiếp nhận |
| CÓ | Analysis Worker → AI Core | POST /api/v1/analyze; service JWT; patient_id=null |
| CÓ | AI Core → Analysis Worker | Validate version/hash/geometry/null; reject mock |
| CÓ | Analysis Worker → Profile API | ANALYSIS_READ ngay trước commit |
| CÓ | Analysis Worker → DB + Private Blob | Chỉ khi hai lần quyền đều cho phép và fence còn sống: result + outbox; denial lần hai -> REJECTED, transient -> retry |
| CÓ | Analysis Worker → RabbitMQ | Sau transaction; cache update best effort |
| KHÔNG | Analysis Worker → DB + Private Blob | Authoritative denial: terminal failure/outbox |
| KHÔNG | Analysis Worker → RabbitMQ | Không tiếp tục AI cho quyền đã bị thu hồi |

## Ràng buộc và ngoại lệ

- Fencing token ngăn worker cũ commit sau lease hết hạn; Profile được kiểm hai lần.
- Không có general-purpose analysis inbox trong luồng này; persisted job identity và terminal checks chống chạy lại.
- Mock output bị giữ để điều tra, không commit kết quả giả.
- Nhánh chính trong hình là lần kiểm quyền đầu. Lần kiểm thứ hai vẫn có thể từ chối hoặc dependency lỗi; COMMIT CÓ ĐK không được thực hiện khi đó.

## Truy vết mã nguồn

- [src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs:62](../../../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs#L62)
- [src/services/Aura.Worker.Analysis/Data/Repositories/JobRepository.cs:26](../../../../src/services/Aura.Worker.Analysis/Data/Repositories/JobRepository.cs#L26)
- [src/services/Aura.Worker.Analysis/Data/Repositories/AnalysisRepository.cs:59](../../../../src/services/Aura.Worker.Analysis/Data/Repositories/AnalysisRepository.cs#L59)

[Về danh mục](../README.md)
