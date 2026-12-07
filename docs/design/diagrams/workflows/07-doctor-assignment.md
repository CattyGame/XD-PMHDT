# 07. Phân công, thu hồi và chuyển bác sĩ

**Nhóm:** Phòng khám · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-13, FR-18, FR-23

## Activity

![Activity — Phân công, thu hồi và chuyển bác sĩ](../svg/07-doctor-assignment-activity.svg)

[Mở HTML](../html/07-doctor-assignment-activity.html) · [PlantUML](../plantuml/07-doctor-assignment-activity.puml)

## Sequence

![Sequence — Phân công, thu hồi và chuyển bác sĩ](../svg/07-doctor-assignment-sequence.svg)

[Mở HTML](../html/07-doctor-assignment-sequence.html) · [PlantUML](../plantuml/07-doctor-assignment-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Binding hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Clinic Admin → Profile API | POST /api/v1/clinics/{clinicId}/assignments |
| Trước điều kiện | Profile API → Identity / Analysis | Identity: ACTIVE + DOCTOR; Analysis: optional analysis binding |
| Trước điều kiện | Profile API → Profile DB | Profile DB: active clinic, DOCTOR membership và patient đúng tenant |
| CÓ | Profile API → Profile DB | analysisId null = toàn patient; có ID = riêng case |
| CÓ | Profile API → Clinic Admin | 200 hoặc 409 nếu đã ACTIVE |
| CÓ | Clinic Admin → Profile API | DELETE .../assignments/{assignmentId} hoặc POST .../transfer |
| CÓ | Profile API → Profile DB | Thu hồi; transfer revoke + create trong transaction |
| KHÔNG | Profile API → Clinic Admin | Bác sĩ/patient/case không hợp lệ; không mở quyền |

## Ràng buộc và ngoại lệ

- Case-specific assignment không cấp longitudinal history toàn bệnh nhân.
- Batch assignment xử lý từng bệnh nhân, không all-or-nothing cho cả batch. Transfer riêng có transaction.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs:691](../../../../src/services/AURA.Profile.Api/ProfileCoreEndpoints.cs#L691)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:1160](../../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L1160)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:1475](../../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L1475)

[Về danh mục](../README.md)
