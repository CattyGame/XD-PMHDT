# 05. Mời và chấp nhận thành viên phòng khám

**Nhóm:** Phòng khám · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-23

## Activity

![Activity — Mời và chấp nhận thành viên phòng khám](../svg/05-clinic-invitation-activity.svg)

[Mở HTML](../html/05-clinic-invitation-activity.html) · [PlantUML](../plantuml/05-clinic-invitation-activity.puml)

## Sequence

![Sequence — Mời và chấp nhận thành viên phòng khám](../svg/05-clinic-invitation-sequence.svg)

[Mở HTML](../html/05-clinic-invitation-sequence.html) · [PlantUML](../plantuml/05-clinic-invitation-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Token/email hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Clinic Admin / Web → Profile API | POST /api/v1/clinics/{clinicId}/memberships/invite |
| Trước điều kiện | Profile API → Profile DB | Hash token 32 bytes; hết hạn sau 72h |
| Trước điều kiện | Profile API → Clinic Admin / Web | 201; token bàn giao cho người nhận |
| Trước điều kiện | Người nhận / Web → Profile API | POST /api/v1/clinics/invitations/{membershipId}/accept |
| Trước điều kiện | Profile API → Profile DB | Verified email; đúng account/email; hash và expiry |
| CÓ | Profile API → Profile DB | Consume token + membership ACTIVE + audit |
| CÓ | Profile API → Người nhận / Web | 200 |
| KHÔNG | Profile API → Người nhận / Web | Email chưa verified/mismatch 403; expiry 410; token sai 400 |

## Ràng buộc và ngoại lệ

- Luồng này dùng explicit accept; bootstrap không tự accept.
- Route POST .../memberships bằng accountId là đường cấp ACTIVE trực tiếp khác. DELETE membership thu hồi ACTIVE và chặn xóa sole admin; không phải hủy token INVITED.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs:460](../../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs#L460)
- [src/services/AURA.Profile.Api/ProfilePublicMembershipEndpoints.cs:25](../../../../src/services/AURA.Profile.Api/ProfilePublicMembershipEndpoints.cs#L25)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:1808](../../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L1808)

[Về danh mục](../README.md)
