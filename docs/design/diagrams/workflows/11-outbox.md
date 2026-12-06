# 11. Outbox và giao nhận công việc bền vững

**Nhóm:** Phân tích · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-2, FR-24

## Activity

![Activity — Outbox và giao nhận công việc bền vững](../svg/11-outbox-activity.svg)

[Mở HTML](../html/11-outbox-activity.html) · [PlantUML](../plantuml/11-outbox-activity.puml)

## Sequence

![Sequence — Outbox và giao nhận công việc bền vững](../svg/11-outbox-sequence.svg)

[Mở HTML](../html/11-outbox-sequence.html) · [PlantUML](../plantuml/11-outbox-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Broker xác nhận?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Outbox Publisher → PostgreSQL | FOR UPDATE SKIP LOCKED; claim_generation |
| Trước điều kiện | PostgreSQL → Outbox Publisher | Row và ownership còn hiệu lực |
| Trước điều kiện | Outbox Publisher → RabbitMQ | Persistent message; mandatory route |
| CÓ | RabbitMQ → Outbox Publisher | Ack và không returned |
| CÓ | Outbox Publisher → PostgreSQL | published_at chỉ với live generation |
| CÓ | RabbitMQ → Job Consumer | Có thể lặp cùng event ID |
| CÓ | Job Consumer → RabbitMQ | Sau xử lý/durable ingest phù hợp consumer |
| KHÔNG | Outbox Publisher → PostgreSQL | Nack/return/timeout; quá lượt NEEDS_ATTENTION |

## Ràng buộc và ngoại lệ

- At-least-once, không tuyên bố exactly-once. Crash sau publish trước DB acknowledgment có thể phát lại.
- Broker unavailable không tiêu hết retry cho row chưa đụng; consumer phải tự chống lặp.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Outbox/OutboxSql.cs:5](../../../../src/services/AURA.Analysis.Api/Outbox/OutboxSql.cs#L5)
- [src/services/AURA.Analysis.Api/Outbox/OutboxPublisher.cs:24](../../../../src/services/AURA.Analysis.Api/Outbox/OutboxPublisher.cs#L24)
- [src/services/Aura.Worker.Analysis/Messaging/JobRunConsumer.cs:94](../../../../src/services/Aura.Worker.Analysis/Messaging/JobRunConsumer.cs#L94)

[Về danh mục](../README.md)
