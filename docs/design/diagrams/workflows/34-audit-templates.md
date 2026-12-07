# 34. Audit và mẫu thông báo an toàn

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-37, FR-39

## Activity

![Activity — Audit và mẫu thông báo an toàn](../svg/34-audit-templates-activity.svg)

[Mở HTML](../html/34-audit-templates-activity.html) · [PlantUML](../plantuml/34-audit-templates-activity.puml)

## Sequence

![Sequence — Audit và mẫu thông báo an toàn](../svg/34-audit-templates-sequence.svg)

[Mở HTML](../html/34-audit-templates-sequence.html) · [PlantUML](../plantuml/34-audit-templates-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Nội dung/version hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | System Admin → Profile Audit API | GET /api/v1/admin/audit-events |
| Trước điều kiện | Profile Audit API → System Admin | Role/scope/filter/cursor có quyền |
| Trước điều kiện | System Admin → Notification API | GET /api/v1/admin/notification-templates |
| Trước điều kiện | System Admin → Notification API | PUT .../{templateId}; expectedVersion + reason |
| CÓ | Notification API → Owned DBs | Allowlisted neutral title/body; optimistic version + audit |
| CÓ | Notification API → System Admin | Template version mới; enabled chi phối push |
| KHÔNG | Notification API → System Admin | 400 unsafe content; 409 version conflict |

## Ràng buộc và ngoại lệ

- Audit read/content là quyền riêng; SYSTEM_ADMIN không có wildcard xem mọi ảnh PHI.
- Tắt template chặn push theo template nhưng không xóa inbox đã lưu. Không trộn audit log với dữ liệu chẩn đoán.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/AuditEndpoints.cs:54](../../../../src/services/AURA.Profile.Api/AuditEndpoints.cs#L54)
- [src/services/AURA.Notification.Api/PushTemplates.cs:83](../../../../src/services/AURA.Notification.Api/PushTemplates.cs#L83)
- [src/common/AURA.Common.Audit/AuditPublisher.cs:1](../../../../src/common/AURA.Common.Audit/AuditPublisher.cs#L1)

[Về danh mục](../README.md)
