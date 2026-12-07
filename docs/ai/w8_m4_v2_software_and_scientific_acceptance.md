# Biên bản Nghiệm thu Phần mềm AI V2 & Báo cáo Khoa học Trung thực (`W8-M4-02` / `SCRUM-424`)

**Bổ sung Iowa40 ngày 07/12/2026:** đã chạy đủ inventory40, đo được35/40 (87,5%); bias so trung bình hai observer **+0,01359013**, đạt điều kiện `|bias| <= 0.02` trên35 cặp; MAE0,06818635. Chủ dự án đã chấp nhận hồi cứu phạm vi nghiên cứu 35/40, giữ 5 ca unavailable và ca sai số lớn. Gate hiện hành là **`PASS_RESEARCH_WITH_LIMITATIONS`** trong [registry v1.2](../benchmarks/w8_current_serving_registry_v1.2.json). Xem [biên bản hoàn tất SCRUM-373](SCRUM373_COMPLETION_20261207.md), [baseline](IOWA40_BASELINE_20261207.md) và [JSON tổng hợp](../benchmarks/iowa40_baseline_20261207.json). `clinicalValidation=false`; không tự đóng Jira. Các phần ghi ngày 04–05/12 và dòng Iowa `NOT_TESTED` bên dưới là snapshot trước lượt đo mới, không phải kết quả hiện hành.

**Cập nhật:** 05/12/2026 (đối soát AUD-07/AUD-13 với runtime serving `ResNet34 APTOS A` / `REST 1.4.0` / `FairInferenceSlot`, bảo toàn nguyên vẹn snapshot lịch sử ngày 21–24/11/2026).
**Owner:** Đào Duy Quân (Module M4 — AI Core)
**Truy vết RTM:** `FR-3`, `FR-4`, `NFR-15`, `NFR-22`, `NFR-23` · **Test ID:** `TC-W8-M4-02`
**Dữ liệu đối chiếu máy đọc được (lịch sử):** [`docs/benchmarks/w8_v2_acceptance_summary.json`](../benchmarks/w8_v2_acceptance_summary.json) · **Registry phục vụ hiện hành:** [`docs/benchmarks/w8_current_serving_registry_v1.2.json`](../benchmarks/w8_current_serving_registry_v1.2.json) · **Registry ngày 04/12 bất biến:** [`v1.1`](../benchmarks/w8_current_serving_registry_v1.1.json)

---

## PHẦN I — Biên bản Nghiệm thu Phần mềm AI V2 (Functional Software Handoff)

Phần này nghiệm thu **năng lực vận hành kỹ thuật của phần mềm AI nghiên cứu V2** theo phạm vi đồ án (tách biệt hoàn toàn giữa: chất lượng mô hình, tính đúng đắn phần mềm, độ trễ suy luận HTTP, thời gian chờ hàng đợi và cold start; không đánh đồng với chứng nhận y khoa lâm sàng).

### 1A. Cấu hình Serving Hiện hành (`04/12/2026` — `A384` / `REST 1.4.0` / `FairInferenceSlot`)

