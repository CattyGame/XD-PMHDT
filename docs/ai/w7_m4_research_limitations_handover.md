# Bàn giao Giới hạn Nghiên cứu & Regression Ảnh khó — Module M4 (Sprint 7 / W7-M4-03 / SCRUM-407)

**Phạm vi tài liệu:** Bàn giao kỹ thuật chính thức cho nhánh AI Core (`src/ai-core`), hợp đồng API (`1.3.0` bảo toàn lịch sử & `1.4.0` hiện hành), luồng tiêu thụ Worker / Analysis API / PDF / Web (`AnalysisResultPage.tsx`), và bộ kiểm thử ảnh khó / fail-closed của Module M4.
**Cập nhật mô hình hiện hành (03/12/2026):** DR serving mặc định hiện hành là **ResNet34 APTOS A** (`FUNDUS_FOV_PAD_384_V1`, SHA-256 `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494`); **HRF224** và **mock inference** đã ngừng phục vụ; cơ chế admission đồng thời sử dụng `FairInferenceSlot` (`src/ai-core/app/inference_admission.py`). Xem [resnet34_a_only.md](resnet34_a_only.md) và [w7_m4_v2_evaluation_inventory.md](w7_m4_v2_evaluation_inventory.md).
**Trạng thái lâm sàng:** `clinicalValidation = false`, `icdrGradingSupported = false`, `expert_confirmed = false` (tuyệt đối không sinh `expert_confirmed=true` từ kết quả máy) — **chỉ phục vụ nghiên cứu / hỗ trợ tham khảo kỹ thuật, không phải thiết bị y tế hay công cụ chẩn đoán lâm sàng.**

---

## 1. Phạm vi chức năng đã xác minh vs. Giới hạn khoa học hiện hữu

| Thành phần | Trạng thái serving | Phạm vi đã xác minh (Functional / Engineering) | Giới hạn khoa học bắt buộc nêu rõ |
| :--- | :--- | :--- | :--- |
| **ResNet34 APTOS A (DR vs No-DR)** | **Hiện hành (từ 01/12/2026)** | Phân loại nhị phân nghiên cứu (`task=dr_vs_no_dr`) trên khung toàn FOV `FUNDUS_FOV_PAD_384_V1` (`Trim black border -> Pad square -> Resize(384x384) -> Normalize(ImageNet)`), checkpoint pin SHA-256 `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494` kiểm fail-closed trước giải tuần tự (`dr_aptos_service.py`); Grad-CAM thật từ `layer4` đúng kích thước `384×384`; `risk_available=false`. | **Không phải phân độ 5 mức ICDR** (`notIcdrGrading=true`). Kết quả `No-DR` **không đồng nghĩa mắt khỏe hoặc toàn bộ nguy cơ thấp**. Holdout nội bộ APTOS 529 ca (`AUC=0.997655`, `515/529`) là đánh giá hồi cứu đã xem kết quả và **chưa xác lập độc lập bệnh nhân** (`patient_independence=NOT_ESTABLISHED`). Bản đồ Grad-CAM `384×384` chỉ là giải thích mô hình trong khung pad384, **không phải nhãn tổn thương chuyên gia**. |
| **HRF Binary DR CNN (`ResNet34`)** | **Đã ngừng phục vụ (Lịch sử)** | Chỉ còn hỗ trợ **đọc lại siêu dữ liệu và ảnh kết quả lịch sử `224×224`** trên Worker/API/PDF/Web; nhánh suy luận HRF224 và mock đã gỡ bỏ hoàn toàn khỏi runtime (`app/main.py` trả `503 SERVICE_NOT_READY` với engine đã nghỉ). | **Giới hạn hình học lịch sử (`IMAGENET_CENTER_CROP_224`):** kết quả lịch sử trước 01/12/2026 dùng `Resize(shorter_edge=256) -> CenterCrop(224x224)`. Bản đồ nhiệt `224×224` chỉ phản ánh vùng crop trung tâm 224×224 — **tuyệt đối không phủ/kéo giãn lên full-frame ảnh fundus native**. Khả năng đọc lại kết quả cũ không đồng nghĩa hệ thống vẫn chạy model HRF224. |
| **Frangi v0.2 Vessel Segmentation** | **Hiện hành** | Chạy CPU ổn định trên ảnh gốc (`RGB -> Green -> Gaussian -> 6-pass separable Hessian`), giữ nguyên kích thước ảnh, Golden Parity `Dice = 1.000000` (`0` pixel lệch so với `skimage.filters.frangi`). | Thuật toán lọc giải tích không học sâu và không đồng nghĩa mô hình phân loại DR: `CHASE_DB1` Mean Dice `~0.40` (full 28) / `0.420052` (test 6), `HRF` Mean Dice `~0.48`. Không trả nguy cơ lâm sàng trong cấu hình mặc định (`risk_available=false`, `risk_assessment=null`). |
| **AVR V8 (RRWNet RITE + LU-Net v2 ONNX + Knudtson)** | **Hiện hành (giữ nguyên RRWNet RITE)** | Đo đường kính mạch native-pixel trong Zone B (`2R–3R` từ tâm đĩa thị) và tính CRAE/CRVE/AVR theo công thức Knudtson cải tiến (6 động mạch + 6 tĩnh mạch). Nhánh `RRWNet V4` / SSL / APTOS đang nghiên cứu **không tự trở thành model phục vụ**. | **Chính sách Abstention bắt buộc:** khi không định vị được đĩa thị (`OPTIC_DISC_NOT_LOCALIZED`), Zone B bị cắt biên (`INCOMPLETE_ZONE_B`), hoặc không đủ 6 nhánh độc lập (`INSUFFICIENT_SIX_VESSEL_SETS`), hệ thống **bắt buộc trả `measurement_available=false`, `avr = null`, `crae_px = null`, `crve_px = null` kèm `unavailable_reason`** — tuyệt đối không thay bằng `0`, `LOW risk` hay spinner vô hạn. Ca `unavailable` luôn được giữ trong mẫu số `coverage = measured / denominator`. Kết quả DR độc lập **không bị xóa** khi AVR unavailable. |

