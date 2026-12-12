# AURA — Quy trình demo một lượt cho buổi báo cáo

Bản chia sẻ trên GitHub dùng placeholder email/mật khẩu. Điền bộ tài khoản TEST được cấp riêng trên máy demo; bản hướng dẫn có thông tin đăng nhập thật được giữ cục bộ.

Ngày chuẩn bị: **12/12/2026**. Thời lượng dự kiến: **15–20 phút**, tùy thời gian phân tích ảnh.

Luồng trình bày: **Phòng khám → gửi ảnh → AI trả kết quả → bác sĩ đối chiếu, xác nhận/chỉnh sửa → PDF → tài khoản cá nhân → quản trị → kiểm tra phân quyền**.

Một ca mới được gửi trong buổi demo; các bước sau dùng lại chính ca đó. Dùng hồ sơ **DEMO_GUI_ANH_01** đã tạo. Môi trường thanh toán là **TEST/Sandbox**.

## 1. Chuẩn bị trước khi bắt đầu

- [ ] Docker và bộ demo đang chạy; mở [AURA](https://localhost:5320), nhấn **Ctrl + F5** để tải bản web đã sửa nút Chi tiết.
- [ ] Chuẩn bị ảnh **AVRDB__IM001192.jpg** đã được chuẩn bị và cấp quyền sử dụng trên máy demo.
- [ ] Mở Notepad để ghi mã ca và URL kết quả sau khi gửi ảnh.
- [ ] Chuẩn bị thông tin đăng nhập được cấp riêng; chuyển sang cửa sổ web khi trình chiếu.
- [ ] Mỗi lần chuyển vai trò, bấm **Đăng xuất** trước khi đăng nhập tài khoản tiếp theo.

Ví dụ vị trí ảnh; thay bằng đường dẫn trên máy demo:

```text
C:\AURA-DEMO\AVRDB__IM001192.jpg
```

**Lời mở đầu:**

> “Em sẽ trình diễn một ca từ phòng khám tiếp nhận và gửi ảnh, AI phân tích, đến bác sĩ đối chiếu, lưu đánh giá và xuất báo cáo. Sau đó em giới thiệu các vai trò và kiểm tra quyền truy cập. Các dữ liệu sử dụng trong lượt thao tác này là dữ liệu TEST phục vụ báo cáo môn học.”

## 2. Năm tài khoản sử dụng trong buổi demo

Đăng nhập tại [https://localhost:5320/login](https://localhost:5320/login).

| Vai trò trình diễn | Email | Mật khẩu |
|---|---|---|
| Quản trị phòng khám | `<EMAIL_CLINIC_DEMO>` | `<MAT_KHAU_CLINIC_DEMO>` |
| Bác sĩ | `<EMAIL_DOCTOR_DEMO>` | `<MAT_KHAU_DOCTOR_DEMO>` |
| Bệnh nhân cá nhân | `<EMAIL_PATIENT_DEMO>` | `<MAT_KHAU_PATIENT_DEMO>` |
| Quản trị hệ thống — SYSTEM_ADMIN | `<EMAIL_SYSTEM_ADMIN_DEMO>` | `<MAT_KHAU_SYSTEM_ADMIN_DEMO>` |
| Người dùng ngoài phân công | `<EMAIL_OUTSIDER_DEMO>` | `<MAT_KHAU_OUTSIDER_DEMO>` |

**Lưu ý để tránh nhầm tài khoản:**

- Tài khoản phòng khám có tên hiển thị **Synthetic Rollout patient**, nhưng có quyền **CLINIC_ADMIN** trong phòng khám.
- Tài khoản bác sĩ hiển thị **Synthetic Rollout doctor**.
- Tài khoản bệnh nhân cá nhân có email chứa `-admin` và tên **Synthetic Rollout admin**, nhưng vai trò là **PATIENT**; không dùng tài khoản này để mở trang quản trị.
- Tài khoản SYSTEM_ADMIN hiển thị **AURA DEMO System Admin 12-12-2026**.
- Chỉ dùng bộ 5 tài khoản trên; lượt này không có bước chuyển sang bác sĩ B.

## 3. Bước 1 — Phòng khám mở hồ sơ, phân công và gửi ảnh

**Thời gian:** khoảng 3 phút.

**Tài khoản đăng nhập:** Quản trị phòng khám.

- Email: `<EMAIL_CLINIC_DEMO>`
- Mật khẩu: `<MAT_KHAU_CLINIC_DEMO>`

**Thao tác:**

1. Đăng nhập, mở [Danh bạ bệnh nhân](https://localhost:5320/clinics/patients).
2. Chọn phòng khám có tên **SYNTHETIC Rollout …60909b05**.
3. Tìm **DEMO_GUI_ANH_01**, bấm **Chi tiết**. Trang tự cuộn đến **Hồ Sơ Bệnh Án**.
4. Trong **Phân công bác sĩ**, chọn **Synthetic Rollout doctor**, bấm **Phân công bác sĩ**. Nếu bác sĩ này đã được phân công, giữ nguyên phân công đó.
5. Bấm **+ Chụp / Gửi ảnh phân tích** và chọn **AVRDB__IM001192.jpg**.
6. Kiểm tra bệnh nhân vẫn là **DEMO_GUI_ANH_01**. Ở mục mắt, chọn theo thông tin ảnh; nếu chưa biết thì chọn **Chưa xác định**.
7. Bấm **Gửi 1 ảnh phòng khám** một lần.

Nếu cần mở trực tiếp màn hình gửi ảnh cho hồ sơ đã tạo: [Gửi ảnh cho DEMO_GUI_ANH_01](https://localhost:5320/clinic-upload?clinicContextId=ea0df41d-4f72-47e7-b0b4-26577d3a60a4&patientId=fda7988b-d839-4b38-b988-67eecd4497df).

**Lời trình bày:**

> “Phòng khám tiếp nhận hồ sơ và phân công bác sĩ phụ trách. Ảnh được gắn với đúng bệnh nhân và phạm vi phòng khám, giúp quản lý việc xử lý và quyền xem kết quả.”

**Điểm cần cho thầy thấy:** tên bệnh nhân, bác sĩ phụ trách, ảnh xem trước và thông báo đã tiếp nhận lượt tải.

**Phương án nếu không tìm thấy hồ sơ đã chuẩn bị:** bấm **+ Đăng ký Bệnh nhân mới**, nhập tên TEST dễ nhớ, bấm **Lưu hồ sơ**, rồi phân công và gửi ảnh theo các bước trên. Ghi lại tên mới để tìm trong không gian bác sĩ. Liên kết trực tiếp ở trên chỉ dành cho DEMO_GUI_ANH_01 đã có sẵn.

## 4. Bước 2 — Theo dõi xử lý và giới thiệu kết quả AI

**Thời gian:** khoảng 2–3 phút, tùy ca. Giữ tài khoản phòng khám.

**Thao tác:**

1. Bấm **Theo dõi tiến trình phòng khám**.
2. Chờ trạng thái **Hoàn tất / COMPLETED**, rồi mở kết quả phân tích.
3. Sao chép **URL kết quả** vào Notepad. Ghi thêm mã ca và tên bệnh nhân.
4. Giới thiệu lần lượt các phần dưới đây theo nội dung đang hiển thị.

| Phần trên web | Nội dung giới thiệu |
|---|---|
| Ảnh gốc | Ảnh vừa được gửi cho ca này |
| Mask/lớp phủ mạch máu | Kết quả phân vùng phục vụ quan sát và đo mạch |
| Mật độ, độ ngoằn ngoèo, AVR, CRAE, CRVE | Những số đo mà luồng phân tích tính được; đọc đúng trạng thái của từng chỉ số |
| DR | Đầu ra sàng lọc võng mạc đái tháo đường của mô hình |
| Grad-CAM | Vùng ảnh để bác sĩ tham khảo khi đối chiếu đầu ra DR |
| Systemic V1 và gợi ý CAD V2, khi khả dụng | Đầu ra nghiên cứu và trạng thái bằng chứng của từng nhánh |
| **Kết luận bệnh theo kịch bản** | Phần có nhãn **Kết quả giả lập**, được lưu riêng với đầu ra AI thật |

**Lời trình bày:**

> “Sau khi tiếp nhận, công việc được xử lý qua hàng đợi và worker gọi các mô hình AI. Ảnh gốc, phân vùng, số đo, DR và các đầu ra V1/V2 là kết quả từ luồng phân tích thật khi khả dụng. Riêng khối kết luận bệnh theo kịch bản có nhãn Kết quả giả lập để minh họa quy trình bác sĩ xử lý.”

**Khi có mục chưa trả được kết quả:**

> “Hệ thống giữ nguyên trạng thái Chưa đo được hoặc Chưa đủ bằng chứng. Đây là giới hạn của phép đo hoặc bằng chứng mô hình ở ca này, và bác sĩ vẫn cần đối chiếu thông tin bổ sung.”

Không giới thiệu điểm mô hình là xác suất mắc bệnh đã được kiểm định. Không khẳng định ảnh mẫu sẽ có đầy đủ mọi số đo hoặc mọi kết luận bệnh.

**Chuyển bước:** đăng xuất tài khoản phòng khám.

## 5. Bước 3 — Bác sĩ xem bằng chứng, lưu đánh giá và chỉnh sửa kịch bản

**Thời gian:** khoảng 4–5 phút.

**Tài khoản đăng nhập:** Bác sĩ.

- Email: `<EMAIL_DOCTOR_DEMO>`
- Mật khẩu: `<MAT_KHAU_DOCTOR_DEMO>`

**Mở đúng ca:**

1. Mở [Không gian bác sĩ](https://localhost:5320/doctor/workspace?clinicContextId=ea0df41d-4f72-47e7-b0b4-26577d3a60a4).
2. Chọn đúng phòng khám nếu được yêu cầu.
3. Nhập **DEMO_GUI_ANH_01** tại ô **Tên bệnh nhân**, bấm **Tìm theo tên**. Nếu đã tạo tên khác ở bước 1, dùng tên đó.
4. Đối chiếu mã ca đã ghi, bấm **Mở chi tiết** của ca mới.
5. Mở ảnh gốc, mask và Grad-CAM để minh họa việc xem bằng chứng.

**Lưu đánh giá của bác sĩ:**

6. Kéo xuống **Kết luận của bác sĩ**.
7. Với lượt một ảnh này, có thể giữ việc xem riêng ảnh hiện tại. Chỉ xác nhận nhóm ảnh cùng lượt khám khi đã đối chiếu đúng nhóm ảnh.
8. Điền các mục sau:

| Mục | Cách thao tác trong hồ sơ TEST |
|---|---|
| Sàng lọc DR | Chọn **Đồng ý với nhận định DR của AI** khi mục này khả dụng |
| Đánh giá nhận định bệnh hệ thống | Chọn **Giữ nhận định AI** hoặc **Chưa đánh giá** cho **từng nhánh** đang hiển thị |
| Xử lý gợi ý CAD V2 | Chọn **Chưa đánh giá CAD** nếu chưa thực hiện đánh giá lâm sàng |
| Kết luận lâm sàng | Dùng nội dung TEST bên dưới |
| Khuyến nghị của bác sĩ | Dùng nội dung TEST bên dưới |

**Nội dung có thể sao chép — Kết luận lâm sàng:**

```text
Hồ sơ TEST phục vụ báo cáo môn học. Đã đối chiếu ảnh và đầu ra AI; chưa đưa ra kết luận lâm sàng.
```

**Nội dung có thể sao chép — Khuyến nghị của bác sĩ:**

```text
Cần đối chiếu tiền sử, thăm khám và thông tin bổ sung trước khi kết luận.
```

9. Bấm **Xác nhận và lưu đánh giá**.
10. Bấm **Làm mới chi tiết**, cho thầy quan sát dữ liệu vẫn được lưu.

Nếu chọn **Điều chỉnh nhận định DR** hoặc **Ghi nhận định riêng của bác sĩ** ở một nhánh systemic, cần điền nhận định riêng và **Lý do điều chỉnh**. Trong lượt TEST có thể chọn **Chưa xác định** khi thực sự thiếu bằng chứng; không tự khẳng định bệnh để hoàn tất biểu mẫu.

**Minh họa chỉnh sửa phần kết luận giả lập:**

11. Tìm khối **Bác sĩ xử lý kết luận giả lập**.
12. Ở **Quyết định**, chọn **Chỉnh sửa kịch bản**.
13. Sửa ô **Kết luận** bằng nội dung minh họa:

```text
Nội dung được bác sĩ chỉnh sửa để minh họa trong buổi demo phần mềm. Đây là kết luận giả lập theo kịch bản, không phải chẩn đoán lâm sàng.
```

14. Điền **Đề nghị đối chiếu**:

```text
Đề nghị đối chiếu ảnh gốc, thông tin hồ sơ và đánh giá trực tiếp của bác sĩ. Nội dung này chỉ phục vụ kịch bản demo.
```

15. Bấm **Lưu xử lý kết luận giả lập**. Quan sát trạng thái **Đã chỉnh sửa kết luận giả lập**; có thể bấm **Tải lại kết luận giả lập** để kiểm tra nội dung đã lưu.

**Lời trình bày:**

> “Bác sĩ xem bằng chứng, quyết định cách xử lý từng nhận định và lưu đánh giá riêng. Giữ nhận định AI là giữ đúng trạng thái đã hiển thị, kể cả chưa đủ bằng chứng; không đồng nghĩa xác nhận có bệnh. Phần kịch bản giả lập có thao tác chỉnh sửa và bản lưu riêng.”

**Điểm cần cho thầy thấy:** ca đúng phân công, ảnh và bằng chứng, trạng thái đã lưu đánh giá, nội dung kịch bản sau chỉnh sửa.

## 6. Bước 4 — Xuất PDF của chính ca vừa xử lý

**Thời gian:** khoảng 1–2 phút. Tiếp tục dùng tài khoản bác sĩ.

**Thao tác:**

1. Trong khối kết luận giả lập, bấm **Tải PDF có kết luận giả lập**.
2. Mở PDF đã tải, lần lượt chỉ ra:
   - Mã ca và thông tin hồ sơ.
   - Ảnh, bằng chứng và những số đo đã tính được.
   - Đầu ra AI và trạng thái bằng chứng.
   - Nội dung bác sĩ vừa lưu.
   - Kết luận kịch bản đã chỉnh sửa và nhãn **Kết quả giả lập**.
3. Nếu cần đối chiếu báo cáo thường, mở URL kết quả đã lưu và dùng nút **Tải PDF**.

**Lời trình bày:**

> “Báo cáo tổng hợp kết quả phân tích và nội dung bác sĩ đã lưu để người đọc đối chiếu. Phần kết luận giả lập vẫn được ghi nhãn rõ trong báo cáo.”

**Chuyển bước:** đăng xuất tài khoản bác sĩ.

## 7. Bước 5 — Bệnh nhân cá nhân, credit và giao dịch Sandbox

**Thời gian:** khoảng 2 phút.

**Tài khoản đăng nhập:** Bệnh nhân cá nhân.

- Email: `<EMAIL_PATIENT_DEMO>`
- Mật khẩu: `<MAT_KHAU_PATIENT_DEMO>`

**Thao tác:**

1. Mở [Hồ sơ cá nhân](https://localhost:5320/profile).
2. Mở [Các gói credit](https://localhost:5320/billing/packages).
3. Chọn chủ thanh toán là **tài khoản cá nhân**, chọn gói rồi bấm **Mua gói**.
4. Trên màn hình thanh toán TEST, bấm **Thanh toán thành công (Sandbox)**.
5. Quan sát số dư credit và mở [Lịch sử giao dịch](https://localhost:5320/billing/history).
6. Mở [Lịch sử phân tích](https://localhost:5320/analyses/history), [Thông báo](https://localhost:5320/notifications) và [Tư vấn](https://localhost:5320/consultations) để giới thiệu các chức năng cá nhân.

Không cần gửi thêm ảnh ở bước này. Lịch sử của tài khoản cá nhân có thể khác hồ sơ DEMO_GUI_ANH_01 do phòng khám quản lý; trình bày đúng dữ liệu đang hiển thị. Nếu không có cuộc hội thoại hay thông báo, chỉ giới thiệu màn hình, không nói đã kiểm thử gửi/nhận trực tiếp ở lượt này.

**Lời trình bày:**

> “Người dùng cá nhân quản lý hồ sơ, credit, lịch sử và trao đổi trong phạm vi tài khoản của mình. Giao dịch em đang minh họa là Sandbox, không phải giao dịch thu tiền thật.”

**Chuyển bước:** đăng xuất tài khoản bệnh nhân.

## 8. Bước 6 — Quản trị hệ thống

**Thời gian:** khoảng 1–2 phút.

**Tài khoản đăng nhập:** SYSTEM_ADMIN.

- Email: `<EMAIL_SYSTEM_ADMIN_DEMO>`
- Mật khẩu: `<MAT_KHAU_SYSTEM_ADMIN_DEMO>`

**Thao tác:**

1. Mở [Quản lý tài khoản](https://localhost:5320/admin/accounts), chỉ ra danh sách và các vai trò.
2. Mở [Quản lý phòng khám](https://localhost:5320/admin/clinics), tìm phòng khám có tên **SYNTHETIC Rollout …60909b05** và giới thiệu trạng thái.
3. Mở [Dashboard quản trị](https://localhost:5320/admin/dashboard), giới thiệu các thông tin đang hiển thị.

**Lời trình bày:**

> “Quản trị hệ thống quản lý tài khoản, vai trò và vòng đời phòng khám. Các thao tác quản trị được tách khỏi chức năng sử dụng của bệnh nhân và bác sĩ.”

**Chuyển bước:** đăng xuất tài khoản quản trị.

## 9. Bước 7 — Kiểm tra tài khoản ngoài phân công

**Thời gian:** khoảng 1 phút.

**Tài khoản đăng nhập:** Người dùng ngoài phân công.

- Email: `<EMAIL_OUTSIDER_DEMO>`
- Mật khẩu: `<MAT_KHAU_OUTSIDER_DEMO>`

**Thao tác:**

1. Dán **URL kết quả của ca mới** đã ghi ở bước 2.
2. Quan sát ứng dụng từ chối truy cập hoặc không tìm thấy ca trong phạm vi quyền.
3. Thử mở [Quản lý tài khoản](https://localhost:5320/admin/accounts) để minh họa việc chặn quyền quản trị.

**Lời trình bày:**

> “Cùng một đường dẫn ca chụp, tài khoản không có quyền sẽ không đọc được hồ sơ. Việc kiểm tra quyền được thực hiện ở máy chủ, ngoài việc giới hạn chức năng trên giao diện.”

**Lời kết thúc buổi demo:**

> “Em đã trình diễn một ca xuyên suốt: phòng khám gửi ảnh, AI phân tích, bác sĩ đối chiếu và lưu đánh giá, sau đó xuất báo cáo. Em cũng minh họa chức năng cá nhân, quản trị và bảo vệ hồ sơ theo quyền. Phần kết luận bệnh giả lập được phân biệt với đầu ra AI nghiên cứu; các giới hạn về phép đo và bằng chứng bệnh được giữ nguyên trong kết quả.”

## 10. Xử lý nhanh khi thao tác khác dự kiến

| Hiện tượng | Cách xử lý |
|---|---|
| Bấm Chi tiết nhưng chưa đến hồ sơ | Nhấn **Ctrl + F5**, tìm lại bệnh nhân rồi bấm **Chi tiết**; có thể dùng liên kết gửi ảnh trực tiếp ở bước 1 cho hồ sơ đã chuẩn bị |
| Bác sĩ chưa thấy ca mới | Kiểm tra phân công **Synthetic Rollout doctor** ở hồ sơ bệnh nhân, chọn đúng phòng khám và tìm lại theo tên/mã ca |
| Không lưu được đánh giá | Đọc thông báo trên biểu mẫu; kiểm tra đã xử lý từng nhánh systemic và mục **Xử lý gợi ý CAD V2**; điền kết luận, khuyến nghị và lý do nếu có điều chỉnh |
| Báo xung đột phiên bản | Bấm **Tải phiên bản mới nhất** hoặc tải lại chi tiết theo hướng dẫn trên màn hình, đối chiếu rồi lưu lại |
| Không gửi được do credit | Kiểm tra số dư đúng chủ thanh toán là phòng khám; ví cá nhân không phải ví phòng khám |
| Ca vẫn đang xử lý | Theo dõi trạng thái, tránh gửi lặp ảnh chỉ để thúc xử lý; có thể giới thiệu quản trị trong lúc chờ rồi quay lại |
| Có Chưa đo được / Chưa đủ bằng chứng | Trình bày đúng trạng thái; không thay số đo hay kết luận bằng giá trị tự đặt |
| PDF chưa có nội dung vừa nhập | Kiểm tra đã lưu thành công, làm mới chi tiết rồi tải lại đúng loại PDF; PDF có kịch bản dùng nút **Tải PDF có kết luận giả lập** |

## 11. Ca dự phòng

Nếu cần mở ngay một ca đã hoàn tất để minh họa phần xem kết quả, dùng tài khoản **phòng khám hoặc bác sĩ**:

[Mở ca dự phòng đã hoàn tất](https://localhost:5320/analyses/3504e644-4193-5509-9e82-05b576875380?clinicContextId=ea0df41d-4f72-47e7-b0b4-26577d3a60a4).

Ca dự phòng đã được đọc qua API với trạng thái COMPLETED và isMock=false trong lượt kiểm tra trước. Ca có thể đã có đánh giá; dùng để xem kết quả, không hứa có thể lưu đè đánh giá cũ. Khi chuyển sang ca dự phòng, nói rõ với thầy đây là ca có sẵn.

## 12. Phiếu ghi nhanh trong lúc demo

| Nội dung | Ghi lại |
|---|---|
| Tên bệnh nhân | DEMO_GUI_ANH_01 |
| Mã ca mới | … |
| URL kết quả mới | … |
| Bác sĩ phụ trách | Synthetic Rollout doctor |
| Đã lưu đánh giá bác sĩ | ☐ |
| Đã lưu chỉnh sửa kết luận giả lập | ☐ |
| Đã mở PDF đúng ca | ☐ |
| Đã kiểm tra tài khoản ngoài phân công bị chặn | ☐ |

---

Tài khoản lấy từ bộ 5 tài khoản đã kiểm tra đăng nhập ngày 12/12/2026. Tên nút được đối chiếu mã web develop@610462a và bản sửa mở hồ sơ c6cf7e7. Tài liệu là kịch bản thao tác cho người trình bày; không thay thế biên bản nghiệm thu toàn bộ thao tác giao diện.
