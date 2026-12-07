# 01. Đăng ký, đăng nhập và cấp phiên backend

**Nhóm:** Tài khoản · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-1, FR-13

## Activity

![Activity — Đăng ký, đăng nhập và cấp phiên backend](../svg/01-auth-bootstrap-activity.svg)

[Mở HTML](../html/01-auth-bootstrap-activity.html) · [PlantUML](../plantuml/01-auth-bootstrap-activity.puml)

## Sequence

![Sequence — Đăng ký, đăng nhập và cấp phiên backend](../svg/01-auth-bootstrap-sequence.svg)

[Mở HTML](../html/01-auth-bootstrap-sequence.html) · [PlantUML](../plantuml/01-auth-bootstrap-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Profile đã READY?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Firebase Auth | Email/password, đăng ký email hoặc Google popup |
| Trước điều kiện | Firebase Auth → Người dùng / Web | Firebase ID token |
| Trước điều kiện | Người dùng / Web → Identity / Gateway | POST /api/v1/identity/bootstrap |
| Trước điều kiện | Identity / Gateway → Profile API | POST /internal/v1/profile/provision; service JWT |
| CÓ | Profile API → Identity / Gateway | Provision idempotent; PERSONAL tenant/patient |
| CÓ | Identity / Gateway → Người dùng / Web | ACTIVE account và provisioning READY |
| CÓ | Người dùng / Web → Profile API | GET /api/v1/profiles/me |
| CÓ | Profile API → Người dùng / Web | Context hợp lệ; session ready |
| KHÔNG | Profile API → Identity / Gateway | Provision lỗi hoặc dependency chưa sẵn sàng |
| KHÔNG | Identity / Gateway → Người dùng / Web | HTTP 200 có provisioning PENDING; Web chưa vào app |

## Ràng buộc và ngoại lệ

- Gateway và Identity xác minh Firebase token, bao gồm thu hồi token; UID không phải internal accountId.
- Bootstrap mới mặc định PATIENT. Profile chưa READY không được xem là đăng nhập backend thành công.
- Bootstrap không tự kích hoạt membership INVITED.

## Truy vết mã nguồn

- [src/web/aura-web/src/api/backendContext.ts:60](../../../../src/web/aura-web/src/api/backendContext.ts#L60)
- [src/services/AURA.Identity.Api/Program.cs:121](../../../../src/services/AURA.Identity.Api/Program.cs#L121)
- [src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs:16](../../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs#L16)

[Về danh mục](../README.md)
