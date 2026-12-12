# AURA — Biên bản dọn file dự án ngày 12/12/2026

Đã xóa **23,563 file dư**, tổng dung lượng file **17.809 GiB**. Thời điểm kiểm tra: 2026-12-12T14:36:36+07:00.

Phạm vi dọn: checkout báo cáo `C:\Users\nguye\.codex\worktrees\sprint6-completion\XD-PMHDT` và thư mục dự án `D:\XD-PMHDT`. Các worktree đã được kiểm kê; nhánh, lịch sử Git và thay đổi mã nguồn đang làm được giữ nguyên.

## Dung lượng đã xóa theo ổ

| Ổ | Số file | Dung lượng file |
|---|---:|---:|
| C: | 20,238 | 11.255 GiB |
| D: | 3,325 | 6.554 GiB |

Số trên là tổng kích thước file đã xóa. Dung lượng trống thực tế có thể dao động do Docker, cache và tác vụ hệ thống đang chạy.

## Các nhóm đã dọn

| Nhóm | Số file | Dung lượng |
|---|---:|---:|
| Bản publish và thư viện fixture cũ | 11,692 | 6.031 GiB |
| Gói build/candidate và archive mã nguồn cũ | 30 | 7.794 GiB |
| Bản sao mã nguồn phục vụ kiểm thử cũ | 6,586 | 1.612 GiB |
| Bản sao dependency của fixture | 4,906 | 0.022 GiB |
| Model staging trùng SHA-256 với bản được giữ | 5 | 0.926 GiB |
| Bộ PTTK ngày 09/12 đã được thay thế | 220 | 0.073 GiB |
| Bản xuất PTTK ngày 10/12 đã được thay thế | 4 | 0.029 GiB |
| Bản xuất 4 chương đã được thay bằng Chương 1–2 | 2 | 0.016 GiB |
| Cache biên dịch và kiểm thử có thể tạo lại | 52 | 0.004 GiB |
| File scratch rỗng/cache hệ điều hành | 1 | 0.000 GiB |
| Bản giải nén tham khảo dự án tiệc cưới | 57 | 0.012 GiB |
| Docker image export của fixture cũ | 8 | 1.290 GiB |

## Bộ tài liệu chính được giữ

- [Mục lục tài liệu chính](TAI_LIEU_CHINH.md).
- [Word PTTK Chương 1–2](docs/design/pttk_bao_cao_20261212/AURA_PTTK_Chuong_1_2.docx) và [PDF 112 trang](docs/design/pttk_bao_cao_20261212/AURA_PTTK_Chuong_1_2.pdf).
- [Trang trình chiếu sơ đồ](docs/design/pttk_bao_cao_20261212/AURA_Trinh_chieu_Use_Case.html).
- Nguồn 68 sơ đồ và mẫu Word được gom dưới `docs/design/pttk_bao_cao_20261212/nguon/pttk_base/`; bộ dựng được cập nhật sang vị trí này.
- Hướng dẫn demo riêng tư gồm 5 tài khoản, mật khẩu, ảnh mẫu và lời trình bày; tài liệu học ba phần và báo cáo M1.
- SRS/RTM, ADR, hợp đồng API, migration, bằng chứng nghiệm thu có tham chiếu, metadata và giấy phép dữ liệu.
- Các model gốc, model phục vụ demo, dữ liệu gốc và backup mã hóa. Chỉ những model trong staging có bản trùng SHA-256 được giữ ở vị trí khác mới được xóa.

## Kiểm tra sau dọn

- **1,847 file mã nguồn** giữ nguyên SHA-256; các nhánh Git giữ nguyên HEAD.
- Word/PDF/trang trình chiếu chính, tài khoản và kịch bản demo giữ nguyên SHA-256.
- PTTK còn đúng **112 trang PDF, 41 bảng và 68 hình**; nguồn đủ 68 sơ đồ PNG/SVG/HTML.
- **13 container demo** giữ nguyên ID/image và vẫn chạy; các healthcheck hiện có đều healthy.
- HTTPS xác minh chứng chỉ thành công; trang chủ, đăng nhập và danh bạ bệnh nhân trả HTTP 200.
- Không có bước xóa Docker volume, đổi model, sửa số dư hoặc xóa hồ sơ bệnh nhân trong lượt dọn này.
- Kiểm tra sau dọn xác minh mã nguồn, tài liệu và trạng thái phục vụ; không phải chạy lại toàn bộ quy trình nghiệp vụ mới.

## File bị bỏ qua

Có **0 file** bị bỏ qua do khóa file hoặc thay đổi sau kiểm kê.

Danh sách chi tiết, hash và receipt nằm trong `.review-evidence/cleanup-20261212/`; thư mục này được Git ignore.

Dọn theo danh sách file cụ thể, kiểm tra đường dẫn nằm trong hai thư mục dự án; giữ mọi đường dẫn bind mount Docker và bỏ qua junction.
