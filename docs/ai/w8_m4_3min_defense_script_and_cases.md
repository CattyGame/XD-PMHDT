# Bài nói AI Nghiên cứu 3 Phút & Minh họa Ca Đo được vs. Không Đo được (`W8-M4-03` / `SCRUM-425`)

**Cập nhật:** 04/12/2026 (đồng bộ với runtime serving hiện hành `ResNet34 APTOS A` / `FUNDUS_FOV_PAD_384_V1` / `REST 1.4.0` / `FairInferenceSlot`, đồng thời giữ ca đọc lại lịch sử `IMAGENET_CENTER_CROP_224`).
**Owner:** Đào Duy Quân (Module M4 — AI Core)
**Truy vết RTM:** `FR-3`, `FR-4` · **Test ID:** `TC-W8-M4-03`
**Kiểm định tự động:** `python src/ai-core/scripts/verify_w8_defense_script.py --verify`

---

## 1. Kịch bản Bài nói Bảo vệ 3 Phút Có Bấm Giờ (`[0:00–3:00]`)

<!-- SPEECH_TRANSCRIPT_START -->
[0:00–0:40] Thưa hội đồng, trong đồ án AURA, Module M4 phụ trách dịch vụ suy luận ảnh đáy mắt AI Core theo hợp đồng REST 1.4.0 qua xác thực RS256 Service JWT nội bộ, đồng thời bảo toàn tương thích đọc kết quả lịch sử 1.3.0 và điều phối truy cập bằng hàng đợi `FairInferenceSlot` trả HTTP 429 khi quá tải. Ở lớp phân đoạn mạch nền, `frangi-v0.2` dùng bộ lọc Hessian 2D tách chiều 6 lượt trên kênh xanh lá, giữ nguyên kích thước ảnh gốc và đạt Golden Parity `Dice = 1.000000`. Cổng kiểm tra chất lượng chạy trước suy luận để chặn ảnh tối, lóa, mờ hoặc sai định dạng như OCT. Chúng em tách rõ chất lượng mô hình, tính đúng đắn phần mềm, độ trễ HTTP, thời gian chờ hàng đợi và cold start; p95 1.65 giây chỉ là hồ sơ Frangi-only lịch sử, còn đo lại hiệu năng toàn pipeline tích hợp đang ở trạng thái hoãn đo lại đến giai đoạn hoàn thiện.

[0:40–1:25] Với bài toán sàng lọc DR nhị phân đang phục vụ hiện hành, hệ thống chạy mô hình `ResNet34` APTOS biến thể A với hash SHA-256 khóa trước khi nạp và hệ quy chiếu toàn khung `FUNDUS_FOV_PAD_384_V1` — cắt viền đen, đệm vuông rồi resize 384×384. Holdout nội bộ APTOS 529 ca đạt AUC 0.9977 là đánh giá hồi cứu chưa xác lập độc lập bệnh nhân, không phải chứng nhận trên mọi bệnh nhân mới hay phân độ 5 mức ICDR, và kết quả không DR không đồng nghĩa mắt khỏe. Bản đồ giải thích `GRAD_CAM` lấy gradient thật tại `layer4` đúng tọa độ pad384, không phải mask tổn thương chẩn đoán; các bản ghi cũ trước khi nâng cấp vẫn được giao diện và PDF đọc đúng theo nhãn lịch sử `IMAGENET_CENTER_CROP_224` mà không kéo giãn đè lên ảnh gốc.

