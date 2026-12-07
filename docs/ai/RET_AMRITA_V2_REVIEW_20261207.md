# Đối soát kết quả RET-Amrita V2

Ngày 07/12/2026, giờ Việt Nam. Đã hoàn tất kiểm gói, tái tính số liệu và chạy lại checkpoint trên CPU. **Lượt huấn luyện hoàn tất; chưa đề nghị thay đồng loạt V1 và chưa tích hợp model này vào hệ thống đang phục vụ.**

**Quyết định sau đối soát:** ngày 07/12/2026, chủ dự án chốt **systemic V1 làm bản chính**. V2 giữ làm candidate nghiên cứu, không promote và không ghép head V2 vào V1. Xem [phiên bản V1 được chọn và phạm vi đầu ra](systemic_findings_model.md#bản-chính-được-chốt). Tích hợp systemic V1 được mô tả trong [runbook API/web](systemic_v1_integration.md); các chỉ số đánh giá V2 bên dưới giữ nguyên.

V2 thuộc nhánh nhận định bệnh hệ thống RET-Amrita, không thay ResNet34 APTOS phân loại DR hoặc RRWNet đo mạch. Dữ liệu đích là nhãn hypertension, coronary artery disease và stroke history đã ghi trong nguồn; không phải nguy cơ biến cố tương lai hoặc đột quỵ cấp.

## 1. Tính toàn vẹn và trạng thái

| Gói nhận | Bytes | SHA-256 |
|---|---:|---|
| AURA_RET_AMRITA_V2_RESULTS.zip | 79.419.797 | 93a0eee906462f7d49d48acba2ef932a0b2e684914d861379178e0a1fd12ae95 |
| AURA_RET_AMRITA_V2_RECOVERY.zip | 476.089.025 | 79043151b3280b8ff58822fa64e10ab73d7c5b66456190eebdc57b7e223575c0 |

- RESULTS có 36 tệp, RECOVERY có 42 tệp. Toàn bộ payload khớp FILE_MANIFEST tương ứng; mọi payload chung giữa hai ZIP giống byte.
- Sáu COMPLETE.json khớp signature và hash model/report/prediction/history. Các model fold có trong RECOVERY; RESULTS chỉ giữ trọng số final cùng báo cáo. Đây là cách export đã thiết kế, không phải thiếu checkpoint.
- SESSION.training_status là COMPLETE, error là null. Tên RECOVERY không có nghĩa chiến dịch còn dang dở.
- 514 tệp input local khớp manifest đã khóa; manifest input khớp RUN_CONFIG. Bốn tệp source đi kèm giống byte gói chuẩn bị. PROTOCOL giống cấu trúc/nội dung JSON; khác bytes do cách serialize lại, không có thay đổi kế hoạch/config.
- V1 và encoder vẫn khớp pin. Không có sidecar SHA-256 gốc đi kèm hai ZIP nhận; hash trên được tính tại máy nhận, còn đối soát provenance dựa thêm gói input/source đã chuẩn bị.

Checkpoint cuối: final/model.pt, SHA-256 **e7939b279403461200d456e36c97fdc2dea8ff464edf40e661c7dbe1797654f5**. RUN_CONFIG ghi Tesla T4 ×2, FP32, pad384, seed42, layer4/head; BatchNorm đóng băng. Descriptor giữ research_only=true, clinical_validation=false, runtime_promoted=false.

## 2. Kế hoạch được thực hiện đúng

230 record/500 ảnh; split V1 giữ nguyên train160/validation35/test35. Các nhãn trong predictions khớp records input, các nhóm train/validation/evaluation không giao nhau ở từng lượt.

| Lượt | Train | Validation | Evaluation | Epoch được chọn | Epoch đã chạy |
|---|---:|---:|---:|---:|---:|
| fold1 | 124 | 32 | 39 | 13 | 21 |
| fold2 | 124 | 32 | 39 | 15 | 23 |
| fold3 | 124 | 32 | 39 | 11 | 19 |
| fold4 | 124 | 32 | 39 | 2 | 10 |
| fold5 | 124 | 32 | 39 | 27 | 35 |
| final | 160 | 35 | 35 | 9 | 17 |

Dừng sớm patience8 là một phần giao thức; tối đa40epoch không có nghĩa phải chạy đủ40 mới COMPLETE. Epoch chọn khớp lịch sử inner-validation. Năm outer-fold phủ đúng195 development records, mỗi record có đúng một dự đoán ngoài fold; test35 không tham gia CV.

Baseline CV là **V1_METHOD_REFIT_INNER_TRAIN_ONLY**. Baseline final là **FROZEN_V1** nguyên bản. Không gọi hai baseline này là cùng một artifact. Đã đối chiếu 210 score V1 final giữa gói mới và dữ liệu holdout V1 lưu trước đó, sai số dưới 1e-12.

Đã tái tính độc lập 1.176 trường chỉ số: số ca/nhãn, AUC, PR-AUC, confusion matrix, độ nhạy, đặc hiệu, balanced accuracy và accuracy, cho từng fold và tổng hợp, cả single-view/đa view. Đã tái tính thêm 36 khoảng bootstrap 95%, 500 resample/interval, seed42; khớp ở tolerance1e-12. Khoảng bootstrap theo record, có điều kiện trên các model đã fit; không bao gồm toàn bộ biến thiên khi train lại.

## 3. Đánh giá cross-validation trên195 development records

Các số dưới là AUC out-of-fold; ảnh của cùng record được gộp theo mean-logit của V2. V1 dùng phương pháp refit như trên.

| Nhãn | Dương/tổng | AUC V1 refit | AUC V2 | CI95% AUC V2 | Chênh lệch V2−V1 và CI95% |
|---|---:|---:|---:|---|---|
| Hypertension | 95/195 | 0,7343 | 0,6571 | [0,5853; 0,7329] | −0,0773 [−0,1640; +0,0113] |
| CAD | 41/195 | 0,5599 | 0,6620 | [0,5595; 0,7544] | +0,1022 [+0,0024; +0,2054] |
| Stroke history | 28/195 | 0,6065 | 0,6689 | [0,5882; 0,7513] | +0,0624 [−0,0655; +0,1751] |

Kết quả chỉ cho thấy CAD có tín hiệu cải thiện nhất quán hơn trong phép so sánh này. Hypertension giảm điểm OOF; chênh lệch stroke còn bất định. Không dùng một CI dương như chứng nhận lâm sàng hoặc kiểm định ngoài.

## 4. Đối chiếu35 hồ sơ test lịch sử

Test này đã được xem khi đánh giá V1, nên giữ tên HISTORICAL_COMPARISON. Đây không phải tập kiểm định ngoài mới.

### Đa view cùng record

| Nhãn | Dương/tổng | AUC V1 → V2 | CI95% AUC V2 | Độ nhạy V1 → V2 | Đặc hiệu V2 | Balanced accuracy V2 | Accuracy V2 |
|---|---:|---|---|---|---:|---:|---:|
| Hypertension | 15/35 | 0,8033 → 0,8200 | [0,6600; 0,9467] | 86,67% → 73,33% | 65,00% | 69,17% | 68,57% |
| CAD | 8/35 | 0,4444 → 0,6852 | [0,4189; 0,8981] | 12,50% → 62,50% | 77,78% | 70,14% | 74,29% |
| Stroke history | 5/35 | 0,4533 → 0,3600 | [0,1432; 0,6172] | 60,00% → 0,00% | 66,67% | 33,33% | 57,14% |

V2 confusion (TP/TN/FP/FN): hypertension11/13/7/4; CAD5/21/6/3; stroke0/20/10/5. Nhánh stroke bỏ sót cả5 record dương ở ngưỡng đã chọn, dù accuracy tổng thể là57,14%; không dùng accuracy riêng để khẳng định nhánh này tốt.

Paired delta AUC95%: hypertension +0,0167 [−0,1717; +0,2017]; CAD +0,2407 [+0,0602; +0,4237]; stroke −0,0933 [−0,2867; +0,0902]. CAD tốt hơn baseline yếu trong so sánh này nhưng CI của AUC tuyệt đối vẫn rất rộng và cắt0,5.

### Một ảnh đại diện

Ảnh đại diện là ảnh đầu theo thứ tự tên trong mỗi record, không là bằng chứng cho mọi góc/mắt hoặc ảnh tải ngẫu nhiên.

| Nhãn | AUC V1 → V2 | CI95% AUC V2 | Độ nhạy V2 | Đặc hiệu V2 | Balanced accuracy V2 |
|---|---|---|---:|---:|---:|
| Hypertension | 0,7867 → 0,7967 | [0,6233; 0,9251] | 80,00% | 45,00% | 62,50% |
| CAD | 0,4213 → 0,6667 | [0,3911; 0,8959] | 62,50% | 81,48% | 71,99% |
| Stroke history | 0,4533 → 0,3600 | [0,1200; 0,6133] | 20,00% | 63,33% | 41,67% |

Ngưỡng lấy từ validation, không thay theo test: [0,4235446; 0,4040532; 0,3987041]. Điểm số chưa hiệu chuẩn thành xác suất bệnh cá nhân. AUC0,82 không có nghĩa độ chính xác82% hoặc xác suất bệnh82%.

## 5. Chạy lại trên CPU local

Đã dùng strict state_dict và weights_only=True để nạp model, không thực thi source nhận trong ZIP. Không tải hoặc cài lại Torch/CUDA. Môi trường hiện có: Python3.14.8, PyTorch2.15.0+cpu, torchvision0.29.2+cpu, NumPy2.5.3, Pillow12.3.0.

- Chạy đủ35record/64ảnh test, pad384 đúng tiền xử lý, batch4, hai thread CPU.
- Tensor/đầu ra hữu hạn, model khớp kiến trúc ba đầu ra.
- 174 tensor backbone đóng băng và108 mục trạng thái BatchNorm giữ nguyên so với encoder được strict-load; layer4 có cập nhật thật.
- Sai lệch xác suất tối đa so với Kaggle: **6,854534149169922e-7**; cả210 quyết định nhãn×view ở ngưỡng cố định giống nhau.
- Thời gian nội bộ sau import:16,20giây cho toàn lượt gồm nạp/đối chiếu model và64ảnh; phần inference/tiền xử lý khoảng15,36giây. Không phải độ trễ p95 hoặc benchmark API AURA, không so trực tiếp với phép đo một ảnh/cold của V1.

Encoder ImageNet cũ thiếu BatchNorm num_batches_tracked trong file gốc; đã chuẩn hóa qua strict loader PyTorch trước khi so, không bỏ kiểm tra trạng thái.

## 6. Quyết định đề xuất

| Nhánh | Đề xuất sau đánh giá |
|---|---|
| Hypertension | Giữ V1 làm baseline/nhánh nghiên cứu tham chiếu. V2 AUC test nhỉnh hơn nhưng OOF giảm0,7343→0,6571 và độ nhạy/BA ở ngưỡng cố định giảm; chưa đủ lý do thay toàn bộ. |
| CAD | Giữ V2 là candidate nghiên cứu có tiến bộ. Không tự bật thành khuyến nghị bệnh: test chỉ8 dương, CI tuyệt đối cắt0,5 cả hai view. Có thể dùng kết quả để ưu tiên nghiên cứu bổ sung. |
| Stroke history | Giữ INSUFFICIENT_EVIDENCE; không dùng V2 phát nhận định bệnh. Test đa view không phát hiện ca dương nào, single-view chỉ1/5. Không đảo score/đổi ngưỡng từ test để làm đẹp số. |

Tham chiếu guard tối thiểu hậu kiểm của V1 (cận dưới AUC95% >0,5 và BA >0,5 ở cả hai view) chỉ hypertension đạt trên test lịch sử. Đây là guard nghiên cứu đã có, **không phải tiêu chuẩn nghiệm thu lâm sàng định trước**; vượt guard cũng không đủ chứng minh V2 hơn V1.

Không đổi registry/API/web, không xóa V1, không thay DR/RRWNet, không tự ghi FR-3/FR-5 toàn phạm vi đã hoàn tất. Có model chạy được giúp triển khai phần mềm nhận định, nhưng việc dự đoán bệnh hệ thống còn cần dữ liệu/đánh giá đủ cho đúng nhãn và quần thể.

## 7. Bằng chứng và giới hạn

Bằng chứng local trong .review-evidence/ret-amrita-v2-review-20261207/: archive-verification.json; analysis.json; CPU_REPLAY.json; INTERVAL_REPLAY.json và các helper kiểm lại. Dự đoán theo record giữ riêng, không đưa ảnh hoặc ID vào báo cáo công khai này.

Chưa có cohort ngoài, chưa hiệu chuẩn xác suất, chưa xác minh độc lập người bệnh giữa mọi RECORD ID hoặc loại hết ảnh gần trùng. Test chỉ35record; CI rộng, đặc biệt CAD/stroke. Chưa kiểm hiệu năng/thay thế/rollback model này trong API Docker toàn hệ thống và chưa có nghiệm thu lâm sàng.
