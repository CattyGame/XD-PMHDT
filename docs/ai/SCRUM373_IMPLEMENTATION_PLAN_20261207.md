# SCRUM-373 — kế hoạch nối gate và kiểm ca sai số lớn

Phạm vi đã được chủ dự án chấp nhận: nghiên cứu trên đúng lượt Iowa40 ngày 07/12/2026, 35/40 ca đo được; giữ 5 ca unavailable, outlier image26 và mọi giới hạn. Quyết định được đưa ra sau khi xem kết quả, không gọi là tiêu chí coverage đã đăng ký trước hoặc chứng nhận lâm sàng.

1. Thêm verifier nhận receipt Iowa có pin SHA, đối chiếu số ca/coverage/comparator/model/source, kiểm chéo private report/reference/ảnh khi operator cung cấp dữ liệu. CI xác minh receipt đã lưu, không giả đã chạy lại dữ liệu ngoài.
2. Tạo registry hiện hành v1.2 và nối verifier/release manifest/repro pack; bảo toàn registry v1.1, S7/S8 và số liệu lịch sử. Chỉ cho phép đúng metadata nghiên cứu đã kiểm vào pack, tiếp tục chặn ảnh/reference/weights/credentials.
3. Kiểm image26 từ xác suất A/V, sáu thân và caliper; xuất ảnh chẩn đoán bằng dữ liệu máy, kiểm số học CRAE/CRVE và tọa độ. Không sửa tay, clip, đảo nhãn theo GT hoặc loại ca để làm đẹp chỉ số.
4. Viết regression trước implementation, chạy targeted/full AI và release checks cần thiết; chốt tài liệu nghiệm thu và bằng chứng copy-paste cho SCRUM-373. Không đổi model hoặc tự merge/deploy.

Jira đọc mới ngày 07/12: SCRUM-373 đã ở Done, nhưng description còn số liệu V8 và yêu cầu giữ In Review phần khoa học. Lượt này sẽ đối chiếu và chuẩn bị nội dung bằng chứng mới; không tuyên bố đã đổi trạng thái Jira.