[1:25–2:20] Thành phần thứ ba là đo tỷ số động-tĩnh mạch AVR hình học bằng `RRWNET_RITE` kết hợp định vị đĩa thị `lunetv2_odc.onnx` trong vành khăn `Zone B` từ 2 đến 3 bán kính đĩa thị, áp dụng công thức `Knudtson` cải tiến cho đúng 6 động mạch và 6 tĩnh mạch độc lập. Chúng em minh họa hai ca đối lập từ fixture xác minh trực tiếp mã nguồn. Ở ca đo được, hệ thống đặt `measurement_available = true`, trả `crae_px`, `crve_px` và `AVR` khớp `metrics.av_ratio`, giữ `risk_available = false`. Ngược lại khi thiếu đĩa thị, `Zone B` cắt biên hoặc không đủ 6 cặp mạch, hệ thống bắt buộc trả `measurement_available = false`, giữ `avr = null` cùng `unavailable_reason` và cảnh báo `AVR_UNAVAILABLE`, vẫn bảo toàn kết quả DR độc lập, tuyệt đối không điền 0 hay gán nguy cơ thấp, và giữ ca thiếu trong mẫu số độ phủ.

[2:20–3:00] Về ranh giới lâm sàng, AI Core có `clinicalValidation = false`; mọi nhận định ICDR chính thức thuộc bác sĩ nhãn khoa trên giao diện `Doctor Review`, không sinh nhãn xác nhận bác sĩ từ đầu ra tự động. Cổng khoa học `SCRUM-373` yêu cầu sai số tuyệt đối dưới 0.02 trên bảng chuẩn hai chuyên gia 40 ca Đại học Iowa hiện vẫn giữ nguyên `OPEN_NOT_PASSED` với độ lệch baseline surrogate `-0.2136`. Em xin cảm ơn hội đồng.
<!-- SPEECH_TRANSCRIPT_END -->

---

## 2. Minh họa 3 Ca Đối chiếu Có Nhãn Nguồn & Hai Hệ Geometry (`1.4.0` Hiện hành & `1.3.0` Lịch sử)

> **Minh bạch nguồn ca minh họa:** Ca 2.1 và 2.2 là **fixture tổng hợp tất định (`SYNTHETIC_DETERMINISTIC_FIXTURE`)** trong đó số đo AVR (`crae_px = 10.744`, `crve_px = 19.317`, `avr = 0.5561940259874721`) và lý do dừng (`INSUFFICIENT_SIX_VESSEL_SETS`) được sinh trực tiếp bởi `measure_avr_prediction()` trong `src/ai-core/app/services/avr_service.py` (xác minh sống qua `verify_w8_defense_script.py --print-live`), ghép cùng metadata phục vụ hiện hành **ResNet34 APTOS A (`FUNDUS_FOV_PAD_384_V1`)**. Ca 2.3 là **fixture đọc lại kết quả lịch sử (`HISTORICAL_READBACK_FIXTURE`)** minh họa cách Worker/API/Web/PDF vẫn đọc bản ghi `224×224` cũ — **không phải suy luận mới**.

### 2.1. Ca 1 (Hiện hành `1.4.0` / `FUNDUS_FOV_PAD_384_V1`) — Đo được AVR (`measurement_available = true`, `SYNTHETIC_DETERMINISTIC_FIXTURE`)

- **Ngữ cảnh tương đương thực tế:** Ảnh fundus rõ nét, đĩa thị trọn khung, `Zone B (2R–3R)` đầy đủ 6 động mạch + 6 tĩnh mạch độc lập (ví dụ `IM000001` trong lô vận hành `m4_aptos_promotion_20261128.json` hoặc `IM001246` trong `AVRDB100`).
- **Trên Web UI (`AnalysisResultPage.tsx`) & PDF (`MedicalReportPdfRenderer.cs`):** Đọc `gradcam_geometry = "FUNDUS_FOV_PAD_384_V1"` để hiển thị đúng chú thích `384×384` (cắt viền đen → đệm vuông → resize 384×384), hiển thị `avRatio = 0.556194...`, `CRAE = 10.744 px`, `CRVE = 19.317 px`, giữ `risk_available = false`.

