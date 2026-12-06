# 10. Khôi phục tải ảnh và kết quả chưa rõ

**Nhóm:** Phân tích · **Phạm vi source:** `IMPLEMENTED` · **SRS:** FR-2, FR-24

## Activity

![Activity — Khôi phục tải ảnh và kết quả chưa rõ](../svg/10-upload-recovery-activity.svg)

[Mở HTML](../html/10-upload-recovery-activity.html) · [PlantUML](../plantuml/10-upload-recovery-activity.puml)

## Sequence

![Sequence — Khôi phục tải ảnh và kết quả chưa rõ](../svg/10-upload-recovery-sequence.svg)

[Mở HTML](../html/10-upload-recovery-sequence.html) · [PlantUML](../plantuml/10-upload-recovery-sequence.puml)

## Thông điệp và nhánh

**Điều kiện Sequence:** Đã rõ kết quả?

| Nhánh | Bên gửi → bên nhận | Thông điệp đầy đủ |
|---|---|---|
| Trước điều kiện | Web / Reconciler → Analysis API / Journal | GET /api/v1/analysis-upload-batches/{batchId} |
| Trước điều kiện | Analysis API / Journal → Web / Reconciler | DECLARED/STAGED/UNKNOWN/ACCEPTED/REJECTED |
| Trước điều kiện | Web / Reconciler → Analysis API / Journal | Lease và journal phase; cùng deterministic key |
| Trước điều kiện | Analysis API / Journal → Billing API | Replay reservation với key và generation gốc |
| Trước điều kiện | Billing API → Analysis API / Journal | Reservation đã được xác minh |
| CÓ | Analysis API / Journal → Billing API | Chỉ sau quyết định abort hợp lệ |
| CÓ | Analysis API / Journal → Private Blob | Xóa đúng attempt blob sau release chắc chắn |
| CÓ | Analysis API / Journal → Web / Reconciler | Giữ accepted receipt hoặc aborted outcome |
| KHÔNG | Analysis API / Journal → Web / Reconciler | Dependency chưa rõ; không release/delete chỉ do timeout |

## Ràng buộc và ngoại lệ

- Recovery không tự tiếp nhận upload đã quá tuổi; acceptance cần caller authority hiện hành và bytes gốc.
- Timeout/lost COMMIT acknowledgment không phải bằng chứng đủ để hoàn credit hay xóa originals.
- Replay reserve trước decision để biết outcome; chỉ bù trừ khi journal và lease xác nhận đủ bằng chứng.

## Truy vết mã nguồn

- [src/services/AURA.Analysis.Api/Upload/UploadRecovery.cs:25](../../../../src/services/AURA.Analysis.Api/Upload/UploadRecovery.cs#L25)
- [src/services/AURA.Analysis.Api/Upload/UploadRecoveryReconciler.cs:3](../../../../src/services/AURA.Analysis.Api/Upload/UploadRecoveryReconciler.cs#L3)
- [src/services/AURA.Analysis.Api/Upload/ItemUploadService.cs:268](../../../../src/services/AURA.Analysis.Api/Upload/ItemUploadService.cs#L268)

[Về danh mục](../README.md)
