# Artifact Registry & Hướng dẫn Tái lập Đúng Giấy phép — Module M4 (`W8-M4-01` / `SCRUM-423`)

**Cập nhật:** 07/12/2026 (nối evidence Iowa40; giữ runtime `ResNet34 APTOS A` / `REST 1.4.0` / `FairInferenceSlot`).
**Truy vết RTM:** `NFR-16` (Cập nhật model/config không downtime & rollback), `NFR-21` (REST contract AI `1.4.0` + bảo toàn đọc `1.3.0`), `NFR-23` (Truy vết phiên bản model/config/threshold/hash trên từng báo cáo).
**Test ID thiết kế:** `TC-W8-M4-01` (`src/ai-core/tests/test_w8_m4_sprint8.py`).
**Registry phục vụ hiện hành (07/12/2026):** [`docs/benchmarks/w8_current_serving_registry_v1.2.json`](../benchmarks/w8_current_serving_registry_v1.2.json). Registry [v1.1](../benchmarks/w8_current_serving_registry_v1.1.json) giữ nguyên theo ngày 04/12.
**Registry snapshot lịch sử (24/11/2026 — bất biến, HRF224/REST 1.3):** [`docs/benchmarks/w8_artifact_registry_v1.0.json`](../benchmarks/w8_artifact_registry_v1.0.json).
**Trạng thái lâm sàng:** `clinicalValidation = false`, `icdrGradingSupported = false`. Gate Iowa hiện hành `PASS_RESEARCH_WITH_LIMITATIONS`: chủ dự án chấp nhận hồi cứu phạm vi nghiên cứu 35/40, bias +0,01359013; giữ 5 ca unavailable và ca sai số lớn. `OPEN_NOT_PASSED` chỉ còn là trạng thái các snapshot cũ. Xem [biên bản SCRUM-373](../ai/SCRUM373_COMPLETION_20261207.md).

---

## 1. Danh mục Artifact Phục vụ Hiện hành (`04/12/2026`), Định dạng, SHA-256 & Giấy phép

Git repository **không chứa** file trọng số nhị phân (`*.pt`, `*.safetensors`, `*.onnx`), bộ ảnh dataset giải nén (`datasets/`) hay credentials/keys (`.env`, `*.pem`, `*.key`). Mọi SHA-256 bên dưới được lấy trực tiếp từ mã nguồn/manifest (không dùng tiền tố suy đoán) và kiểm tra fail-closed trước khi nạp:

