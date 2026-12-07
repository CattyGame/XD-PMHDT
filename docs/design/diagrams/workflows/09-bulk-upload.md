# 09. Tải nhiều ảnh: manifest, item và finalize

**Nhóm:** Phân tích · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-2, FR-24

## Activity

![Activity — Tải nhiều ảnh: manifest, item và finalize](../svg/09-bulk-upload-activity.svg)

[Mở HTML](../html/09-bulk-upload-activity.html) · [PlantUML](../plantuml/09-bulk-upload-activity.puml)

## Sequence

![Sequence — Tải nhiều ảnh: manifest, item và finalize](../svg/09-bulk-upload-sequence.svg)

[Mở HTML](../html/09-bulk-upload-sequence.html) · [PlantUML](../plantuml/09-bulk-upload-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Item sẵn sàng?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Người dùng / Web → Analysis API | POST /api/v1/analysis-upload-batches |
| Trước điều kiện | Analysis API → Profile / Billing | ANALYSIS_CREATE từng patient; finite staging quota |
| Trước điều kiện | Analysis API → DB + Private Blob | Lưu parent batch + DECLARED items |
| Trước điều kiện | Người dùng / Web → Analysis API | PUT .../{batchId}/items/{itemId}; key=itemId |
| CÓ | Analysis API → DB + Private Blob | Validate bytes/SHA; private staging blob |
| CÓ | Người dùng / Web → Analysis API | POST .../{batchId}/finalize |
| CÓ | Analysis API → Profile / Billing | Durable acceptance từng ảnh mới; duplicate không reserve |
| CÓ | Analysis API → DB + Private Blob | Journal + ảnh/job/outbox; parent admission hoàn tất |
| CÓ | Analysis API → Người dùng / Web | GET /api/v1/batches/{batchId} |
| KHÔNG | Analysis API → Người dùng / Web | DECLARED chưa đủ; UNKNOWN phải reconcile, không finalize giả |

## Ràng buộc và ngoại lệ

- Multipart legacy POST /analyses chỉ nhận 1 ảnh; multi-image dùng protocol này.
- Web tự thử serial một lượt khi còn lỗi contention 409 REQUEST_IN_PROGRESS; giữ nguyên key và skip STAGED.
- Cùng patient/modality/eye/SHA có thể thành DUPLICATE và không trừ credit mới.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs:59](../../../../src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs#L59)
- [src/services/AURA.Analysis.Api/Upload/ItemUploadService.cs:50](../../../../src/services/AURA.Analysis.Api/Upload/ItemUploadService.cs#L50)
- [src/web/aura-web/src/api/itemUpload.ts:1](../../../../src/web/aura-web/src/api/itemUpload.ts#L1)

[Về danh mục](../README.md)
