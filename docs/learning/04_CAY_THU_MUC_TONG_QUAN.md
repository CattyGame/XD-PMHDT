# Cây thư mục AURA có chú thích

Đọc bản này để hiểu cấu trúc; dùng [cây đầy đủ](05_CAY_THU_MUC_DAY_DU.md) khi cần tìm từng tệp. Cây chính bám theo develop@4e9e066; phần local bên dưới giải thích thêm các mục trong ảnh của bạn. Sự tồn tại của một file không chứng minh nó được nạp vào đường chạy hiện hành.

## Nhìn từ gốc dự án

~~~text
XD-PMHDT/
├── src/                           # Mã ứng dụng: web, backend, worker, AI và thư viện chung
├── contracts/                     # Hợp đồng API, JSON Schema, event và ví dụ dữ liệu
├── infra/                         # Hạ tầng, migration DB, cấu hình security/NiFi/monitoring
├── scripts/                       # Tự động hóa kiểm tra, triển khai, backup và tài liệu
├── tests/                         # Các project kiểm thử/Checks nhiều thành phần
├── tools/                         # Công cụ .NET phục vụ vận hành hoặc đo kiểm
├── docs/                          # Yêu cầu, thiết kế, sơ đồ, hướng dẫn và bằng chứng dạng tài liệu
├── data-assets/                   # Tài sản dữ liệu/bằng chứng theo từng gói; không phải source web
├── datasets/                      # Nguồn dữ liệu/metadata cho nghiên cứu và đo kiểm
├── model-artifacts/               # Metadata/gói mô hình; trọng số ngoài Git có thể được gắn lúc chạy
├── .github/workflows/             # GitHub Actions build/test/security/release
├── .superpowers/                  # Tài liệu/kế hoạch hỗ trợ quá trình phát triển nếu có
├── AURA.sln                       # Solution gom các project .NET
├── global.json                    # Chọn .NET SDK cho build bằng CLI
├── compose.yaml                   # Định nghĩa cơ sở của stack Docker
├── compose.workers.yaml           # Bổ sung worker/notification và cấu hình xử lý nền
├── compose.pipeline.yaml          # Nối cấu hình pipeline giữa các dịch vụ
├── compose.research-avr.yaml      # Bật/gắn artifact và thư viện đo AVR nghiên cứu
├── compose.research-integrated.yaml # Nối DR ResNet34 A với pipeline tích hợp
├── compose.research-aptos-candidate.yaml # Cấu hình thử candidate; không tự là model phục vụ
├── compose.monitoring.yaml        # Stack monitoring triển khai riêng
├── compose.security.yaml          # Các image được pin trong cấu hình security của snapshot
├── compose.camera-tls.yaml        # Overlay liên quan TLS/nhánh camera
├── compose.capacity*.yaml         # Cấu hình tài nguyên phục vụ đo/triển khai có kiểm soát
├── compose.web-release.yaml       # Overlay cho triển khai web release
├── compose.adr005.yaml            # Overlay triển khai các quyết định ADR-005
├── compose.dev.yaml               # Cấu hình phát triển; không mặc định dùng cho demo
├── .env.example                   # Mẫu biến môi trường; không phải toàn bộ secret đang dùng
├── .gitignore                     # Những mục Git không theo dõi
├── .dockerignore                  # Những mục không gửi vào Docker build context
├── .gitattributes                 # Quy tắc Git như chuẩn hóa line ending
├── requirements-contract.txt      # Dependency cho các công cụ kiểm hợp đồng
├── README.md                      # Cửa vào tài liệu; kiểm ngày/commit của nội dung
├── QUY_TRINH_DEMO_SPRINT3.md        # Quy trình Sprint 3 lịch sử, không thay runbook demo mới
└── Simulate-CameraCapture.bat      # Điểm gọi script mô phỏng gửi ảnh camera
~~~

Các mẫu có dấu * gom một nhóm tên; không khẳng định có một file mang nguyên dấu *.

## Web: đọc từ main.tsx

