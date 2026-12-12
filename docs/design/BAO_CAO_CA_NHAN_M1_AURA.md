# Phần báo cáo cá nhân M1 – Nguyễn Trương Hậu

**Vai trò trong AURA:** phụ trách kiến trúc, nền tảng và vận hành (Lead Architect / Platform / DevOps). M1 thiết kế cách các dịch vụ phối hợp, cung cấp môi trường để nhóm chạy chung và kiểm tra hệ thống khi có lỗi. Từ Sprint 4–5, M1 còn nhận luồng camera NiFi, thanh toán Sandbox, credit phòng khám và thông báo đẩy phía backend theo phân công điều chỉnh.

## 1. Công việc theo tám sprint

Ma trận dự án ghi 40 đầu việc mang nhãn M1. Cột cuối nêu phần có thể trình bày từ mã nguồn hoặc biên bản. Trạng thái nghiệm thu phụ thuộc từng phiên bản được kiểm.

| Sprint | Đầu việc | Phần M1 có thể trình bày |
|---|---|---|
| 1 | 45–48, 259, 260, 276, 277, 279 | Chốt ranh giới dịch vụ và ghi quyết định kiến trúc (ADR). Dựng Docker Compose có Redis, mẫu dịch vụ .NET và Gateway. Thiết lập Jira/Confluence, GitHub, quy tắc merge và CI cho .NET, Python, React. |
| 2 | 299–301 | Cấu hình Gateway cho API nghiệp vụ, kho ảnh riêng tư và quyền dịch vụ. Kiểm chứng đăng nhập Firebase qua Gateway, khởi tạo hồ sơ Identity → Profile, migration PostgreSQL và liên kết đọc ảnh hết hạn. |
| 3 | 317–322 | Dựng RabbitMQ và môi trường tích hợp, phân quyền tiến trình gửi/nhận, kiểm nhánh hết lượt thử lại và ghi biên nhận an toàn. Điều phối demo ảnh camera qua NiFi tới web. M2 phụ trách Outbox Publisher và Analysis Worker. |
| 4 | 338–341 | Dựng Prometheus, Grafana và cảnh báo, cấu hình Redis và cách tăng số worker. Thực hiện sao lưu/phục hồi, kiểm tải theo lô, diễn tập broker gián đoạn và viết sổ tay vận hành. |
| 5 | 362–366 | Đặt hạn mức tài nguyên worker, hoàn thiện chống trùng và cách ly ảnh lỗi trong NiFi. Triển khai FCM backend, gói dịch vụ cho phòng khám, đối soát và hoàn credit có kiểm soát. |
| 6 | 380–383 | Hoàn thiện nhật ký kiểm toán dùng chung, lọc thông tin nhạy cảm, ràng buộc camera với phòng khám, kiểm TLS. Bổ sung quản trị gói và phiên bản giá, lịch sử sử dụng credit và mẫu thông báo an toàn. |
| 7 | 398–401 | Xác minh TLS, mã hóa ổ lưu trữ và quét bảo mật. Phục hồi DB cùng kho ảnh trong môi trường riêng, đo thời gian phục hồi, thử một/bốn worker với lô 100 ảnh và đối soát sau sự cố. |
| 8 | 416, 417, 422, 427, 428 | Đóng gói bản bàn giao, ghi phiên bản mã nguồn/image/model, thử quay về bản trước, cập nhật SAD và hướng dẫn cài đặt. Diễn tập Sandbox, Chat, FCM và kiểm tra kết quả/PDF trên máy local. Bàn giao độc lập trên máy sạch vẫn cần người nhận thực hiện. |

