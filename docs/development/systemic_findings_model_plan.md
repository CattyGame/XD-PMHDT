# Kế hoạch tạo model nhận định gợi ý

**Goal:** Tạo artifact được huấn luyện thật và CLI nhận ảnh trả nhận định nghiên cứu cho bác sĩ.

**Architecture:** ResNet34 ImageNet đóng băng → embedding 512 → Logistic Regression L2 riêng theo nguồn/nhãn. Mỗi hồ sơ giữ cùng split, nhiều ảnh được gộp theo hồ sơ. Runtime DR và registry hiện hành không thay đổi.

**Spec:** [Thiết kế](../ai/systemic_findings_model_design.md).

## Tiến độ và phạm vi tệp

- [x] `scripts/prepare_systemic_findings.py`: đọc nguồn gốc, ghép ảnh/nhãn, cách ly lỗi, hash và manifest theo record; kiểm thử thiếu nhãn, ID bất đồng, đường dẫn nguy hiểm và chia tập.
- [x] `scripts/train_systemic_findings.py`: trích xuất đặc trưng có cache/resume, fit scaler/head train-only, chọn ngưỡng validation-only và báo holdout; kiểm thử chống leak, một lớp, NaN và parity hệ số xuất.
- [x] `app/systemic_findings.py`: hình học cố định, encoder và artifact kiểm SHA-256, suy luận score/nhận định không biến âm tính thành khỏe; kiểm thử bundle hỏng và scope/version.
- [x] Huấn luyện đủ dữ liệu hợp lệ, xuất artifact/report, chạy ảnh thật và ghi lại thời gian/RAM/giới hạn; không tạo số đánh giá thay thế.
- [x] `docs/ai/systemic_findings_model.md`: hướng dẫn lệnh, kết quả đo, giới hạn và vị trí gói bàn giao.

## Các lỗi phải chặn

1. Record trùng hai split hoặc ảnh trùng qua tập: fail/cách ly trước train.
2. N/A/thiếu nhãn: không tính là No.
3. CSV/XLSX và tên tệp hoa/thường không khớp: dùng tên thực tế, không đoán ID.
4. Gián đoạn trích xuất: resume chỉ khi manifest/encoder/geometry cùng hash; không bỏ qua lỗi ảnh.
5. Model/embedding không hữu hạn hoặc SHA khác: không tạo nhận định.

## Nhật ký

- Đã tạo nhánh `feat/m4-systemic-findings-model`, giữ nguyên thay đổi tài liệu trước đó.
- Ruling: dùng Python PyTorch và scikit-learn đã có trong hai môi trường nghiên cứu riêng, trao đổi embedding NumPy; không cài lại phụ thuộc hoặc dừng Docker khi máy ít RAM.
- Đã tải archive RET-Amrita công khai theo liên kết Data của IBIA: 529.770.037 byte, SHA-256 `42846e70117eccad75d2eed9a61ff6329b2b253dad9246346a2f66206670e8cb`.
- Review độc lập phát hiện chuỗi ảnh trùng qua nhiều hồ sơ; đã thay bằng connected components và regression test đỏ → xanh. Quarantine giữ nguyên 4.993 hồ sơ ODIR hiện tại vì nguồn này chỉ có một cặp trùng trực tiếp.
- Đã pin hash metadata RET-Amrita; nếu archive ảnh chứa bảng nhãn, phải so sánh nội dung với bản đính kèm. Report ghi rõ phép đo một ảnh lấy mắt trái ODIR/ảnh đầu theo tên RET, không suy ra hiệu năng mọi mắt.
- Đã tải/đọc đủ archive RET: 500 ảnh, 230 record, không có workbook nhãn trong TAR; dùng ZIP metadata đã pin. Đã ghép toàn bộ ảnh/nhãn và kiểm tra không trùng pixel giữa hai nguồn.
- Đã fit thật 4 head: nhánh H có tín hiệu sơ bộ; CAD và stroke-history không vượt mức ngẫu nhiên trên holdout. Bổ sung guard sau đánh giá để hai nhánh đó trả chưa đủ bằng chứng; không thay trọng số/ngưỡng theo test, không xóa số đo chưa đạt.
- 16 kiểm thử mới qua; chạy ảnh thật qua module trong gói khớp cache đúng, scope lâm sàng false, hai head chưa đạt giữ null. Toàn pipeline web/serving chưa thay đổi và không nghiệm thu lại trong công việc tạo model này.
- Hồi quy toàn bộ `src/ai-core/tests`: 350 passed, 5 skipped, 8 cảnh báo deprecation Starlette trong 120,23 giây. Dùng thư mục thư viện kiểm thử riêng; không thay môi trường phục vụ. Đã đối chiếu CLI và module cho kết quả giống nhau trên ảnh thật, kiểm tra manifest/SHA-256/CRC của ZIP bàn giao.