~~~text
src/web/aura-web/
├── package.json                  # Thư viện và lệnh dev/build/test/lint
├── package-lock.json             # Khóa cây dependency npm
├── index.html                    # Trang gốc có phần tử để React gắn vào
├── vite*.ts                      # Cấu hình build/dev; gồm build service worker theo file thực có
├── tsconfig*.json                # Quy tắc TypeScript
├── Dockerfile                    # Build bằng Node, phục vụ bằng NGINX
├── nginx*.conf                   # Cấu hình static web/proxy/chính sách theo từng file
├── public/                       # Tài sản web tĩnh; file sinh ra không phải luôn sửa trực tiếp
├── e2e/                          # Kiểm thử trình duyệt theo cấu trúc snapshot
└── src/
    ├── main.tsx                  # Điểm khởi tạo React, router và backend session
    ├── App.tsx                   # Một component được route nạp theo điều kiện; không phải toàn app
    ├── index.css, App.css        # CSS nền và phần giao diện tương ứng
    ├── routes/
    │   ├── ApplicationRoutes.tsx # Route ứng dụng, session và lazy loading các màn hình
    │   ├── ProtectedRoute.tsx    # Điều hướng theo tình trạng phiên/quyền web
    │   └── AppRouter.tsx         # Router khác cần xem điều kiện nạp, có phần demo
    ├── auth/                    # Phiên backend, khôi phục phiên và xử lý trạng thái xác thực
    ├── firebase/                # Auth, token, FCM, service worker và điều hướng từ notification
    ├── api/                     # Hàm gọi/mapping API theo chức năng
    │   ├── analysisUpload.ts    # Hỗ trợ gọi luồng upload phân tích
    │   ├── itemUpload.ts        # Hỗ trợ upload từng item/session
    │   ├── analysisResult.ts    # Dữ liệu kết quả và các trường có thể thiếu
    │   ├── doctorReview.ts      # Gửi/đọc quyết định review theo hợp đồng
    │   ├── backendContext.ts    # Ngữ cảnh phiên dùng cho các request tương ứng
    │   └── ...                  # Clinic, billing, notification, consultation, report, admin...
    ├── pages/                   # Màn hình của từng chức năng
    │   ├── LoginPage.tsx        # Màn hình đăng nhập
    │   ├── AnalysisResultPage.tsx # Kết quả AI, review và các thông tin liên quan
    │   ├── BatchProgressPage.tsx # Theo dõi lô ảnh
    │   ├── ClinicPatientPage.tsx # Danh bạ bệnh nhân theo clinic
    │   ├── PatientHistoryPage.tsx # Lịch sử phân tích theo phạm vi clinic
    │   └── ...                  # Các workspace, upload, billing, notification, portal...
    ├── components/              # Thành phần UI tái sử dụng và phần chức năng nhỏ
    │   ├── common/              # Nút/hộp thoại/bảng/form/loading và thành phần dùng chung
    │   └── layout/              # Khung workspace, navigation và bố cục dùng chung
    ├── layouts/                 # Các layout khác, cần lần theo import để biết nơi dùng
    ├── hooks/                   # Logic React tái sử dụng như kết nối consultation/FCM
    ├── assets/                  # Ảnh, icon và tài sản được import trong web
    ├── mocks/                   # API giả cho test/demo theo điều kiện; không mặc định runtime thật
    ├── testFixtures/            # Dữ liệu đầu vào kiểm thử
    └── *.test.ts(x)             # Test đặt cạnh mã tương ứng ở nhiều thư mục
~~~

## Backend và Worker

~~~text
src/
├── gateway/AURA.ApiGateway/      # Cửa vào YARP, xác thực/định tuyến/chính sách request
├── common/
│   ├── AURA.Common.Audit/        # Hợp đồng và thành phần ghi/tra audit dùng chung
│   └── AURA.Common.Cache/        # Redis cache, namespace key và tiến độ batch
└── services/
    ├── AURA.Identity.Api/        # Account/role và token danh tính dịch vụ
    ├── AURA.Profile.Api/         # Clinic, patient, membership, assignment, privacy và quyền
    ├── AURA.Billing.Api/         # Gói/đơn Sandbox, wallet, reservation, ledger và settlement
    ├── AURA.Notification.Api/    # Inbox, FCM, chat/tư vấn SignalR và delivery
    ├── AURA.Analysis.Api/
    │   ├── Program.cs           # Lắp host, middleware và các nhóm chức năng
    │   ├── Http/                # Endpoint, đăng ký runtime và readiness
    │   ├── Upload/              # Upload, recovery, result, review, history, report, storage adapter
    │   │   ├── Ports.cs        # Interface và kiểu dữ liệu nối nghiệp vụ với phụ thuộc
    │   │   ├── UploadService.cs # Phần điều phối tiếp nhận theo caller tương ứng
    │   │   ├── ItemUploadService.cs # Tiếp nhận item upload
    │   │   ├── DurableUploadService.cs # Luồng upload bền vững và phối hợp journal
    │   │   ├── DoctorReviewService.cs # Quy tắc và lưu quyết định bác sĩ qua repository
    │   │   ├── ClinicalDecisionSupport.cs # Tạo gợi ý trong phạm vi AI được hỗ trợ
    │   │   └── Postgres*.cs     # Adapter dữ liệu PostgreSQL theo từng trách nhiệm
    │   ├── Outbox/              # Gửi sự kiện đã ghi bền vững sang broker, có retry
    │   ├── Analytics/           # Truy vấn/tổng hợp phục vụ analytics
    │   ├── Alerts/              # Chức năng cảnh báo theo quy tắc và quyền
    │   ├── Feedback/            # Thu nhận/quản lý feedback liên quan phân tích
    │   ├── Exports/             # Xuất dữ liệu theo chức năng/quyền
    │   └── Privacy/             # Xử lý vòng đời dữ liệu và yêu cầu riêng tư
    ├── Aura.Worker.Analysis/
    │   ├── Program.cs           # Đăng ký options, DB, clients, repository và processor
    │   ├── Configuration/       # Options cho AI, Blob, broker, auth và Worker
    │   ├── Messaging/           # Nhận job và các kiểu message, kết nối RabbitMQ
    │   ├── Processing/JobProcessor.cs # Claim/lease, gọi AI, kiểm quyền, commit kết quả
    │   ├── Services/            # AI/Profile/Blob/token clients và helper tương ứng
    │   ├── Data/                # DbContext, entity và repository
    │   └── Domain/              # Kiểu dữ liệu/quy tắc miền của Worker
    ├── AURA.Analysis.Api.Tests/  # Test đặt cạnh solution backend
    └── AURA.Billing.Api.Tests/   # Test nghiệp vụ/API Billing