| Hạng mục phần mềm hiện hành | Bằng chứng thực thi & Cấu hình | Trạng thái chức năng | Giới hạn bắt buộc |
|---|---|---|---|
| **Hợp đồng AI REST 1.4.0 & RS256 Service Auth** | `contracts/ai-openapi-1.4.yaml`, `contracts/ai-response-1.4.schema.json`, `src/ai-core/app/schemas/analysis.py`, `src/ai-core/app/auth/service_jwt.py` | **VERIFIED** | Nội bộ RS256 fail-closed (`TTL <= 300s`), `patient_id = null`, bảo toàn đọc hợp đồng lịch sử `1.3.0`, từ chối `OCT`/`XRAY` bằng `HTTP 422 UNSUPPORTED_MODALITY` (**OCT DEFERRED**). |
| **DR Nhị phân Hiện hành (`ResNet34 APTOS A`)** | `src/ai-core/app/services/dr_aptos_service.py`, `compose.research-integrated.yaml`, SHA-256 `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494` | **VERIFIED** | Geometry `FUNDUS_FOV_PAD_384_V1` (`Trim -> Pad square -> Resize 384×384`), `task=dr_vs_no_dr`, `risk_available=false`. **Không phải phân độ ICDR 5 mức**; `NO_DR` không đồng nghĩa mắt khỏe hay nguy cơ thấp. |
| **AVR Hình học (`RRWNet RITE` + `LU-Net v2 ONNX`)** | `src/ai-core/app/services/avr_rrwnet.py`, `avr_optic_disc.py`, `avr_service.py`, `runtime.json` SHA-256 `a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa` | **VERIFIED** | Giữ nguyên RRWNet RITE (không tự promote RRWNet V4/SSL); khi thiếu OD/Zone B/6 cặp mạch bắt buộc trả `measurement_available=false`, `avr=null` + `unavailable_reason`, không xóa kết quả DR hợp lệ. |
| **Cổng chất lượng ảnh khó & Fail-Closed** | `src/ai-core/tests/test_w7_m4_sprint7.py` (`TC-W7-M4-03`), `app/main.py` | **VERIFIED** | Positive control pass `200 OK`; ảnh tối, lóa, mờ, bytes hỏng trả `422 LOW_QUALITY_IMAGE` / `400 INVALID_IMAGE_PAYLOAD`; engine retired (`mock`/`hrf`) trả `503 SERVICE_NOT_READY`; sai hash trả `503`/`409`. |
| **Điều phối đồng thời FIFO (`FairInferenceSlot`)** | `src/ai-core/app/inference_admission.py` (`CNN_SLOT = FairInferenceSlot()`), `tests/test_inference_admission.py` | **VERIFIED** | Giữ 1 slot suy luận nghiên cứu trên container `--workers 1`, trả `HTTP 429 RESEARCH_MODEL_BUSY` + `Retry-After: 1` khi quá tải, không gây OOMKill container `2g`. |
| **Registry hiện hành 2 mức & Atomic rollout** | `docs/benchmarks/w8_current_serving_registry_v1.1.json`, `manage_w8_artifact_registry.py`, `runtime_registry.py`, `test_runtime_registry_concurrency.py` | **VERIFIED_IN_UNIT_SCOPE** | Chuẩn bị/smoke ngoài reader lock và event loop; commit recheck version/idempotency, giữ atomic persisted state và snapshot pinning. Tách metadata (`--verify`) với đủ 5 binary/descriptor/license serving (`--profile current --require-serving-binaries`). Integrated smoke vẫn giữ CNN slot; full-load zero-downtime/blue-green chưa được xác minh. |
| **Tách biệt Kết quả AI `AUTO` vs `Doctor Review`** | `AnalysisResponse` (`risk_available=false`, `research`), `MedicalReportPdfRenderer.cs` | **VERIFIED** | **Tuyệt đối không sinh nhãn bác sĩ (`expert_confirmed` / `DoctorApproved = true`) từ đầu ra `AUTO`.** |

Kiểm kỹ thuật mới ngày 05/12 trên working tree sửa AUD-07: full AI `334 passed / 4 skipped / 9 warnings`, `101.42s`, numerical threads giới hạn `2`; log/JUnit local `.review-evidence/project-completion-20261205/ai-suite.log` và `ai-suite.xml`. Có `17` regression mới dùng smoke double cho reader/prepare/smoke, event-loop heartbeat, concurrent activation/rollback, version/idempotency recheck, state/canonical file không đổi khi smoke fail, late failure không xóa commit khác và hủy HTTP không nhả slot sớm. Bốn skip: thiếu INSPIRE_AVR, chưa cấu hình actual exported A, hai test thiếu HRF; warning là dependency deprecation. Đây không phải benchmark hiệu năng hay phép kiểm lâm sàng.

Kiểm current registry metadata và `verify_w8_v2_acceptance.py --verify` mới đạt; strict `--profile current --dr-profile aptos_a --require-serving-binaries` **FAIL đúng fail-closed** trong checkout này vì thiếu cả năm file external A/RRWNet/LU-Net/descriptor/license dưới `model-artifacts/`. Không ký serving-ready/clean-machine từ metadata; không tải, thay bytes model hay đổi threshold để làm xanh. Smoke tích hợp vẫn chiếm một CNN slot; request bị hủy có thể hoàn tất commit ở worker, nên đối soát bằng idempotency receipt trước khi gửi lệnh mới.

