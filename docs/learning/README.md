# Học AURA từ đầu qua ba phần

Báo cáo và kịch bản demo hiện hành ngày **12/12/2026** được tập hợp tại [Tài liệu chính](../../TAI_LIEU_CHINH.md). Các cây thư mục trong bộ học này là bản chụp theo ngày đối chiếu bên dưới.

Tài liệu dành cho người chưa biết các công nghệ của AURA. Mục tiêu là tự giải thích được một ảnh đi qua hệ thống như thế nào, đọc đúng chỗ trong mã, thực hiện thay đổi nhỏ có kiểm tra và trình bày được trước giảng viên. Ba phần là ba chặng học, không phải ba buổi học hết toàn bộ công nghệ.

## Bắt đầu ở đây

1. [Phần 1 — Kiến thức nền và web](01_NEN_TANG_VA_WEB.md): trình duyệt, HTTP, HTML/CSS, JavaScript/TypeScript, React, routing, đăng nhập và kiểm thử web.
2. [Phần 2 — Backend và dữ liệu](02_BACKEND_VA_DU_LIEU.md): C#, OOP, .NET, Gateway, PostgreSQL, storage, Redis, RabbitMQ, Worker, nghiệp vụ, chat và thông báo.
3. [Phần 3 — AI và vận hành](03_AI_VA_VAN_HANH.md): Python, xử lý ảnh, các mô hình, huấn luyện/đánh giá, Docker, NiFi, bảo mật, backup, monitoring và CI.
4. [Cây thư mục tổng quan có chú thích](04_CAY_THU_MUC_TONG_QUAN.md): tìm đường trước khi đọc mã.
5. [Cây thư mục đầy đủ có chú thích từng tệp](05_CAY_THU_MUC_DAY_DU.md): tra cứu bằng Ctrl+F tên file hoặc chức năng.

Trong mỗi bài, đi theo thứ tự: đọc giải thích → mở file được chỉ → tự vẽ/ghi luồng → làm bài tập → trả lời câu hỏi. Không cần nhớ mọi dòng của mọi file.

## Bản mã dùng để học

Ngày đối chiếu: 07/12/2026, giờ Việt Nam. Bản hướng dẫn chức năng bám theo develop ở commit 4e9e066, tại:

~~~text
C:\Users\nguye\.codex\worktrees\m4-iowa373-gate\XD-PMHDT
~~~

Các đường dẫn mã trong bài là đường dẫn tương đối tính từ thư mục trên. Tài liệu học được lưu trong thư mục docs/learning của checkout sprint6-completion để không sửa các tài liệu hiện có của bạn.

**Lưu ý quan trọng:** D:\XD-PMHDT trong ảnh được kiểm tra đang ở nhánh fix/m4-branch-graph-v1, commit e0471af. Checkout sprint6-completion cũng khác develop. Không lấy tên thư mục hay một file App.tsx làm bằng chứng rằng đó là luồng demo đang chạy. Đọc main.tsx rồi lần theo import và route. Không tự checkout/merge trong thư mục có thay đổi chưa lưu chỉ để theo bài học.

## Cách học khi chưa biết lập trình

Một phiên học khoảng 45–90 phút: 15 phút đọc khái niệm, 20–40 phút mở mã và quan sát, phần còn lại ghi lại điều hiểu được. Có thể dành nhiều phiên cho một bài. Thứ tự quan trọng hơn số ngày.

- Trước phần 1: biết mở thư mục, phân biệt file/thư mục, mở terminal và đọc thông báo lỗi.
- Trước phần 2: biết biến, hàm, điều kiện, vòng lặp, object, JSON và request/response.
- Trước phần 3: hiểu API, job chạy nền, dữ liệu lưu ở đâu và kết quả trả về đâu.

Mỗi lần gặp file, trả lời năm câu: **ai gọi nó; nó nhận gì; nó làm gì; nó trả/lưu gì; khi lỗi thì sao?** Ghi lại bằng lời của bạn thay vì chép nguyên mã.

## Bảng phủ các công nghệ

