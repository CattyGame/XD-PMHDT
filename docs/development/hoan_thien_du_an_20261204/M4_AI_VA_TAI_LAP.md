# M4 — Đồng bộ AI hiện hành, tái lập và thuyết minh

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Các checkbox là công việc đề xuất, chưa phải kết quả đã thực thi.

**Ngày đối soát:** 04/12/2026, Asia/Saigon.  
**Người phụ trách:** M4 — Đào Duy Quân.  
**Baseline:** develop@ae2da136d297d4f37f949fbbcfec2043f897ba6a.  
**Goal:** Người nhận dựng đúng AI đang phục vụ; model/config/geometry trong source, registry, báo cáo và bài nói nhất quán.  
**Architecture:** Giữ pipeline serving hiện hành. Sửa registry, hướng dẫn và verifier để kiểm phiên bản hiện hành, đồng thời bảo toàn snapshot lịch sử.  
**Tech Stack:** Python/FastAPI/PyTorch, artifact SHA-256, model/config manifests, JSON/Markdown verifiers.  
**Spec:** [SRS](../../requirements/srs_v0.2.md), [A-only serving](../../ai/resnet34_a_only.md), [AI contract 1.4](../../../contracts/ai-openapi-1.4.yaml).

## 1. M4 làm lúc nào?

**Bắt đầu ngay, song song M2/M6 và M5. Không cần chờ backend hoặc train thêm.**

| Đợt | Trách nhiệm |
|---|---|
| A | M2/M6 chốt backend/quyền; M4 sửa registry, tài liệu và verifier AI. M1 chuẩn bị TEST, M5 làm UI đã có API. |
| B | M5 nối API mới; M4 review geometry/null/provenance của Result/PDF cùng M2/M5. |
| C | M6 chạy E2E; M4 đối soát AI artifact/output và sửa lỗi thuộc AI. |
| D | M1 khóa candidate; M4 giao registry/model/config/checksums hiện hành, M6 kiểm hồ sơ. |

M4 bàn giao hồ sơ AI hiện hành trước khi M5 khóa slide/video và trước khi M1 đóng candidate.

## 2. Ràng buộc chung

- Serving hiện hành: ResNet34 APTOS A, FOV pad384; RRWNet RITE, LU-Net và AVR descriptor hiện hành.
- Không tự promote RRWNet V4/SSL, thay checkpoint, thay threshold hoặc train lại trong đợt sửa hồ sơ.
- Binary DR không phải grading ICDR; Grad-CAM không là mask tổn thương.
- AVR/CRAE/CRVE unavailable giữ null + reason và không xóa DR hợp lệ.
- SCRUM-373/Iowa và clinicalValidation tiếp tục mở; đây là giới hạn nghiên cứu được khai báo.
- Hiệu năng đang hoãn đo lại. Frangi-only p95 không được gọi là p95 toàn pipeline.
- Sửa lỗi/tài liệu dùng fix/; tính năng mới dùng feat/; không dùng codex/. Không sửa metrics/snapshot lịch sử để thành kết quả mới.

## 3. Đã có và vấn đề hiện tại

Source đã dùng REST 1.4, FairInferenceSlot và A384; kiểm hash artifact trước nạp và giữ provenance. Audit chưa xác nhận lỗi runtime blocking mới trong đường serving đã đọc.

Nhưng hồ sơ Sprint 8 vẫn có chỗ mô tả HRF224/REST1.3/BoundedSemaphore, hướng dẫn trainer đã xóa, và verifier vẫn duy trì giả định cũ. Verifier PASS hiện tại không chứng minh người nhận dựng đúng A hiện hành.

## 4. Việc 1 — registry và cách nhận artifact đúng

**Files:**

- [manage_w8_artifact_registry.py](../../../src/ai-core/scripts/manage_w8_artifact_registry.py)
- [w8_artifact_registry_v1.0.json](../../benchmarks/w8_artifact_registry_v1.0.json)
- [w8_artifact_reproducibility_guide.md](../../data_cards/w8_artifact_reproducibility_guide.md)
- [artifact-manifests.json](../../../src/ai-core/config/artifact-manifests.json)
- [resnet34_a_only.md](../../ai/resnet34_a_only.md).

**Lỗi đã đọc:** registry/verifier yêu cầu HRF224 nhưng chưa bắt buộc A đang phục vụ; hướng dẫn còn lệnh train_dr_cnn.py đã bị xóa.

- [ ] Giữ registry/snapshot lịch sử có nhãn thời điểm. Tạo manifest hiện hành hoặc addendum được verifier chọn rõ; không âm thầm đổi hash của evidence cũ.
- [ ] Liệt kê đầy đủ A SHA-256 25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494 và các artifact RRWNet/LU-Net/descriptor/calibration đúng cấu hình serving.
- [ ] Lấy SHA đầy đủ từ manifest/source, không đoán từ tiền tố; kiểm bytes nhận được trước load.
- [ ] Ghi cách nhận artifact hợp lệ và giấy phép. Không đưa credential/dataset hạn chế vào Git hoặc gói public.
- [ ] Bỏ lệnh trainer đã xóa khỏi hướng dẫn hiện hành; kiểm mọi lệnh/path của phần hướng dẫn mới.
- [ ] Tách kiểm metadata registry với kiểm đủ binary để dựng serving. Thiếu binary có thể là NOT_TESTED của môi trường docs, không được ký clean-machine readiness.
- [ ] Thêm test: profile A thiếu A weights, sai SHA hoặc chọn HRF cũ phải không được coi là current-serving ready.

**Bàn giao M1:** registry được chọn, model/config hashes, cách vận chuyển bytes và lệnh kiểm readiness. **Bàn giao M6:** phạm vi verifier nào chỉ kiểm metadata và verifier nào kiểm artifact thực.

