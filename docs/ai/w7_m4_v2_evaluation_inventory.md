# Inventory Đánh giá V2, Phạm vi Hiện hành vs. Lịch sử & Hồ sơ Latency/RAM — Module M4 (Sprint 7)

**Ngày cập nhật:** 01/12/2026 (UTC+7)
**Phạm vi:** Tổng hợp minh bạch tài sản mô hình hiện hành, bằng chứng lịch sử bất biến, tách biệt chỉ số theo từng bài toán/cohort (`SCRUM-405`), phạm vi benchmark Latency/RAM/Parity (`SCRUM-406`), và bàn giao liên thành viên (`M1`, `M2`, `M5`, `M6`).
**Trạng thái khoa học & lâm sàng:** `clinicalValidation = false`, `icdrGradingSupported = false`, `SCRUM-373 = OPEN_NOT_PASSED` (`autoCloseAllowed = false`, `iowaGatePassed = false`), `expert_confirmed = false` (không tạo nhãn bác sĩ giả từ đầu ra tự động).

---

## 1. Inventory Mô hình, Trọng số & Cấu hình (Hiện hành vs. Đã ngừng phục vụ)

| Thành phần | Trạng thái (01/12/2026) | Artifact / Config Path | SHA-256 đã khóa | Geometry / Đầu vào | Ghi chú phạm vi |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **ResNet34 APTOS A** (`dr_vs_no_dr`) | **ACTIVE SERVING** | `model-artifacts/dr-resnet34-aptos-a-v2/model.pt` *(ngoài Git)* | `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494` | `FUNDUS_FOV_PAD_384_V1` (`Trim -> Pad square -> 384×384`) | Mặc định DR/Không DR; `risk_available=false`; không phải ICDR 5 mức. Xem [resnet34_a_only.md](resnet34_a_only.md). |
| **RRWNet RITE** (A/V Segmentation) | **ACTIVE SERVING** | `model-artifacts/avr-rrwnet-rite/model.safetensors` *(ngoài Git, CC-BY-NC-4.0)* | `32d93fa770f2f1c52359cc30ae524346043443b972b108974dbf524db8104485` | Native RGB -> Zone B (`2R–3R`) | Giữ nguyên RRWNet RITE; `RRWNet V4` / Kaggle SSL là nhánh nghiên cứu riêng, **không đưa vào serving Sprint 7**. |
| **LU-Net v2 ONNX** (Optic Disc) | **ACTIVE SERVING** | `model-artifacts/avr-rrwnet-rite/lunetv2_odc.onnx` *(ngoài Git)* | `f72f6c9ea2ade798b80539de77fa610bb6553bb0fd7fcb78d1e841982cae0b5f` | Native RGB -> tọa độ tâm & bán kính OD | Runtime bundle AVR SHA-256: `a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa`. |
| **Frangi v0.2** (Vessel Segmentation) | **ACTIVE SERVING** | `src/ai-core/config/ai-frangi.yaml`<br>`src/ai-core/config/ai-frangi-v1.3.yaml`<br>`src/ai-core/config/ai-frangi-hrf.yaml` | `0b0451cad981b69471920b374c19042f169b991a26c49e2c3e29395db7c6a0ee`<br>`dd444ce85afdcda830cdc825ace92d34d13e476739bdd2575890be13e8305087`<br>`8af374dc5dc1e70df09e333730e46a27c40e51a9f76e554498d3fa8e27119aca` | Native RGB -> Green channel (`float64`) | Lọc giải tích không có weights; Golden Parity `Dice = 1.000000` (`0` pixel lệch). |
| **HRF224 Binary DR CNN** (`ResNet34`) | **RETIRED / HISTORICAL** | `dr-resnet34-hrf-v1/model.pt` *(đã gỡ khỏi runtime)* | `8c9114c54f1b06300081bb82b80a0ea3a10e3d035232e1c5f3570b2db42df8f7` *(S7/S8 snapshot)*<br>`fa7a72d4019d340de5a92c2ed94a4194f7a8acb38c1cc203f26a9d0dedc01bab` *(paired529 local)* | `IMAGENET_CENTER_CROP_224` | Đã gỡ khỏi serving; chỉ giữ khả năng đọc lại kết quả lịch sử `224×224` trong DB/UI/PDF. |
| **Mock AI Runtime** | **RETIRED / REMOVED** | `AURA_AI_ENGINE=mock` | N/A | N/A | Đã gỡ bỏ hoàn toàn; kích hoạt trả `503 SERVICE_NOT_READY`. Không thêm lại mock. |

