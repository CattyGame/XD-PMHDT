# Model nhận định gợi ý bệnh hệ thống — thiết kế

Ngày 07/12/2026. Phạm vi theo yêu cầu: AI cung cấp tín hiệu nghiên cứu để bác sĩ xác nhận hoặc chỉnh sửa; bác sĩ quyết định. Không sinh mức nguy cơ tương lai hay thay model DR đang phục vụ.

## Cách triển khai

Dùng ResNet34 ImageNet có sẵn làm bộ trích xuất đặc trưng đóng băng, ảnh giữ tỷ lệ và pad 224. Huấn luyện Logistic Regression L2 trên đặc trưng 512 chiều; chuẩn hóa chỉ bằng tập train. Cách này giảm thời gian và số tham số phải học. Fine-tune toàn CNN được để lại cho lượt cải thiện có bằng chứng.

Các nhãn được học riêng theo nguồn: ODIR H ở cấp bệnh nhân; RET-Amrita gồm chẩn đoán tăng huyết áp, bệnh mạch vành và tiền sử đột quỵ ở cấp hồ sơ. Không gộp ODIR H với nhãn lâm sàng RET-Amrita thành một ground truth. Không dùng từ khóa chẩn đoán, tuổi, giới, ID hoặc tên ảnh làm đặc trưng dự đoán.

Mỗi hồ sơ dùng trung bình embedding của các ảnh hợp lệ. Khi suy luận một ảnh, phải ghi rõ thiếu các góc/mắt còn lại; không coi hiệu năng trên bộ nhiều ảnh là hiệu năng một ảnh. Đánh giá một ảnh đại diện riêng để có bằng chứng cho luồng upload đơn.

## Dữ liệu và đánh giá

- ZIP ODIR giữ nguyên; loại cả ca bất đồng nhãn Anh/Trung và các view sai được tác giả xác định. Dùng train gốc để tách train/validation seed 42; giữ hai tập test gốc làm holdout.
- Phát hiện trùng byte/RGB, gom theo hồ sơ và loại giao thoa giữa split. RET-Amrita chia theo RECORD ID, giữ nguyên nhóm ảnh; không tuyên bố các record chắc chắn là bệnh nhân độc lập nếu thiếu mapping bệnh nhân.
- RET-Amrita chia 70/15/15, phân tầng nhãn stroke để giữ ca hiếm; không sử dụng test để chọn trọng số, cấu hình hoặc ngưỡng.
- Logistic Regression dùng C=0.01, class_weight=balanced, seed=42. Ngưỡng tối ưu Youden trên validation; báo ROC-AUC, PR-AUC, confusion matrix, độ nhạy/đặc hiệu và số ca theo từng split. Score chưa hiệu chuẩn, không là xác suất mắc bệnh cá nhân.
- Thiếu nhãn không chuyển thành âm tính. Từ chối nguồn không khớp hash, ảnh không đọc được, embedding/tensor không hữu hạn hoặc split trùng.

## Bàn giao

Gói encoder + hệ số phân loại JSON + model card + báo cáo đánh giá + manifest SHA-256; có chương trình suy luận trên ảnh thật. Artifact và dữ liệu nằm ngoài Git. Không tự cập nhật serving registry, không tự merge/push, không chỉnh quyết định bác sĩ. Mọi đầu ra có model version, nhãn đích, nguồn, ngưỡng, cảnh báo nghiên cứu và yêu cầu bác sĩ xem xét. Module `app/systemic_findings.py` độc lập với khởi tạo các dịch vụ API để công cụ train không cần nạp toàn bộ dependencies của serving.

## Giới hạn

RET-Amrita nhỏ (230 hồ sơ; 33 tiền sử stroke theo metadata đã đọc), thiếu thời điểm biến cố/follow-up. Chỉ thử nghiệm tương quan với nhãn bệnh đã ghi nhận; không xác nhận chẩn đoán hay nguy cơ tương lai. Bác sĩ xem xét không thay thế việc đo hiệu năng model. Tệp ảnh và bảng nhãn phải được ghép, kiểm tra trước khi train.
