# M4 — Rà soát và hướng hoàn thiện từng task Sprint 7

**Thành viên:** Đào Duy Quân. **Cập nhật:** 02/12/2026, UTC+7.  
**Snapshot:** `develop@dcfe5667ec3de3591b8f989b804b1a8897109981`. Jira: SCRUM-405–407 đều **In Review**. Báo cáo thay bản 01/12; không train, promote hoặc đổi model trong lượt này.

## 1. Kết luận từng task

| Task | Hiện trạng đúng sau kiểm lại | Phần còn lại |
|---|---|---|
| [SCRUM-405 — Đánh giá V2](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-405) | Đã bổ sung inventory current/historical, provenance và cohort; verifier báo cáo lịch sử chạy đạt | Ngoại kiểm A trên HRF chưa được inventory ghi nhận đã chạy; Iowa40 chưa có; chốt phạm vi evaluation trung thực |
| [SCRUM-406 — Latency/RAM/parity](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-406) | Đã tách benchmark Frangi khỏi integrated; có helper cgroup/admission và evidence M1 mới để tham chiếu | Chưa có đo lại trên artifact tích hợp cuối; hiệu năng đã được chủ dự án đồng ý hoãn đo lại |
| [SCRUM-407 — Ảnh khó/fail-closed](https://nguyentruonghau2202.atlassian.net/browse/SCRUM-407) | UTF-8 và tài liệu geometry 224/384 đã sửa; có regression positive/negative | Giữ regression và kết nối evidence với Worker/API/PDF/Web; không tự đóng scientific gate |

**Không giao lại yêu cầu “sửa UTF-8” hoặc “chưa có inventory” như lỗi đang mở.** Các phần đó đã có source/test. SCRUM-373 vẫn OPEN_NOT_PASSED; hoàn thành công việc đánh giá không có nghĩa model đạt chứng nhận lâm sàng.

## 2. Mô hình nào đang phục vụ

Đối chiếu `app/main.py`, `app/services/dr_aptos_service.py`, `docs/ai/resnet34_a_only.md` và `w7_m4_v2_evaluation_inventory.md`:

- **DR:** ResNet34 APTOS A, checkpoint SHA-256 `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494`, full FOV pad/resize384, `FUNDUS_FOV_PAD_384_V1`.
- **A/V và AVR:** RRWNet RITE + LU-Net v2 ONNX + tính hình học/Knudtson. RRWNet V4 hoặc SSL/APTOS đang nghiên cứu không tự trở thành model phục vụ.
- **Frangi:** phân đoạn/đặc trưng giải tích; không cần weights và không đồng nghĩa mô hình phân loại DR.
- HRF224 và mock inference đã nghỉ. Vẫn cần đọc kết quả lịch sử224; không xóa khả năng đọc lịch sử hoặc kéo Grad-CAM224 lên full native.

DR/Không DR là phân loại nhị phân nghiên cứu; `risk_available=false`. No-DR không đồng nghĩa mắt khỏe hay nguy cơ thấp toàn hệ thống. Grad-CAM là giải thích mô hình, không phải nhãn tổn thương chuyên gia.

## 3. SCRUM-405 — Đánh giá và nguồn gốc kết quả

### Những lỗi báo cáo cũ đã được xử lý

- `docs/ai/w7_m4_v2_evaluation_inventory.md` đã liệt kê model hiện hành, retired, hash, dataset, coverage và status.
- `docs/ai/w7_m4_research_limitations_handover.md` đã cập nhật A384/current và HRF224/historical; có regression yêu cầu các disclosures này.
- `v2_evaluation_report_s7.json` ngày 21/11 giữ đúng số lịch sử HRF224/Frangi. Không sửa file lịch sử để giả rằng đã đánh giá A.

### Bằng chứng và giới hạn

- APTOS paired holdout529: AUC **0,997655**, 515/529 đúng; đây là đánh giá hồi cứu nội bộ đã xem kết quả, **chưa xác lập độc lập bệnh nhân**. Không gọi là độ chính xác trên người bệnh mới.
- Inventory ghi ngoại kiểm A/HRF chưa thực hiện trong môi trường của người lập inventory. Đây là trạng thái ở thời điểm báo cáo, không chứng minh serving đang thiếu weights.
- Iowa40 chưa có dữ liệu được xác minh để kết luận bias; không thay bằng AVRDB100.
- AVR phải báo đồng thời coverage và unavailable, không chỉ MAE trên các ca thuận lợi.
- Kiểm ngày 02/12: `evaluate_v2_protocol.py --verify` **PASS**; đây là kiểm báo cáo, **không chạy inference hay đánh giá dataset mới**.

### Hướng hoàn thiện

1. Gắn mỗi kết quả với model/config/input manifest hash, split và source revision. Phân biệt EVALUATED, historical reference, NOT_TESTED, thiếu external data.
2. Chấm đúng bài toán: Dice/IoU cho mask, AUC cho binary DR trên cohort có cả hai lớp, bias/MAE AVR với reference phù hợp. Không cộng thành “accuracy toàn AI”.
3. Giữ RGB-only inference: không truyền GT/mask/reference vào đường prediction hoặc lookup ID→nhãn.
4. Nếu chạy ngoại kiểm mới, chỉ dùng cohort/split đã khóa và xuất report mới; không tune trên holdout đã xem rồi gọi đó là test độc lập mới.
5. Giữ `SCRUM-373=OPEN_NOT_PASSED`, `clinicalValidation=false`, `autoCloseAllowed=false`; không sinh expert_confirmed từ máy.
6. Cập nhật ngày và điều kiện của dòng NOT_TESTED trong inventory khi có bằng chứng mới, không ghi môi trường của một máy thành trạng thái chung của hệ thống.

**Chốt405:** protocol/report/provenance và giới hạn đáp ứng phạm vi đánh giá; scientific gate chưa đạt được ghi rõ. Không bắt task đánh giá phải tự làm model đạt clinical gate, cũng không lấy task đánh giá làm clinical PASS.

## 4. SCRUM-406 — Latency, RAM và parity

### Dữ liệu nào dùng được

- Frangi-only p95 khoảng 1.653 ms/RSS157,5 MB thuộc benchmark thành phần lịch sử; không đại diện RRWNet+OD+ResNet34 A.
- Evidence M1 ngày 02/12: hai batch100, stored AI processing p95 **13,27 / 13,22 s**, không OOM; queue/cold/network tách riêng.
- Các cửa sổ M1 thuộc snapshot trước tích hợp M6 và trước vá OS cuối. Không gọi đây là benchmark trên dcfe566.
- `docs/ai/w7_m4_v2_evaluation_inventory.md` còn ghi “Docker off/coordinate M1” của lần cục bộ trước. Cần thêm nguồn M1 mới và phạm vi; không xóa raw kết quả cũ, không biến sample RAM thành cgroup memory.peak.

### Việc triển khai đúng

1. Giữ `inference_admission.py`/FairInferenceSlot, giới hạn concurrent inference, 429 + Retry-After; không bỏ auth/hash hoặc mở song song vô hạn để đạt tốc độ.
2. Giữ runtime model A/RITE và resolution/version đã pin. ONNX/FP16/INT8/quantization chỉ là phương án nếu có parity và đo thực, không phải yêu cầu tự chuyển ngay.
3. **Hiện tại cập nhật handoff/known limitation; không yêu cầu đo tải lại ngay.** Chủ dự án đã hoãn đến giai đoạn hoàn thiện.
4. Khi đo lại: một artifact/hardware/threads/caps/worker count, đủ warm samples, cold/queue/admission riêng; p50/p95/p99 + error/coverage + container peak RAM.
5. So golden masks/metrics/probability/geometry trước-sau tối ưu theo tolerance đã chốt. Không giảm độ phân giải hoặc bỏ ảnh khó âm thầm.
6. Giữ mục tiêu AI warm p95 <20s và resolver <5ms; stretch<1,5s là chỉ tiêu khác. Không đổi tiêu chí để report xanh.

**Chốt406:** evidence có boundary/candidate, parity và resource đúng; phần chưa đo trên candidate cuối ghi rõ DEFERRED_REMEASUREMENT.

## 5. SCRUM-407 — Ảnh khó, UTF-8 và consumer

### Đã kiểm source

- `tests/test_w7_m4_sprint7.py:113,129,186` dùng `encoding="utf-8"`; có test chống bare read_text ở các suite liên quan.
- `dr_aptos_service.py:74–90` kiểm artifact SHA, kết quả research và geometry384.
- `app/main.py:414–420` từ chối engine retired/mock; các nhánh admission có Retry-After.
- Handover phân biệt current384/historical224, OCT deferred, quality/measurement unavailable, không clinical validation.

### Các ca phải giữ trong nghiệm thu

1. Fundus đủ chất lượng thành công; sau đó ảnh đen/mờ/lóa, file/base64 hỏng, OCT/sai modality, thiếu OD/mạch/Zone B và slot bận.
2. Thiếu model/sai SHA phải fail closed; không random weights, mock hay fallback HRF retired.
3. Thiếu AVR: `measurement_available=false`, `avr=null`, reason; không 0/LOW, không spinner vô hạn. DR có thể tồn tại độc lập.
4. JWT thiếu401, scope sai403, authority unavailable503; ảnh/PDF private recheck quyền.
5. API/Worker/PDF/Web hiểu result1.4 mới và1.3 lịch sử; metadata model/config/version/geometry không mất khi serialize.
6. Không phủ Grad-CAM crop224 lên full native; chú thích384 đúng khung pad/crop transform.

Lệnh kiểm mục tiêu:

```powershell
$env:PYTHONUTF8='1'
$env:OMP_NUM_THREADS='2'
$env:MKL_NUM_THREADS='2'
python -m pytest src/ai-core/tests/test_w7_m4_sprint7.py -q
python src/ai-core/scripts/evaluate_v2_protocol.py --verify docs/benchmarks/v2_evaluation_report_s7.json
```

Dùng môi trường Python/dependencies đã pin khi nghiệm thu; lượt kiểm báo cáo này dùng Python3.11 cục bộ cho kiểm mục tiêu, không thay environment acceptance Python3.12. **Kết quả ngày 02/12: 12/12 test PASS, 2 deprecation warnings, 5,29 s khi chạy ngoài sandbox.** Lượt sandbox dừng tại TestClient/asyncio.socketpair, không phải assertion nghiệp vụ fail; không sửa source để né lỗi môi trường. Đây là regression cục bộ bằng fixture, chưa phải phép đánh giá model/dataset hoặc benchmark deployment.

## 6. Bàn giao cho nhóm

- M1: exact model/config hashes và sample hợp lệ cho inference thật; resource profile và bằng chứng cgroup khi mở lại benchmark.
- M2: schema1.4/current,1.3/history, null/reason và provenance/report binding.
- M5: geometry fixtures224/384 và UI research disclosure/private layers.
- M6: inventory đã cập nhật, per-case evaluation/coverage và các gate chưa kiểm. Không gửi weights/raw ảnh có hạn chế hoặc credential trong Jira.

**Giới hạn:** chưa đánh giá lại A/HRF, RRWNet V4/SSL hay Iowa40, chưa đo lại hiệu năng trên artifact cuối; không có bảo đảm train thêm sẽ cải thiện model.