---

## 2. Gate khoa học mở riêng (`SCRUM-373`)

- **Trạng thái:** `OPEN_NOT_PASSED` (`autoCloseAllowed = false`, `iowaGatePassed = false`, `clinicalValidation = false`).
- **Tiêu chí khoa học:** `|bias| <= 0.02` trên bảng đối chiếu 40 ca Iowa two-observer (`Iowa40`).
- **Số liệu baseline đã ghi nhận (INSPIRE-AVR / AVRDB 29 ca surrogate):** `bias = -0.2136`, `MAE = 0.2335`.
- **Nguyên tắc bàn giao:** Việc hoàn tất các hạng mục kỹ thuật Sprint 7 (`W7-M4-01`, `W7-M4-02`, `W7-M4-03`) **không đóng tự động `SCRUM-373`**. Bảng `Iowa40` là dữ liệu ngoài không đóng gói trong Git/ZIP và luôn được báo cáo trung thực là `NOT_TESTED_MISSING_EXTERNAL_DATASET` trong báo cáo lịch sử (`docs/benchmarks/v2_evaluation_report_s7.json`) và bảng tổng hợp hiện hành (`docs/ai/w7_m4_v2_evaluation_inventory.md`). Tuyệt đối không hạ ngưỡng `0.02` hoặc thay `Iowa40` bằng `AVRDB100`.

---

## 3. Ma trận kiểm thử Ảnh khó, Fail-Closed & Consumer Contract (`TC-W7-M4-03`)

Tất cả các ca dưới đây được khóa bằng regression tests tự động trong `src/ai-core/tests/test_w7_m4_sprint7.py`, `src/ai-core/tests/test_integrated_inference.py`, `src/ai-core/tests/test_dr_aptos_candidate.py`, `src/ai-core/tests/test_resnet34_a_rollout.py`, `src/ai-core/tests/test_inference_admission.py`, cùng các bộ kiểm thử consumer ở Worker / Analysis API / PDF và UI (`src/web/aura-web/src/pages/AnalysisResultPage.test.tsx`):

