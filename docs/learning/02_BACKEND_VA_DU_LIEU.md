# Phần 2 — Backend, OOP và dữ liệu trong AURA

Sau [phần 1](01_NEN_TANG_VA_WEB.md), bạn đã biết web gọi API. Phần này giải thích phía sau API: ai kiểm tra quyền, dữ liệu nằm ở đâu, vì sao cần hàng đợi và cách các dịch vụ phối hợp. Các đường dẫn tính từ bản source develop được ghi trong [README](README.md).

## Bài 1 — C# và .NET từ đầu

C# là ngôn ngữ viết chương trình. .NET là nền tảng biên dịch/chạy và cung cấp thư viện. ASP.NET Core xây dựng ứng dụng HTTP; Worker Service phù hợp với chương trình chạy nền. AURA dùng ASP.NET Core cho các API, còn Analysis Worker nhận và xử lý job. Phần lớn API target .NET 10, Worker hiện target .NET 8; đọc TargetFramework trong từng .csproj thay vì mặc định tất cả giống nhau.

Học cú pháp theo thứ tự: biến và kiểu → if/foreach → hàm → class/object → interface → collection/generic → exception → Task/async/await → CancellationToken. Ví dụ minh họa độc lập:

~~~csharp
public sealed record Measurement(double? Avr, string? Reason);

public string Describe(Measurement result)
{
    return result.Avr is double value
        ? value.ToString("F3")
        : result.Reason ?? "Chưa đo được";
}
~~~

record thường dùng mô tả dữ liệu. double? cho phép null. Task<T> mô tả công việc bất đồng bộ trả T. CancellationToken báo ý định hủy; việc dọn reservation hoặc ghi nhận hoàn tất đôi khi vẫn cần cơ chế riêng có thời hạn để tránh mất dữ liệu.

**Mở mã:** AURA.sln → src/services/AURA.Analysis.Api/AURA.Analysis.Api.csproj → Program.cs. Solution gom project; csproj khai báo framework/thư viện; Program.cs lắp cấu hình, dependency, middleware và endpoint. Đừng bắt đầu bằng cách đọc cả Program.cs từ đầu đến cuối; tìm nơi đăng ký chức năng mình đang học.

**Tự kiểm:** async có nghĩa tạo thêm một dịch vụ không? Không. Nó là cách biểu diễn công việc bất đồng bộ trong chương trình; Worker chạy nền là một thành phần kiến trúc khác.

## Bài 2 — OOP bằng ví dụ thật

OOP tổ chức chương trình thành đối tượng có dữ liệu và hành vi. Cần hiểu đóng gói, trừu tượng, kế thừa và đa hình; không cần ép mọi class dùng đủ bốn đặc tính. AURA dùng nhiều interface, composition và dependency injection.

Đọc src/services/AURA.Analysis.Api/Upload/Ports.cs. Một ví dụ là IPrivateFileStorage quy định PutAsync, OpenReadAsync, DeleteAsync và CreateReadAccessAsync. UploadService chỉ cần biết hợp đồng này; AzureBlobPrivateFileStorage cung cấp cách làm qua Blob. Đọc LocalPrivateFileStorage để thấy adapter khác nếu cần, không mặc định nó là storage đang chạy.

~~~text
UploadService cần lưu ảnh
    → gọi hợp đồng IPrivateFileStorage
    → dependency injection cung cấp adapter đã cấu hình
    → adapter lưu/đọc bytes trong storage
~~~

**Dependency injection — DI** là đưa dependency từ ngoài vào thay vì class tự tạo tất cả. Mở Http/AnalysisRuntime.cs để tìm phần đăng ký. Trong Worker, mở Program.cs để xem IJobRepository, IAnalysisRepository, IJobProcessor được đăng ký với implementation nào.

| Khái niệm | Ví dụ cách hiểu trong AURA |
|---|---|
| Đóng gói | Repository giấu chi tiết SQL khỏi phần điều phối nghiệp vụ |
| Trừu tượng | Interface chỉ nêu việc cần làm, không buộc biết driver cụ thể |
| Đa hình | Cùng hợp đồng storage có thể có adapter khác nhau |
| Composition | Service nhận nhiều cộng tác viên qua constructor |
| Repository | Đóng gói thao tác lưu/đọc của một miền |
| DTO/record | Mang dữ liệu qua ranh giới, không mặc định là bảng DB |
| Singleton/Scoped/Transient | Vòng đời đối tượng DI; không tùy tiện dùng một DbContext giữa nhiều tác vụ đồng thời |

**Bài tập:** vẽ UploadService và bốn interface mà nó gọi. Ghi lợi ích khi test bằng adapter kiểm soát được. SOLID là nguyên tắc thiết kế; DI là kỹ thuật; chúng không phải một dịch vụ Docker.