---

## 2. Đánh giá tách biệt theo từng bài toán & Cohort (`SCRUM-405`)

> **Quy tắc bắt buộc:** Không trộn Segmentation Dice/IoU, Binary DR AUC và AVR MAE/Bias thành một chỉ số “accuracy toàn AI”. Mọi snapshot ngày 21/11/2026 (`docs/benchmarks/v2_evaluation_report_s7.json`, `docs/benchmarks/model_card_v2_registry.json`) được giữ **bất biến** làm bằng chứng lịch sử; không sửa hash trong file cũ để giả lập lần đo mới.

| Cohort & Split | Manifest / Archive SHA-256 | Độc lập bệnh nhân / Khóa split | Bài toán & Mô hình | Mẫu số / Độ phủ | Kết quả đã đo hoặc trạng thái trung thực | Nguồn bằng chứng |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **CHASE_DB1** (`test: 6`, full `28`) | `b22bb7f635aad4c1ef670abd15a68e038d9c5d9a1383a01976f8ae7664a6455a` | Khóa 16 train / 6 val / 6 test theo chủ thể | Phân đoạn mạch máu — **Frangi v0.2** | `6/6` (`1.0`) / `28/28` (`1.0`) | Test 6: `Mean Dice = 0.420052`, `Mean IoU = 0.266994` (S7)<br>Full 28: `Mean Dice = 0.401484`, `Mean IoU = 0.251719` | `docs/benchmarks/v2_evaluation_report_s7.json` *(bất biến)*, `chase_db1_frangi_benchmark_v1.0.json` |
| **APTOS 2019 Holdout** (`529` ca) | Paired ZIP SHA: `09fe4006ccf91e47da21de04153c940253334a248b6d9feda7ada5b145e811b8` | **Chưa xác lập độc lập bệnh nhân** (`NOT_ESTABLISHED`); holdout đã xem kết quả (không dùng để chọn lại ngưỡng hay tune RRWNet; không có mask A/V) | Binary DR vs No-DR — **ResNet34 APTOS A** (`FUNDUS_FOV_PAD_384_V1`) so sánh cặp với **HRF224 cũ** | `529/529` (`1.0`) | **ResNet34 A (hiện hành):** `AUC = 0.997655`, `BCE = 0.196933`, `515/529` (`TP 248 / TN 267 / FP 2 / FN 12`)<br>**HRF224 cũ (chuyển miền):** `AUC = 0.539920`, `BCE = 0.698389`, `286/529` | `docs/ai/m4_aptos_candidate_vi.md`, `docs/benchmarks/m4_aptos_trial_20261128.json` |
| **HRF45** (`val: 6`, `test: 6`, `glaucoma_ood: 15` tách riêng) | `a6d0d719066d01e113ca2e1ade0e89324e99ce36ef5772afd1742a55973a11ce` | Khóa theo bệnh nhân, chống trùng SHA ảnh; 15 ca Glaucoma tách thành OOD, không gộp vào AUC | 1) **Snapshot lịch sử 21/11 (HRF224 `8c9114...`)**<br>2) **Ngoại kiểm hiện hành ResNet34 A (`25e2fb41...`)** | 1) `6/6` (`1.0`)<br>2) `0/6` (`0.0`) | 1) Lịch sử HRF224: `val AUC = 0.888889`, `test AUC = 1.0` *(không phải model A hiện hành)*<br>2) Ngoại kiểm ResNet34 A trên HRF45: **`NOT_TESTED_MISSING_CHECKPOINT_AND_TORCH_IN_WORKSPACE`** *(cần chạy ở môi trường có weights A + PyTorch/HRF images với `--output` mới)* | 1) `docs/benchmarks/v2_evaluation_report_s7.json` *(lịch sử)*<br>2) `src/ai-core/scripts/evaluate_v2_protocol.py` |
| **AVRDB100 / INSPIRE-AVR** (`99` ca hợp lệ / 100 thư mục; `IM000189` rỗng) | `2ae7cba1d278178fc337dd622a7fba12609e2afbba0d9af1eefc980c89ac9211` | Khóa 70 train / 15 val / 14 test; hiệu chỉnh ngưỡng mạch chỉ trên 15 ca val (`test_cases_used=false`, `iowa_references_used=false`) | Zone B AVR & Độ phủ Abstention — **RRWNet RITE + LU-Net v2 ONNX + Knudtson** | Tham chiếu `29` ca val+test; local CI `0/99` (`0.0`, giữ đủ `unavailable` trong mẫu số) | Tham chiếu surrogate 29 ca: `MAE = 0.2335`, `Bias = -0.2136`, `Vessel Dice = 0.3494`. Ca thiếu điều kiện đo luôn trả `avr=null` + `unavailable_reason` và giữ nguyên trong mẫu số `coverage`. | `docs/benchmarks/inspire_avr_benchmark_v1.0.json`, `docs/benchmarks/v2_evaluation_report_s7.json` |
| **Iowa40** (`40` ca two-observer `GT/GT.txt`) | `null` *(ngoài Git/ZIP)* | Không dùng cho hiệu chỉnh (`calibrationAllowed=false`) | Gate khoa học độc lập `|bias| <= 0.02` (**SCRUM-373**) | `0/40` (`0.0`) | **`NOT_TESTED_MISSING_EXTERNAL_DATASET`** — **`SCRUM-373 = OPEN_NOT_PASSED`**, `autoCloseAllowed = false`, `iowaGatePassed = false`. Không thay thế bằng AVRDB100. | `docs/benchmarks/v2_evaluation_report_s7.json`, `docs/benchmarks/w8_v2_acceptance_summary.json` |

