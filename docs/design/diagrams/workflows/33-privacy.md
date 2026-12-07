# 33. Yêu cầu xuất hoặc xóa dữ liệu cá nhân

**Nhóm:** Quyền riêng tư · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-37

## Activity

![Activity — Yêu cầu xuất hoặc xóa dữ liệu cá nhân](../svg/33-privacy-activity.svg)

[Mở HTML](../html/33-privacy-activity.html) · [PlantUML](../plantuml/33-privacy-activity.puml)

## Sequence

![Sequence — Yêu cầu xuất hoặc xóa dữ liệu cá nhân](../svg/33-privacy-sequence.svg)

[Mở HTML](../html/33-privacy-sequence.html) · [PlantUML](../plantuml/33-privacy-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Yêu cầu hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Chủ tài khoản → Profile / Orchestrator | POST /api/v1/privacy/requests |
| CÓ | Profile / Orchestrator → Privacy Store | Persist own request + optional idempotency key |
| CÓ | Profile / Orchestrator → Privacy Store | Lease và progress theo owner |
| CÓ | Profile / Orchestrator → Các owner service | analysis/billing/notification export hoặc erase theo service scope |
| CÓ | Các owner service → Profile / Orchestrator | Đúng account/service; data hoặc retention reasons |
| CÓ | Profile / Orchestrator → Privacy Store | Persist từng owner; retry không làm lại phần đã hoàn tất |
| CÓ | Profile / Orchestrator → Chủ tài khoản | GET /api/v1/privacy/requests/{requestId} |
| KHÔNG | Profile / Orchestrator → Chủ tài khoản | Payload/identity không hợp lệ; không tạo thao tác sai |

## Ràng buộc và ngoại lệ

- ERASE có thể PARTIAL vì retention hoặc owner chưa hoàn tất; không hứa xóa mọi ledger/audit bắt buộc giữ.
- Export được kiểm quyền owner và không phải chứng nhận HIPAA/GDPR.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/Privacy/PrivacyEndpoints.cs:16](../../../../src/services/AURA.Profile.Api/Privacy/PrivacyEndpoints.cs#L16)
- [src/services/AURA.Profile.Api/Privacy/PrivacyOrchestrator.cs:15](../../../../src/services/AURA.Profile.Api/Privacy/PrivacyOrchestrator.cs#L15)

[Về danh mục](../README.md)
