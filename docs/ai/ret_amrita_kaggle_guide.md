# Chạy RET-Amrita V2 trên Kaggle

Chủ dự án đã chốt systemic V1 làm bản chính sau khi train và đối soát V2 ngày 07/12/2026. V2 giữ làm candidate nghiên cứu; hướng dẫn dưới đây mô tả lượt thử nghiệm, không phải chỉ dẫn đổi model đang phục vụ. Xem [tích hợp V1](systemic_v1_integration.md).

Kết quả nhận từ Kaggle và đối chiếu CPU được ghi trong [báo cáo RET-Amrita V2](RET_AMRITA_V2_REVIEW_20261207.md). Gợi ý CAD V2 bổ sung có [quy tắc và luồng bác sĩ riêng](CAD_V2_BAC_SI_20261208.md); không ghép trọng số V2 vào V1.

## Tệp cần dùng

Các tệp nằm trong `model-artifacts/ret-amrita-kaggle-v2/` của worktree này:

1. **`AURA_RET_AMRITA_V2_INPUT_20261207.zip`** — dữ liệu, encoder, baseline V1 và mã train.
2. **`AURA_RET_Amrita_V2.ipynb`** — notebook import lên Kaggle.
3. `.zip.sha256` và `PREPARATION_RECEIPT.json` — kiểm tra tính toàn vẹn trên máy; không cần upload thành Dataset.

ZIP input đã chứa toàn bộ nguồn cần thiết; không cần dataset APTOS, ODIR, RFMiD, model DR hoặc dữ liệu từ tài khoản cũ. Không đưa ZIP kết quả RRWNet/ResNet34 vào notebook này.

## Dữ liệu và cách train

| Nội dung | Quy mô |
|---|---:|
| Ảnh RET-Amrita đã kiểm hash/pixel | 500 |
| Hồ sơ RECORD ID | 230 |
| Train/validation/test V1 giữ nguyên | 160 / 35 / 35 |
| Dương tính hypertension / CAD / stroke toàn nguồn | 110 / 49 / 33 |

Ba nhãn giữ nguyên từ metadata nguồn, không tạo thêm bệnh nhân hoặc nhãn giả. RECORD ID chưa được xác minh là định danh người độc lập qua mọi lần khám. Các ảnh của một record giữ cùng tập. Nhiều ảnh giúp biểu diễn record, không được đếm thành nhiều ca bệnh.

ResNet34 ImageNet fine-tune layer4 và head ba đầu ra, ảnh giữ tỷ lệ/pad384, BatchNorm đóng băng, loss cân bằng theo số record mỗi nhãn. Một view ngẫu nhiên/record mỗi epoch. Tối đa40epoch và dừng sớm patience8; cùng seed42 và một cấu hình, không chọn seed đẹp nhất.

Notebook chạy sáu lượt:

- `fold1` đến `fold5`: outer CV trên195 development records. Mỗi fold dùng inner-validation riêng để chọn epoch/ngưỡng; outer-fold dùng để đánh giá. Baseline ở đây là phương pháp V1 refit trong từng inner-train, không phải V1 cố định đã nhìn một số outer records.
- `final`: train đúng160record, chọn epoch/ngưỡng trên35validation; đối chiếu với V1 nguyên byte trên35test cũ. Không lấy trọng số CV tiếp tục train bản cuối.

V1 dùng feature224 đã trích xuất và kiểm hash; V2 dùng384. Mỗi phương pháp được báo riêng single-view và đa view, cùng record IDs. Single-view dùng ảnh đầu theo tên; đa view V2 trung bình logits rồi sigmoid. Không gọi hiệu năng đa view là hiệu năng ảnh bất kỳ.

Test35 đã được xem trong V1 nên tên báo cáo là **HISTORICAL_COMPARISON**. CV/CI ở đây cũng không là kiểm định ngoài hoặc chứng nhận lâm sàng. Khoảng bootstrap theo record điều kiện trên các fold model đã fit, không bao gồm toàn bộ biến thiên khi train lại. Score chưa hiệu chuẩn thành xác suất bệnh cá nhân; stroke history không là nguy cơ biến cố tương lai.

## Thao tác lần đầu

1. Đăng nhập Kaggle. Tạo **Dataset Private**, upload ZIP input, chờ phiên bản Dataset xử lý thành công.
2. Tạo Notebook mới → **File → Import Notebook** → chọn `AURA_RET_Amrita_V2.ipynb`.
3. **Add Input** → gắn đúng Dataset input vừa tạo. Chỉ một bản input khớp hash được gắn.
4. **Session options → Accelerator → GPU T4 x2**. Notebook cũng chạy với một GPU. Giữ nguyên Torch/CUDA của Kaggle; Internet chỉ cần nếu thiếu scikit-learn/Pillow.
5. Giữ notebook **Private**, bấm **Save Version → Save & Run All**. Không cần chạy ô smoke trên Kaggle; mặc định chạy đầy đủ cả sáu lượt.
6. Mở version → **Logs**. Chỉ đóng trình duyệt/tắt máy sau khi lượt batch đã được Kaggle tiếp nhận (Running hoặc queue của version đã lưu); không nhầm với chạy tương tác trong Draft.

Các log quan trọng: `VERIFIED_INPUT`, `TRAIN_PROGRESS`, `EPOCH_SAVED`, `RESUMED`, `SKIP_VERIFIED_COMPLETE`, `PAUSED`, `EXPORTED`. Epoch log là AUC trung bình ba nhãn trên inner-validation, không phải độ chính xác test. Tốc độ/thời gian trên T4 chưa được đo local; không cam kết hoàn tất trong một phiên.