### Kiểm tra RGB-Only & Lệnh tái lập (`SCRUM-405`)

- **RGB-only signature audit:** `evaluate_v2_protocol.py:audit_rgb_only_inference()` xác minh cả 4 hàm suy luận (`run_frangi_segmentation`, `process_frangi_analysis`, `screen_dr_aptos`, `calculate_automatic_avr`) không nhận tham số ground-truth (`gt_mask`, `ground_truth`, `manual_mask`, `label`, ...).
- **Xác minh báo cáo lịch sử bất biến (không chạy inference):**
  ```powershell
  python src/ai-core/scripts/evaluate_v2_protocol.py --verify docs/benchmarks/v2_evaluation_report_s7.json
  python src/ai-core/scripts/verify_model_card_v2_registry.py
  ```
- **Chạy đánh giá mới cho ResNet34 A khi có đầy đủ weights + dữ liệu + Python 3.12 (`requirements.lock` + PyTorch):**
  ```powershell
  $env:PYTHONPATH = "src/ai-core"
  python src/ai-core/scripts/evaluate_v2_protocol.py `
    --dr-checkpoint "<path-to-verified-dr-resnet34-aptos-a-v2/model.pt>" `
    --output docs/benchmarks/v2_evaluation_report_aptos_a_<YYYYMMDD>.json
  ```
  *(Luôn ghi ra tệp `--output` mới có ngày chạy; không ghi đè `docs/benchmarks/v2_evaluation_report_s7.json`.)*

---

## 3. Phân tách phạm vi Latency, RAM & Parity (`SCRUM-406`)

> **Quy tắc bắt buộc:** Tuyệt đối không dùng số đo Frangi-only (`1.653 ms`, `157.5 MB`) hoặc smoke 1 ảnh để tuyên bố pipeline tích hợp `ResNet34 A + RRWNet + OD + Frangi` đạt `SRS p95 < 20s` hay đã đo `cgroup memory.peak`.

