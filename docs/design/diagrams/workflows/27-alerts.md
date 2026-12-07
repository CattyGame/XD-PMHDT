# 27. Danh sách cảnh báo và xác nhận xử lý

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-5, FR-29

## Activity

![Activity — Danh sách cảnh báo và xác nhận xử lý](../svg/27-alerts-activity.svg)

[Mở HTML](../html/27-alerts-activity.html) · [PlantUML](../plantuml/27-alerts-activity.puml)

## Sequence

![Sequence — Danh sách cảnh báo và xác nhận xử lý](../svg/27-alerts-sequence.svg)

[Mở HTML](../html/27-alerts-sequence.html) · [PlantUML](../plantuml/27-alerts-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Cảnh báo trong scope?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Clinic / Doctor Web → Analysis AlertService | GET /api/v1/clinics/{clinicId}/alerts |
| Trước điều kiện | Analysis AlertService → Profile Authority | Clinic/doctor current authorized scope |
| CÓ | Analysis AlertService → Alert Repository | Query bounded candidates và dữ liệu hợp lệ |
| CÓ | Analysis AlertService → Clinic / Doctor Web | Cursor; không suy missing AVR thành low risk |
| CÓ | Clinic / Doctor Web → Analysis AlertService | PATCH /api/v1/clinics/{clinicId}/alerts/{alertId} |
| CÓ | Analysis AlertService → Alert Repository | Kiểm quyền hiện hành; ACKNOWLEDGED/CLOSED |
| KHÔNG | Analysis AlertService → Clinic / Doctor Web | Không được cập nhật/read ngoài scope |

## Ràng buộc và ngoại lệ

- Cảnh báo dựa dữ liệu/quy tắc được phép và provenance; không hứa có nguy cơ lâm sàng khi integrated risk_available=false.
- Luồng list/ack không tự chứng minh một hệ thống cảnh báo sức khỏe đa bệnh đã được kiểm định.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/AlertEndpoints.cs:11](../../../../src/services/AURA.Analysis.Api/Http/AlertEndpoints.cs#L11)
- [src/services/AURA.Analysis.Api/Alerts/AlertService.cs:1](../../../../src/services/AURA.Analysis.Api/Alerts/AlertService.cs#L1)

[Về danh mục](../README.md)