| Nhóm công nghệ | Học ở đâu | Sản phẩm sau khi học |
|---|---|---|
| File, terminal, Git, commit, branch, worktree | Phần 1 bài 1; phần 3 bài 11 | Xác định đúng bản mã và đọc diff |
| HTTP, REST, JSON, OpenAPI, JSON Schema | Phần 1 bài 2; phần 2 bài 3 | Giải thích request upload và response thiếu AVR |
| HTML, CSS, React, React Router | Phần 1 bài 3–6 | Đọc được màn hình và đường điều hướng |
| JavaScript, TypeScript, async/await | Phần 1 bài 4, 6 | Hiểu dữ liệu, trạng thái và gọi API |
| Firebase Authentication, JWT, phân quyền | Phần 1 bài 7; phần 2 bài 4 | Phân biệt đăng nhập và quyền xem một bệnh nhân |
| Node.js, npm, Vite, TypeScript compiler, Oxlint | Phần 1 bài 8 | Đọc scripts và hiểu build khác chạy backend |
| Vitest, Testing Library, MSW, jsdom, Playwright | Phần 1 bài 9 | Biết kiểm thử component khác kiểm thử hệ thống thật |
| C#, .NET, ASP.NET Core, OOP, DI | Phần 2 bài 1–3 | Theo được Endpoint → Service → Repository |
| YARP, API Gateway | Phần 2 bài 3 | Hiểu cửa vào và nơi xử lý nghiệp vụ |
| PostgreSQL, SQL, Npgsql, EF Core, migration | Phần 2 bài 5 | Hiểu dữ liệu quan hệ, transaction và thay đổi schema |
| Azure Blob SDK, Azurite | Phần 2 bài 6 | Phân biệt ảnh gốc và hàng dữ liệu DB |
| Redis, RabbitMQ, outbox, retry, idempotency, lease | Phần 2 bài 7–8 | Giải thích vì sao gửi lại không được trừ credit lặp |
| QuestPDF, SkiaSharp, QRCoder, Sandbox payment | Phần 2 bài 9 | Theo luồng bác sĩ duyệt, credit và báo cáo |
| SignalR, WebSocket, FCM, service worker | Phần 2 bài 10 | Phân biệt chat trực tiếp và push nền |
| xUnit và các chương trình Checks | Phần 2 bài 11 | Tìm được kiểm thử cho nghiệp vụ backend |
| Python, venv, pip, FastAPI, Uvicorn, Pydantic | Phần 3 bài 1–2 | Đọc được API AI và cấu trúc dữ liệu |
| NumPy, Pillow, OpenCV, SciPy, scikit-image, Frangi | Phần 3 bài 3 | Hiểu ảnh/mask, tọa độ và tiền xử lý |
| PyTorch, Torchvision, ResNet34, RRWNet, LU-Net, ONNX Runtime | Phần 3 bài 4–5 | Biết chính xác nhiệm vụ mỗi mô hình |
| Grad-CAM, caliper, CRAE/CRVE/AVR, Knudtson | Phần 3 bài 5 | Phân biệt giải thích AI, phân đoạn và phép đo |
| Kaggle, train/validation/holdout, AUC/Dice/bias | Phần 3 bài 6 | Đọc log và tránh kết luận sai về độ chính xác |
| Safetensors, SHA-256, artifact, pytest | Phần 3 bài 6–7 | Kiểm đúng model và hiểu kiểm thử AI |
| Docker, Compose, image/container/volume/network, WSL2, NGINX | Phần 3 bài 8 | Biết ứng dụng đang chạy ở đâu, dữ liệu tồn tại thế nào |
| NiFi và camera simulator | Phần 3 bài 9 | Theo được đường camera vào pipeline thật |
| HTTPS/TLS, BitLocker, DPAPI, Task Scheduler, backup | Phần 3 bài 10 | Phân biệt các lớp bảo vệ và khôi phục |
| Prometheus, Grafana, Alertmanager, GitHub Actions, Trivy | Phần 3 bài 10–11 | Hiểu chỉ số vận hành, kiểm tra tự động và release |

## Bài xuyên suốt cả ba phần

Chọn một bệnh nhân synthetic và một ảnh demo đã được phép dùng. Quan sát ca có sẵn trước để tránh vô tình tạo giao dịch hoặc dữ liệu mới. Ghi lại: đường dẫn trang → request ở Network → endpoint → kiểm tra quyền → DB/Blob → job → Worker → AI → kết quả → bác sĩ duyệt → báo cáo/thông báo.

Không chụp/copy Authorization header, token, recovery key hoặc nội dung .env vào bài nộp. Ví dụ mã và dữ liệu trong tài liệu chỉ phục vụ học; không sửa trực tiếp kết quả bệnh nhân, quyền truy cập hoặc số dư để làm bài tập.

## Khi nào coi là đã hiểu dự án

Bạn tự giải thích được các tình huống sau mà không cần đọc thuộc lòng:

1. Ảnh gửi thành công nhưng AI chưa xử lý xong.
2. Một tài khoản đăng nhập được nhưng không được xem ca của phòng khám khác.
3. AI trả kết quả DR nhưng AVR không đo được.
4. RabbitMQ giao lại một job hoặc người dùng gửi lại request.
5. Bác sĩ sửa nhận định: kết quả AI gốc, quyết định bác sĩ và báo cáo được phân biệt thế nào.
6. Đóng tab, nhận push rồi bấm mở lại khi đã hết phiên đăng nhập.
7. Tạo container mới nhưng vẫn giữ dữ liệu; rollback image mà chưa chắc rollback được schema.

**Giới hạn của bộ học:** đây là hướng dẫn đi qua toàn bộ nhóm công nghệ hiện có, không thay thế toàn bộ tài liệu chuyên sâu của từng nền tảng. Cây đầy đủ là danh mục có chú thích; các mô tả tự phân loại theo tên/vị trí được đánh dấu, không phải kết luận mọi file đều được chạy hoặc đã kiểm thử.
