# 14. Lỗi AI, retry và trạng thái kết thúc

**Nhóm:** Phân tích · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-2, FR-3, FR-24

## Activity

![Activity — Lỗi AI, retry và trạng thái kết thúc](../svg/14-worker-retry-activity.svg)

[Mở HTML](../html/14-worker-retry-activity.html) · [PlantUML](../plantuml/14-worker-retry-activity.puml)

## Sequence

![Sequence — Lỗi AI, retry và trạng thái kết thúc](../svg/14-worker-retry-sequence.svg)

[Mở HTML](../html/14-worker-retry-sequence.html) · [PlantUML](../plantuml/14-worker-retry-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Transient còn lượt?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Analysis Worker → AI Core | HTTP deadline; 429 Retry-After trong cùng call |
| Trước điều kiện | AI Core → Analysis Worker | 422 hoặc timeout/network/503/5xx |
| CÓ | Analysis Worker → Analysis DB | Current attempt RETRY_READY; next QUEUED + delayed outbox |
| CÓ | Analysis Worker → RabbitMQ | ACK delivery hiện tại sau durable retry |
| CÓ | Analysis DB → RabbitMQ | Outbox publisher phát analysis.job.run trễ, không chặn ACK delivery hiện tại |
| KHÔNG | Analysis Worker → Analysis DB | 422 -> LOW_QUALITY; hết transient hoặc lỗi khác -> FAILED |
| KHÔNG | Analysis DB → RabbitMQ | Outbox analysis.failed để release/notification |

## Ràng buộc và ngoại lệ

- HTTP 429 không tự tạo inference attempt mới; client retry trong deadline hiện tại.
- Hiện worker map mọi AI 422 thành LOW_QUALITY, kể cả một số schema/mode error; đây là hành vi source cần biết.
- AVR_UNAVAILABLE là output hợp lệ, không đi vào nhánh retry này.

## Truy vết mã nguồn

- [src/services/Aura.Worker.Analysis/Services/AiHttpClient.cs:45](../../../../src/services/Aura.Worker.Analysis/Services/AiHttpClient.cs#L45)
- [src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs:205](../../../../src/services/Aura.Worker.Analysis/Processing/JobProcessor.cs#L205)
- [src/services/Aura.Worker.Analysis/Messaging/JobRunConsumer.cs:127](../../../../src/services/Aura.Worker.Analysis/Messaging/JobRunConsumer.cs#L127)

[Về danh mục](../README.md)