### 1B. Snapshot Lịch sử Sprint 7/8 (`21–24/11/2026` — Bảo toàn bất biến)

Đối soát AUD-13 ngày 05/12 gắn source nền `eb9a146811de4e12258a645a554b169dbc3e3209` + working tree sửa AUD-07; SHA nền chưa chứa thay đổi này. Registry hiện hành v1.1 có SHA-256 LF `441a47e3bcadf17ec6ac00dc048d9ca55e162683654b02aa1a29b8b888757e01`; Frangi catalog `ce448cf729de04d20adfc4353ad4f3698901bb76237399f9117b1427dcda8acd`. [RTM M4](../testing/w8_m4_rtm_and_acceptance_verification.md) dùng A384/REST1.4 cho hiện hành. Không sửa hash, receipt hay metric lịch sử thành kết quả mới; các cohort dưới đây giữ ngày/phạm vi gốc, không có benchmark APTOS/Iowa mới trong đợt sửa.

| Thành phần lịch sử | Bằng chứng bất biến | Phạm vi & Lý do bảo toàn |
|---|---|---|
| **HRF224 Binary DR CNN (`ResNet34`)** | `docs/benchmarks/w8_artifact_registry_v1.0.json` (`3771c85c...6a68`), `v2_evaluation_report_s7.json` (`7c7f536b...7275`) | **ĐÃ NGỪNG PHỤC VỤ từ 01/12/2026.** Geometry `IMAGENET_CENTER_CROP_224` (`Resize 256 -> CenterCrop 224×224`) chỉ còn dùng khi đọc lại kết quả cũ trong DB/UI/PDF. |
| **Hợp đồng REST 1.3.0 & `BoundedSemaphore(1)`** | `contracts/ai-openapi-1.3.yaml`, `w7_latency_ram_profile_v1.0.json` (`1c8049f5...4e65`) | Đã được nâng cấp lên REST `1.4.0` và `FairInferenceSlot`; giữ hợp đồng `1.3.0` để tương thích ngược dữ liệu lịch sử. |
| **Frangi-only Latency/RAM & Golden Parity** | `docs/benchmarks/w7_latency_ram_profile_v1.0.json` (Frangi-only, KHÔNG đại diện toàn pipeline tích hợp) | Golden Parity `Dice = 1.000000` (`0` pixel lệch trên `999×960`); Frangi-only `cold = 1518.05 ms`, `warm p50 = 1458.8 ms`, `warm p95 = 1653.1 ms`, host RSS `157.51 MB`. Hiệu năng pipeline tích hợp cuối đang ở trạng thái **`DEFERRED_REMEASUREMENT`** theo quyết định bàn giao M1 ngày 02/12 (`M1_SPRINT7_BAN_GIAO_DEVELOP_20261202.md`, trong đó 2 lượt M1 trước merge M6 ghi nhận stored AI processing p95 `13,27 / 13,22 s` tách riêng queue/cold/network). |

### 2. Thể hiện Phạm vi V2 & Hai Hệ Geometry (`384` Hiện hành / `224` Lịch sử) trên Web UI, PDF & Export

Consumers chọn đúng nhãn và khung hiển thị **dựa trên metadata `gradcam_geometry` của từng kết quả** (tuyệt đối không resize cứng mọi kết quả về một kích thước):

1. **Web UI (`src/web/aura-web/src/pages/AnalysisResultPage.tsx`, `src/web/aura-web/src/api/analysisResult.ts`):**
   - Hỗ trợ cả hai geometry có nhãn: `FUNDUS_FOV_PAD_384_V1` (*"giữ toàn trường ảnh, thêm đệm vuông rồi resize 384×384"*) cho kết quả ResNet34 A hiện hành và `IMAGENET_CENTER_CROP_224` (*"resize cạnh ngắn 256 rồi crop vùng trung tâm 224×224"*) cho kết quả lịch sử; luôn kèm cảnh báo *"Kết quả này không phân độ ICDR và không thay thế kết luận lâm sàng."*
   - Khi `avRatio === null` hoặc `measurement_available === false`: hiển thị trạng thái **Chưa có kết quả AVR**, nêu `unavailable_reason` và khẳng định *"Thiếu AVR không có nghĩa nguy cơ thấp."*
   - Khi trạng thái cuối là `LOW_QUALITY` / `FAILED` / `REJECTED`: hiển thị `error.code` + `error.message`, dừng polling, không tự đoán chỉ số.
