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

Trên máy demo này, cấu hình hoạt động tại `%USERPROFILE%/.aura/ops/systemic-v1/active.compose.private.json`; chạy `scripts/dev/Start-AuraDemo.ps1` để khởi động lại bộ đã provision. Bộ rollback giữ image IDs và cấu hình trước thay đổi, dùng cùng dữ liệu; các ca có V1 vẫn được giữ trong DB sau rollback nhưng giao diện cũ chưa có chức năng đọc/duyệt phần mở rộng này. Không xóa dữ liệu để rollback. Script quay lại bộ cũ: `%USERPROFILE%/.aura/ops/systemic-v1/Rollback-AuraDemo.ps1`. Đã xác minh image/cấu hình rollback còn đủ; chưa thực hiện đổi qua lại trên bộ demo trong lượt này.

Ảnh được xử lý từ lần cập nhật này có V1; không tự thêm nhận định hoặc ghi đè kết quả của ca cũ. Worklist bác sĩ chỉ liệt kê ca **chờ duyệt** theo thiết kế hiện có. Sau khi lưu, ca đã duyệt được đọc từ lịch sử bệnh nhân/trang kết quả được phân quyền.

## Bác sĩ thao tác trên web

1. Đăng nhập tài khoản `DOCTOR` đã được phân công, mở `/doctor/workspace` và chọn phòng khám.
2. Tìm bệnh nhân, mở ca chờ duyệt. Đọc khối “Nhận định gợi ý bệnh hệ thống — systemic V1”, nguồn nhãn và các cảnh báo.
3. Chọn cách xử lý cho cả bốn nhãn. Khi chọn ghi nhận định riêng, nhập nội dung và lý do điều chỉnh; kết luận và khuyến nghị chung vẫn do bác sĩ nhập.
4. Bấm “Xác nhận và lưu đánh giá”. Không chọn giữ nhận định AI để thay thế việc khám lâm sàng; CAD/stroke thiếu bằng chứng vẫn giữ đúng trạng thái đó.
5. Mở ca từ lịch sử bệnh nhân để xem lại sau tải trang. PDF ca và PDF/CSV batch có nguồn model, trạng thái AI và từng quyết định bác sĩ.

## Xác minh

Receipt đã lược bỏ dữ liệu tài khoản: [systemic_v1_integration_20261207.json](../benchmarks/systemic_v1_integration_20261207.json). Log/TRX/XML và ảnh kiểm thử nằm tại `.review-evidence/systemic-v1/` của worktree; tệp `.private.*` không được đưa vào Git.

| Kiểm tra | Kết quả |
|---|---|
| AI regression | 406 passed, 6 skipped; không tính skipped là đã kiểm |
| Web regression | 643 passed, 5 skipped; TypeScript đạt, lint không có error, còn cảnh báo có sẵn |
| Analysis API regression | 534 passed, 46 PostgreSQL/environment tests skipped trong lượt unit |
| Worker regression | 63 passed, 6 storage/PostgreSQL tests skipped; đường worker thật đã chạy trong hai ca demo |
| PostgreSQL fixture riêng | Áp 55 migration theo initializer; 55 kiểm thử review/audit/concurrency/report đạt, không bỏ qua |
| Release/rollback helpers | 74 passed, 83 subtests |
| Hợp đồng | Ba OpenAPI/CDS specs, schema DR/systemic và regression Analysis đạt; raw/Cds JSON từ ca thật khớp schema |
| Demo HTTPS | 13 container running/healthy; readiness suy luận đạt; hai hash V1 trong container khớp, hai bind chỉ đọc |
| Hai ảnh native, tài khoản TEST | Giữ nhận định ở ca 1; chỉnh một nhãn và chọn chưa đánh giá ở ca 2; đọc lại trên web bác sĩ/người xem được cấp quyền đạt; không bypass TLS |
| Dữ liệu và quyền | AI payload không đổi; hai review có audit khớp JSON; stale 409; người không liên quan và người không có vai trò bác sĩ bị từ chối |
| Báo cáo thật | Hai PDF ca, mỗi tệp 2 trang và <1,2 MB; PDF batch 1 trang; CSV 26 cột đồng nhất và hai dòng ca, giữ score null/đánh giá bác sĩ |

Bốn serving image của lượt demo có source revision `528f089237079a75759e4025a82bc62f35e21cc9`. Nhãn revision/tree của image và container đã được đồng bộ; việc sửa metadata giữ nguyên các filesystem layer đã qua E2E. Lớp dependency AI/nginx được tái sử dụng từ image cũ đã pin; các đầu vào dependency AI được đối chiếu trước khi chép source. API và worker được build/publish bằng Dockerfile của dự án. Cấu hình Firebase/FCM được giữ nguyên và không xuất ra log.

Hai lượt suy luận mất 19.211,72 ms và 19.200,53 ms; đây là kiểm thử chức năng với hai ảnh, không phải p95/load benchmark hay độ chính xác bệnh. Mọi nội dung bác sĩ trong hai ca đều mang dấu **SYNTHETIC SOFTWARE TEST**, không phải bác sĩ phê duyệt lâm sàng hoặc nhãn huấn luyện mới. Chưa kiểm trên máy/người nhận sạch hoặc cohort lâm sàng độc lập. Không suy ra FR-3 nguy cơ bệnh hệ thống đã được kiểm định từ việc luồng phần mềm hoạt động.
