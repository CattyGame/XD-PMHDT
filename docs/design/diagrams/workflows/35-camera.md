# 35. Camera/NiFi: tiếp nhận ảnh bằng service principal

**Nhóm:** Tích hợp · **Phạm vi source:** `OPTIONAL_PROFILE` · **SRS:** FR-2, FR-24

## Activity

![Activity — Camera/NiFi: tiếp nhận ảnh bằng service principal](../svg/35-camera-activity.svg)

[Mở HTML](../html/35-camera-activity.html) · [PlantUML](../plantuml/35-camera-activity.puml)

## Sequence

![Sequence — Camera/NiFi: tiếp nhận ảnh bằng service principal](../svg/35-camera-sequence.svg)

[Mở HTML](../html/35-camera-sequence.html) · [PlantUML](../plantuml/35-camera-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Delegation hợp lệ?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Camera / NiFi → Gateway / Analysis | POST /api/v1/analyses/camera; x-device-id + service token |
| Trước điều kiện | Gateway / Analysis → Profile Delegation | POST /internal/v1/profile/camera-delegation/resolve |
| CÓ | Profile Delegation → Gateway / Analysis | Service principal/client/device/patient/tenant/clinic |
| CÓ | Gateway / Analysis → Journal + Private Blob | Cùng admission journal/reservation/blob/outbox |
| CÓ | Gateway / Analysis → Camera / NiFi | Key/correlation ổn định cho replay và receipt |
| KHÔNG | Gateway / Analysis → Camera / NiFi | Token/delegation/metadata sai; không nhận forged actor/tenant |

## Ràng buộc và ngoại lệ

- API camera có trong source; NiFi/reporting DB là profile tùy chọn, không thuộc 13 service đang demo.
- NiFi HTTP ingress không đồng nghĩa DICOM/OCT inference; endpoint hiện cần một ảnh và patient binding.
- Không tự suy receipt NiFi cũ thành bằng chứng camera hardware đã được nghiệm thu ở môi trường hiện tại.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs:311](../../../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs#L311)
- [src/services/AURA.Analysis.Api/Upload/CameraDelegationClient.cs:23](../../../../src/services/AURA.Analysis.Api/Upload/CameraDelegationClient.cs#L23)
- [src/services/AURA.Profile.Api/CameraDelegationEndpoints.cs:12](../../../../src/services/AURA.Profile.Api/CameraDelegationEndpoints.cs#L12)

[Về danh mục](../README.md)
