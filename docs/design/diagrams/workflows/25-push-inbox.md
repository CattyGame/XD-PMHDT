# 25. Bật push, nhận nền và mở thông báo an toàn

**Nhóm:** Giao tiếp · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-9, FR-39

## Activity

![Activity — Bật push, nhận nền và mở thông báo an toàn](../svg/25-push-inbox-activity.svg)

[Mở HTML](../html/25-push-inbox-activity.html) · [PlantUML](../plantuml/25-push-inbox-activity.puml)

## Sequence

![Sequence — Bật push, nhận nền và mở thông báo an toàn](../svg/25-push-inbox-sequence.svg)

[Mở HTML](../html/25-push-inbox-sequence.html) · [PlantUML](../plantuml/25-push-inbox-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Permission granted?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Browser / SW | Hành động người dùng gọi permission API |
| Trước điều kiện | Browser / SW → Người dùng / Web | granted/denied/default |
| CÓ | Browser / SW → FCM | Firebase token cho service worker |
| CÓ | Người dùng / Web → Notification API | POST /api/v1/notifications/devices; current account |
| CÓ | FCM → Browser / SW | Foreground toast; background SDK/SW display |
| CÓ | Browser / SW → Người dùng / Web | Allowlist same-origin target; ProtectedRoute yêu cầu login |
| CÓ | Người dùng / Web → Notification API | GET /api/v1/notifications/inbox; POST .../{id}/read |
| KHÔNG | Người dùng / Web → Người dùng / Web | Hiển thị lý do; không giả định có token |

## Ràng buộc và ngoại lệ

- Click không cấp quyền truy cập. API đích luôn kiểm current resource authority; hết phiên về login.
- Open link và mark-read là hai hành động khác; inbox read_at idempotent.
- Cài đặt hiện quản lý subscription/token thiết bị; chưa có API lưu tùy chọn mọi kênh thông báo.

## Truy vết mã nguồn

- [src/web/aura-web/src/components/NotificationSettings.tsx:209](../../../../src/web/aura-web/src/components/NotificationSettings.tsx#L209)
- [src/web/aura-web/src/firebase/firebaseMessagingWorker.js:16](../../../../src/web/aura-web/src/firebase/firebaseMessagingWorker.js#L16)
- [src/web/aura-web/src/firebase/notificationNavigation.ts:28](../../../../src/web/aura-web/src/firebase/notificationNavigation.ts#L28)
- [src/services/AURA.Notification.Api/Program.cs:467](../../../../src/services/AURA.Notification.Api/Program.cs#L467)

[Về danh mục](../README.md)
