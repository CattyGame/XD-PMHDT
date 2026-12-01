> **Đã thay thế ngày 01/12/2026:** đây là hồ sơ triển khai/thử nghiệm lịch sử. Mock và ResNet34 HRF đã được gỡ khỏi runtime; không dùng hướng dẫn rollback HRF bên dưới. Xem [cấu hình hiện hành](../ai/resnet34_a_only.md).

# APTOS A: so sánh baseline và tích hợp nghiên cứu có rollback

Nhánh đồng bộ hiện hành `feat/m4-resnet34-a-rollout`; nguồn tích hợp M4 từ `feat/m4-resnet34-aptos-candidate`. Sau ba gate phần mềm ngày28/11/2026, A được chọn làm mặc định **trong cấu hình tích hợp nghiên cứu** `compose.research-integrated.yaml`; không sửa RRWNet/AVR và không đóng gate SCRUM-373. Không DR không đồng nghĩa mắt khỏe hay nguy cơ thấp. Sau đồng bộ 30/11, code mặc định A khi thiếu selector; HRF chỉ qua lựa chọn rollback rõ ràng. Các deployment/nhánh chưa nhận thay đổi không tự chuyển sang A.

## Chốt ba gate để chọn A

Bằng chứng: `docs/benchmarks/m4_aptos_promotion_20261128.json`.

1. **Đúng baseline:** container tích hợp gần nhất `aura-m1-s7-27115aee-ai-core-1` đang dừng có cấu hình hash `fa7a72...`; đọc checkpoint `/models/dr.pt` từ volume read-only cho đúng hash này, khớp baseline của paired529. Registry Sprint8 ghi `8c9114...` được giữ nguyên làm lịch sử, không sửa giả để khớp file.
2. **Toàn luồng thật:** fresh stack mã nguồn hiện tại, Firebase thật/tài khoản fixture, Gateway→upload→RabbitMQ→worker→PostgreSQL/Azurite→trình duyệt. 12 ảnh native công khai:11 COMPLETED,1 LOW_QUALITY đúng kỳ vọng;11 kết quả,44 annotations,0 kết quả trùng, attempt tối đa1. Upload/finalize replay không nhân bản. Trình duyệt đăng nhập thật và lấy blob qua endpoint được cấp quyền, Grad-CAM384; ca thiếu AVR vẫn hoàn tất và không có risk score. Trang batch đạt100%,12/12. Không mock API hoặc AI; chỉ cấp100 credit TEST có ghi rõ fixture, không giao dịch tiền thật.
3. **Độ trễ/timeout:** 2 CPU/2 GiB cho AI, một worker/prefetch1, timeout240s. Lượt native đầu112,77s ghi riêng (readiness đã warm).10 lượt tiếp theo có p95 nearest-rank79,78s, đạt ngưỡng180s khóa trước đo; không timeout/retry/OOM. Đây là sample nhỏ local, không phải SLA production. Hàng đợi lâu nhất843,06s do xử lý tuần tự; p95 này là thời gian inference, không phải thời gian từ lúc upload đến hoàn tất batch.

Compose mặc định A và override `AURA_INTEGRATED_DR_MODEL=hrf` đều render hợp lệ, mounts read-only, timeout240s. Checkpoint A được pin SHA-256 `25e2fb41...ec7494`; file weights không vào Git. Rollback HTTP thật HRF→A→HRF đã khớp xác suất/hash/geometry ở lượt thử trước; consumer mới tiếp tục đọc được kết quả224 lịch sử.

Gate này chọn bản **nghiên cứu** cho DR/Không DR. Không phải phân độ ICDR, xác nhận nhãn chuyên gia hoặc chứng nhận lâm sàng; không có thay đổi đối với RRWNet/AVR/gate Iowa.

## Kết quả paired comparison đã đối soát ngày28/11/2026

ZIP trả về `AURA_APTOS_BASELINE_COMPARISON_RESULTS_20261128_135631_728107.zip`, SHA-256 `09fe4006ccf91e47da21de04153c940253334a248b6d9feda7ada5b145e811b8`. Cả6 tệp CRC/hash hợp lệ; protocol, cohort và evaluator khớp byte gói đã khóa. Đã tính lại AUC/BCE/confusion và paired counts độc lập từ529 dòng; logits A khớp kết quả holdout trước, không có trùng ID/hash ảnh với train/validation.

