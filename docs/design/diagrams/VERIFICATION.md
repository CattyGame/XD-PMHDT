# Kiểm tra bộ sơ đồ AURA — 06/12/2026

**Đối soát bổ sung 07/12/2026:** catalog hiện trỏ baseline `b37d390` trên nhánh `fix/project-completion-20261207`, đã hợp nhất CDS/camera và sửa phân trang/tìm tên. Đồng bộ ngày/baseline trong 72 HTML, thư viện và thuyết minh; sửa luồng 16 để có CDS và ràng buộc phiên bản khi bác sĩ xác nhận/chỉnh sửa. Hai hình thay đổi này được xuất bằng exporter upstream, kiểm bounding box và xem PNG đầy đủ. Catalog/source line/FR coverage được chạy lại. Các bằng chứng 72 hình bên dưới thuộc lần kiểm 06/12; không tuyên bố đã xem lại toàn bộ 72 ảnh ngày 07/12. Manifest được tái tính sau chuẩn hóa LF.

**Phạm vi:** 36 luồng, 36 Activity và 36 Sequence; baseline ứng dụng `3a0e195d6e38b87bf47bb4c3c67715236976ea98`. Không thay đổi source/runtime ứng dụng để vẽ sơ đồ.

| Phép kiểm | Kết quả |
|---|---|
| Danh mục và đường dẫn source/line | PASS; mọi reference tồn tại trong checkout |
| Truy vết yêu cầu chức năng | 39/39 FR có hình chi tiết hoặc giới hạn phủ một phần được ghi rõ; hình tổng quan không được dùng để lấp chỗ trống |
| Budget mỗi hình | PASS; Activity 9 node, tối đa 12 connector; Sequence tối đa 5 lifeline/12 message |
| Plugin `self_check.py` | 72/72 PASS; accessible SVG, title/desc, complete document, viewBox và text-fit |
| Plugin `verify_geometry.py` | 72/72 PASS; không có finding về route/overlap/mask |
| PlantUML 1.2026.10, Java local | 72/72 qua `-checkonly -failfast2 -charset UTF-8`; witness cố ý sai bị từ chối với exit 200 |
| SVG export | 72/72 qua `export_svg.py` upstream; nguồn là đúng HTML đã kiểm |
| Edge headless, render desktop | 72/72 PASS; toàn bộ text nằm trong canvas, không có bounding-box text chồng nhau |
| Mobile 390 px | 72/72 PASS; không overflow toàn trang, local scroller giữ canvas >=1280 px |
| Typography | Render receipt ghi nhận Geist, Geist Mono và Instrument Serif đã tải; không thay bằng font giả định khi nghiệm thu hình |
| Visual review | Đã xem các hình tiêu biểu ở kích thước đầy đủ và 12 contact sheet bao phủ 72 bản render cuối |
| Liên kết tài liệu | PASS với relative paths trong repository; tham chiếu source trong ZIP cần checkout đầy đủ |

## Đối chiếu nghiệp vụ

Đã đối chiếu độc lập ba nhóm source Identity/Profile, Analysis/AI và Billing/Notification. Các sai khác tìm được trong bản nháp đã sửa trước bản cuối, gồm:

- Provision PENDING không cho web vào session ready; lời mời không tự ACTIVE khi bootstrap.
- Activity gate đặt sau bước validate; Sequence gọi kiểm tra version/smoke trước khi rẽ nhánh theo kết quả.
- Review kiểm DOCTOR_REVIEW lại khi submit, giữ nguyên AI result và không tự thêm event `analysis.reviewed` không có trong repository.
- Worker commit có điều kiện authority/fence; retry durable rồi ACK trước delayed publication. Terminal event được phát bởi outbox publisher, không gán trực tiếp cho AI.
- Integrated AI được ghi là profile đã bật; plain Frangi là cấu hình khác. Thiếu AVR không bị vẽ thành LOW_QUALITY hay LOW risk.
- Sandbox HTTP/domain outcome được phân biệt với callback trực tiếp; reserve/capture/release/refund giữ đúng ledger semantics.
- Refund preflight internal có thể từ chối cả request trước mutation; CAPTURED refund không đổi reservation sang RELEASED.
- Chat REST writes và SignalR events được tách rõ; push click không mang quyền đọc dữ liệu.
- Không tạo giả luồng tự link clinic patient/account, tự retrain, export training masks, OCT inference hay public AI rollback API.

## Độ trung thực của bản vẽ

Đây là tài liệu được dựng theo catalog, không phải kết quả tự động reverse-engineer mọi dòng code. Tên ngắn trên hình được giải nghĩa đầy đủ trong bảng thông điệp; một số thao tác đã nhóm để hình đọc được. Actor nhóm được đặt tên rõ; một fragment `alt` thể hiện quyết định chính, các nhánh phụ được giữ trong thuyết minh. Activity HTML dùng responsibility labels; PlantUML có lane tương ứng.

Bằng chứng máy đọc, PNG và log kiểm nằm trong `.review-evidence/diagram-validation/` tại máy lập tài liệu; không commit cache trình duyệt, plugin upstream hoặc PlantUML JAR. `catalog.json` và các hình là nội dung bàn giao có thể tái dựng.

Chưa chạy lại E2E ứng dụng cho thay đổi tài liệu. Việc qua các phép kiểm trên không thay thế nghiệm thu production, máy sạch hoặc kiểm định lâm sàng; SRS/RTM và các gate được giữ nguyên trạng thái.