| Artifact ID | Trạng thái | Định dạng | Đường dẫn | SHA-256 đầy đủ (`LF` text / `Raw` binary) | Nguồn & Cách nhận hợp lệ | Giấy phép |
|---|---|---|---|---|---|---|
| `dr-resnet34-aptos-a-v2-pytorch` | **ACTIVE SERVING (DR)** | PyTorch `.pt` (`state_dict`, `FUNDUS_FOV_PAD_384_V1`) | `model-artifacts/dr-resnet34-aptos-a-v2/model.pt` | `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494` | Nhận ngoài Git từ gói phát hành nội bộ M4/M1, kiểm SHA-256 trước khi mount read-only (`/run/aura-dr-aptos/model.pt`) | `BSD-3-Clause` backbone + APTOS 2019 research derivative (phi lâm sàng, không phải ICDR) |
| `avr-rrwnet-rite-safetensors` | **ACTIVE SERVING (A/V)** | SafeTensors | `model-artifacts/avr-rrwnet-rite/model.safetensors` | `32d93fa770f2f1c52359cc30ae524346043443b972b108974dbf524db8104485` | Tải pin revision `9b61e9042e7693f2538e01be9b15c68a3656718f` bằng `fetch_avr_rrwnet.py` | **CC-BY-NC-4.0** (nghiên cứu phi thương mại; code wrapper MIT) |
| `avr-lunetv2-odc-onnx` | **ACTIVE SERVING (OD)** | **ONNX** (artifact ONNX duy nhất) | `model-artifacts/avr-rrwnet-rite/lunetv2_odc.onnx` | `f72f6c9ea2ade798b80539de77fa610bb6553bb0fd7fcb78d1e841982cae0b5f` | Tải pin revision `cf1f116d6b9898aa7b2aa3b075e071d3460e3a6e` bằng `fetch_avr_rrwnet.py` | PVBM / RLAD Research License (`third_party/pvbm/LICENSE`) |
| `avr-rrwnet-rite-runtime-descriptor` | **ACTIVE SERVING (Descriptor)** | JSON Descriptor | `model-artifacts/avr-rrwnet-rite/runtime.json` | `a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa` | Sinh tất định bởi `fetch_avr_rrwnet.py`, mount read-only tại `/run/aura-avr/runtime.json` (`AURA_AVR_MODEL_PATH` + `AURA_AVR_MODEL_SHA256`) | CC-BY-NC-4.0 / Research descriptor |
| `avr-rrwnet-rite-weights-license` | **ACTIVE SERVING (License)** | Text License | `model-artifacts/avr-rrwnet-rite/WEIGHTS_LICENSE_CC_BY_NC_4.0.txt` | `517acfe79046fca3d989a5a6f8b55b8c3919bb442609bd9ed0e81af6e25deb3a` | Tải tự động cùng bộ AVR qua `fetch_avr_rrwnet.py` | CC-BY-NC-4.0 upstream license |
| `frangi-baseline-config-v1.0` | **ACTIVE SERVING** | YAML Config | `src/ai-core/config/ai-frangi.yaml` | `0b0451cad981b69471920b374c19042f169b991a26c49e2c3e29395db7c6a0ee` | Có sẵn trong Git (ngưỡng `0.02` chốt trên CHASE_DB1 val) | Internal coursework config (AURA SP26SE025) |
| `frangi-vectorized-config-v1.3` | **ACTIVE SERVING (Integrated default)** | YAML Config | `src/ai-core/config/ai-frangi-v1.3.yaml` | `dd444ce85afdcda830cdc825ace92d34d13e476739bdd2575890be13e8305087` | Có sẵn trong Git (bootstrap manifest `11111111-1111-4111-8111-111111110405`; integrated ép `risk_available=false`) | Internal coursework config (AURA SP26SE025) |
| `frangi-hrf-clahe-config-v1.0` | Optional research profile | YAML Config | `src/ai-core/config/ai-frangi-hrf.yaml` | `8af374dc5dc1e70df09e333730e46a27c40e51a9f76e554498d3fa8e27119aca` | Có sẵn trong Git (HRF OpenCV CLAHE research profile) | Internal coursework config (AURA SP26SE025) |

> **Hợp đồng hiệu chỉnh AVR (Calibration):** Cấu hình phục vụ mặc định dùng `vessel_threshold = 0.5` (`measurement_vessel_threshold = 0.5`). Mọi ngưỡng khác mặc định bắt buộc kèm tệp `calibration.json` + `calibration_sha256` khớp manifest AVRDB (`0481a7cad9b3a534067cc5facdaa85551eef4d6177c2c02fcfe13871d390f51f`), 15 ca validation cố định, `test_cases_used = false`, `iowa_references_used = false` (kiểm tra trong `src/ai-core/app/services/avr_rrwnet.py:verify_vessel_calibration`).
>
> **Artifact đã ngừng phục vụ (Lịch sử):** `dr-resnet34-hrf-v1/model.pt` (`8c9114c5...` trong snapshot W8 v1.0 / `fa7a72d4...` trong đối chiếu paired529), script `train_dr_cnn.py` và engine `mock` đã được gỡ bỏ khỏi serving từ 01/12/2026 (xem [resnet34_a_only.md](../ai/resnet34_a_only.md)). Khả năng đọc lại kết quả cũ `224×224` không đồng nghĩa còn chạy model HRF. Không tự đưa `RRWNet V4` hay nhánh SSL/APTOS thử nghiệm vào serving.

---

## 2. Danh mục Dataset, Giấy phép & Quy tắc Cấm Phân phối lại (`Iowa40`)

