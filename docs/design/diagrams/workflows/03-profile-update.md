# 03. Xem và cập nhật hồ sơ cá nhân

**Nhóm:** Tài khoản · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-8

## Activity

![Activity — Xem và cập nhật hồ sơ cá nhân](../svg/03-profile-update-activity.svg)

[Mở HTML](../html/03-profile-update-activity.html) · [PlantUML](../plantuml/03-profile-update-activity.puml)

## Sequence

![Sequence — Xem và cập nhật hồ sơ cá nhân](../svg/03-profile-update-sequence.svg)

[Mở HTML](../html/03-profile-update-sequence.html) · [PlantUML](../plantuml/03-profile-update-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Version còn khớp?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Profile API | GET /api/v1/profiles/me |
| Trước điều kiện | Profile API → Identity API | Current active account context |
| Trước điều kiện | Profile API → Người dùng / Web | Profile + ETag profileVersion |
| Trước điều kiện | Người dùng / Web → Profile API | PATCH /api/v1/profiles/me; If-Match |
| CÓ | Profile API → Profile DB | Conditional update theo account và expected version |
| CÓ | Profile DB → Profile API | Commit cập nhật hồ sơ PERSONAL |
| CÓ | Profile API → Người dùng / Web | 200 + ETag mới |
| KHÔNG | Profile API → Người dùng / Web | 409; không ghi đè chỉnh sửa đồng thời |

## Ràng buộc và ngoại lệ

- Validate displayName, phone, DOB, gender và độ dài medicalHistory; payload sai trả 400.
- PERSONAL patientId trong profiles/me khác CLINIC_MANAGED patientId do phòng khám tạo.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs:75](../../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs#L75)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:195](../../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L195)

[Về danh mục](../README.md)