2. **Báo cáo PDF đơn ca (`src/services/AURA.Analysis.Api/Upload/MedicalReportPdfRenderer.cs`):**
   - In tiêu đề riêng `RESEARCH OUTPUTS - NOT A CLINICAL DIAGNOSIS`; chọn đúng chú thích theo `gradcam_geometry`:
     - `FUNDUS_FOV_PAD_384_V1`: `Grad-CAM uses full-FOV square padding -> Resize 384x384, not native lesion localization. NO_DR does not mean healthy or low risk.`
     - `IMAGENET_CENTER_CROP_224` (lịch sử): `Grad-CAM uses an ImageNet center crop (Resize 256 -> Crop 224x224), not full-image lesion localization or ICDR grading.`
   - Hiển thị `AVR unavailable: <reason>` khi thiếu AVR và pin `Research artifact hashes: AVR=... | DR=...`. `IcdrLevel` chỉ xuất hiện khi có bản ghi `DoctorReportReview` được bác sĩ phê duyệt (`review?.IsApproved == true`).
3. **Báo cáo hàng loạt & Export nghiên cứu (`AnalysisReportService.cs`, `ExportService.cs`):**
   - Pin đủ `ResultVersion`, `ModelVersion`, `ConfigVersion`, `ThresholdVersion`, `ReviewVersion`, giữ nguyên `MeasurementAvailable` và `Avr = null` khi không đo được.

---

## PHẦN II — Snapshot khoa học trước ngày 07/12/2026 (bảo toàn lịch sử)

Phần này giữ số liệu và gate của đợt cũ; trạng thái Iowa mới xem bổ sung đầu tài liệu. Chưa xác lập độc lập dữ liệu huấn luyện OD nên không tuyên bố ngoại kiểm độc lập hoàn toàn từ kết quả mới.

**Trạng thái khoa học tổng quát:** `RESEARCH_ONLY_PARTIAL_GATE_OPEN` (`clinicalValidation = false`, `icdrGradingSupported = false`).

### 1. Bảng Số liệu Khoá Từng Tập Độc lập (Không gộp Cohort, Không giấu `unavailable`)

