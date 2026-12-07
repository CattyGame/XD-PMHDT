# 02. Khôi phục phiên, retry và đăng xuất

**Nhóm:** Tài khoản · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-1, FR-9, FR-37

## Activity

![Activity — Khôi phục phiên, retry và đăng xuất](../svg/02-session-logout-activity.svg)

[Mở HTML](../html/02-session-logout-activity.html) · [PlantUML](../plantuml/02-session-logout-activity.puml)

## Sequence

![Sequence — Khôi phục phiên, retry và đăng xuất](../svg/02-session-logout-sequence.svg)

[Mở HTML](../html/02-session-logout-sequence.html) · [PlantUML](../plantuml/02-session-logout-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Sign-out thành công?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Firebase Auth → Session Store | onAuthStateChanged; context không lưu dài hạn |
| Trước điều kiện | Session Store → Người dùng / Web | Chỉ công bố sau backend validation |
| Trước điều kiện | Người dùng / Web → Session Store | Hủy generation/AbortController hiện tại |
| Trước điều kiện | Session Store → Notification API | Best-effort unregister; xóa FCM token cục bộ |
| Trước điều kiện | Session Store → Firebase Auth | Firebase signOut; không có endpoint logout backend |
| CÓ | Firebase Auth → Session Store | Danh tính Firebase đã kết thúc |
| CÓ | Session Store → Người dùng / Web | Xóa previews/context; protected route trở về login |
| KHÔNG | Session Store → Người dùng / Web | ERR_SIGN_OUT_FAILED; session error, cho người dùng thử lại |

## Ràng buộc và ngoại lệ

- Shared Session Store cleanup là best effort; một số component cũ có trình tự riêng. Sơ đồ mô tả store dùng chung hiện hành.
- Kết quả nạp context cũ bị loại bằng generation/UID check; không đưa context tài khoản trước sang tài khoản mới.

## Truy vết mã nguồn

- [src/web/aura-web/src/auth/backendSessionStore.ts:15](../../../../src/web/aura-web/src/auth/backendSessionStore.ts#L15)
- [src/web/aura-web/src/auth/backendSessionStore.ts:127](../../../../src/web/aura-web/src/auth/backendSessionStore.ts#L127)

[Về danh mục](../README.md)