| Nguồn số liệu | Pipeline & Cấu hình thực tế | Độ trễ đã ghi nhận | RAM / Giới hạn | Trạng thái vs. SRS `< 20s` & Phạm vi |
| :--- | :--- | :--- | :--- | :--- |
| `docs/benchmarks/w7_latency_ram_profile_v1.0.json` *(lịch sử 21/11 — bất biến)* | **Frangi-only** (`POST /api/v1/analyze`, TestClient Windows host, `CHASE_DB1` 6 ảnh `999×960`, `AURA_INTEGRATED_RESEARCH_ENABLED=false`) | Cold `1.662,1 ms`; Warm `p50 = 1.622,1 ms`, `p95 = 1.653,1 ms`; Golden Parity `Dice = 1.000000` (`0 px` lệch); Backpressure `429 + Retry-After: 1` | Host process RSS peak `157.5 MB` (compose limit `2048 MiB`, `--workers 1`) | Đạt `< 20s` **chỉ trong phạm vi Frangi-only**; **KHÔNG đại diện** cho pipeline tích hợp A+RRWNet và không phải `cgroup memory.peak`. |
| `src/ai-core/tests/test_frangi_sprint4.py` | **Frangi-only micro-benchmark** (`6` ảnh CHASE_DB1, tiến trình con cô lập, cap mặc định `OMP/OPENBLAS/MKL_NUM_THREADS=2`) | Gate riêng: mean `< 1.800 ms` + `Dice = 1.000000` (`0` pixel lệch) | Heap growth `< 256 KB` qua 15 vòng lặp | Gate riêng của Frangi vectorized; lỗi quá `1.800 ms` khi host bị tranh chấp tải không phải lỗi suy luận sai và không thay thế SRS `20s`. |
| `docs/benchmarks/m4_aptos_promotion_20261128.json` *(28/11/2026)* | **Integrated A + RRWNet + OD + Frangi** (Docker local, `2 CPU / 2 GiB`, `1 worker`, `12` ảnh native công khai AVRDB: 11 COMPLETED + 1 LOW_QUALITY) | First native `112.772 ms`; Warm (`n=10`) nearest-rank `p95 = 79.782 ms` (so với gate nội bộ `180.000 ms`, worker timeout `240.000 ms`); queue wait max `843,06 s` tách riêng | Lấy mẫu định kỳ `ai-core` max `1.138,69 MiB` / `2 GiB` (`continuous_peak_measured = false`) | **Chưa đạt SRS `p95 < 20s` trên CPU 2 core** (`79,78s > 20s`); mẫu RAM là sampling không liên tục, chưa phải `cgroup memory.peak`. |
| `docs/benchmarks/resnet34_a_rollout_20261201.json` & `retired_ai_cleanup_20261201.json` *(30/11–01/12/2026)* | **Integrated A + RRWNet + OD + Frangi** (Docker local, 1 ảnh native `IM006105`, TLS/JWT thật) | Đơn lẻ `24,15 s` / `16,78 s` / `21,80 s` (kèm lấy token) | Không OOM (`oom = false`); chưa ghi `cgroup memory.peak` | Smoke chức năng 1 ảnh, **không phải chứng nhận p95 hay peak RAM**. |
| **Integrated A + RRWNet Container Benchmark (cập nhật 01/12/2026)** | Candidate hiện hành `ResNet34 A + RRWNet RITE + LU-Net v2 + Frangi` trong container (`2 CPU / 2 GiB / --workers 1`, thread cố định, `cgroup memory.peak`) | **`NOT_TESTED_DOCKER_OFF_COORDINATE_WITH_M1`** | **`NOT_TESTED_DOCKER_OFF_COORDINATE_WITH_M1`** | Docker Desktop đang tắt cục bộ và weights nằm ngoài Git. Cần chạy cùng **M1** trong container với `cgroup v2 memory.peak` (`accept_m4_container.py` / `benchmark_w7_latency_ram.py --threads 2`), tách rõ cold vs. warm `p50/p95/p99` và quyết định phạm vi SRS `< 20s` vs. CPU integrated runtime. |

---

## 4. Bàn giao liên thành viên (Sprint 7)

- **M1 (Infra / DevOps / CI):** Nhận cấu hình runtime A-only (`docs/ai/resnet34_a_only.md`), yêu cầu bỏ `AURA_AI_ENGINE=mock` khỏi harness CI (dùng ảnh fundus hợp lệ + RS256 JWT), pin Python 3.12 (`requirements.lock`), và phối hợp chạy benchmark container tích hợp A+RRWNet đo `cgroup memory.peak`, `p50/p95/p99`, `429 + Retry-After` cùng lease/timeout worker.
- **M2 (Backend / Worker / PDF):** Nhận hợp đồng AI `1.3` (lịch sử) & `1.4` (hiện hành), provenance `model_version` + `checkpoint_sha256`, quy tắc `measurement_available=false` -> `avr=null` + `unavailable_reason` (không điền `0`/`LOW`, không xóa DR), và tương thích đọc kết quả `224` cũ + `384` mới.
- **M5 (Frontend):** Nhận quy tắc hiển thị geometry tách biệt `FUNDUS_FOV_PAD_384_V1` (mới) và `IMAGENET_CENTER_CROP_224` (lịch sử), không kéo giãn Grad-CAM phủ ảnh native, không gắn nhãn mask tổn thương chẩn đoán, và private blob access qua endpoint bảo vệ.
- **M6 (QA / RTM):** Nhận bảng inventory này, danh sách artifact/hash hiện hành vs. lịch sử, giới hạn khoa học (`SCRUM-373 = OPEN_NOT_PASSED`, `clinicalValidation = false`, `Iowa40 = NOT_TESTED`), và kết quả phân tách test suite trên môi trường Python 3.12 đã pin để cập nhật RTM trung thực.