| Chỉ số | HRF224 baseline local | APTOS A384 |
|---|---:|---:|
| AUC |0,53991993|0,99765513|
| BCE |0,69838930|0,19693330|
| Đúng /529 |286|515|
| TP / TN / FP / FN |219 /67 /202 /41|248 /267 /2 /12|

A sửa đúng236 ca baseline sai;7 ca baseline đúng nhưng A sai;279 ca cùng đúng,7 ca cùng sai. Kết quả ủng hộ thử tích hợp A riêng cho DR/Không DR; không chứng minh ensemble tốt hơn. Đây là so sánh hồi cứu sau khi đã xem holdout, baseline áp dụng chéo miền HRF→APTOS; thay cả trọng số và tiền xử lý, chưa tách riêng tác động của huấn luyện. Chưa xác lập độc lập bệnh nhân; không dùng tập này chọn lại ngưỡng hoặc checkpoint.

## Artifact và bằng chứng hiện có

- A: `D:/XD-PMHDT/model-artifacts/dr-resnet34-aptos-a-v2/model.pt`.
- SHA-256: `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494`.
- Task `dr_vs_no_dr`, variant A, epoch11, geometry `FUNDUS_FOV_PAD_384_V1`.
- Holdout nội bộ529: AUC0,99765513, accuracy515/529, TP248/TN267/FP2/FN12; chưa xác lập độc lập bệnh nhân. Hai ZIP trả về có dự đoán giống nhau, không thành hai cohort.
- Holdout đã được xem kết quả. Không fit ngưỡng/calibration, chọn lại checkpoint hoặc train dựa trên14 lỗi rồi gọi đây là test chưa nhìn.

## Baseline được khóa cho phép so sánh

Builder dùng baseline HRF local đã dùng trong các lượt Kaggle trước:
`D:/XD-PMHDT/model-artifacts/dr-resnet34-hrf-v1/model.pt`, SHA
`fa7a72d4019d340de5a92c2ed94a4194f7a8acb38c1cc203f26a9d0dedc01bab`.

Đã xác minh hash này với cấu hình và bytes trong volume của container tích hợp gần nhất như gate1 ở trên. Registry Sprint8 ghi `8c9114c5...` là artifact khác; không tắt hash guard hay gọi hai artifact giống nhau. Các deployment ngoài môi trường được kiểm tra vẫn cần tự đối chiếu artifact của mình.

Baseline giữ đúng resize cạnh ngắn256 → crop224 → ImageNet normalization. A giữ full-FOV pad384 → ImageNet normalization. Hai mô hình dùng cùng529 ảnh RGB gốc, nhãn0 so với1–4 và ngưỡng0,5. Không resize/crop baseline theo cách của A chỉ để tạo con số so sánh. HRF DR-vs-Healthy áp dụng qua APTOS là đối chứng chuyển miền; không chứng nhận hai định nghĩa nhãn hay dữ liệu bệnh nhân tương đương lâm sàng.

## Bằng chứng so sánh đã khóa

So sánh paired529 đã hoàn tất; không train/chọn ngưỡng lại trong rollout này. Công cụ tạo gói Kaggle thuộc nhánh nghiên cứu M4 trước đó; deployment dùng checkpoint đã xác minh và các báo cáo `m4_aptos_trial_20261128.json`, `m4_aptos_promotion_20261128.json`.

## Endpoint ứng viên

`POST /api/v1/research/dr-candidate` dùng cùng AnalysisRequest, Service JWT RS256 `ai:analyze`, quality gate và một CNN_SLOT với các endpoint nghiên cứu hiện có. `patient_id` phải null; không tự thử lại bằng mock/legacy khi lỗi.

Mặc định thiếu cờ trả503 `RESEARCH_CANDIDATE_DISABLED`; thiếu artifact, sai hash/task/geometry, CPU-smoke checkpoint hoặc tensor không hữu hạn trả503 `RESEARCH_MODEL_UNAVAILABLE`. Slot bận trả429 + Retry-After; ảnh không đạt chất lượng trả422. Auth vẫn được kiểm trước khi đọc cờ/artifact.

Response nghiên cứu có `risk_available=false`, task, probability_dr, checkpoint SHA, model_version và Grad-CAM trong khung pad384. Overlay384×384 đúng khung đầu vào, không kéo giãn thành mask tổn thương native. Điểm sigmoid chưa được hiệu chỉnh xác suất.