[Ma trận công việc Sprint 1–8](https://github.com/CattyGame/XD-PMHDT/blob/610462a/docs/testing/project-wide-audit-20261205/TASK_MATRIX.md) · [Phân công sau điều chỉnh nhân sự](https://github.com/CattyGame/XD-PMHDT/blob/610462a/docs/development/sprint4_5_integrated_task_breakdown.md) · [Quyết định kiến trúc và ranh giới từng thành viên](https://github.com/CattyGame/XD-PMHDT/blob/610462a/docs/adr/ADR-005-shared-design-decisions-d1-d6.md)

## 2. Công nghệ M1 sử dụng và vai trò thực tế

| Công nghệ | Là gì và M1 dùng vào đâu? | Ví dụ để nói với giảng viên |
|---|---|---|
| Docker, Docker Compose | Đóng gói và khởi động nhiều dịch vụ cùng mạng, volume và cấu hình. M1 dùng để dựng môi trường demo, môi trường kiểm thử riêng và thử rollback. | “Em có thể thử khôi phục dữ liệu vào một bộ Docker riêng trong khi vẫn giữ dữ liệu demo.” |
| C#, ASP.NET Core, YARP | ASP.NET Core dùng viết dịch vụ HTTP. YARP chuyển yêu cầu từ Gateway đến đúng API. M1 làm nền tảng Gateway và phần backend Billing/Notification theo phân công. | “Khi người dùng mua gói, Gateway chuyển yêu cầu đến Billing. Billing mới xử lý đơn và credit.” |
| PostgreSQL, Blob Storage/Azurite | PostgreSQL giữ dữ liệu có cấu trúc, gồm đơn, sổ credit và thông tin công việc. Blob giữ nội dung ảnh/tệp riêng tư. Azurite cung cấp Blob trong môi trường local. | “Cần sao lưu cả hai nơi. Khôi phục mỗi DB có thể còn hồ sơ nhưng thiếu tệp ảnh.” |
| Apache NiFi, Groovy, SHA-256 | NiFi điều phối nhận ảnh camera. Script Groovy gửi ảnh và metadata tới API, kiểm biên nhận. Mã băm giúp kiểm nội dung, kết hợp định danh yêu cầu để xử lý gửi lại. | “Camera mất mạng có thể thử lại có giới hạn. Ảnh lỗi được đưa sang nhánh cách ly để kiểm tra.” |
| RabbitMQ, Redis | RabbitMQ chuyển công việc/phát sự kiện cho tiến trình nền. Redis giữ dữ liệu tạm có hạn dùng. M1 cấu hình broker, quyền, tài nguyên và chính sách cache. | “Web nhận biên nhận trước. Worker lấy việc qua RabbitMQ. Kết quả cần giữ lâu được ghi vào DB và kho ảnh.” |
| Billing Sandbox, HMAC, sổ credit PostgreSQL | Sandbox mô phỏng cổng thanh toán. Backend kiểm chữ ký và nội dung callback, ghi giao dịch một lần. Khi chạy phân tích, hệ thống giữ credit trước rồi quyết toán theo kết quả đã xác minh. | “Cổng gửi lại cùng callback thì ví chỉ được cộng một lần. Nếu chưa biết một ca có hoàn tất hay không, Billing giữ để đối soát.” |
| Firebase Authentication, JWT, TLS, BitLocker | Dùng token để xác minh người dùng hoặc dịch vụ, TLS bảo vệ kết nối. M1 kiểm đường qua Gateway, quyền camera, chứng chỉ và mã hóa ổ chứa dữ liệu. | “Camera cần được cấp quyền cho đúng phòng khám. Bản kiểm trên máy TEST ghi nhận ổ C/D dùng XTS-AES 128.” |
| Firebase Cloud Messaging, Service Worker, SignalR | M1 làm phía gửi push qua FCM và phối hợp kiểm với web. Service Worker nhận push nền. SignalR phục vụ chat khi có kết nối. | “Em đã kiểm trường hợp đóng tab AURA, nhận push, rồi bấm thông báo sau khi đăng xuất. Hệ thống yêu cầu đăng nhập lại.” |
| Prometheus, Grafana, Alertmanager | Prometheus thu số liệu, Grafana hiển thị biểu đồ, Alertmanager xử lý thông báo cảnh báo. M1 cấu hình để theo dõi API, broker và worker. | “Nếu người dùng chờ lâu, em xem số việc đang xếp hàng và tốc độ xử lý trước khi quyết định tăng worker.” |
| GitHub Actions, Trivy, PowerShell, Python, Windows Task Scheduler | Tự động build/test, quét image và thư viện, lập gói bàn giao, chạy backup và kiểm tính toàn vẹn của bản phục hồi. | “Mỗi biên bản gắn với phiên bản được thử. Trước khi đổi bản demo, em giữ bản cũ và thử rollback tương thích dữ liệu.” |

**Phân công khi trình bày chung.** M1 phụ trách nền tảng và kiểm chứng tích hợp. M2 phụ trách nghiệp vụ phân tích, worker và báo cáo. M4 phụ trách thuật toán và model. M5 phụ trách giao diện và tích hợp trình duyệt. M6 phụ trách chính sách định danh, phòng khám và phân công bác sĩ. Ở luồng AI, đóng góp của M1 là giúp ảnh tới đúng dịch vụ, quan sát được quá trình xử lý và đối soát khi có lỗi.

## 3. Bài nói gợi ý khoảng 90 giây

> Em là Nguyễn Trương Hậu, thành viên M1, phụ trách kiến trúc và hạ tầng của AURA. Em xin minh họa công việc bằng một ảnh đáy mắt được gửi từ camera mô phỏng.
>
> Apache NiFi nhận ảnh và thông tin thiết bị, rồi gửi qua Gateway. Hệ thống kiểm tra camera có quyền gửi cho đúng phòng khám hay không. Khi ảnh và công việc đã được ghi nhận, bên gửi nhận biên nhận. RabbitMQ chuyển công việc cho worker để gọi AI. Nhờ vậy, người gửi có thể theo dõi tiến độ trong lúc ảnh đang được xử lý. Phần em phụ trách ở đây là luồng camera, cấu hình hàng đợi, môi trường chạy và phối hợp kiểm tra toàn luồng.
>
> Em cũng phụ trách phần thanh toán thử nghiệm, credit và thông báo đẩy phía backend. Một tình huống em phải xử lý là cổng thanh toán gửi lại cùng thông báo thành công. Backend kiểm chữ ký, đối chiếu đơn và nhận ra giao dịch đã xử lý, nên ví chỉ được cộng credit một lần.
>
> Để kiểm tra hệ thống, nhóm chạy cùng lô 100 ảnh với một worker rồi với bốn worker. Mỗi lượt có 80 ảnh hoàn tất, 20 ảnh bị từ chối do chất lượng và đối soát đủ 100 lần giữ credit. Em còn diễn tập mất kết nối, khôi phục dữ liệu và quay lại phiên bản trước. Đó là cách em kiểm tra ngoài trường hợp demo thành công thông thường.

## 4. Ba hình nên mở khi vấn đáp

1. **Ảnh từ camera đi đường nào?** Chỉ vào NiFi, Gateway, API và bước trả biên nhận HTTP 202. Với người dùng tải ảnh trực tiếp trên web, luồng bắt đầu ở web và đi qua Gateway. [Sơ đồ camera NiFi](aura_doc_hieu_luong_backend_20261210/so_do/html/be-nifi-camera.html)
2. **Gửi callback hai lần thì sao?** Theo đường callback từ Sandbox đến Billing. Chỉ ra lúc kiểm chữ ký và lúc ghi giao dịch để giải thích vì sao không cộng thêm credit. [Sơ đồ thanh toán Sandbox](aura_doc_hieu_luong_backend_20261210/so_do/html/be-payment-callback.html)
3. **Nếu máy demo gặp sự cố thì làm gì?** Phân biệt quay lại phiên bản ứng dụng với phục hồi dữ liệu. Chỉ vào bản sao của PostgreSQL, tệp Blob và bước kiểm lại nội dung sau phục hồi. [Sơ đồ backup và restore](aura_doc_hieu_luong_backend_20261210/so_do/html/be-backup.html)

## 5. Bằng chứng và giới hạn nên nói đúng

- **Tải và credit.** Hai lượt Sprint 7 đều xử lý lô 100 ảnh, mỗi lượt có 80 hoàn tất, 20 lỗi chất lượng, 0 lỗi hạ tầng, 0 trùng và đối soát đủ 100 reservation. Thời gian tra quyền p95 khi đã làm nóng là 6,51 ms và 5,83 ms, vượt mục tiêu dưới 5 ms. Đây là kết quả của cấu hình và dữ liệu đã thử. [Biên bản Sprint 7](https://github.com/CattyGame/XD-PMHDT/blob/610462a/docs/development/M1_SPRINT7_BAN_GIAO_DEVELOP_20261202.md)
- **FCM và quyền truy cập.** Trong lượt local R2, trình duyệt nhận push khi đang mở và sau khi đóng các tab AURA. Người thử bấm thông báo Windows sau đăng xuất và được đưa đến đăng nhập. Chat được kiểm riêng với hai tài khoản, mất kết nối, thu hồi và cấp lại quyền. [Biên bản Sprint 8 R2](https://github.com/CattyGame/XD-PMHDT/blob/610462a/docs/development/m1_sprint8_local_completion_20261204_r2.md)
- **Bảo mật.** Lượt SCRUM-398 ghi nhận 12/12 endpoint trong phạm vi thử đạt kiểm TLS, 13 image được quét và ổ chứa dữ liệu đã bật bảo vệ. Khi báo cáo nên nêu ngày và phạm vi của lượt quét. [Biên bản bảo mật](https://github.com/CattyGame/XD-PMHDT/blob/610462a/docs/testing/scrum398_security_completion_20261201.md)
- **Backup vận hành.** Ngày 09/12, sau khi sửa đường dẫn PowerShell của tác vụ Windows, lượt chạy bằng Task Scheduler kết thúc thành công. Nhóm kiểm được bản mã hóa, database dump và đủ 1.556 đối tượng riêng tư theo danh mục. Việc giao bộ cài cho người khác trên máy sạch vẫn là mục nghiệm thu riêng. [Biên bản backup ngày 09/12](https://github.com/CattyGame/XD-PMHDT/blob/610462a/docs/development/project_readiness_fixes_20261209.md)

Tài liệu trình bày dựa trên phân công, mã nguồn và biên bản lưu trong dự án ở `develop@610462a`. Các số liệu thuộc từng lượt kiểm lịch sử.
