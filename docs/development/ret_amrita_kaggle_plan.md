# Kế hoạch chuẩn bị RET-Amrita Kaggle V2

**Goal:** Bàn giao ZIP dữ liệu và notebook chạy trọn lượt ba nhánh, đối chiếu V1 và tự xuất/resume.
**Architecture:** Reuse metrics/threshold/linear fit và encoder V1; thêm một trainer CNN, một builder gói/notebook và tests. Dữ liệu/trọng số/evidence nằm ngoài Git.
**Tech Stack:** Python, PyTorch/torchvision có sẵn Kaggle, NumPy, Pillow, scikit-learn; ZIP/JSON chuẩn.
**Spec:** [Thiết kế](../ai/ret_amrita_kaggle_design.md).

## Công việc

- [x] Tests trước: folds không chạm test/không leak record; baseline CV refit; weighted loss missing; chọn epoch/ngưỡng; ZIP traversal; resume sai hash; export status; notebook compile.
- [x] `src/ai-core/scripts/train_ret_amrita_kaggle.py`: grouped records, nested splits, train/eval, V1 comparisons, checkpoint và export/recovery.
- [x] `src/ai-core/scripts/package_ret_amrita_kaggle.py`: kiểm nguồn/cache/model hash, đóng gói 500 ảnh/manifest/protocol/source và sinh notebook một nút chạy.
- [x] Build gói thật; verify tất cả ảnh/model/cache/baseline; CPU forward/backward/checkpoint/evaluation có giới hạn và tests hồi quy AI.
- [x] Hướng dẫn tải/upload/Save & Run All/read status/resume; commit nguồn, giữ V1 nguyên byte.

## Review focus

Không dùng outer/test để chọn epoch/ngưỡng; split/threshold baseline cùng fold; record nhiều view không overweight; test từng nhãn có một lớp; checkpoint khác code không resume; archive không thoát root; export lỗi không ghi COMPLETE; notebook không yêu cầu module chỉ có trên máy local.

## Nhật ký

- User đã chọn triển khai đầy đủ trên nguồn RET hiện có và giữ V1; thực hiện trong worktree feature hiện tại, không merge/push.
- Cấu hình và cách so sánh cố định trước V2; kiểm GPU/hiệu năng thật thực hiện sau khi người dùng chạy trên Kaggle.
- Review độc lập: sửa thiếu dependencies trong source xuất và nhãn None trong tổng hợp OOF bằng tests đỏ → xanh. CPU real-image check phát hiện nhãn đầy đủ bị tạo tensor int64; đã thêm regression đỏ và sửa float32 tại Dataset.
- CPU real-image check (64px, một epoch, chỉ kiểm thực thi): backward hữu hạn, head đổi, conv đóng băng/BN stats giữ nguyên; resume không train lại và prediction khớp tuyệt đối. Không phải candidate hoặc phép đo accuracy V2.
- Toàn bộ AI suite: 362 passed, 5 skipped, 8 cảnh báo deprecation Starlette trong 138,58 giây. Notebook chuyển nbformat4.4 để không yêu cầu cell ID; kiểm compile lại khi đóng gói cuối.
- Deferred minor: bootstrap OOF theo record không gồm training variability; RUN_CONFIG phản ánh môi trường lượt resume hiện tại, không giữ lịch sử mọi môi trường. Cả hai giới hạn được ghi trong hướng dẫn, không tuyên bố exact cross-version reproducibility.
- Gói cuối: 514 tệp được hash, 500 ảnh/230 hồ sơ; ZIP 645.539.369 byte, SHA-256 `8121fa5ff483e65fa87dc6fda74e8518353f059e363ef6bcc98e711d2ba7dbfe`. Đã đọc/kiểm hash toàn ZIP, compile ô notebook và đối chiếu210score baseline với sai số0; source trong ZIP khớp source đã kiểm. Chưa chạy GPU Kaggle.
