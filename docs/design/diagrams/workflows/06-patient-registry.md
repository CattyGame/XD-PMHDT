# 06. Danh bạ và hồ sơ bệnh nhân phòng khám

**Nhóm:** Phòng khám · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-13, FR-18, FR-23

## Activity

![Activity — Danh bạ và hồ sơ bệnh nhân phòng khám](../svg/06-patient-registry-activity.svg)

[Mở HTML](../html/06-patient-registry-activity.html) · [PlantUML](../plantuml/06-patient-registry-activity.puml)

## Sequence

![Sequence — Danh bạ và hồ sơ bệnh nhân phòng khám](../svg/06-patient-registry-sequence.svg)

[Mở HTML](../html/06-patient-registry-sequence.html) · [PlantUML](../plantuml/06-patient-registry-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Được xem/sửa?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Nhân viên / Bác sĩ → Profile API | GET /api/v1/clinics/{clinicId}/patients |
| Trước điều kiện | Profile API → Identity API | Xác thực account ACTIVE |
| Trước điều kiện | Profile API → Profile DB | Clinic, membership và assignment hiện hành |
| CÓ | Profile API → Nhân viên / Bác sĩ | Chỉ bệnh nhân được phép; STAFF che medicalHistory |
| CÓ | Nhân viên / Bác sĩ → Profile API | POST collection hoặc PATCH .../{patientId} |
| CÓ | Profile API → Profile DB | Tạo patientId CLINIC_MANAGED; linked_account_id NULL |
| CÓ | Profile API → Nhân viên / Bác sĩ | 201 tạo / 200 cập nhật |
| KHÔNG | Profile API → Nhân viên / Bác sĩ | 403 hoặc 404; không trả dữ liệu ngoài phạm vi |

## Ràng buộc và ngoại lệ

- Bác sĩ chỉ đọc bệnh nhân được phân công; quản lý/sửa registry thuộc clinic admin hoặc staff theo policy. Clinic suspended chỉ cho đọc, không mutation.
- Chưa có endpoint production tự liên kết clinic patient với tài khoản cá nhân; không vẽ chức năng liên kết tự động.
- Danh bạ có limit/offset và nút trang trước/tiếp; đổi clinic hoặc tìm kiếm reset trang. Thu hồi quyền phải xóa cả danh sách và chi tiết đang mở.

## Truy vết mã nguồn

- [src/services/AURA.Profile.Api/ProfilePatientEndpoints.cs:12](../../../../src/services/AURA.Profile.Api/ProfilePatientEndpoints.cs#L12)
- [src/services/AURA.Profile.Api/ProfileRepository.cs:1541](../../../../src/services/AURA.Profile.Api/ProfileRepository.cs#L1541)
- [src/services/AURA.Profile.Api/ProfileRepository.Security.cs:772](../../../../src/services/AURA.Profile.Api/ProfileRepository.Security.cs#L772)

[Về danh mục](../README.md)
