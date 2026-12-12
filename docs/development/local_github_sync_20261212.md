# Đồng bộ tài liệu và bản sửa web ngày 12/12/2026

Nền tích hợp: `develop@610462a`. Bản sửa `c6cf7e7` đưa tiêu điểm và cuộn đến hồ sơ khi chọn Chi tiết trong danh bạ phòng khám; đã qua 11 kiểm thử ClinicPatientPage, kiểm tra TypeScript, build và đối chiếu web Docker thực tế.

## Nội dung đưa vào Git

- Bộ PTTK Chương 1–2, Word/PDF 112 trang, trang trình chiếu và nguồn 68 sơ đồ.
- Báo cáo M1, tài liệu vấn đáp, bộ học ba phần và các bản đối soát/handoffs local có ngày lập rõ ràng.
- Mục lục tài liệu chính và biên bản dọn 23.563 file dư trên hai thư mục dự án.
- Hướng dẫn demo chia sẻ dùng placeholder; bản có email/mật khẩu giữ riêng trong `.review-evidence/`.
- Bảo vệ các tên file `*.private.*` bằng Git ignore.

## Xử lý các checkout có thời điểm khác nhau

Checkout báo cáo trước lượt đồng bộ ở nhánh nghiên cứu systemic cũ. Tài liệu được commit riêng rồi tích hợp lên develop; giữ các cập nhật trên develop về systemic V1 đã phục vụ và gate Iowa đã chấp nhận phạm vi nghiên cứu.

Checkout `D:\XD-PMHDT` ở nhánh lịch sử `fix/m4-branch-graph-v1` có 90 thay đổi tracked: 27 file trùng develop hiện hành, 36 file đã có trong lịch sử develop và 27 file khác nội dung lịch sử. Các thay đổi đó thuộc baseline hợp đồng/AI/benchmark trước những lượt tích hợp gần đây; giữ nguyên local và lưu patch riêng, không ghi đè lên phiên bản hiện hành. Đồng bộ này không biến checkout lịch sử đó thành nguồn demo mới.

Không đưa mật khẩu, token, chứng chỉ/khóa riêng, `.env`, dataset, trọng số model hoặc toàn bộ thư mục evidence riêng tư lên GitHub. Các số đo và trạng thái ngày cũ trong tài liệu được giữ làm bằng chứng lịch sử, không tự chuyển toàn bộ gate nghiên cứu sang đạt.

Docker demo đã dùng web có bản sửa c6cf7e7 trước lượt đồng bộ GitHub. Lượt đồng bộ tài liệu không build lại hoặc thay các model đang phục vụ.