Luồng `/api/v1/research/dr-screening` dùng cùng selector: mặc định A384, chỉ dùng HRF224 khi chọn rollback `hrf`. Contract hoạt động là1.4; các file contract1.3 được bảo toàn. `/api/v1/analyze`, worker và UI nhận đúng hai geometry224/384; worker kiểm cả kích thước PNG thực tế trước khi ghi blob/commit. API lưu provenance trong research JSON hiện có, không cần migration DB. Viewer hiển thị Grad-CAM riêng với ảnh gốc, không kéo giãn lên tọa độ native; PDF mô tả theo geometry của từng kết quả, bao gồm kết quả224 cũ.

`AURA_INTEGRATED_DR_MODEL=aptos_a` chọn A cho pipeline tích hợp khi `AURA_INTEGRATED_RESEARCH_ENABLED=true`. Compose tích hợp mặc định `aptos_a`; đặt `hrf` để rollback. Python standalone cũng mặc định A; thiếu artifact trả503, không fallback HRF. Giá trị lạ, thiếu artifact hoặc sai hash trả503; không tự fallback sang HRF/mock. Readiness và smoke khi đổi Frangi manifest dùng đúng profile; warm cache có profile trong khóa. Cờ `AURA_DR_APTOS_CANDIDATE_ENABLED` chỉ điều khiển endpoint rời `/research/dr-candidate`, không tự bật pipeline tích hợp.

## Bật/tắt trong môi trường thử nghiệm

Artifact đã được stage ngoài Git. `candidate-on.env` và `candidate-off.env` tại cùng thư mục là dữ liệu cấu hình, không chạy bằng Invoke-Expression. Chỉ thay env của một tiến trình thử nghiệm; không có endpoint HTTP sửa env hoặc tự reload model.

Ba biến runtime:

```text
AURA_DR_APTOS_CANDIDATE_ENABLED=true
AURA_DR_APTOS_CHECKPOINT=D:/XD-PMHDT/model-artifacts/dr-resnet34-aptos-a-v2/model.pt
AURA_DR_APTOS_SHA256=25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494
```

Giữ các env xác thực/cấu hình Frangi hiện có. Tắt **endpoint rời** bằng `AURA_DR_APTOS_CANDIDATE_ENABLED=false` rồi khởi động lại tiến trình nếu env được inject lúc start; thao tác này không rollback pipeline tích hợp. Pipeline dùng `AURA_INTEGRATED_DR_MODEL=hrf` như quy trình bên dưới. TestClient đã kiểm baseline → candidate → baseline cùng xác suất/model version trước/sau.

Compose tích hợp yêu cầu thêm host path `AURA_DR_APTOS_CHECKPOINT_FILE` cho A và giữ cặp path/hash HRF để rollback. Mount read-only, build bằng tùy chọn research CNN hiện có; không đưa weights vào Git/image. Overlay `compose.research-aptos-candidate.yaml` chỉ bổ sung endpoint rời, không ghi đè lựa chọn DR của pipeline; endpoint rời vẫn mặc định tắt.

## Quy trình chuyển đổi thử nghiệm và rollback

1. Triển khai worker/API/web có hỗ trợ contract1.4 trước khi bật A. Không bật producer384 khi worker/UI cũ còn chỉ chấp nhận224.
2. Giữ nguyên cặp path/hash HRF đang được môi trường đó xác minh. HRF local dùng trong so sánh không được tự coi là cùng artifact với registry Sprint8.
3. Gắn A read-only và cấu hình `AURA_DR_APTOS_CHECKPOINT`, `AURA_DR_APTOS_SHA256`; với Compose dùng biến host `AURA_DR_APTOS_CHECKPOINT_FILE`.
4. Trong môi trường thử nghiệm, chọn `AURA_INTEGRATED_DR_MODEL=aptos_a` rồi restart riêng AI. Chỉ nhận việc sau `/ready`200; kiểm `research.dr.checkpoint_sha256` và geometry384, `risk_available=false`, AVR thiếu giữnull/có lý do.
5. Rollback bằng `AURA_INTEGRATED_DR_MODEL=hrf`, restart riêng AI và chờ `/ready`200. Không cần xóa kết quả384 cũ; consumer mới đọc được cả hai. Không sửa DB/history để biến kết quảA thànhHRF.