<!-- CASE_MEASURED_JSON -->
```json
{
  "request_id": "11111111-1111-4111-8111-111111110801",
  "patient_id": null,
  "timestamp": "2026-12-04T06:15:00Z",
  "status": "WARNING",
  "warnings": [
    {
      "code": "RISK_UNAVAILABLE",
      "message": "Research configuration only; clinical risk assessment is disabled."
    },
    {
      "code": "RESEARCH_RESULTS",
      "message": "AVR và DR là kết quả nghiên cứu. Grad-CAM dùng khung pad 384×384 (FUNDUS_FOV_PAD_384_V1), không phải mask tổn thương chẩn đoán."
    }
  ],
  "is_mock": false,
  "model_version": "frangi-v0.2",
  "config_version": "s45-frangi-1.3.0-integrated-research-aptos-a-v1",
  "threshold_version": "frangi-threshold-0.02-v1",
  "limitations": "Segmentation research baseline; no clinical risk assessment. Native-pixel AVR V8 (RRWNet RITE) and binary ResNet34 APTOS A DR/Grad-CAM (FUNDUS_FOV_PAD_384_V1) research; no clinical validation or ICDR grading.",
  "processing_time_ms": 1482.5,
  "image_info": {
    "width": 512,
    "height": 512,
    "channels": 3,
    "eye_side": "left",
    "modality": "FUNDUS"
  },
  "metrics": {
    "vessel_density": 0.0642,
    "tortuosity_index": null,
    "av_ratio": 0.5561940259874721,
    "fractal_dimension": null,
    "branching_points": null
  },
  "risk_available": false,
  "risk_assessment": null,
  "segmentation": {
    "mask_format": "png_base64",
    "mask_base64": "iVBORw0KGgo=",
    "overlay_base64": "iVBORw0KGgo=",
    "av_overlay_base64": "iVBORw0KGgo=",
    "gradcam_base64": "iVBORw0KGgo="
  },
  "research": {
    "avr": {
      "measurement_available": true,
      "avr": 0.5561940259874721,
      "crae_px": 10.744,
      "crve_px": 19.317,
      "unavailable_reason": null,
      "model_version": "avr-rrwnet_rite-native-edge-v9-a0b4a83af4c6",
      "model_sha256": "a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa"
    },
    "dr": {
      "probability_dr": 0.6124,
      "model_version": "resnet34-aptos-25e2fb41f73539e9",
      "checkpoint_sha256": "25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494",
      "gradcam_method": "GRAD_CAM",
      "gradcam_geometry": "FUNDUS_FOV_PAD_384_V1"
    }
  }
}
```

### 2.2. Ca 2 (Hiện hành `1.4.0` / `FUNDUS_FOV_PAD_384_V1`) — Không đo được AVR (`measurement_available = false`, `SYNTHETIC_DETERMINISTIC_FIXTURE`)

- **Ngữ cảnh tương đương thực tế:** Ảnh không đủ 6 động mạch hoặc 6 tĩnh mạch tách biệt trong `Zone B` (`INSUFFICIENT_SIX_VESSEL_SETS`, ví dụ `IM000024` trong `m4_aptos_promotion_20261128.json`), đĩa thị sát rìa (`INCOMPLETE_ZONE_B`), hoặc không định vị được đĩa thị (`OPTIC_DISC_NOT_LOCALIZED`).
- **Hành vi fail-closed bắt buộc:** Trả `measurement_available = false`, `avr = null`, `crae_px = null`, `crve_px = null`, `metrics.av_ratio = null`, kèm `AVR_UNAVAILABLE`, vẫn giữ kết quả phân vùng mạch máu và xác suất DR nhị phân ResNet34 A độc lập (tuyệt đối không điền `0`, không suy ra `LOW` risk, giữ ca thiếu trong mẫu số `coverage`).