~~~

Trong từng project thường có .csproj (dependency/framework), Dockerfile (build image), appsettings*.json (cấu hình mặc định/theo môi trường), Properties/launchSettings.json (chạy dev). Cấu hình thực tế có thể bị environment/overlay ghi đè; không copy appsettings mẫu để suy ra secret đang chạy.

## AI Core

~~~text
src/ai-core/
├── Dockerfile                    # Môi trường Python và tùy chọn thư viện CNN/AVR
├── requirements*.txt, *.lock      # Dependency API/AI/test/nghiên cứu và ràng buộc phiên bản
├── config/                       # Profile thuật toán, artifact manifest và cấu hình liên quan
├── app/
│   ├── main.py                   # FastAPI endpoints và điều phối request
│   ├── auth/                     # Xác minh service JWT/khóa công khai theo cấu hình
│   ├── schemas/                  # Pydantic request/response/health
│   └── services/
│       ├── integrated_inference.py # Nối Frangi, AVR, DR thành response tích hợp
│       ├── dr_aptos_service.py    # ResNet34 A, preprocessing và Grad-CAM tương ứng
│       ├── avr_rrwnet.py         # Nạp/kiểm RRWNet và suy luận mask A/V
│       ├── avr_optic_disc.py     # Chạy mô hình ONNX hỗ trợ định vị đĩa thị
│       ├── avr_geometry.py       # Xử lý hình học cho phép đo mạch
│       ├── avr_service.py        # Đo/tổng hợp CRAE, CRVE, AVR hoặc trả không đo được
│       ├── avr_model.py          # Nạp và xác minh cấu hình/artifact AVR
│       ├── frangi_service.py     # Chất lượng ảnh và pipeline xử lý mạch bằng Frangi
│       ├── runtime_registry.py   # Quản lý metadata/cấu hình runtime
│       ├── image_preprocessor.py # Các bước tiền xử lý ảnh theo caller
│       └── third_party/rrwnet/   # Kiến trúc mạng RRWNet bên thứ ba
├── scripts/                      # Chuẩn bị dữ liệu, train, đánh giá, kiểm artifact/gate
├── tests/                        # pytest cho thuật toán, API, auth và pipeline
└── README.md                     # Hướng dẫn riêng của AI, cần xem phạm vi/profile
~~~

## Hạ tầng và công cụ

~~~text
infra/
├── postgres/                     # Khởi tạo PostgreSQL và migration theo miền
├── service-auth/                 # Registry/cấu hình danh tính dịch vụ và hướng dẫn
├── storage/                      # Khởi tạo/private storage và hướng dẫn
├── nifi/                         # Flow, script, compose và reporting cho nhánh camera
├── monitoring/                   # Prometheus, Grafana, Alertmanager và quy tắc
├── security/                     # Build cấu hình image/scan, chứng chỉ/mẫu theo file thực có
└── sprint3/                      # Tài liệu/config/legacy source và contract lịch sử