| Nhóm ca kiểm thử | Đầu vào mô phỏng / thực tế | Hành vi fail-closed kỳ vọng | Mã lỗi / Trạng thái | Không được phép xảy ra |
| :--- | :--- | :--- | :--- | :--- |
| **Positive Control (chạy trước negative)** | Ảnh fundus hợp lệ đạt chuẩn độ sáng, tương phản, sắc nét | Trả `HTTP 200`, `is_mock=false`, `risk_available=false`, `risk_assessment=null`, `status=WARNING` kèm `RISK_UNAVAILABLE` | `200 OK` | Không được từ chối nhầm ảnh hợp lệ |
| **Ảnh quá tối / pitch-black** | Ảnh đen hoàn toàn hoặc tối dưới ngưỡng `min_luminance` | Từ chối trước bước Frangi/neural với chi tiết `failed_checks` | `422 LOW_QUALITY_IMAGE` | Không trả `200`, không đoán `LOW risk` |
| **Ảnh cháy sáng / lóa (glare)** | Ảnh bão hòa trắng vượt ngưỡng `max_luminance` / mất tương phản | Từ chối trước bước Frangi/neural | `422 LOW_QUALITY_IMAGE` | Không trả mask rỗng giả thành công |
| **Ảnh mờ / out-of-focus** | Ảnh phẳng / độ sắc nét Laplacian thấp hơn `min_sharpness` | Từ chối với `sharpness` trong `failed_checks` | `422 LOW_QUALITY_IMAGE` | Không tạo kết quả mạch nhiễu |
| **Sai modality (OCT deferred)** | `modality="OCT"` hoặc `modality="XRAY"` | Từ chối rõ ràng theo hợp đồng API | `422 UNSUPPORTED_MODALITY` / `INVALID_MODALITY` | Không tự ép sang `FUNDUS` |
| **Payload hỏng / sai định dạng** | Base64 hỏng, bytes PNG bị cắt cụt, data-URL prefix hoặc WebP | Từ chối fail-closed ở bước giải mã | `400 INVALID_IMAGE_PAYLOAD` | Không gây `500` crash |
| **AVR thiếu điều kiện đo** | Thiếu đĩa thị / Zone B cắt biên / `< 6` mạch mỗi loại | `measurement_available=false`, `avr=null`, có `unavailable_reason`; DR độc lập (nếu bật integrated) vẫn giữ nguyên | `200` + `AVR_UNAVAILABLE` | Không điền `avr=0`, không suy ra `LOW risk`, không xóa kết quả DR |
| **Artifact hỏng / sai SHA-256 / engine cũ** | Checkpoint A bị sửa byte, thiếu SHA-256, hoặc cấu hình `hrf`/`mock` đã nghỉ | Từ chối phục vụ / từ chối kích hoạt manifest | `503 RESEARCH_MODEL_UNAVAILABLE` / `503 SERVICE_NOT_READY` / `409 ARTIFACT_HASH_MISMATCH` | Không fallback sang mock, random weights hay HRF224 |
| **Quá tải đồng thời (`FairInferenceSlot`)** | Slot suy luận FIFO (`CNN_SLOT = FairInferenceSlot()`) đang bận trên container 1 worker | Áp dụng backpressure có giới hạn hàng đợi ngay lập tức | `429 RESEARCH_MODEL_BUSY` + `Retry-After: 1` | Không bỏ giới hạn slot hoặc spawn quá `2g` gây OOMKill |
| **Deny controls & Authority** | Thiếu/sai Service JWT, sai scope (`ai:analyze`), authority unavailable, hoặc truy cập ảnh/PDF private không auth | Từ chối trước bước suy luận/đọc asset; private ảnh/PDF recheck quyền theo yêu cầu | `401 Unauthorized` / `403 Forbidden` / `503 Service Unavailable` | Không bypass JWT, không cache quyền sai hoặc lộ asset riêng tư |
| **Consumer Contract (Worker / API / PDF / Web)** | Kết quả `1.4` mới (`FUNDUS_FOV_PAD_384_V1`) và `1.3` lịch sử (`IMAGENET_CENTER_CROP_224`), hoặc trạng thái cuối `LOW_QUALITY`/`FAILED`/`REJECTED` | Bảo toàn đầy đủ `model_version`, `config_version`, `checkpoint_sha256`, `gradcam_geometry` qua serialize; hiển thị đúng caption transform; dừng polling khi lỗi cuối | `384×384` / `224×224` tách biệt / Terminal error UI | Không mất provenance khi serialize; không phủ Grad-CAM 224 lên full native; không hiển thị AVR `0` hay `LOW risk` |

---

## 4. Lộ trình cải tiến & Liên kết bằng chứng (Không tạo nhãn bác sĩ giả)

