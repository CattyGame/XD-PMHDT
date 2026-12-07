# 04. Đăng ký và xét duyệt phòng khám

**Nhóm:** Phòng khám · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-22, FR-38

## Activity

![Activity — Đăng ký và xét duyệt phòng khám](../svg/04-clinic-registration-activity.svg)

[Mở HTML](../html/04-clinic-registration-activity.html) · [PlantUML](../plantuml/04-clinic-registration-activity.puml)

## Sequence

![Sequence — Đăng ký và xét duyệt phòng khám](../svg/04-clinic-registration-sequence.svg)

[Mở HTML](../html/04-clinic-registration-sequence.html) · [PlantUML](../plantuml/04-clinic-registration-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Admin có quyền?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người đăng ký / Web → Profile API | POST /api/v1/clinics |
| Trước điều kiện | Profile API → Profile DB | CLINIC tenant; creator membership CLINIC_ADMIN ACTIVE |
| Trước điều kiện | Profile API → Người đăng ký / Web | 201; clinic còn PENDING |
| Trước điều kiện | System Admin → Profile API | PATCH /api/v1/admin/clinics/{clinicId}/status |
| CÓ | Profile API → Profile DB | Khóa hàng; reason và optional expectedVersion |
| CÓ | Profile DB → Profile API | Trạng thái mới + version |
| CÓ | Profile API → System Admin | 200; decision inbox được xử lý độc lập |
| KHÔNG | Profile API → System Admin | 403; không có SYSTEM_ADMIN hiện hành |

## Ràng buộc và ngoại lệ

- Source cho phép PENDING/ACTIVE/SUSPENDED/REJECTED; chưa áp một đồ thị chuyển trạng thái chặt hơn.
- Tạo clinic không thay global role của người đăng ký. Admin-decision đi vào inbox qua polling, không phải FCM trực tiếp.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs:308](../../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs#L308)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:454](../../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L454)
- [src/services/AURA.Notification.Api/AdminDecisionNotificationWorker.cs:9](../../../../src/services/AURA.Notification.Api/AdminDecisionNotificationWorker.cs#L9)

[Về danh mục](../README.md)