Hai file cấu hình thử nghiệm ngoài Git tại `D:/XD-PMHDT/model-artifacts/dr-resnet34-aptos-a-v2/integrated-aptos.env` và `integrated-hrf.env` khóa artifact local đã đo, không chứa khóa JWT. Dùng `--env-file` với Compose hoặc nạp dưới dạng dữ liệu vào tiến trình; không chạy bằng Invoke-Expression. Khi ghép Compose: base/worker/auth hiện có → research-avr → research-integrated → research-aptos-candidate. Không ghi đè auth hoặc volume production.

## Kiểm thử và giới hạn bàn giao

- Tiền xử lý ứng viên so với trainer đã khóa: parity cho ảnh viền, pixel ngoại vi mờ và ảnh trống.
- Nạp ResNet34 thật, Grad-CAM384, xác suất khớp forward không attribution; sai hash/metadata bị chặn.
- Kiểm auth, gate mặc địnhfalse,429/422, tắt cờ và actual exported A/HRF roundtrip qua HTTP TestClient.
- Paired evaluator được chạy CPU với ảnh/tensor fixture; ảnh nguồn bị sửa bị chặn trước khi xuất báo cáo.
- Regression bao gồm HRF CNN, ensemble, integrated inference, schema, nghiên cứu HTTP và trainer APTOS hiện có.
- Kết quả paired529 từ Kaggle đã nhận và đối soát như trên. A đã được chọn cho cấu hình nghiên cứu sau ba gate; chưa có kiểm định bệnh nhân độc lập.

### Bằng chứng lượt thử trước khi chốt mặc định

- Container `aura-ai-m4:aptos-integration-20261128` chạy source hiện tại trên base research có sẵn, Python3.12.15 / torch2.15.0+cpu / torchvision0.29.2+cpu / onnxruntime1.31.1 / safetensors0.8.0. Đã đối chiếu hash5 file serving với worktree. Không phải kiểm thử build dependencies từ mạng sạch.
- HTTP qua localhost, RS256 JWT, ảnh native AVRDB `IM006105.JPG`, giới hạn2 CPU/2 GiB, weights read-only. Ba lượt HRF→A→HRF đều `/ready`200 và `/api/v1/analyze`200, `is_mock=false`. Rollback trả cùng DR probability/hash/geometry và cùng AVR như lượt HRF đầu.
- Thiếu AVR thật (`INSUFFICIENT_SIX_VESSEL_SETS`) giữnull cho AVR/CRAE/CRVE và không sinh LOW/risk score. A trả Grad-CAM PNG384×384, HRF224×224. Hash A sai trả503 cả readiness/inference, không fallback; thiếu auth401, PHI/ảnh đen/ảnh native IM001031 độ nét thấp bị422.
- Một ảnh thử phần mềm không có nhãn đánh giá độ chính xác: HRF67,40s; A73,85s; rollback65,77s. RAM container lấy mẫu sau response lần lượt702,9 /754,9 /556,6 MiB; đây không phải peak RAM hoặc p95/SLA. Readiness warm-up mất30–35s. Pipeline CPU tích hợp cần timeout240s và concurrency1 của overlay hiện có; không áp SLA Frangi1,8s cho toàn pipeline neural.
- JSON thực từ Docker đạt schema1.4, đi qua .NET worker validator/PNG metadata, AnalysisResultMapper rồi TypeScript `parseAnalysis`: giữ đúng geometry/hash vànull/risk boundaries. Đây là replay dữ liệu thật qua các component, không phải chạy broker→DB→browser end-to-end.
- Kiểm thử:90 Python đạt;58 web đạt (55 chức năng +3 replay thực);38 worker đạt,5 PostgreSQL test bỏ qua vì chưa gắn DB thử;24 API/PDF đạt. Web build và lint exit0 (lint còn các warning sẵn có). PDF224/384 đã render và kiểm tra phần mô tả.
- Bằng chứng tóm tắt: `docs/benchmarks/m4_aptos_trial_20261128.json`. Kịch bản và payload local: `.superpowers/aptos-integrated-20261128/` ngoài Git. Các container thử đã dừng/xóa; không xóa volume hay dữ liệu ứng dụng.

Ba gate và lựa chọn A đã chốt trong phạm vi tích hợp nghiên cứu local. Xem biên bản rollout 30/11 để biết phạm vi triển khai mới; không nghiệm thu gate bias Iowa/SCRUM-373 hay hiệu quả lâm sàng trên bệnh nhân mới.
