# W1 v0.2 — bản gốc của hai tệp đã phát triển về sau

Hai tệp trong thư mục này được lấy nguyên nội dung từ commit `e434dd344ae40651bf689b1a3e8233f2150f9402`, chuẩn hóa CRLF thành LF. Hash đã đối chiếu khớp bảng [BASELINE-W1-v0.2](../../BASELINE-W1-v0.2.md); bảng hash và nội dung tuần 1 không bị sửa.

- `analysis-openapi.yaml`: bản lịch sử trước các thay đổi nullable/metadata phục vụ hiện hành.
- `validate_analysis_contract.py`: mã validator nguyên bản, chỉ là artifact lịch sử để kiểm hash, không chạy thay validator hiện hành ở `scripts/`.

Các tệp khác trong bảng W1 vẫn khớp bản gốc ngay tại đường dẫn cũ. Validator hiện hành kiểm tất cả fixture Analysis/Profile theo đúng schema, các hợp đồng hiện hành và đầy đủ 31 hash lịch sử; không bỏ gate khi triển khai tiến hóa.
