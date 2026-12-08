# Nghiệm thu luồng nhiều ảnh, nhận định AI và đánh giá bác sĩ

Ngày kiểm tra: 08/12/2026. Nhánh: `feat/encounter-ai-review`.

## Phạm vi triển khai

1. Khi tải ảnh từ một hồ sơ bệnh nhân, web nhận 1–10 ảnh, cho chọn mắt từng ảnh. Bác sĩ chủ động xác nhận các ảnh thuộc cùng lượt khám. Server chỉ gom các ảnh đã tiếp nhận trong cùng inventory đã finalized, cùng bệnh nhân, chủ sở hữu và phòng khám. Không ghép các bệnh nhân khác nhau hoặc tự gom những lần tải khác nhau.
2. Màn hình và PDF hiển thị số đo theo từng ảnh/mắt, trạng thái xử lý/chất lượng, DR và bốn nhánh systemic. Gợi ý CAD V2 ở cùng phần bệnh mạch vành nhưng tách rõ với đầu ra V1. Không lấy trung bình hai mắt hoặc tạo thêm điểm nguy cơ. Số đo thiếu vẫn là `null` và hiển thị “Chưa đo được”.
3. Bác sĩ nhập tiền sử, thông tin khám và thông tin bổ sung, đối chiếu/xác nhận/chỉnh sửa nhận định, lưu rồi xem lại và xuất PDF. Nội dung bác sĩ có nhãn nguồn riêng; không ghi đè kết quả AI. Mỗi trường bối cảnh tối đa 2.000 ký tự, bỏ trống được.

## Tính toàn vẹn và phân quyền

- Snapshot nguồn giữ tên ảnh, mắt, SHA-256, ID/phiên bản kết quả, cấu hình và model. Server đọc lại nguồn khi lưu; nguồn sửa tay hoặc phiên bản cũ bị từ chối.
- Kiểm tra quyền trên từng ảnh nguồn ở lúc tạo nhóm, lưu đánh giá, xem đánh giá đã lưu, tạo và tải báo cáo. Mất quyền trên một ảnh khiến báo cáo nhóm bị chặn, kể cả PDF đã tạo trước đó.
- PDF kiểm tra chính các nguồn nằm trong snapshot bất biến của báo cáo; không dựa vào đánh giá mới hơn. Báo cáo con trong ZIP cũng được kiểm tra nguồn.
- Ảnh lỗi/không đạt chất lượng vẫn xuất hiện với kết quả thiếu. CAD nhóm không khả dụng cần bác sĩ ghi nhận “Chưa đánh giá”; không biến thành không có tín hiệu hoặc bệnh nguy cơ thấp.
- Khóa nguồn theo thứ tự ổn định cho cả luồng encounter và CAD cũ, tránh khóa chéo khi hai bác sĩ lưu đồng thời.

## Bằng chứng kiểm thử

- Backend toàn bộ tại commit tính năng `04c2000`: **546 passed, 46 skipped**. Các test DB integration bị skip do thiếu cấu hình DB test; không xem là đã chạy. Các commit sau chỉ sửa bố cục PDF, được kiểm tra bằng bộ 25 test liên quan và lượt Docker mới. Các tình huống phân quyền và lưu dữ liệu quan trọng còn được thử trực tiếp trên Docker dưới đây.
- Web: **72 passed / 7 files**; TypeScript và build production đạt.
- Hợp đồng CDS/OpenAPI đạt kiểm tra tự động.
- Sau sửa bố cục PDF: **25 passed**, gồm PDF, encounter và CAD review.
- Journey Docker thực tế: tải hai ảnh RET-Amrita 211 từ web, AI trả độc lập, bác sĩ lưu/chỉnh sửa và tải PDF; kiểm tra desktop/mobile và không tràn ngang. Hai ảnh live cùng mắt trái, khác góc chụp; không mô tả chúng là hai mắt. Fixture đơn vị bổ sung trường hợp mắt phải và ảnh không đạt.
- Ca PARTIAL gồm hai ảnh nghiên cứu và một PNG đen có nhãn synthetic: giữ nguồn không đạt, không bịa số đo; bác sĩ lưu từ web với CAD “Chưa đánh giá”, xuất PDF và tải lại được.
- Thu hồi quyền chỉ ảnh B: ảnh A còn quyền riêng; nguồn nhóm, xem nhóm và PDF nhóm bị chặn. Sau khi lưu đánh giá mới chỉ dùng A, A xem được nhưng PDF nhóm A+B cũ vẫn bị chặn. Đã khôi phục các phân công sau phép thử.
- Nguồn bị sửa/phiên bản cũ bị từ chối; hai yêu cầu lưu nhóm từ hai nhánh API không gây deadlock; các kết quả AI trước/sau đánh giá không đổi; inventory trộn bệnh nhân không được gom.
- Tất cả dữ liệu bác sĩ trong phép thử mang nhãn `SYNTHETIC SOFTWARE TEST`; đây là nghiệm thu phần mềm, không phải bác sĩ chứng nhận bệnh hoặc ground truth của model.