## Bài 3 — Gateway, API và hợp đồng

Gateway là cửa vào thống nhất. YARP chuyển request tới đúng backend. Nó không thay Analysis để tính credit, không thay Profile quyết định quyền và không thay AI để dự đoán.

Đọc src/gateway/AURA.ApiGateway/Program.cs và cấu hình route của gateway; sau đó đọc src/services/AURA.Analysis.Api/Http/AnalysisEndpoints.cs. Endpoint nối method/URL với code xử lý. Http/AnalysisRuntime.cs nối các thành phần cần dùng. Upload/ chứa phần nghiệp vụ và adapter.

API AURA có nhiều đường: upload từng item, finalize batch, truy vấn tiến độ/kết quả, camera và bác sĩ review. Không gọi mọi thao tác là một POST duy nhất. Mở hợp đồng để biết đường nào dùng cho tình huống nào:

- contracts/analysis-openapi-0.9.yaml: API phân tích.
- contracts/doctor-review-openapi.yaml: quyết định bác sĩ.
- contracts/ai-openapi-1.4.yaml: backend gọi AI.
- contracts/analysis-events.schema.json: cấu trúc sự kiện.

OpenAPI/Swagger giúp mô tả và khám phá API. JSON Schema mô tả dữ liệu. Cấu trúc đúng schema chưa có nghĩa nội dung lâm sàng đúng hoặc người gọi có quyền.

**Thực hành:** tìm request đã quan sát ở phần 1 trong endpoint và contract. Ghi validation đầu vào, nơi lấy principal và nơi gọi service. Không lấy user ID từ body làm người đã đăng nhập.

## Bài 4 — Xác thực khác phân quyền

Xác thực trả lời: người/dịch vụ gọi là ai? Phân quyền trả lời: họ được làm gì trên tài nguyên cụ thể lúc này? Một bác sĩ không mặc định xem mọi bệnh nhân.

| Thành phần | Trách nhiệm |
|---|---|
| Firebase Authentication | Xác minh tài khoản người dùng |
| Identity API | Tài khoản, vai trò toàn cục và danh tính dịch vụ |
| Profile API | Clinic, membership, bệnh nhân, phân công và quyền tài nguyên hiện hành |
| Service JWT | Danh tính, audience/scope của dịch vụ gọi nội bộ |
| Analysis/Notification/... | Kiểm tra quyền tương ứng trước khi đọc, ghi hoặc gửi dữ liệu |

Mở src/services/AURA.Profile.Api/AccountAuthority.cs, AnalysisBindingAuthority.cs, UserIdentityResolver.cs và ProfileRepository.Security.cs. Đọc các nhánh allowed/denied; theo đường gọi từ Analysis qua ProfileAccessClient hoặc ProfileClinicAccessClient.

**Bài tập:** với bác sĩ bị thu hồi phân công, giải thích vì sao tab cũ và token chưa hết hạn không được giữ quyền truy cập mãi. Frontend ẩn nút chỉ giúp UX; server vẫn phải từ chối.

## Bài 5 — PostgreSQL, SQL, Npgsql và EF Core

Cơ sở dữ liệu quan hệ lưu dữ liệu trong bảng: dòng là bản ghi, cột là thuộc tính. Primary key định danh; index hỗ trợ tìm kiếm; constraint bảo vệ tính hợp lệ; transaction nhóm thay đổi có tính nguyên tử. Schema là không gian tên trong DB, không phải một file JSON.

AURA có các schema nghiệp vụ như identity, profile, analysis, billing và notification. Mỗi miền có trách nhiệm sở hữu dữ liệu; không mặc định được ghi xuyên schema chỉ vì cùng máy PostgreSQL.

Npgsql là driver PostgreSQL của .NET. Nhiều API dùng SQL có tham số trực tiếp. Analysis Worker có EF Core/Npgsql provider và WorkerDbContext. Hai cách truy cập cùng tồn tại; không gọi toàn bộ backend là EF Core.

Đọc:

1. infra/postgres/migrations/: các bước thay đổi cấu trúc và quyền DB.
2. Upload/PostgresAnalysisQueryRepository.cs: truy vấn dữ liệu phân tích.
3. Upload/PostgresDoctorReviewRepository.cs: lưu/đọc quyết định bác sĩ.
4. src/services/Aura.Worker.Analysis/Data/WorkerDbContext.cs: ánh xạ dữ liệu Worker.

SQL chỉ đọc để học cấu trúc, chạy bằng tài khoản được nhóm cho phép trên DB TEST:

~~~sql
SELECT table_schema, table_name
FROM information_schema.tables
WHERE table_schema IN ('identity','profile','analysis','billing','notification')
ORDER BY table_schema, table_name;
~~~

Không cần xuất hồ sơ thật để học. Không chạy migration hoặc UPDATE tùy ý trên DB demo. Số thứ tự migration cần đọc theo initializer/release manifest; không tự sắp xếp rồi chạy bằng tay.

**Tự kiểm:** vì sao cần SQL có tham số? Để truyền giá trị an toàn và đúng kiểu thay vì ghép dữ liệu người dùng vào câu SQL. Index không thay thế kiểm tra quyền.

## Bài 6 — Blob và Azurite

Ảnh là bytes lớn; DB lưu metadata như ID, chủ sở hữu, trạng thái, vị trí storage và phiên bản kết quả. Blob lưu nội dung tệp. Azurite giả lập Azure Storage trên local; Azure.Storage.Blobs là SDK mà backend dùng để giao tiếp.

Đọc Upload/AzureBlobPrivateFileStorage.cs, Upload/FileAccessService.cs và Upload/PostgresFileAccessRepository.cs. Tách ba câu hỏi: tệp tồn tại không; người gọi có được xem không; cách truyền bytes về browser có còn hiệu lực không? Có file không có nghĩa được phát URL công khai.

**Bài tập:** vẽ một ảnh với hai hộp: metadata PostgreSQL và bytes Blob. Ghi vì sao backup phải có cả DB lẫn private assets. Khi link báo cáo hết hạn, phân biệt link truy cập tạm với snapshot/report metadata vẫn còn.

## Bài 7 — Redis khác RabbitMQ

Redis là kho key/value thường dùng làm cache. Trong AURA nó hỗ trợ cache và tiến độ; cache có thể dựng lại từ nguồn bền vững. Redis lỗi không được làm một kết quả đã commit biến thành job phải chạy AI lại.

RabbitMQ là message broker: nhận message, giữ trong queue và giao cho consumer. Producer gửi; consumer nhận; ack xác nhận xử lý theo chính sách. Delivery có thể lặp; không hứa mỗi job chỉ được giao đúng một lần.

Đọc src/common/AURA.Common.Cache/BatchRedisProgressService.cs và AuraRedisCacheService.cs. Sau đó đọc src/services/Aura.Worker.Analysis/Messaging/JobRunConsumer.cs và JobRunMessage.cs.

**Ví dụ:** nhà hàng có sổ đơn chính là PostgreSQL; bảng báo tiến độ nhanh là Redis; phiếu chuyển việc tới bếp là RabbitMQ. Ví dụ chỉ để nhớ vai trò, không mô tả mọi chi tiết kỹ thuật.

**Tự kiểm:** vì sao không lưu kết quả duy nhất trong Redis? Vì chính sách cache và độ bền không được dùng thay cho nguồn nghiệp vụ đã thiết kế. Vì sao không gửi ảnh lớn nguyên khối trong mọi event? Queue chủ yếu chuyển thông tin công việc; Worker có thể đọc ảnh từ storage đã kiểm soát.

## Bài 8 — Upload, outbox, Worker và chống chạy trùng

Đọc luồng upload từng item/batch trước rồi mới đọc cả hệ thống:

~~~text
HTTP endpoint → lập kế hoạch/nhận item/finalize
→ kiểm ảnh + quyền + credit + storage + journal
→ commit dữ liệu tiếp nhận và outbox
→ publisher gửi RabbitMQ
→ JobRunConsumer → JobProcessor
→ đọc ảnh → gọi AI → commit kết quả + sự kiện kết thúc
~~~

File cần mở: Http/AnalysisEndpoints.cs; Upload/UploadPlanningService.cs; ItemUploadService.cs; DurableUploadService.cs; UploadRecovery.cs; Outbox/OutboxPublisher.cs; Worker/Processing/JobProcessor.cs; Worker/Services/AiHttpClient.cs.

**Outbox:** ghi sự kiện chờ gửi cùng giao dịch DB thích hợp rồi publisher gửi lại khi broker sẵn sàng. Nó giải quyết khoảng hở giữa ghi DB và gửi message, không tạo transaction phân tán thần kỳ giữa mọi hệ thống.

**Idempotency:** cùng thao tác đã nhận diện được gửi lại phải trả/khôi phục kết quả phù hợp mà không tạo tác dụng phụ lặp. **Retry** chỉ là thử lại; không có idempotency thì retry có thể gây hại.

**Lease/generation/fencing:** Worker cần quyền nhận việc trong thời hạn và phiên xử lý; một Worker cũ quay lại không được ghi đè kết quả của lượt mới. **Dead-letter/quarantine** giữ các trường hợp không nên lặp vô hạn hoặc cần điều tra.

