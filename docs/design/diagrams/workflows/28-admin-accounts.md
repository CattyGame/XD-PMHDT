# 28. Quản trị tài khoản, vai trò và doctor capability

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-31, FR-32

## Activity

![Activity — Quản trị tài khoản, vai trò và doctor capability](../svg/28-admin-accounts-activity.svg)

[Mở HTML](../html/28-admin-accounts-activity.html) · [PlantUML](../plantuml/28-admin-accounts-activity.puml)

## Sequence

![Sequence — Quản trị tài khoản, vai trò và doctor capability](../svg/28-admin-accounts-sequence.svg)

[Mở HTML](../html/28-admin-accounts-sequence.html) · [PlantUML](../plantuml/28-admin-accounts-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Guard/version hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | System Admin → Identity API | GET /api/v1/admin/accounts |
| Trước điều kiện | Identity API → Identity DB | Filter/cursor trong phạm vi admin |
| Trước điều kiện | Identity API → System Admin | Account status/roles/version |
| Trước điều kiện | System Admin → Identity API | PATCH .../status hoặc .../roles; expectedVersion + reason |
| Trước điều kiện | Identity API → Identity DB | Recheck actor; chặn self-disable/self-demote/last admin |
| CÓ | Identity API → Identity DB | Atomic version/role/status và lifecycle audit |
| CÓ | Identity API → System Admin | 200; doctor capability dùng PUT riêng |
| KHÔNG | Identity API → System Admin | 400 self/last-admin guard; actor auth 403; stale version 409; DOCTOR capability route riêng |

## Ràng buộc và ngoại lệ

- DOCTOR global capability dùng PUT /api/v1/admin/accounts/{accountId}/doctor-capability; không thêm qua general roles patch.
- Disable backend account không gọi Firebase disable API ở các handler này; downstream current authority chặn truy cập.

## Truy vết mã nguồn

- [src/services/AURA.Identity.Api/Program.cs:386](../../../../src/services/AURA.Identity.Api/Program.cs#L386)
- [src/services/AURA.Identity.Api/IdentityRepository.cs:319](../../../../src/services/AURA.Identity.Api/IdentityRepository.cs#L319)
- [src/services/AURA.Identity.Api/IdentityRepository.cs:541](../../../../src/services/AURA.Identity.Api/IdentityRepository.cs#L541)

[Về danh mục](../README.md)