## Model và giới hạn

Giữ nguyên RRWNet đang phục vụ, ResNet34 A, systemic V1 và CAD V2 bổ sung với quy tắc khoảng 0,03. Không train, đổi trọng số hoặc ngưỡng trong thay đổi này. `riskAvailable=false`/nguy cơ lâm sàng chưa được đánh giá được giữ nguyên. V1 CAD và tiền sử đột quỵ vẫn `INSUFFICIENT_EVIDENCE`, không xuất score bị giữ lại.

Đây là cải thiện luồng đối chiếu và báo cáo; không làm tăng độ chính xác AI đã đo, không bảo đảm một ảnh có đủ mọi số đo hoặc mọi nhánh bệnh. Chất lượng ảnh và phạm vi bằng chứng vẫn có thể làm thiếu đầu ra.

## Triển khai và bàn giao

- Docker demo: **https://localhost:5320**. Source revision build: `84caaf73e17796c52c025a5b6fc3f37b8e3770e0` (tính năng `04c2000`; các commit tiếp theo chỉ sửa bố cục PDF). Đã chạy lại journey trên candidate của revision mới rồi smoke sau khi chuyển sang cổng demo chính.
- Giữ nguyên cấu hình môi trường, volumes, AI core và worker. Chỉ thay image Analysis API và web; các model được đối chiếu đúng SHA-256 khi đọc lại kết quả qua HTTPS.
- Kiểm tra sau triển khai: đủ 13 container chạy, các health check khai báo đều healthy, image thực tế khớp cấu hình; hai QR PDF đã giải mã và xác nhận đúng HTTPS localhost:5320.
- Ca đo đủ năm chỉ số `AVRDB__IM001192` vẫn còn nguyên (tortuosity 1,0866; AVR, CRAE, CRVE và mật độ đã có từ lượt trước). Không dùng ảnh RET211 để hứa đủ số đo AVR.
- Bản rollback và images cũ còn tại `%USERPROFILE%\.aura\ops\encounter-demo-20261208`; chạy `Rollback-AuraDemo.ps1` khi cần quay về bản demo ngay trước thay đổi. `Start-AuraDemo.ps1` mở lại bản mới. Không chạy hai script cùng lúc.
- **Chưa merge/push vào develop**. Các mã nguồn, schema và kiểm thử nằm trên nhánh nêu trên. Tài liệu nghiệm thu này được commit sau source revision build; image không cần build lại cho riêng tài liệu.
- PDF `AURA_LUOT_KHAM_NHIEU_ANH_BAC_SI.pdf`: 4 trang, 232413 byte; đã kiểm nội dung nguồn/bối cảnh và xem bản render từng trang. QR xuất từ cổng 5320.
- PDF `AURA_LUOT_KHAM_THIEU_ANH_CHAT_LUONG.pdf`: 4 trang, 233092 byte; đã kiểm nội dung nguồn/bối cảnh và xem bản render từng trang. QR xuất từ cổng 5320.
- Ca TEST RET211: analysis `423114b6-b54e-59f7-a4f9-48486a63f589`, review v11, 2 ảnh, nguồn READY.
- Ca TEST PARTIAL: analysis `a7e277c2-d6bd-5adf-9ec4-29caeadac20b`, review v1, 3 ảnh, nguồn PARTIAL.

Bằng chứng cục bộ ở `.review-evidence/encounter-demo/` trong checkout `sprint6-completion/XD-PMHDT`: `build.json`, `live-verification-04c2000.json`, `live-verification.json`, `final-smoke.json`, `deployment.json`, `pdf-check.json`, log kiểm thử và hai PDF trên. Các file `*.private.json` là fixture vận hành, không commit hoặc gửi kèm vì có thể chứa token/cấu hình riêng.