1. **Đóng gate `SCRUM-373` bằng dữ liệu thật:**
   - Xin cấp quyền sử dụng và chạy đánh giá ngoài trên bộ 40 ca **University of Iowa INSPIRE-AVR** có nhãn đối chiếu 2 bác sĩ thật (`GT/GT.txt`) ở môi trường bảo mật không phân phối lại dữ liệu.
   - Tách rõ lỗi do định vị đĩa thị (`OPTIC_DISC_NOT_LOCALIZED`) vs. lỗi phân loại A/V (`RRWNet`) vs. sai lệch đo caliper đường kính native-pixel; tuyệt đối không sinh `expert_confirmed=true` từ dự đoán tự động.
2. **Nâng cấp đánh giá DR & Explainability (ngoài phạm vi Sprint 7):**
   - Thu thập bộ dữ liệu đa trung tâm có phân độ ICDR 5 mức do bác sĩ nhãn khoa thực tế gắn nhãn và thiết lập chia tách theo bệnh nhân độc lập (`patient_independence`).
   - Đánh giá ngoài mô hình ResNet34 APTOS A hiện hành trên `HRF45` khi có đủ checkpoint + PyTorch trong môi trường đánh giá bằng lệnh `evaluate_v2_protocol.py --output <file_mới>.json` (không ghi đè snapshot lịch sử 21/11).
3. **Đo lại hiệu năng trên candidate cuối (`DEFERRED_REMEASUREMENT`):**
   - Theo quyết định của chủ dự án trong [M1_SPRINT7_BAN_GIAO_DEVELOP_20261202.md](../development/M1_SPRINT7_BAN_GIAO_DEVELOP_20261202.md), việc đo lại hiệu năng trên cây tích hợp cuối sau merge M6 và vá OS được hoãn đến giai đoạn hoàn thiện dự án (`DEFERRED_REMEASUREMENT`).
   - Khi mở lại benchmark: giữ nguyên mục tiêu AI warm p95 `< 20s` và resolver `< 5 ms` (stretch `< 1,5s` là chỉ tiêu riêng), đo đủ cold/queue/admission riêng, `p50/p95/p99`, `cgroup v2 memory.peak`, và Golden Parity Gate (`max_abs_prob_diff <= 1e-4`, `gradcam_cosine >= 0.99`, không làm giảm độ phủ AVR) trước–sau mọi tối ưu.
4. **Liên kết bằng chứng Hiện hành & Lịch sử:**
   - **Hiện hành (03/12/2026):**
     - Cấu hình serving A-only: `docs/ai/resnet34_a_only.md`
     - Inventory đánh giá hiện hành vs. lịch sử & phạm vi latency/RAM: `docs/ai/w7_m4_v2_evaluation_inventory.md`
     - Bằng chứng chấp nhận M1 ngày 02/12 (`ecb8606`, trước merge M6/vá OS) và quyết định hoãn đo lại: `docs/development/M1_SPRINT7_BAN_GIAO_DEVELOP_20261202.md`, `docs/testing/m1_sprint7_acceptance_20261202.md`, `docs/testing/m1_sprint7_merge_20261202.md`
     - Rollout & loại bỏ model cũ/mock: `docs/benchmarks/resnet34_a_rollout_20261201.json`, `docs/benchmarks/retired_ai_cleanup_20261201.json`, `docs/benchmarks/m4_aptos_promotion_20261128.json`
   - **Snapshot lịch sử bất biến (21/11/2026 — giữ nguyên để đối chiếu audit/Sprint 8):**
     - Báo cáo V2 lịch sử (HRF224 `8c9114...`): `docs/benchmarks/v2_evaluation_report_s7.json` (xác minh bằng `src/ai-core/scripts/evaluate_v2_protocol.py --verify`)
     - Hồ sơ latency/RAM Frangi-only lịch sử: `docs/benchmarks/w7_latency_ram_profile_v1.0.json` (xác minh bằng `src/ai-core/scripts/benchmark_w7_latency_ram.py --verify`)
   - **Bộ kiểm thử tự động:** `src/ai-core/tests/test_w7_m4_sprint7.py`, `src/ai-core/tests/test_resnet34_a_rollout.py`, `src/ai-core/tests/test_dr_aptos_candidate.py`, `src/ai-core/tests/test_frangi_sprint4.py`, `src/ai-core/tests/test_inference_admission.py`, `src/web/aura-web/src/pages/AnalysisResultPage.test.tsx`, `tests/research/m4_compose_checks.cjs`.