Nguồn vận hành: [Kaggle Notebooks](https://www.kaggle.com/docs/notebooks). Quota và giới hạn phiên phụ thuộc tài khoản/nền tảng; kiểm trực tiếp trước khi chạy.

## Đọc kết quả và tải về

Vào **Output của version đã lưu**, tải:

- `AURA_RET_AMRITA_V2_STATUS.json`.
- `AURA_RET_AMRITA_V2_RESULTS.zip` và `.sha256`.
- `AURA_RET_AMRITA_V2_RECOVERY.zip` và `.sha256` nếu còn cần tiếp tục hoặc lưu tiến độ.

| Trường trạng thái | Ý nghĩa |
|---|---|
| `training_status: COMPLETE` | Đủ năm fold, lượt cuối và báo cáo OOF/historical |
| `training_status: PARTIAL` | Chủ động tạm dừng do ngân sách phiên; cần resume |
| `training_status: FAILED` | Lỗi thiết lập/train/đánh giá; đọc `error` và Logs |
| `export_succeeded: true` | Hai ZIP đã xuất, không khẳng định train xong |
| `runtime_promoted: false` | Chưa thay model hệ thống |

Đọc `OOF_COMPARISON.json` cho kết quả CV; `final/comparison.json` cho đối chiếu35test cũ. Mỗi báo cáo có AUC, PR-AUC, độ nhạy/đặc hiệu, balanced accuracy, accuracy, confusion matrix, CI và paired delta AUC theo từng nhãn. Ngưỡng lấy từ inner-validation/validation, không từ tập đang báo cáo. Baseline CAD/stroke có raw score nghiên cứu dù chương trình V1 hiện chặn nhận định do bằng chứng yếu.

Model candidate cuối là **`final/model.pt`**, mô tả/hash trong `FINAL_CANDIDATE.json`; đây là trọng số epoch tốt nhất theo validation. `last.pt` chứa trạng thái tiếp tục train, không phải model tốt nhất. Source đi kèm trong `source/scripts/` và `source/app/`; có thể đọc/tái lập mà không cần đường dẫn Windows trong máy người chuẩn bị.

Không có cơ chế tự động nhận model mới vào web. Sau khi train, cần kiểm lại gói/hash, từng nhãn, khả năng suy luận CPU và tiêu chí bằng chứng trước khi quyết định dùng nhánh nào.

## Tiếp tục sau PARTIAL

Notebook chủ động dành thời gian xuất trước10,5giờ; không thể ép Kaggle chạy liên tục vượt giới hạn phiên. Checkpoint atomic sau từng epoch; epoch dở làm lại từ checkpoint đã xác minh gần nhất.

1. Lưu/tải recovery từ **Output của version**, không chỉ giữ log trên màn hình.
2. Tạo Dataset **Private** từ recovery mới nhất. Giữ input gốc gắn cùng notebook.
3. Gỡ recovery cũ khỏi Input, chỉ gắn một recovery mới nhất. Không trộn recovery RRWNet/ResNet34 hoặc RET V1.
4. Chạy lại bằng Save & Run All. Notebook kiểm hash, code/input signature, bỏ qua fold hoàn tất và tiếp tục epoch còn lại.

Nếu hash/signature không khớp, dừng để đối soát; không xóa assertion hoặc sửa nhãn/split để vượt kiểm tra. `RUN_CONFIG.json` mô tả môi trường lượt chạy hiện tại; không bảo đảm bit-identical nếu đổi phiên bản Torch/GPU. Kaggle hard-kill, hết quota hoặc lỗi nền tảng trước khi lưu Output vẫn có thể mất tiến độ của phiên chưa lưu.

## Nguồn và phạm vi

[RET-Amrita OPTHS_1000000049](https://ibdc.dbt.gov.in/ibia/study_details_print/OPTHS_1000000049/) là bản công khai500ảnh được dùng ở V1, có điều kiện nghiên cứu phi thương mại/học thuật. Giữ citation, không công khai lại ảnh hoặc notebook chứa dữ liệu. Gói này không bao gồm quyền với các phần dữ liệu chưa công bố. Không có thêm nhãn CAD/stroke từ nguồn khác trong lượt V2.

Kiểm thử local chỉ xác minh đóng gói, split, baseline parity và khả năng thực thi trên CPU. Kết quả cải thiện và khả năng chạy GPU thật chỉ có sau lượt Kaggle; không có số đo V2 được giả lập trong báo cáo.

## Xác minh bản bàn giao ngày 07/12/2026

- ZIP 645.539.369 byte, SHA-256 `8121fa5ff483e65fa87dc6fda74e8518353f059e363ef6bcc98e711d2ba7dbfe`; đã đọc và kiểm hash514tệp, không có đường ảnh Windows trong manifest portable.
- 210score baseline trên35test (ba nhãn, một ảnh/đa ảnh) khớp V1 đã lưu, sai số tuyệt đối0. Model V1 giữ nguyên SHA-256 `867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d`.
- Hồi quy AI: **362 passed, 5 skipped**, 8 cảnh báo deprecation Starlette. Sau chỉnh định dạng notebook4.4, kiểm compile notebook đạt. Không tính các kiểm thử bỏ qua là đã xác minh.
- CPU real-image execution check ở64px/một epoch đã kiểm forward/backward, head update, lớp đóng băng/BN stats và resume prediction khớp. Đây chỉ là kiểm thực thi; cấu hình notebook vẫn384px/40epoch và không dùng trọng số kiểm thử CPU.
- Evidence local: `.review-evidence/ret-amrita-kaggle-v2/CPU_SMOKE.json`, `PACKAGE_VERIFICATION.json`, `ai-regression.xml`. Không xác nhận GPU Kaggle hoặc cải thiện accuracy trước khi có kết quả chạy thật.
