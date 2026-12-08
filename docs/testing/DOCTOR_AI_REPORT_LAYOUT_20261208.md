# Màn hình bác sĩ và PDF nhận định AI

Ngày 08/12/2026. Nhánh `fix/doctor-ai-report-layout`, triển khai từ `develop@84c351d`.

## Cách trình bày trên web

Phần “AI ghi nhận gì trên ảnh?” xuất hiện trước thông tin kỹ thuật. DR, AVR, các nhận định V1 và gợi ý CAD V2 được thể hiện bằng trạng thái tiếng Việt. Mỗi trạng thái có chỉ dẫn đối chiếu ảnh hoặc thông tin khám.

- Gợi ý CAD V2 được đưa vào phần tóm tắt chính khi có dữ liệu đối chiếu. Khi bác sĩ thay đổi lựa chọn xét ảnh đơn hay các ảnh cùng lượt khám, tóm tắt cập nhật theo đúng kết quả đang xem.
- Tên ảnh gây kích hoạt được làm nổi và có nút xem ảnh nguồn trong biểu mẫu. Khối ảnh và khối kết quả nằm cạnh nhau ở màn hình rộng, chuyển thành một cột trên màn hình nhỏ.
- Biểu mẫu bác sĩ dùng toàn chiều rộng, có các mục đối chiếu DR, V1, CAD V2, kết luận và khuyến nghị. Phản hồi cải thiện mô hình nằm trong mục thu gọn.
- Điểm nghiên cứu, nguồn nhãn, hash và phiên bản nằm trong các mục mở rộng. Điểm DR dùng thang 0–1 để dễ phân biệt với xác suất bệnh cá nhân.
- Trạng thái thiếu bằng chứng và chưa đo được tiếp tục hiển thị rõ. Dữ liệu nguồn và nội dung bác sĩ đã lưu được giữ nguyên.

## Bố cục PDF

PDF một ca dùng tiếng Việt và có ba phần trên ba trang trong ca kiểm thử thông thường.

1. Trang đầu có bảng “AI ghi nhận gì?”, ảnh gây kích hoạt gợi ý CAD và kết luận cùng khuyến nghị của bác sĩ.
2. Trang tiếp theo chứa ảnh, số đo mạch, đánh giá từng nhận định và danh sách ảnh đối chiếu CAD.
3. Phụ lục chứa phiên bản, hash mô hình, snapshot, điểm nghiên cứu và giới hạn.

Ghi chú dài tiếp tục được phân trang tự động. Nội dung bác sĩ nhập được xuất nguyên văn, kể cả ghi chú kiểm thử bằng tiếng Anh đã có trong hồ sơ. PDF tổng hợp cũng dùng trạng thái tiếng Việt, bao gồm trường hợp lượt phân tích hoàn tất một phần.

## Kiểm tra

- TypeScript build đạt.
- 30 kiểm thử web đạt cho trạng thái DR, AVR thiếu, phần gợi ý bệnh hệ thống, biểu mẫu bác sĩ và khung ảnh.
- 18 kiểm thử PDF/CAD đạt, gồm ghi chú dài, 100 ca tổng hợp, lượt hoàn tất một phần, nguồn ảnh CAD và kích thước PDF.
- Kiểm thử HTTPS trên Docker dùng hồ sơ TEST có ảnh RET-Amrita gốc. Đã kiểm tra màn hình 1440 px và 390 px, thao tác xem ảnh nguồn, bản nháp nhận định và tải PDF.
- Đối chiếu API trước và sau xác nhận dữ liệu AI cùng đánh giá bác sĩ đã lưu không bị thay đổi bởi thao tác xem hoặc sửa bản nháp.
- Đã render và kiểm tra trực quan ba trang PDF xuất thật của ca 211. Phần nhận định đầu báo cáo dùng tiếng Việt và tên ảnh kích hoạt chính xác. Hash và mã kỹ thuật nằm ở phụ lục.

Phạm vi này là kiểm thử phần mềm trình bày kết quả. Giới hạn bằng chứng lâm sàng của các mô hình tiếp tục được thể hiện trong sản phẩm.

## Vận hành demo

Bộ demo dùng địa chỉ `https://localhost:5320`. Bản trình bày mới chỉ cần cập nhật image `analysis-api` và `aura-web`.

Cấu hình và image trước cập nhật được giữ trong `C:\Users\nguye\.aura\ops\doctor-report-layout-20261208`. `Start-AuraDemo.ps1` chọn bản mới, `Rollback-AuraDemo.ps1` chọn lại bản trước. Các model và volumes dữ liệu được giữ nguyên trong quá trình cập nhật.