<!-- CASE_UNAVAILABLE_JSON -->
```json
{
  "request_id": "22222222-2222-4222-8222-222222220802",
  "patient_id": null,
  "timestamp": "2026-12-04T06:16:00Z",
  "status": "WARNING",
  "warnings": [
    {
      "code": "RISK_UNAVAILABLE",
      "message": "Research configuration only; clinical risk assessment is disabled."
    },
    {
      "code": "AVR_UNAVAILABLE",
      "message": "Chưa đủ điều kiện tính AVR: INSUFFICIENT_SIX_VESSEL_SETS"
    },
    {
      "code": "RESEARCH_RESULTS",
      "message": "AVR và DR là kết quả nghiên cứu. Grad-CAM dùng khung pad 384×384 (FUNDUS_FOV_PAD_384_V1), không phải mask tổn thương chẩn đoán."
    }
  ],
  "is_mock": false,
  "model_version": "frangi-v0.2",
  "config_version": "s45-frangi-1.3.0-integrated-research-aptos-a-v1",
  "threshold_version": "frangi-threshold-0.02-v1",
  "limitations": "Segmentation research baseline; no clinical risk assessment. Native-pixel AVR V8 (RRWNet RITE) and binary ResNet34 APTOS A DR/Grad-CAM (FUNDUS_FOV_PAD_384_V1) research; no clinical validation or ICDR grading.",
  "processing_time_ms": 1410.2,
  "image_info": {
    "width": 512,
    "height": 512,
    "channels": 3,
    "eye_side": "right",
    "modality": "FUNDUS"
  },
  "metrics": {
    "vessel_density": 0.0318,
    "tortuosity_index": null,
    "av_ratio": null,
    "fractal_dimension": null,
    "branching_points": null
  },
  "risk_available": false,
  "risk_assessment": null,
  "segmentation": {
    "mask_format": "png_base64",
    "mask_base64": "iVBORw0KGgo=",
    "overlay_base64": "iVBORw0KGgo=",
    "av_overlay_base64": "iVBORw0KGgo=",
    "gradcam_base64": "iVBORw0KGgo="
  },
  "research": {
    "avr": {
      "measurement_available": false,
      "avr": null,
      "crae_px": null,
      "crve_px": null,
      "unavailable_reason": "INSUFFICIENT_SIX_VESSEL_SETS",
      "model_version": "avr-rrwnet_rite-native-edge-v9-a0b4a83af4c6",
      "model_sha256": "a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa"
    },
    "dr": {
      "probability_dr": 0.41474,
      "model_version": "resnet34-aptos-25e2fb41f73539e9",
      "checkpoint_sha256": "25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494",
      "gradcam_method": "GRAD_CAM",
      "gradcam_geometry": "FUNDUS_FOV_PAD_384_V1"
    }
  }
}
```

### 2.3. Ca 3 (Đọc lại Lịch sử `1.3.0` / `IMAGENET_CENTER_CROP_224`) — `HISTORICAL_READBACK_FIXTURE` (KHÔNG phải suy luận mới)

- **Mục đích:** Chứng minh Worker / Analysis API / PDF / Web tiếp tục đọc chính xác bản ghi lưu trữ từ trước ngày 01/12/2026 theo metadata `IMAGENET_CENTER_CROP_224` (`Resize 256 -> CenterCrop 224×224`) mà **không** kéo giãn Grad-CAM 224 phủ toàn khung ảnh gốc và **không** bật lại model HRF224.

