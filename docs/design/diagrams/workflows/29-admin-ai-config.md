# 29. Cập nhật cấu hình AI có version và smoke

**Nhóm:** Quản trị · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-33

## Activity

![Activity — Cập nhật cấu hình AI có version và smoke](../svg/29-admin-ai-config-activity.svg)

[Mở HTML](../html/29-admin-ai-config-activity.html) · [PlantUML](../plantuml/29-admin-ai-config-activity.puml)

## Sequence

![Sequence — Cập nhật cấu hình AI có version và smoke](../svg/29-admin-ai-config-sequence.svg)

[Mở HTML](../html/29-admin-ai-config-sequence.html) · [PlantUML](../plantuml/29-admin-ai-config-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Candidate smoke đạt?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | System Admin → Analysis API / Journal | GET /api/v1/admin/ai/config |
| Trước điều kiện | System Admin → Analysis API / Journal | PUT /api/v1/admin/ai/config; expectedVersion,manifest,hash,reason |
| Trước điều kiện | Analysis API / Journal → DB / Runtime State | Lưu command intent/key trước call |
| Trước điều kiện | Analysis API / Journal → AI Runtime Registry | PUT /internal/v1/ai/config; ai:config service JWT |
| CÓ | AI Runtime Registry → DB / Runtime State | Đúng manifest/hash/version; pin in-flight snapshot |
| CÓ | AI Runtime Registry → Analysis API / Journal | Command receipt đối soát khi lost ACK |
| CÓ | Analysis API / Journal → DB / Runtime State | Reconcile journal và audit theo receipt |
| CÓ | Analysis API / Journal → System Admin | 200 |
| KHÔNG | AI Runtime Registry → Analysis API / Journal | Unknown manifest 404; stale 409; smoke fail 503 |
| KHÔNG | Analysis API / Journal → System Admin | Giữ active config; không nhận arbitrary weights |

## Ràng buộc và ngoại lệ

- Không có public Analysis admin rollback route được map; rollback nội bộ/service có nhưng không vẽ nút web chưa có.
- Thao tác thay config/artifact đã đăng ký không đồng nghĩa training tự động hoặc promote tùy ý Kaggle.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Upload/AiConfigService.cs:361](../../../../src/services/AURA.Analysis.Api/Upload/AiConfigService.cs#L361)
- [src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs:201](../../../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs#L201)
- [src/ai-core/app/services/runtime_registry.py:475](../../../../src/ai-core/app/services/runtime_registry.py#L475)

[Về danh mục](../README.md)