1. **`CHASE_DB1` (28 ảnh / 14 đối tượng, `999×960`)**: Giấy phép `CC BY 4.0`. Split cố định `16 train / 6 val / 6 test` trong `docs/datasets/chase_db1/manifest.csv` (`sha256_lf: b22bb7f635aad4c1ef670abd15a68e038d9c5d9a1383a01976f8ae7664a6455a`).
2. **`HRF45` (45 ảnh: 15 DR / 15 Healthy / 15 Glaucoma OOD)**: Giấy phép Academic Research Use (FAU). Split theo bệnh nhân `18 train / 6 val / 6 test` + `15 glaucoma_ood` tách riêng trong `docs/datasets/hrf/manifest.csv` (`sha256_lf: a6d0d719066d01e113ca2e1ade0e89324e99ce36ef5772afd1742a55973a11ce`).
3. **`AVRDB100` (99 ca hợp lệ, bỏ `IM000189` rỗng)**: Giấy phép `CC BY 4.0` (DOI `10.17632/3csr652p9y.2`). Split `70 train / 15 val / 14 test` trong `docs/datasets/inspire_avr/manifest.csv` (`sha256_lf: 2ae7cba1d278178fc337dd622a7fba12609e2afbba0d9af1eefc980c89ac9211`).
4. **`Iowa40` (40 ca bảng chuẩn 2 chuyên gia Đại học Iowa — `SCRUM-373`)**:
   - **Cấm tuyệt đối** đóng gói hoặc phân phối lại trong Git (`redistributedInGit = false`) và trong mọi file ZIP (`redistributedInZip = false`).
   - Không dùng `Iowa40` để hiệu chỉnh ngưỡng (`calibrationAllowed = false`).
   - Người đánh giá có quyền hợp lệ xin cấp dataset trực tiếp từ chủ sở hữu học thuật Đại học Iowa, đặt tại thư mục ngoài Git và chạy lệnh đo độc lập bên dưới.

---

## 3. Hướng dẫn Dựng & Kiểm định Serving Hiện hành Từ Máy Sạch

Mọi đường dẫn và script dưới đây đã được kiểm chứng tồn tại trên nhánh hiện hành (đã loại bỏ hoàn toàn lệnh `train_dr_cnn.py` đã xóa):

```powershell
# Bước 1: Cài môi trường Python 3.12 theo lockfile
python -m pip install -r src/ai-core/requirements.lock -r src/ai-core/requirements-dev.txt
# (Trên máy dựng serving AI neural: cài thêm torch, torchvision, safetensors, onnxruntime theo Dockerfile research)

# Bước 2: Tải bộ artifact AVR nghiên cứu (RRWNet RITE CC-BY-NC-4.0 + LU-Net v2 ONNX + runtime.json + license)
python src/ai-core/scripts/fetch_avr_rrwnet.py --destination model-artifacts/avr-rrwnet-rite

# Bước 3: Đặt checkpoint ResNet34 APTOS A đã nhận ngoài Git vào model-artifacts/dr-resnet34-aptos-a-v2/model.pt
# và kiểm tra SHA-256 fail-closed trước khi chạy serving:
python src/ai-core/scripts/manage_w8_artifact_registry.py --profile current --verify-artifact dr-resnet34-aptos-a-v2-pytorch --file model-artifacts/dr-resnet34-aptos-a-v2/model.pt
python src/ai-core/scripts/manage_w8_artifact_registry.py --profile current --verify-artifact avr-rrwnet-rite-runtime-descriptor --file model-artifacts/avr-rrwnet-rite/runtime.json

# Bước 4A: Kiểm metadata registry + Git hygiene (môi trường docs/CI không cần binary; KHÔNG ký clean-machine readiness)
python src/ai-core/scripts/manage_w8_artifact_registry.py --verify

# Bước 4B: Kiểm đủ binary để dựng serving thật (FAIL-CLOSED nếu thiếu bất kỳ binary A/RRWNet/LU-Net/descriptor hoặc sai SHA)
python src/ai-core/scripts/manage_w8_artifact_registry.py --profile current --require-serving-binaries

# Bước 5: Biến HOST cho bind mount và descriptor của bốn Compose overlay
$env:AURA_AVR_ARTIFACT_DIR = (Resolve-Path model-artifacts/avr-rrwnet-rite).Path
$env:AURA_AVR_DESCRIPTOR_SHA256 = "a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa"
$env:AURA_DR_APTOS_CHECKPOINT_FILE = (Resolve-Path model-artifacts/dr-resnet34-aptos-a-v2/model.pt).Path
# Các overlay tự đặt đường dẫn trong container, aptos_a và SHA checkpoint đã khóa.
# Chuẩn bị .env theo .env.example và cấu hình TLS/service credentials của môi trường nhận.
# Chỉ kiểm cấu hình, không in secrets ra console:
docker compose -f compose.yaml -f compose.workers.yaml -f compose.research-avr.yaml -f compose.research-integrated.yaml config -q
if ($LASTEXITCODE -ne 0) { throw "Compose chưa hợp lệ; không khởi động serving." }
docker compose -f compose.yaml -f compose.workers.yaml -f compose.research-avr.yaml -f compose.research-integrated.yaml up -d --build

# Bước 6: Kiểm toàn bộ verifier & regression tests
python src/ai-core/scripts/verify_model_card_v2_registry.py
python src/ai-core/scripts/evaluate_v2_protocol.py --verify docs/benchmarks/v2_evaluation_report_s7.json
python src/ai-core/scripts/benchmark_w7_latency_ram.py --verify docs/benchmarks/w7_latency_ram_profile_v1.0.json
python src/ai-core/scripts/verify_w8_v2_acceptance.py --verify
python src/ai-core/scripts/verify_w8_defense_script.py --verify
python -m pytest src/ai-core/tests/test_w8_m4_sprint8.py src/ai-core/tests/test_resnet34_a_rollout.py -q

# Bước 7A: Kiểm receipt Iowa đã khóa (không chạy inference/dữ liệu ngoài)
python src/ai-core/scripts/verify_iowa_gate.py

# Bước 7B: Chỉ người đánh giá có quyền sử dụng Iowa40 mới chạy lượt đo mới.
# Thư mục phải chứa GT/GT.txt và org/image1.jpg ... image40.jpg.
$env:PYTHONPATH = "src/ai-core"
$iowaRoot = 'D:\AURA-PRIVATE\Iowa40'
$descriptor = 'model-artifacts/avr-rrwnet-rite/runtime.json'
python src/ai-core/scripts/benchmark_expert_references.py `
  --dataset inspire-avr --root $iowaRoot --model $descriptor `
  --sha256 a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa `
  --output '.review-evidence/iowa40-new/report.json'