| Tập dữ liệu | Manifest / Archive SHA-256 | Split & Mẫu số (`Denominator`) | Độ phủ (`Coverage`) | Số đo thực tế (`Metric` / `Bias`) | Nguồn Nhãn Tham chiếu (`Annotation Source`) & Giới hạn |
|---|---|---|---|---|---|
| **APTOS 2019 Holdout** *(ResNet34 A hiện hành — hồi cứu)* | Paired ZIP SHA: `09fe4006ccf91e47da21de04153c940253334a248b6d9feda7ada5b145e811b8` | Holdout nội bộ hồi cứu `529` ca (`DR vs No-DR`) | `529 / 529` (`1.0`) | ResNet34 A (`FUNDUS_FOV_PAD_384_V1`): `AUC = 0.997655`, `BCE = 0.196933`, `515/529` (`TP 248 / TN 267 / FP 2 / FN 12`) | **Đánh giá hồi cứu nội bộ đã xem kết quả; độc lập bệnh nhân chưa xác lập (`patient_independence = NOT_ESTABLISHED`).** Không dùng AUC này làm chứng nhận trên mọi bệnh nhân mới, không phải phân độ ICDR 5 mức. |
| **CHASE_DB1** (`CC BY 4.0`, 28 ảnh / 14 người) | `b22bb7f635aad4c1ef670abd15a68e038d9c5d9a1383a01976f8ae7664a6455a` | `16 train / 6 val / 6 test`<br>Mẫu số test: `6` | `6 / 6` (`1.0`) | Test 6 `Mean Dice = 0.420052`, `Mean IoU = 0.266240`<br>(Full 28: `Mean Dice = 0.401484`; `bias: null`) | Mask phân vùng mạch máu người đánh dấu thứ nhất (`_1stHO.png`; giữ `_2ndHO.png` đối chiếu). Không có nhãn bệnh lý DR/AVR. |
| **HRF45** (`FAU Academic`, 45 ảnh — **snapshot lịch sử HRF224**) | `a6d0d719066d01e113ca2e1ade0e89324e99ce36ef5772afd1742a55973a11ce` | Nhị phân `DR vs H`: `18 train / 6 val / 6 test`<br>`15 glaucoma_ood` tách riêng<br>Mẫu số test: `6` | `6 / 6` (`1.0`) | Lịch sử HRF224 (`8c9114...`): `Val AUC = 0.888889`, `Test AUC = 1.0`, `glaucoma_ood = 15` tách riêng; Frangi HRF test 9 `Mean Dice = 0.483415`. Ngoại kiểm ResNet34 A trên HRF45: chưa chạy tại bản kiểm này (`NOT_TESTED_IN_LOCAL_CHECKOUT`). | Nhãn phân nhóm lâm sàng gốc của FAU (15 DR, 15 Healthy, 15 Glaucoma) + mask mạch chuyên gia FAU. **Không phải nhãn ICDR 5 mức.** |
| **AVRDB100** (`CC BY 4.0`, 99 ca hợp lệ, bỏ `IM000189`) | `2ae7cba1d278178fc337dd622a7fba12609e2afbba0d9af1eefc980c89ac9211` | `70 train / 15 val / 14 test`<br>Mẫu số toàn bộ: `99` | Snapshot S7 `0 / 99` (`0.0`); vận hành M1 02/12 (`2×100` ảnh native): `55` measured / `25` unavailable / `20` quality-fail | Tham chiếu `29` ca val+test (`inspire_avr_benchmark_v1.0.json`, SHA `e8cbdf68...9120`): `Mean AVR MAE = 0.2335`, **`Mean AVR Bias = -0.2136`**, `Mean Vessel Dice = 0.3494` | Mask động/tĩnh mạch vector/ảnh Mendeley DOI `10.17632/3csr652p9y.2` (**chỉ là mask surrogate**, không thay bảng đo 2 chuyên gia Iowa). |
| **Iowa40** (Ngoài repo & ZIP) | `null` (Không lưu trong repo/ZIP) | Tập kiểm định độc lập `40` ca (`calibrationAllowed = false`) | `0 / 40` (`0.0`) | **`NOT_TESTED_MISSING_EXTERNAL_DATASET`**<br>Ngưỡng mục tiêu: `abs(bias) <= 0.02` | Bảng đối chiếu AVR độc lập của 2 chuyên gia Đại học Iowa (`GT/GT.txt`). |

### 2. Trạng thái Gate Khoa học `SCRUM-373` & Cam kết Trung thực

- **`SCRUM-373` giữ nguyên `OPEN_NOT_PASSED`:** Độ lệch baseline surrogate trên 29 ca INSPIRE-AVR đang là `bias = -0.2136` (`MAE = 0.2335`), chưa đạt ngưỡng khoa học `|bias| <= 0.02` và bộ chuẩn `Iowa40` chưa có mặt trong workspace/CI. Không được chuyển `FAIL` / `OPEN_NOT_PASSED` thành `PASS`.
- **Signature audit RGB-only:** `audit_rgb_only_inference()` thực hiện **signature audit** qua `inspect.signature` để kiểm tra hàm suy luận không khai báo tham số ground-truth (không tự khẳng định tĩnh về thân hàm); `OCT` tiếp tục bị từ chối ở hợp đồng `1.4.0` và `1.3.0`.
- **Liên kết kiểm định tự động:** Chạy `python src/ai-core/scripts/verify_w8_v2_acceptance.py --verify` để đối chiếu toàn bộ SHA-256 (gồm cả `w8_current_serving_registry_v1.1.json` và 4 snapshot bất biến), số liệu cohort và bất biến trên JSON, Markdown, Web UI (cả `384` & `224`) và PDF renderer.
