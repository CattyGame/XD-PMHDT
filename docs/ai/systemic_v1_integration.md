# Tích hợp systemic V1 vào AURA

Ngày 07/12/2026. Nhánh `feat/m4-systemic-v1-integration`, phát triển từ `develop@4e9e066`.

## Model và phạm vi

Model chính của nhánh nhận định bệnh hệ thống là `aura-systemic-findings-linear-v1`, SHA-256 `867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d`. Encoder ResNet34 ImageNet đóng băng có hash `b627a593bcbe140c234610266fe4f8ae95ea42fc881d091c9b6052e6b1d0590f`; ảnh RGB được pad toàn khung 224 px. Không train lại hay đổi trọng số/ngưỡng trong lượt tích hợp này.

| Nhãn | Đầu ra được phép | Ý nghĩa |
|---|---|---|
| `odir_h_label` | `REVIEW_SIGNAL` / `NO_MODEL_SIGNAL` | Nhãn H cấp bệnh nhân trong ODIR; một ảnh có thể thiếu thông tin hai mắt. |
| `hypertension` | `REVIEW_SIGNAL` / `NO_MODEL_SIGNAL` | Tín hiệu tương ứng nhãn chẩn đoán đã ghi trong RET-Amrita. |
| `coronary_artery_disease` | `INSUFFICIENT_EVIDENCE`, score/ngưỡng `null` | Không đủ bằng chứng model để phát nhận định bệnh. |
| `stroke_history` | `INSUFFICIENT_EVIDENCE`, score/ngưỡng `null` | Nhãn tiền sử, không dự báo đột quỵ tương lai hoặc đột quỵ cấp. |

Điểm V1 chưa hiệu chuẩn, không hiển thị như phần trăm xác suất bệnh. Tất cả đầu ra giữ `clinicalRiskAvailable=false`, `clinicalRiskLevel=null`, cần bác sĩ đối chiếu. Không có tín hiệu vượt ngưỡng không loại trừ bệnh. FR-3 về nguy cơ bệnh hệ thống được kiểm định vẫn có giới hạn nghiên cứu.

## Luồng phần mềm

1. Giữ nguyên upload, phân quyền, hàng đợi và xử lý chất lượng ảnh. Ảnh không đạt chất lượng không được chạy model để tạo nhận định.
2. AI chạy Frangi → RRWNet RITE/AVR → ResNet34 APTOS A/DR → systemic V1, tuần tự trong slot suy luận hiện có. Không trộn model DR với encoder/head systemic.
3. `research.systemic` chứa trạng thái, bốn nhãn, điểm/ngưỡng có thể null, hash model, số ảnh và giới hạn. Không trả bộ dữ liệu/nhãn huấn luyện hoặc thống kê đánh giá của bệnh nhân nguồn.
4. Worker giữ nguyên phần mở rộng trong `analysis_results.metrics.research`. API dựng `decisionSupport.systemic` từ kết quả đã lưu, xác minh hash, nguồn nhãn, ngưỡng và trạng thái. Ca cũ không được gán thêm kết quả systemic tự động.
5. Web hiển thị AI và nhận định bác sĩ riêng. Với từng nhãn, bác sĩ phải chọn **Giữ nhận định AI**, **Ghi nhận định riêng**, hoặc **Chưa đánh giá**. Chọn giữ `INSUFFICIENT_EVIDENCE` là giữ trạng thái thiếu bằng chứng, không phải xác nhận có bệnh.
6. Nhận định riêng cần nội dung và lý do điều chỉnh. API kiểm quyền phân công hiện có, phiên bản kết quả/review, hash model; đối chiếu và đóng dấu `aiStatus` từ DB. JSON `clinicalReview.systemicReview` được lưu cùng audit, không sửa kết quả AI gốc.
7. GET, lịch sử ca và snapshot báo cáo đọc lại cùng quyết định. PDF cá nhân, PDF batch và CSV giữ riêng nguồn model, đầu ra AI và đánh giá bác sĩ. `REVIEWED` là trạng thái công việc; từng nhãn `NOT_ASSESSED` vẫn hiển thị chưa đánh giá.

Quy tắc DR `aura-cds-dr-v1` giữ nguyên. Quy tắc systemic là `aura-cds-systemic-v1`; không dùng trường mức nguy cơ DR cũ để chứa nhãn bệnh hệ thống. Không cần migration vì cột JSONB `clinical_review` đã có.

## Lỗi và tương thích

- Thiếu/sai artifact hoặc lỗi suy luận systemic: trả `UNAVAILABLE`, không có điểm/nhận định được xác minh; DR/AVR độc lập vẫn được giữ. Readiness của bộ demo bật systemic phải thất bại nếu V1 không chạy được.
- Thiếu AVR giữ `null` và lý do, không đổi thành 0 hoặc nguy cơ thấp.
- Ca cũ tiếp tục đọc được mà không yêu cầu giả lập kết quả V1. Phiên bản AI/review cũ không được ghi đè; yêu cầu stale trả 409.
- Dữ liệu kiểm thử tổng hợp được ghi rõ trong test/receipt, không là bác sĩ nghiệm thu hoặc ground truth.

## Triển khai

Đồng bộ **AI Core, analysis-worker, Analysis API và aura-web** cùng một source revision. Giữ nguyên DB, kho ảnh, TLS, Identity và volumes.

Artifact ngoài Git: thư mục `model-artifacts/systemic-findings-v1` chứa `model.json` và `resnet34-imagenet-b627a593.pth`. Chuyển hai file qua kênh bàn giao có kiểm hash; không đóng gói ảnh nguồn vào serving image.

```powershell
$env:AURA_SYSTEMIC_V1_ARTIFACT_DIR = 'D:/duong-dan/systemic-findings-v1'
# Dùng cùng compose.yaml, compose.workers.yaml, compose.research-avr.yaml
# và compose.research-integrated.yaml trong môi trường đã cấu hình secrets/TLS.
```

Overlay mount đúng hai file chỉ đọc vào `/run/aura-systemic-v1/`; registry hiện hành và công cụ release yêu cầu cả head lẫn encoder. `--model-artifact systemic-v1=<model.json>` và `--model-artifact systemic-encoder=<encoder.pth>` bổ sung vào inventory release hiện có. Không đưa token/secret hoặc model weights vào Git.

Trên máy demo này, cấu hình hoạt động dự kiến tại `%USERPROFILE%/.aura/ops/systemic-v1/active.compose.private.json`; chạy `scripts/dev/Start-AuraDemo.ps1` sau khi đã provision cấu hình. Bộ rollback giữ image IDs và cấu hình trước thay đổi, dùng cùng dữ liệu; các ca có V1 vẫn được giữ trong DB sau rollback nhưng giao diện cũ chưa có chức năng đọc/duyệt phần mở rộng này. Không xóa dữ liệu để rollback.

## Xác minh

Kiểm thử API/worker/web, hợp đồng JSON Schema/OpenAPI, lưu/audit trên PostgreSQL fixture riêng và kiểm thử pipeline AI được lưu tại `.review-evidence/systemic-v1/` của worktree. Kết quả triển khai thực tế và các giới hạn sẽ được bổ sung sau khi chạy bộ demo; không coi mã nguồn build thành công là bằng chứng đã suy luận hoặc bác sĩ đã nghiệm thu.