```

Mỗi lượt đo dùng output mới; không ghi đè baseline đã nghiệm thu. Để kiểm lại toàn bộ bằng chứng riêng tư của lượt 07/12 (ZIP/ảnh/GT/full report/model) bằng `--require-private-evidence`, dùng lệnh và cấu trúc thư mục trong [biên bản SCRUM-373](../ai/SCRUM373_COMPLETION_20261207.md). Việc xác minh receipt không đồng nghĩa vừa chạy lại inference.

---

## 4. Phân tách Mức Kiểm định (Metadata-Only vs. Serving-Ready) & Bàn giao M1/M6

- **Kiểm metadata (`--verify`):** xác minh schema, khóa SHA-256 config/manifest/notices/historical baseline và Git hygiene (`gitHygieneClean=True`). Nếu thiếu binary ngoài Git trên máy docs/CI, kết quả báo tường minh `servingReady=False`, `servingReadinessStatus=NOT_TESTED_MISSING_SERVING_BINARIES` — **không ký `clean-machine readiness`**.
- **Kiểm sẵn sàng serving (`--profile current --require-serving-binaries`):** bắt buộc đủ cả 5 artifact ngoài Git (`dr-resnet34-aptos-a-v2/model.pt`, `model.safetensors`, `lunetv2_odc.onnx`, `runtime.json`, `WEIGHTS_LICENSE_CC_BY_NC_4.0.txt`) đúng từng byte SHA-256 và chọn đúng `dr_profile=aptos_a` (mọi cấu hình `hrf` hoặc `mock` đều bị từ chối fail-closed).
- **Đóng gói Repro Pack sạch:** `python src/ai-core/scripts/manage_w8_artifact_registry.py --bundle-repro-pack <out.zip>` chỉ đóng gói cấu hình/manifest/license/docs. Chỉ cho phép đúng receipt thống kê Iowa đã khóa hash; tiếp tục chặn ảnh/reference Iowa gốc, credential và weights nhị phân.
- **Bàn giao M1:** dùng `docs/benchmarks/w8_current_serving_registry_v1.2.json`, kiểm đủ 5 binary bằng `--profile current --require-serving-binaries` trước khi khóa candidate.
- **Bàn giao M6:** đối chiếu rõ verifier nào chỉ kiểm metadata/invariant (`--verify`) và verifier nào kiểm artifact thực trên máy triển khai (`--require-serving-binaries`).
