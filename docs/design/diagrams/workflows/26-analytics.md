# 26. Dashboard, thống kê và xu hướng theo quyền

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-17, FR-21, FR-25, FR-27, FR-35, FR-36

## Activity

![Activity — Dashboard, thống kê và xu hướng theo quyền](../svg/26-analytics-activity.svg)

[Mở HTML](../html/26-analytics-activity.html) · [PlantUML](../plantuml/26-analytics-activity.puml)

## Sequence

![Sequence — Dashboard, thống kê và xu hướng theo quyền](../svg/26-analytics-sequence.svg)

[Mở HTML](../html/26-analytics-sequence.html) · [PlantUML](../plantuml/26-analytics-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Scope được cấp?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Doctor / Clinic / Admin → Analysis Analytics | Clinic/admin/doctor summary hoặc patient trends |
| Trước điều kiện | Analysis Analytics → Profile Authority | Resolve ANALYTICS authority; finite patient IDs |
| CÓ | Analysis Analytics → Analysis DB | Filter tenant/patient/window; missing AVR và quality riêng |
| CÓ | Analysis Analytics → Billing API | Owner summary theo quyền; chỉ scope phù hợp |
| CÓ | Analysis Analytics → Doctor / Clinic / Admin | Counts/coverage/trends + source versions |
| KHÔNG | Analysis Analytics → Doctor / Clinic / Admin | 403; thiếu authority/dependency 503, không global fallback |

## Ràng buộc và ngoại lệ

- Endpoints: /api/v1/analytics/clinics/{clinicId}/summary, /api/v1/admin/analytics/summary, /api/v1/doctors/me/summary và /api/v1/analyses/patients/{patientId}/trends.
- Xu hướng không trộn model/config thiếu provenance; AVR null không tính thành 0 hay LOW.
- Thống kê không chứng minh tỷ lệ chính xác hoặc SLA AI; scientific/latency gates giữ riêng.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/AnalyticsEndpoints.cs:12](../../../../src/services/AURA.Analysis.Api/Http/AnalyticsEndpoints.cs#L12)
- [src/services/AURA.Analysis.Api/Analytics/AnalyticsService.cs:1](../../../../src/services/AURA.Analysis.Api/Analytics/AnalyticsService.cs#L1)
- [src/services/AURA.Analysis.Api/Analytics/AnalyticsAccessClient.cs:1](../../../../src/services/AURA.Analysis.Api/Analytics/AnalyticsAccessClient.cs#L1)

[Về danh mục](../README.md)