**Bài tập:** vẽ ba thời điểm lỗi: sau lưu Blob nhưng trước commit; sau DB commit nhưng trước publish; sau AI xong nhưng trước ack. Chỉ ra thành phần đọc trong mã để phục hồi mỗi trường hợp. Không ngắt DB/broker của bộ demo để làm bài; học từ test/fixture riêng trước.

## Bài 9 — Bác sĩ review, credit và báo cáo

Kết quả AI là đề xuất có phiên bản. Bác sĩ có thể xác nhận/chỉnh sửa theo quyền; hệ thống lưu quyết định riêng, không giả mạo AI đã tự biết kết luận của bác sĩ. ClinicalDecisionSupport tạo nhận định theo phạm vi hỗ trợ; không suy nguy cơ bệnh hệ thống chỉ từ AVR thiếu.

Đọc Upload/ClinicalDecisionSupport.cs → DoctorReviewService.cs → PostgresDoctorReviewRepository.cs → AnalysisReportService.cs → MedicalReportPdfRenderer.cs. QuestPDF tạo PDF, SkiaSharp xử lý hình ảnh phục vụ render, QRCoder tạo QR. Mã QR không tự cấp quyền xem ca.

Billing có wallet, reservation và ledger. Giữ credit khác quyết toán credit; thất bại cần cơ chế release/đối soát phù hợp. Đọc Billing.Api/Services/CreditSettlementService.cs và AnalysisSettlementWorker.cs. Thanh toán hiện thuộc Sandbox/TEST; đó không phải một tích hợp thu tiền LIVE đã được nghiệm thu.

**Bài tập:** lập ba cột: kết quả AI gốc; quyết định bác sĩ; bản báo cáo theo snapshot. Tiếp theo giải thích gửi lại finalize vì sao không được thu thêm một credit chỉ do mất response mạng.

## Bài 10 — Chat, SignalR, FCM và service worker

SignalR cung cấp kết nối thời gian thực, thường dùng WebSocket khi điều kiện cho phép. AURA dùng nó cho tư vấn/chat; message bền vững còn cần DB và catch-up/dedupe. Không chỉ đẩy một chuỗi lên socket rồi coi là đã lưu.

FCM là dịch vụ push của Firebase. Service worker là mã browser chạy theo sự kiện ngoài vòng đời một trang đang mở; nó có thể nhận push và xử lý click. Nó không phải Analysis Worker chạy AI.

Đọc Notification.Api/ConsultationHub.cs → ConsultationService.cs → ConsultationRepository.cs → ConsultationOutbox.cs; rồi FirebaseAdminFcmClient.cs và NotificationDeliveryWorker.cs. Phía web đọc hooks/useConsultationThread.ts, firebase/messaging.ts, firebase/firebaseMessagingWorker.js và firebase/notificationNavigation.ts.

**Bài tập:** vẽ hai luồng: nhận chat khi tab đang mở; nhận push khi tab đóng rồi mở lại sau logout. Nêu nơi kiểm tra quyền, nơi lưu tin và vì sao push nên dùng nội dung chung không chứa dữ liệu bệnh nhân nhạy cảm. Không gửi push cho người khác khi chỉ đang học.

## Bài 11 — Kiểm thử backend và chốt kiến thức

xUnit là framework test .NET. ASP.NET TestHost hỗ trợ chạy host trong test. Ngoài các project .Tests, AURA có các chương trình .Checks thực hiện kiểm tra bằng fixture/assert; có cái cần DB thật hoặc biến môi trường TEST, có cái chỉ kiểm logic. Đọc README/cấu hình trước khi chạy.

Các nơi bắt đầu: src/services/AURA.Analysis.Api.Tests/; src/services/AURA.Billing.Api.Tests/; tests/Aura.Worker.Analysis.Tests/; tests/AURA.Profile.AuthorizationChecks/; tests/AURA.Analysis.PersistenceChecks/.

Đọc một test theo ba bước: Arrange chuẩn bị → Act thực hiện → Assert kiểm kết quả. Phân biệt test fake adapter và integration test dùng PostgreSQL/RabbitMQ. Một test được bỏ qua vì thiếu môi trường không phải bằng chứng đã đạt.

**Bài kết thúc:** kể lại một ảnh được tiếp nhận mà request web không chờ AI xong; trình bày dữ liệu ở DB/Blob, message ở queue, cache ở Redis, Worker gọi AI và quyết định bác sĩ được lưu ở đâu. Nếu chưa phân biệt được bốn nơi lưu/chuyển này, quay lại bài 5–8 trước khi học [phần 3](03_AI_VA_VAN_HANH.md).
