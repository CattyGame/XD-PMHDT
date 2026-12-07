# 23. Chat: gửi REST, nhận SignalR và chống lặp

**Nhóm:** Giao tiếp · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-10, FR-20

## Activity

![Activity — Chat: gửi REST, nhận SignalR và chống lặp](../svg/23-consultation-chat-activity.svg)

[Mở HTML](../html/23-consultation-chat-activity.html) · [PlantUML](../plantuml/23-consultation-chat-activity.puml)

## Sequence

![Sequence — Chat: gửi REST, nhận SignalR và chống lặp](../svg/23-consultation-chat-sequence.svg)

[Mở HTML](../html/23-consultation-chat-sequence.html) · [PlantUML](../plantuml/23-consultation-chat-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Còn quyền gửi?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Patient / Doctor Web → Notification REST / Hub | POST /api/v1/consultations; Idempotency-Key |
| Trước điều kiện | Notification REST / Hub → Profile Authority | CONSULTATION_CREATE/JOIN; exact patient/doctor/assignment |
| Trước điều kiện | Patient / Doctor Web → Notification REST / Hub | POST /api/v1/consultations/{id}/messages; clientMessageId |
| CÓ | Notification REST / Hub → Profile Authority | Kiểm current CONSULTATION_SEND |
| CÓ | Notification REST / Hub → Notification DB | Replay trước quota; message + outbox trong transaction |
| CÓ | Notification REST / Hub → Web người nhận | MessagePersisted sau reauthorize recipient |
| CÓ | Notification REST / Hub → Patient / Doctor Web | Replay cùng ID/text không tạo message mới |
| CÓ | Web người nhận → Notification REST / Hub | POST .../{id}/read; cursor chỉ tiến |
| KHÔNG | Notification REST / Hub → Patient / Doctor Web | REST từ chối; hub monitor rời nhóm/ngắt kết nối |

## Ràng buộc và ngoại lệ

- Frontend gửi/mark-read qua REST kể cả khi SignalR live; SignalR dùng Join và sự kiện.
- Reconnect rejoin rồi đọc lịch sử, merge messageId; giữ clientMessageId để xử lý lost acknowledgment.
- Monitor quyền/token khoảng 1s; khi revoke UI xóa dữ liệu/draft. Quyền không rõ bị fail closed.
- Consultation yêu cầu patient-account linkage đã tồn tại; không suy ra có luồng tự link clinic patient.
- Notification outbox được tạo cho mọi message mới, không chỉ khi người nhận offline.

## Truy vết mã nguồn

- [src/services/AURA.Notification.Api/ConsultationEndpoints.cs:10](../../../../src/services/AURA.Notification.Api/ConsultationEndpoints.cs#L10)
- [src/services/AURA.Notification.Api/ConsultationService.cs:96](../../../../src/services/AURA.Notification.Api/ConsultationService.cs#L96)
- [src/services/AURA.Notification.Api/ConsultationRepository.cs:181](../../../../src/services/AURA.Notification.Api/ConsultationRepository.cs#L181)
- [src/web/aura-web/src/hooks/useConsultationThread.ts:224](../../../../src/web/aura-web/src/hooks/useConsultationThread.ts#L224)

[Về danh mục](../README.md)