<!-- CASE_HISTORICAL_224_JSON -->
```json
{
  "request_id": "33333333-3333-4333-8333-333333330803",
  "patient_id": null,
  "timestamp": "2026-11-24T06:15:00Z",
  "status": "WARNING",
  "warnings": [
    {
      "code": "RISK_UNAVAILABLE",
      "message": "Research configuration only; clinical risk assessment is disabled."
    },
    {
      "code": "RESEARCH_RESULTS",
      "message": "Historical 224x224 readback record (IMAGENET_CENTER_CROP_224); retired HRF model is not active for new inference."
    }
  ],
  "is_mock": false,
  "model_version": "frangi-v0.2",
  "config_version": "s3-frangi-1.0.0-integrated-research-v1",
  "threshold_version": "frangi-threshold-0.02-v1",
  "limitations": "Historical readback record (2026-11-24, IMAGENET_CENTER_CROP_224); retired HRF224 model is preserved for read-only provenance only.",
  "processing_time_ms": 1482.5,
  "image_info": {
    "width": 512,
    "height": 512,
    "channels": 3,
    "eye_side": "left",
    "modality": "FUNDUS"
  },
  "metrics": {
    "vessel_density": 0.0642,
    "tortuosity_index": null,
    "av_ratio": 0.5561940259874721,
    "fractal_dimension": null,
    "branching_points": null
  },
  "risk_available": false,
  "risk_assessment": null,
  "segmentation": {
    "mask_format": "png_base64",
    "mask_base64": "iVBORw0KGgo=",
    "overlay_base64": "iVBORw0KGgo=",
    "av_overlay_base64": "iVBORw0KGgo=",
    "gradcam_base64": "iVBORw0KGgo="
  },
  "research": {
    "avr": {
      "measurement_available": true,
      "avr": 0.5561940259874721,
      "crae_px": 10.744,
      "crve_px": 19.317,
      "unavailable_reason": null,
      "model_version": "avr-rrwnet_rite-native-edge-v8-32d93fa770f2",
      "model_sha256": "32d93fa770f2f1c52359cc30ae524346043443b972b108974dbf524db8104485"
    },
    "dr": {
      "probability_dr": 0.526169,
      "model_version": "resnet34-8c9114c54f1b0630",
      "checkpoint_sha256": "8c9114c54f1b06300081bb82b80a0ea3a10e3d035232e1c5f3570b2db42df8f7",
      "gradcam_method": "GRAD_CAM",
      "gradcam_geometry": "IMAGENET_CENTER_CROP_224"
    }
  }
}
```

---

## 3. Bảng Đối chiếu Thuật ngữ ↔ Mã nguồn (`Source Alignment`)

| Thuật ngữ trong bài nói | Định danh trong mã nguồn / Contract | Đường dẫn xác minh |
|---|---|---|
| Hợp đồng REST 1.4.0 & đọc lịch sử 1.3.0 | `ai-openapi-1.4.yaml`, `ai-response-1.4.schema.json`, `AnalysisResponse` | `contracts/ai-openapi-1.4.yaml`, `src/ai-core/app/schemas/analysis.py` |
| Điều phối đồng thời FIFO `FairInferenceSlot` | `CNN_SLOT = FairInferenceSlot()`, `HTTP 429 RESEARCH_MODEL_BUSY` | `src/ai-core/app/inference_admission.py`, `src/ai-core/app/main.py` |
| Frangi v0.2 Hessian 6 lượt tách chiều | `fast_vectorized_frangi_2d`, `model_version="frangi-v0.2"` | `src/ai-core/app/services/frangi_service.py` |
| DR nhị phân hiện hành (`ResNet34 APTOS A`, không ICDR) | `screen_dr_aptos`, `task="dr_vs_no_dr"`, SHA `25e2fb41...7494` | `src/ai-core/app/services/dr_aptos_service.py` |
| Grad-CAM 384 hiện hành & 224 lịch sử theo metadata | `FUNDUS_FOV_PAD_384_V1` (hiện hành) / `IMAGENET_CENTER_CROP_224` (readback cũ) | `dr_aptos_service.py`, `AnalysisResultPage.tsx`, `MedicalReportPdfRenderer.cs` |
| AVR hình học Zone B Knudtson | `compute_knudtson_crae` (`0.88`), `compute_knudtson_crve` (`0.95`), `2R–3R` | `src/ai-core/app/services/avr_service.py`, `avr_geometry.py` |
| Chính sách từ chối đo AVR (`null + reason`) | `OPTIC_DISC_NOT_LOCALIZED`, `INCOMPLETE_ZONE_B`, `INSUFFICIENT_SIX_VESSEL_SETS` | `src/ai-core/app/services/avr_service.py` |
| Vai trò Bác sĩ & không tự sinh `expert_confirmed` | `DoctorReportReview` chỉ xuất ICDR khi `review?.IsApproved == true` | `src/services/AURA.Analysis.Api/Upload/MedicalReportPdfRenderer.cs` |
| Gate khoa học mở độc lập | `SCRUM-373`, `status="OPEN_NOT_PASSED"`, `autoCloseAllowed=false` | `docs/benchmarks/v2_evaluation_report_s7.json` |

