# 24. Từ sự kiện đến inbox và giao FCM

**Nhóm:** Giao tiếp · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-9, FR-29

## Activity

![Activity — Từ sự kiện đến inbox và giao FCM](../svg/24-notification-events-activity.svg)

[Mở HTML](../html/24-notification-events-activity.html) · [PlantUML](../plantuml/24-notification-events-activity.puml)

## Sequence

![Sequence — Từ sự kiện đến inbox và giao FCM](../svg/24-notification-events-sequence.svg)

[Mở HTML](../html/24-notification-events-sequence.html) · [PlantUML](../plantuml/24-notification-events-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Authority hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | RabbitMQ → Notification Worker | analysis.completed/failed, batch.completed, billing.payment.success |
| Trước điều kiện | Notification Worker → Analysis / Billing | Notification-context resolver; không tin recipient trong payload |
| CÓ | Analysis / Billing → Notification Worker | Đúng tenant/state/IDs; active recipients |
| CÓ | Notification Worker → Notification DB | Unique account/event; transaction bền vững |
| CÓ | Notification Worker → RabbitMQ | Sau durable ingest |
| CÓ | Notification Worker → FCM Provider | Current device; template trung tính; lease token |
| CÓ | FCM Provider → Notification Worker | Success hoặc transient/terminal failure |
| KHÔNG | Notification Worker → RabbitMQ | Dependency/storage retry; malformed/denied dead-letter |

## Ràng buộc và ngoại lệ

- FCM accepted khác device receipt, browser display và application read receipt.
- Job lease chống stale completion; token unregistered được gỡ có điều kiện; transient backoff và dead-letter có giới hạn.
- Nội dung push trung tính, không đưa PHI vào title/body. Admin-decision polling chỉ lưu inbox, không mặc định FCM.

## Truy vết mã nguồn

- [src/services/AURA.Notification.Api/NotificationEventConsumer.cs:147](../../../../src/services/AURA.Notification.Api/NotificationEventConsumer.cs#L147)
- [src/services/AURA.Notification.Api/NotificationInboxRepository.cs:62](../../../../src/services/AURA.Notification.Api/NotificationInboxRepository.cs#L62)
- [src/services/AURA.Notification.Api/NotificationDeliveryWorker.cs:35](../../../../src/services/AURA.Notification.Api/NotificationDeliveryWorker.cs#L35)

[Về danh mục](../README.md)