scripts/
├── backup/                       # Cài lịch, backup, restore và kiểm tra khôi phục
├── release/                      # Đóng gói, xác minh gate, security và bàn giao
├── dev/                          # Fixture/demo/đo hiệu năng/kiểm phụ thuộc
├── docs/                         # Sinh hoặc render sơ đồ/tài liệu
├── storage/                      # Khởi tạo và kiểm tra storage
└── validate_*.py                 # Kiểm tính nhất quán hợp đồng hoặc chức năng cụ thể

tools/
├── AURA.ServiceIdentity.Setup/   # Công cụ provision danh tính dịch vụ cho môi trường được phép
├── AURA.PrivateStorage.Backup/   # Công cụ sao lưu/khôi phục private assets theo lệnh
└── AURA.M1.ResolverBench/         # Công cụ đo resolver theo fixture/cách đo đã cấu hình

tests/                            # Project Checks và integration/regression ngoài src
docs/
├── design/                       # Kiến trúc, OOP, sơ đồ và mô tả luồng
├── adr/                          # Quyết định kiến trúc và lý do
├── ai/                           # Phạm vi, đánh giá, hạn chế và vận hành mô hình
├── development/                  # Kế hoạch, bàn giao, đối soát và hướng dẫn phát triển
├── testing/                      # Kế hoạch/kết quả kiểm thử theo từng đợt
├── benchmarks/                   # Kết quả đo dạng dữ liệu
├── nifi/                         # Runbook và sơ đồ camera ingestion
├── ux/                           # Thiết kế/trải nghiệm giao diện
└── learning/                     # Bộ học đang đọc, được lưu ở checkout tài liệu hiện tại
~~~

## Các mục local trong ảnh của bạn

Các mục sau không được hiểu là service của AURA. Đây là phần giải thích tên/vai trò; không đọc hoặc xuất nội dung secret và không xóa file trong lượt này.

| Mục | Ý nghĩa | Cách dùng khi học |
|---|---|---|
| .git/ hoặc file .git ở worktree | Lịch sử Git hoặc con trỏ tới kho Git chung | Không sửa/xóa thủ công |
| .codegraph/, codegraph.json | Chỉ mục/cấu hình hỗ trợ tìm và hiểu mã | Công cụ phát triển, không chạy AI của web |
| .venv-*/ | Python interpreter và package đã cài cho từng công việc | Không đọc từng file thư viện để học nghiệp vụ |
| .pytest_cache/ | Cache của pytest | Không phải kết quả lâm sàng hoặc dữ liệu ứng dụng |
| .review-evidence/ | Bằng chứng kiểm thử, fixture và có thể cả cấu hình private | Không đưa cả thư mục vào báo cáo hay Git; chỉ chia sẻ bản đã lọc |
| .env | Biến cấu hình local, có thể có thông tin bí mật | Chỉ giải thích vai trò, không sao chép giá trị |
| .firebaserc, firebase.json | Cấu hình công cụ Firebase nếu checkout có | Không chứng minh web đang deploy bằng Firebase Hosting |
| node_modules/, bin/, obj/, dist/, __pycache__/ | Dependency hoặc đầu ra tự sinh nếu có | Gộp khi đọc cây; không coi là mã nghiệp vụ do nhóm viết |
| datasets/, model-artifacts/ | Ảnh/metadata/trọng số tùy từng máy và gói dữ liệu | Không xóa chỉ vì không được Git theo dõi |
| tasks/ | Ghi chú/cấu trúc công việc ở checkout cũ trong ảnh | Không mặc định là bản trạng thái Jira mới nhất |
| AURA_Bao_Cao_Phan_Tich_Thiet_Ke_He_Thong.docx | File báo cáo Word trên checkout trong ảnh | Nội dung cần đối chiếu bản mã/ngày cập nhật; chưa thẩm định trong bộ học này |
| So_do_tong_quat_AURA_chuan.drawio | File nguồn sơ đồ draw.io trong ảnh | Tài liệu thiết kế, không phải cấu hình chạy hệ thống |
| scratch_drawio_elements.txt | Tệp nháp liên quan sơ đồ theo tên | Không dùng làm đặc tả chuẩn nếu chưa đối chiếu |
| README_PROJECT_MASTER.md | Tài liệu tổng hợp ở checkout trong ảnh | Có thể lịch sử; kiểm commit/phạm vi trước khi dùng |

Thư mục dữ liệu, trọng số, môi trường ảo và bằng chứng private được giải thích theo nhóm. Không liệt kê từng ảnh bệnh nhân, file wheel hoặc tệp bí mật vì chúng không giúp học luồng source và có thể làm lộ dữ liệu. Cây đầy đủ liệt kê từng tệp Git theo dõi của snapshot develop, có ghi rõ phạm vi và cách chú thích.