---

## 4. Hỏi-Đáp Phản biện Hội đồng Thường gặp (Q&A)

1. **Tại sao xác suất DR từ `ResNet34 APTOS A` không chia thành 5 độ ICDR?**
   Mô hình hiện hành được đóng gói cho bài toán nhị phân nghiên cứu `dr_vs_no_dr` (`risk_available=false`, `clinicalValidation=false`). Holdout APTOS 529 ca (`AUC=0.9977`) là đánh giá hồi cứu chưa xác lập độc lập bệnh nhân; hệ thống không tự gán 5 mức ICDR thay cho bác sĩ nhãn khoa.
2. **Tại sao hệ thống vừa nhắc `384×384` vừa nhắc `224×224`?**
   Mọi phân tích mới hiện hành chạy `ResNet34 APTOS A` với khung `FUNDUS_FOV_PAD_384_V1` (giữ toàn trường ảnh, đệm vuông rồi resize `384×384`). Nhãn `IMAGENET_CENTER_CROP_224` (`224×224`) chỉ dùng để đọc lại các bản ghi lịch sử của model HRF đã nghỉ; Web UI và PDF chọn đúng chú thích theo metadata từng kết quả và tuyệt đối không kéo giãn đè lên ảnh gốc.
3. **Khi `AVR = null`, người dùng hoặc bác sĩ có bị hiểu nhầm thành nguy cơ thấp (`LOW`) không?**
   Không. Hợp đồng AI Core `1.4.0`, Web UI (`AnalysisResultPage.tsx`) và PDF (`MedicalReportPdfRenderer.cs`) đều tách riêng `measurement_available = false`, hiển thị rõ `unavailable_reason` + câu nhắc *"Thiếu AVR không có nghĩa nguy cơ thấp"*, đồng thời giữ nguyên kết quả DR độc lập.
4. **Độ trễ 1.65 giây có phải độ trễ của toàn bộ pipeline tích hợp không?**
   Không. `1.65 giây` (`warm p95 = 1653.1 ms`, `cold = 1518.05 ms`, `warm p50 = 1458.8 ms`) chỉ thuộc hồ sơ thành phần **Frangi-only** lịch sử. Với pipeline tích hợp `ResNet34 A + RRWNet + OD + Frangi`, hai cửa sổ M1 ngày 02/12 ghi nhận stored AI processing p95 `13,27 / 13,22 giây` (tách riêng queue và cold start), còn lượt đo lại trên candidate tích hợp cuối đang ở trạng thái hoãn đo lại (`DEFERRED_REMEASUREMENT`).
5. **Trọng số `.pt` / `.safetensors` / `.onnx` nằm đâu nếu Git không lưu?**
   Git lưu manifest SHA-256 đầy đủ + giấy phép tại `docs/benchmarks/w8_current_serving_registry_v1.1.json` (và bản lịch sử bất biến `v1.0`). Máy triển khai tải bộ AVR bằng `fetch_avr_rrwnet.py`, nhận checkpoint ResNet34 A ngoài Git, và chạy `manage_w8_artifact_registry.py --profile current --require-serving-binaries` để xác minh từng byte SHA-256 trước khi phục vụ.