## 5. Việc 2 — sửa thuyết minh và acceptance theo source

**Files:**

- [w8_m4_v2_software_and_scientific_acceptance.md](../../ai/w8_m4_v2_software_and_scientific_acceptance.md)
- [w8_v2_acceptance_summary.json](../../benchmarks/w8_v2_acceptance_summary.json)
- [w8_m4_3min_defense_script_and_cases.md](../../ai/w8_m4_3min_defense_script_and_cases.md)
- [verify_w8_v2_acceptance.py](../../../src/ai-core/scripts/verify_w8_v2_acceptance.py)
- [verify_w8_defense_script.py](../../../src/ai-core/scripts/verify_w8_defense_script.py)
- [main.py](../../../src/ai-core/app/main.py).

- [ ] Ghi riêng bảng hiện hành A384/REST1.4/FairInferenceSlot và bảng HRF224 lịch sử.
- [ ] Mô tả geometry 224 cho kết quả lịch sử và pad384 cho A hiện hành; consumers phải chọn theo metadata, không resize cứng mọi kết quả.
- [ ] Sửa bài nói để người trình bày không gọi model đang demo là HRF45/Grad-CAM224.
- [ ] Sửa verifier đang ép ví dụ224: kiểm hai loại geometry có nhãn; không đổi toàn bộ fixture lịch sử sang384.
- [ ] Tách model quality, software correctness, HTTP latency, queue và cold start.
- [ ] Giữ APTOS529 là đánh giá hồi cứu, độc lập bệnh nhân chưa xác lập; không lấy AUC đó làm chứng nhận trên mọi bệnh nhân mới.
- [ ] Chọn ca minh họa measured/unavailable có nguồn rõ. Fixture tổng hợp phải ghi là fixture; readback không gọi là inference mới.
- [ ] Gửi M5 nội dung slide, tên model, giới hạn và ca demo đã chốt; gửi M6 cập nhật RTM/evidence index.

**Đạt khi:** hình ảnh/output trên web/PDF, registry, bài nói và source mô tả cùng phương pháp, model và transform.

## 6. Việc 3 — sửa công cụ và số liệu tổng hợp lịch sử

**Files:**

- [evaluate_v2_protocol.py](../../../src/ai-core/scripts/evaluate_v2_protocol.py)
- [w7_m4_v2_evaluation_inventory.md](../../ai/w7_m4_v2_evaluation_inventory.md)
- [v2_evaluation_report_s7.json](../../benchmarks/v2_evaluation_report_s7.json)
- [w7_latency_ram_profile_v1.0.json](../../benchmarks/w7_latency_ram_profile_v1.0.json).

- [ ] Generator phải yêu cầu output mới và từ chối ghi đè snapshot được bảo toàn. Viết test CLI bằng fixture, không cần inference.
- [ ] Bảng IoU CHASE sửa về 0.26624 đúng JSON gốc; không sửa JSON gốc thành con số trong bảng sai.
- [ ] Bảng cold/p50 Frangi sửa về 1518.05/1458.8 ms; p95 1653.1 ms thuộc profile lịch sử đó.
- [ ] Khi chưa chạy AVR, dùng trạng thái tương đương NOT_RUN_REFERENCE_ONLY; không tự ghi NO_LOCAL_AVR_WEIGHTS nếu không kiểm weights/config.
- [ ] Gọi inspect.signature là signature audit; không mô tả nó đã chứng minh không lookup ID → nhãn trong thân hàm.
- [ ] Test bảo toàn SHA snapshot trước-sau các lệnh verify và test từ chối overwrite.

## 7. Kiểm tra cần chạy

Sau sửa, chạy bằng môi trường Python đúng dependencies:

~~~powershell
python src/ai-core/scripts/manage_w8_artifact_registry.py --verify
python src/ai-core/scripts/verify_w8_v2_acceptance.py --verify
python src/ai-core/scripts/verify_w8_defense_script.py --verify
python -m pytest src/ai-core/tests/test_w8_m4_sprint8.py src/ai-core/tests/test_resnet34_a_rollout.py -q
~~~

Đây là kế hoạch, chưa phải lượt test mới. Sửa tests hiện có hoặc thêm test đúng vị trí cho guard/generator mới. Tests cần binary mà máy chưa có phải ghi thiếu đầu vào; không tắt assertion để qua.

**Review focus:** registry đúng metadata nhưng thiếu serving bytes; artifact sai hash; nhầm224/384; unavailable thành LOW; snapshot bị ghi đè. Mỗi điểm phải có assertion trong verifier/regression tương ứng.

## 8. Đầu ra và điều kiện hoàn thành

- [ ] Registry hiện hành + artifact/checksum/licensing instructions.
- [ ] Hướng dẫn dựng lại không gọi file đã xóa hoặc model đã nghỉ.
- [ ] Verifier/regression giữ phân biệt metadata-only và serving-ready.
- [ ] Acceptance/bài nói/số liệu tổng hợp đúng nguồn.
- [ ] M1 nhận đủ dữ liệu để khóa model/config trong candidate; M5 nhận nội dung demo; M6 nhận bằng chứng đã chạy và giới hạn.

**Hoàn thành phần M4 khi các đầu ra trên khớp software hiện hành. Không cần ép Iowa/clinical gate đạt hoặc train model mới để đóng phần bàn giao phần mềm.**

**Tài liệu phối hợp:** [M1](M1_HA_TANG_VA_BAN_GIAO.md), [M2](M2_BACKEND_VA_PHUC_HOI.md), [M5](M5_GIAO_DIEN_VA_DEMO.md), [M6](M6_PHAN_QUYEN_VA_NGHIEM_THU.md).
