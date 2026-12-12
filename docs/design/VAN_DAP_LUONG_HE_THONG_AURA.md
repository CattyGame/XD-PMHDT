# AURA — ôn vấn đáp về luồng hoạt động hệ thống

**Đối chiếu:** 06/12/2026, theo bộ sơ đồ implementation tại baseline `3a0e195d6e38b87bf47bb4c3c67715236976ea98`.

**Mục đích:** giải thích phần mềm đang triển khai, cách các dịch vụ phối hợp và cách xử lý lỗi. Đây là tài liệu ôn vấn đáp, không phải biên bản chạy lại toàn bộ kiểm thử hoặc xác nhận độ chính xác y khoa.

## 1. Bài trình bày mở đầu khoảng hai phút

> AURA là hệ thống nghiên cứu hỗ trợ phân tích ảnh đáy mắt. Luồng chính bắt đầu khi người dùng đăng nhập, chọn hồ sơ bệnh nhân và gửi ảnh trên Web.
>
> Firebase xác thực đăng nhập. Gateway kiểm token, còn Identity và Profile xác định tài khoản nội bộ, phòng khám, bệnh nhân và quyền hiện hành. Backend kiểm quyền trên từng tài nguyên, không chỉ dựa vào việc giao diện đã hiện nút chức năng.
>
> Khi gửi ảnh, Analysis kiểm ảnh, thông tin bệnh nhân và yêu cầu chống gửi trùng. Billing giữ một credit; ảnh gốc được lưu riêng tư. Backend ghi công việc và sự kiện vào cơ sở dữ liệu rồi mới xác nhận tiếp nhận. Lúc này ảnh đang chờ xử lý, chưa có kết quả AI.
>
> Outbox Publisher chuyển công việc sang RabbitMQ. Worker nhận công việc, kiểm quyền, đọc ảnh và gọi AI Core. Cách xử lý bất đồng bộ giúp giao diện không phải giữ một request chờ AI chạy xong, đồng thời hỗ trợ thử lại khi có lỗi tạm thời.
>
> Trong cấu hình demo, ResNet34 APTOS A phân loại DR hoặc không DR. RRWNet RITE phân biệt động mạch, tĩnh mạch; LU-Net xác định đĩa thị để hỗ trợ chọn vùng đo và tính AVR. Frangi hỗ trợ trích xuất mạch. Nếu không đủ điều kiện đo AVR, hệ thống trả không đo được cùng lý do; kết quả DR vẫn có thể được trả về.
>
> Worker kiểm tra đầu ra, lưu kết quả và ảnh chú thích, rồi phát sự kiện hoàn tất. Billing chốt credit theo kết quả xử lý; Notification lưu thông báo và giao push. Người dùng xem kết quả, lịch sử và tải báo cáo qua API có kiểm quyền. Bác sĩ được phân công có thể đánh giá kết quả; đánh giá được lưu riêng, gắn với đúng phiên bản AI.
>
> Ngoài tải ảnh Web, hệ thống có nhánh camera qua NiFi để kiểm dữ liệu thiết bị và chuyển vào cùng luồng Analysis. Bản demo dùng AI thật ở phạm vi nghiên cứu, thanh toán Sandbox và vẫn công khai các chỉ số chưa đo được.

Không cần học thuộc từng câu. Cần nhớ thứ tự: **đăng nhập → kiểm quyền → tiếp nhận ảnh → xếp hàng → AI → lưu kết quả → đối soát credit/thông báo → xem và đánh giá**.

## 2. Luồng chính: một ảnh được tải từ Web

[Sơ đồ tổng quan](diagrams/workflows/00-system-overview.md) · [Sơ đồ tải ảnh](diagrams/workflows/09-bulk-upload.md) · [Sơ đồ Worker](diagrams/workflows/12-worker.md)

| Bước | Thành phần chịu trách nhiệm | Cần giải thích khi thầy hỏi |
|---|---|---|
| 1. Đăng nhập | Web, Firebase, Gateway, Identity, Profile | Firebase chứng minh danh tính; backend tạo/đọc tài khoản và hồ sơ nội bộ. Chưa hoàn tất provision hồ sơ thì Web chưa cho coi phiên nghiệp vụ đã sẵn sàng. |
| 2. Chọn ngữ cảnh | Web và Profile | Phân biệt hồ sơ cá nhân với bệnh nhân phòng khám; quyền phụ thuộc tenant, thành viên, phân công và tài nguyên cụ thể. Backend tự kiểm, không tin quyền do trình duyệt khai báo. |
| 3. Khai báo và tải ảnh | Web và Analysis | Luồng nhiều ảnh hiện tại dùng tạo manifest → PUT từng item → finalize. Kiểm ảnh thật, metadata, hash và khóa chống lặp. |
| 4. Tiếp nhận bền vững | Analysis, Billing, Blob, PostgreSQL | Ghi journal trước các tác động bên ngoài; giữ credit, lưu ảnh riêng tư; ghi job và outbox trong transaction tiếp nhận. Chỉ trả chấp nhận khi có trạng thái bền vững. |
| 5. Phát công việc | Outbox Publisher và RabbitMQ | Publisher đọc sự kiện đã lưu, gửi broker và chờ xác nhận. Có thể giao lặp; backend phải xử lý lặp an toàn. |
| 6. Nhận xử lý | Analysis Worker | Claim lease và token chống worker cũ ghi đè; heartbeat duy trì quyền xử lý. Job đã kết thúc thì không chạy AI lại chỉ vì message được giao lại. |
| 7. Gọi AI | Worker và AI Core | Worker kiểm quyền, đọc original và gọi `POST /api/v1/analyze` bằng service token. AI không tự quản tài khoản, ví hoặc quyền bệnh nhân. |
| 8. Ghi kết quả | Worker, Blob và PostgreSQL | Kiểm contract/phiên bản đầu ra; kiểm quyền lại trước commit; lưu ảnh chú thích và kết quả, trạng thái kết thúc, outbox trong transaction có kiểm lease. Sau đó ACK message. |
| 9. Xử lý hệ quả | Billing và Notification | Hai dịch vụ xử lý sự kiện độc lập: đối soát credit và tạo thông báo. Không cần chờ push xuất hiện mới cho xem kết quả. |
| 10. Trình bày kết quả | Web, Analysis và Profile | Đọc status/result từ backend, kiểm quyền hiện hành. Xem ảnh, lịch sử, review và tải report đều qua đường dẫn được bảo vệ. |

**Các endpoint cần nhớ nếu được hỏi sâu:**

- `POST /api/v1/identity/bootstrap`: đồng bộ danh tính đăng nhập với tài khoản/hồ sơ nội bộ.
- `POST /api/v1/analysis-upload-batches`: tạo manifest tải ảnh.
- `PUT /api/v1/analysis-upload-batches/{batchId}/items/{itemId}`: tải một item.
- `POST /api/v1/analysis-upload-batches/{batchId}/finalize`: yêu cầu tiếp nhận các item đã tải.
- `POST /api/v1/analyze`: Worker gọi AI Core; trình duyệt không gọi trực tiếp.

Các endpoint multipart cũ không thay thế giao thức nhiều ảnh ở trên; một request legacy chỉ mang một ảnh.

## 3. Mỗi thành phần có vai trò gì?

| Thành phần | Câu trả lời ngắn |
|---|---|
| React Web | Giao diện, nhập dữ liệu, tải ảnh và trình bày trạng thái/kết quả. Không tự quyết quyền hay số dư. |
| YARP Gateway | Cửa vào API, định tuyến và kiểm token người dùng; không thực hiện toàn bộ nghiệp vụ thay các service. |
| Identity | Ánh xạ Firebase UID sang tài khoản nội bộ, trạng thái tài khoản, vai trò toàn cục và danh tính dịch vụ. |
| Profile | Hồ sơ, tenant, phòng khám, bệnh nhân, thành viên, phân công bác sĩ và quyết định quyền hiện hành. |
| Analysis | Tiếp nhận ảnh, công việc, phiên bản kết quả, review, báo cáo và khôi phục upload. |
| Analysis Worker | Thực hiện công việc nền và ghi kết quả thuộc miền Analysis. |
| AI Core | Tiền xử lý, kiểm chất lượng, chạy model/thuật toán và trả kết quả theo contract. |
| Billing | Đơn hàng, ví credit, giữ/chốt/hoàn credit và sổ giao dịch. |
| Notification | Inbox thông báo, thiết bị nhận push và việc giao thông báo. |
| PostgreSQL | Nguồn dữ liệu nghiệp vụ bền vững. Mỗi service có schema/trách nhiệm sở hữu riêng. |
| RabbitMQ | Chuyển job và sự kiện bất đồng bộ; không thay cơ sở dữ liệu lưu kết quả. |
| Redis | Cache, khóa và tiến độ có thể dựng lại; không là nơi duy nhất lưu kết quả hoặc sổ credit. |
| Private Blob/Azurite | Lưu bytes ảnh gốc, ảnh chú thích và báo cáo. DB lưu metadata, tham chiếu, phiên bản và hash. |

Cấu hình demo gồm **13 service**: Web, Gateway, năm API, Worker, AI Core và bốn thành phần hạ tầng. Firebase và FCM là dịch vụ bên ngoài. NiFi/Reporting là profile riêng, không thuộc bộ 13 service này.

Chọn kiến trúc tách dịch vụ để có ranh giới trách nhiệm và dễ thay/kiểm thử thành phần. Đổi lại phải giải quyết token nội bộ, lỗi mạng, message lặp và nhất quán cuối cùng; không nên trả lời rằng microservice luôn đơn giản hoặc luôn nhanh hơn.

## 4. Bên trong AI xử lý gì?

[Sơ đồ AI](diagrams/workflows/13-ai-inference.md)

Trong cấu hình tích hợp nghiên cứu của demo, thứ tự xử lý hiện tại là tuần tự; không mô tả thành bốn model chạy song song.

1. **Đọc ảnh và kiểm chất lượng:** decode RGB, đúng loại ảnh và các điều kiện xử lý.
2. **Trích xuất mạch:** Frangi tạo thông tin mạch/overlay; RRWNet RITE tạo dự đoán động mạch và tĩnh mạch.
3. **Định vị đĩa thị:** LU-Net v2 hỗ trợ xác định đĩa thị, suy ra vùng đo Zone B.
4. **Đo mạch:** xử lý mask/nhánh mạch, chọn caliper hợp lệ. Khi đủ sáu động mạch và sáu tĩnh mạch độc lập, tính CRAE/CRVE theo thuật toán đã cấu hình, sau đó AVR = CRAE/CRVE. Không ép đủ số mạch bằng cách tạo số liệu.
5. **Phân loại DR:** ResNet34 APTOS A xử lý ảnh đã bỏ viền đen phù hợp, đệm vuông, resize 384 và chuẩn hóa; trả DR/NO_DR, xác suất và Grad-CAM.
6. **Đóng gói đầu ra:** giữ model/config version và trạng thái từng nhóm kết quả; Worker kiểm contract trước khi lưu.

| Đầu ra | Ý nghĩa đúng |
|---|---|
| DR/NO_DR và xác suất | Phân loại nhị phân của model nghiên cứu; không tự suy ra năm mức ICDR. |
| Grad-CAM | Vùng ảnh ảnh hưởng tới dự đoán; không phải mask tổn thương được bác sĩ gán nhãn. |
| CRAE, CRVE, AVR | Chỉ có giá trị khi đủ điều kiện đo; thiếu điều kiện thì `null` kèm lý do. |
| `risk_available=false` | Chưa có đánh giá nguy cơ khả dụng trong payload nghiên cứu; không đổi thành nguy cơ thấp. |
| `COMPLETED` | Công việc phần mềm đã hoàn tất và lưu kết quả; không phải bác sĩ đã phê duyệt hay AI đúng 100%. |

**Model phục vụ hiện hành:** ResNet34 APTOS A, RRWNet RITE và LU-Net v2. Frangi là thuật toán lọc ảnh. Các checkpoint Kaggle V4/SSL là candidate nghiên cứu, không tự trở thành model đang phục vụ vì đã train xong.

Nếu thầy hỏi độ chính xác: ResNet34 A có kết quả nội bộ **515/529 ảnh đúng, khoảng 97,35%, AUC khoảng 0,9977** trên holdout APTOS đã đánh giá. Không diễn giải thành độ chính xác toàn hệ thống hoặc bảo đảm trên bệnh nhân mới; tính độc lập theo bệnh nhân chưa được xác lập. AVR và kiểm định Iowa vẫn có giới hạn riêng.

## 5. Nhánh camera/NiFi khác Web như thế nào?

[Flow và Sequence NiFi](../nifi/diagrams/README.md)

**Web tải ảnh đi thẳng Gateway/Analysis, không bắt buộc qua NiFi.** Nhánh camera/simulator tùy chọn mới đi qua NiFi:

1. Camera gửi ảnh Base64, metadata và chữ ký thiết bị tới `/ingest/camera` qua ingress HTTPS khi bật profile này.
2. NiFi trích metadata, kiểm FUNDUS, decode JPEG/PNG thật, kiểm kích thước và tính SHA-256.
3. Kiểm HMAC riêng thiết bị, đóng gói multipart và giữ `request_id` làm khóa chống lặp.
4. Sender xin service token từ Identity và gọi `POST /api/v1/analyses/camera` qua Gateway. Backend kiểm registry/delegation cùng quyền, credit và tiếp nhận bền vững.
5. NiFi kiểm receipt 202 có đúng request/device/hash/IDs. Receipt hợp lệ được ghi Reporting; lỗi tạm thời retry có giới hạn, lỗi khác cách ly/đối soát theo loại.
6. Sau tiếp nhận, cùng đi outbox → RabbitMQ → Worker → AI → kết quả. Worker có thể bắt đầu trong lúc Reporting đang ghi receipt.

| Mốc | Xác nhận điều gì? |
|---|---|
| Listener HTTP 200 | NiFi đã nhận request. |
| Analysis HTTP 202 | Backend đã xác nhận tiếp nhận bền vững. |
| Reporting COMMITTED | Ghi receipt Reporting thành công. |
| Analysis COMPLETED | Công việc phân tích đã hoàn tất và lưu kết quả. |

Không đánh đồng bốn mốc. Reporting retry không gửi lại ảnh. Không nói NiFi chạy model AI hoặc đang có mặt trong bộ demo 13 service. Cấu hình EvaluateJsonPath có nhánh unmatched auto-terminate; không khẳng định mọi input sai đều được lưu Quarantine.

## 6. Credit đi theo ảnh như thế nào?

[Giữ/chốt credit](diagrams/workflows/20-credit-settlement.md) · [Đối soát sự kiện](diagrams/workflows/21-settlement-inbox.md)

Ví dụ ví có 10 credit, một ảnh mới cần 1 credit:

| Mốc | Số dư khả dụng | Diễn giải |
|---|---|---|
| Ban đầu | 10 | Chưa tiếp nhận ảnh. |
| RESERVE | 9 | Giữ credit đã làm giảm số dư khả dụng một lần; ghi ledger -1. |
| CAPTURE khi hoàn tất hợp lệ | 9 | Chốt khoản đã giữ, không trừ lần thứ hai; ledger capture có delta 0. |
| RELEASE nếu thất bại đủ căn cứ, reservation còn RESERVED | 10 | Nhánh thay thế capture: trả credit đang giữ. |

Billing nhận terminal event, lưu inbox rồi đối soát với trạng thái authoritative từ Analysis trước khi quyết định. Không hoàn credit chỉ vì quá thời gian hoặc mất response. Thiếu AVR vẫn có thể là kết quả COMPLETED hợp lệ, không tự biến thành thất bại để release.

Mua gói trong demo dùng **Sandbox/TEST**: tạo đơn, callback hợp lệ, cộng credit và ghi ledger chống lặp. Không trình bày như đã tích hợp thanh toán ngân hàng LIVE.

## 7. Các nhánh lỗi thầy dễ hỏi

| Tình huống | Cách hệ thống xử lý / điểm cần nói |
|---|---|
| Bấm gửi hai lần hoặc mất response | Key và fingerprint xác định cùng yêu cầu; replay an toàn. Cùng key nhưng nội dung khác bị conflict. Không khẳng định mọi request upload đều chỉ được gửi một lần. |
| Gửi lại cùng ảnh | Hash kết hợp bệnh nhân, modality và mắt hỗ trợ phát hiện duplicate; trả tham chiếu đã có, không tạo job/reserve mới cho duplicate được nhận diện. |
| F5 hoặc đóng rồi mở Web | Web đọc inventory/status từ server. Không chỉ lưu tiến độ trong biến JavaScript. |
| Không biết upload đã commit chưa | Giữ trạng thái UNKNOWN/đối soát; không báo hoàn tất giả và không xóa/hoàn tiền chỉ vì timeout. |
| RabbitMQ tạm ngừng | Job/outbox đã commit còn trong DB; publisher thử lại. Sau giới hạn chuyển cần can thiệp, không hứa retry vô hạn. |
| Broker giao lại message | Job terminal và lease/fencing giúp chống thực hiện lại tác động; Billing/Notification dùng inbox/dedup phù hợp. RabbitMQ vẫn là at-least-once. |
| Worker chết giữa chừng | Lease hết hạn cho phép cơ chế recovery nhận lại; worker cũ không được commit khi đã mất quyền lease. |
| AI chậm hoặc lỗi mạng/5xx | Có deadline, số lần thử giới hạn và lịch retry bền vững; hết lượt ghi trạng thái lỗi. Không để Web quay tải vô hạn. |
| AI trả 422 | Worker hiện ánh xạ sang LOW_QUALITY. Đây là ánh xạ hiện tại, không có nghĩa mọi nguyên nhân 422 đều là bệnh lý/chất lượng ảnh. |
| Không đo được AVR | Giữ null + lý do, vẫn có thể hoàn tất DR. Không dùng số 0 thay null và không kết luận nguy cơ thấp. |
| Redis mất dữ liệu | DB là nguồn gốc để đọc/khôi phục trạng thái; cache/progress có thể bị chậm hoặc cần dựng lại. |
| Bác sĩ bị thu hồi phân công | Các thao tác đọc/review/tải tệp kiểm quyền hiện hành; không chỉ tin quyền khi bác sĩ mở trang lần đầu. |
| Hai bác sĩ gửi review trên version cũ | Version binding/optimistic concurrency chặn ghi đè mù; client phải đọc lại khi conflict. |
| Push gửi thất bại | Kết quả và inbox đã lưu không mất vì toast không xuất hiện; delivery retry theo loại lỗi. Provider chấp nhận chưa chứng minh người dùng đã đọc. |

Không có một transaction bao trùm mọi service. Transaction cục bộ, journal, outbox/inbox, idempotency và đối soát phối hợp để xử lý những đoạn chưa hoàn tất.

## 8. Các chức năng xung quanh luồng ảnh

| Thầy hỏi | Trả lời theo luồng |
|---|---|
| Phòng khám được sử dụng thế nào? | Đăng ký phòng khám → xét duyệt trạng thái → quản lý thành viên/bệnh nhân → phân công bác sĩ → gửi ảnh theo ngữ cảnh được cấp quyền. Vai trò phòng khám và vai trò toàn cục khác nhau. |
| Bác sĩ nào xem được bệnh nhân? | Cần năng lực/vai trò phù hợp, thành viên phòng khám và phân công hiện hành. Phân công một ca không mặc nhiên cho xem toàn bộ lịch sử bệnh nhân. |
| AI và review có ghi đè nhau không? | AI result có version riêng; review gắn với đúng result/model/version. Bác sĩ đánh giá hoặc yêu cầu chỉnh sửa; không âm thầm thay đầu ra AI gốc. |
| Tải PDF thế nào? | Kiểm quyền, chốt snapshot các result/review/ảnh/hash, tạo report riêng tư; khi tải kiểm quyền và hạn report lại. Snapshot report hiện có thời hạn 15 phút, hết hạn có thể tạo lại nếu còn quyền. |
| Chat hoạt động thế nào? | Consultation gắn bệnh nhân/ca/bác sĩ và phân công. Gửi tin qua REST, nhận sự kiện trực tiếp qua SignalR. Lưu tin trước broadcast; reconnect đọc lịch sử và gộp theo ID. |
| Ai nhận thông báo? | Notification phân giải người nhận hợp lệ từ nghiệp vụ, lưu inbox và tạo delivery job; FCM gửi tới thiết bị đăng ký. Click phải vào route được phép, chưa đăng nhập thì về login. |
| Dữ liệu có công khai không? | Original, annotation và report nằm trong private storage; client lấy qua API có kiểm quyền. Không dựa vào một URL ảnh công khai để bảo vệ hồ sơ. |
| Feedback bác sĩ có train lại ngay không? | Không. Feedback được ghi nhận có truy vết; huấn luyện, đánh giá và chọn model là quy trình riêng. |

Không mô tả chức năng tự liên kết hồ sơ clinic với tài khoản bệnh nhân như đã có endpoint production: hiện chưa có luồng self-service này. Chat demo trên bệnh nhân synthetic đã liên kết sẵn không chứng minh chức năng đó.

## 9. Liên hệ môn Xây dựng phần mềm hướng đối tượng

[Class/state và kiến trúc Worker](analysis_worker_report_architecture.md) · [Thiết kế OOP backend](scrum404_backend_oop_design.md)

| Khái niệm | Ví dụ trong dự án | Cách giải thích |
|---|---|---|
| Đóng gói | Job, reservation, result/review có trạng thái và quy tắc chuyển | Không cho client tự đặt trạng thái thành công hoặc tự đổi số dư; nghiệp vụ kiểm điều kiện trước khi ghi. |
| Trừu tượng hóa | `IJobRepository`, `IAiHttpClient`, `IProfileResolveClient`, `IBlobStorageService` | Luồng nghiệp vụ gọi hợp đồng cần dùng, không phải tự viết SQL/HTTP/Blob cho mọi bước. |
| Đa hình qua interface | Implementation của các port được ghép bằng DI; adapter storage cụ thể | Cùng hợp đồng, cách kết nối hạ tầng có thể khác; test có thể thay dependency bằng đối tượng kiểm thử. Không cần dựng một cây kế thừa sâu để có OOP. |
| Phân tách trách nhiệm | Endpoint → application service → repository/client | Transport nhận/kiểm request; service điều phối; repository/adapter xử lý chi tiết lưu trữ và giao tiếp. |
| Dependency inversion | `JobProcessor` dùng các interface repository/AI/Profile/Blob | Phần điều phối phụ thuộc hợp đồng, cấu hình DI chọn implementation cụ thể. |
| Mẫu thiết kế và cơ chế tin cậy | Repository, adapter, DI, outbox/inbox, state transition | Chỉ ra vấn đề cụ thể từng mẫu giải quyết. Không gọi outbox là một trong 23 GoF pattern. |

**Câu trả lời mẫu:** “Trong `JobProcessor`, nhóm tách việc xử lý nghiệp vụ khỏi AI HTTP client và repository bằng interface. Nhờ vậy phần điều phối kiểm lease, quyền và trạng thái không phải phụ thuộc trực tiếp cách gọi HTTP hay câu SQL cụ thể. Khi kiểm thử có thể thay dependency và mô phỏng lỗi để kiểm nhánh retry.”

## 10. Mười câu ngắn cần trả lời được ngay

1. **Tại sao cần queue?** Tách tiếp nhận khỏi xử lý AI dài; quản lý công việc nền, tải và retry.
2. **Có queue rồi cần outbox làm gì?** Tránh DB đã nhận job nhưng mất bước phát message; lưu ý định phát trong cùng transaction nghiệp vụ.
3. **Hệ thống exactly-once không?** Không. Transport at-least-once; tác động nghiệp vụ được chống lặp bằng key, trạng thái, inbox và lease/fencing.
4. **Ai quyết định quyền?** Backend theo danh tính và quyền tài nguyên hiện hành; Profile giữ ngữ cảnh nghiệp vụ, các API áp dụng quyết định.
5. **Ảnh và kết quả nằm đâu?** Bytes trong private Blob; metadata, result/version, job và tham chiếu trong PostgreSQL.
6. **Có cần NiFi để Web upload không?** Không. NiFi phục vụ nhánh camera tùy chọn.
7. **Model chính là model nào?** Tùy nhiệm vụ: ResNet34 A cho DR, RRWNet RITE cho A/V, LU-Net v2 cho đĩa thị; phối hợp trong AI Core.
8. **COMPLETED có nghĩa kết quả đúng không?** Chỉ là công việc đã xử lý/lưu xong, không thay kiểm định hoặc review.
9. **AVR null có phải nguy cơ thấp không?** Không. Là không có phép đo khả dụng, phải đọc lý do.
10. **Thành công của demo chứng minh gì?** Luồng phần mềm đã kiểm trên môi trường demo; không tự chứng minh production, máy sạch/người nhận khác hoặc độ chính xác lâm sàng.

## 11. Cách dẫn demo khi trả lời

1. Mở đăng nhập và chỉ ra hồ sơ/ngữ cảnh đang dùng.
2. Cho xem số dư credit, chọn ảnh và gửi; giải thích tiếp nhận khác hoàn tất.
3. Mở trạng thái/lịch sử; cho thấy dữ liệu còn khi tải lại trang.
4. Mở kết quả: phân biệt DR, ảnh chú thích, AVR có/không và reason.
5. Với tài khoản bác sĩ đã phân công, mở ca và đánh giá đúng phiên bản.
6. Tạo/tải PDF và cho thấy credit được chốt một lần.
7. Minh họa chat/thông báo nếu đang có sẵn tài khoản và quyền thiết bị.

Chuẩn bị một ảnh đã kiểm chạy được và một ca có chỉ số không khả dụng để giải thích nhánh lỗi nghiệp vụ. Dùng hồ sơ synthetic, không cần tạo mới dữ liệu nhạy cảm để ôn tập.

Nếu cần nói về hạn chế, trình bày cụ thể: phạm vi FUNDUS; DR nhị phân; AVR có thể không đo được và chưa đạt kiểm định Iowa; thanh toán Sandbox; release/performance/máy sạch có các bằng chứng riêng, không suy ra từ việc bấm demo thành công.

## 12. Tài liệu mở khi cần chỉ bằng chứng

- [36 luồng / 72 sơ đồ Activity và Sequence](diagrams/README.md).
- [SAD 4+1](sad_v1.0.md) và [quyết định kiến trúc D1–D6](../adr/ADR-005-shared-design-decisions-d1-d6.md).
- [Sequence và flow camera/NiFi](../nifi/diagrams/README.md).
- [Model DR đang phục vụ](../ai/resnet34_a_only.md).
- [Runbook demo Sandbox/Chat/FCM](../testing/m1_sprint8_demo_runbook.md).

Tài liệu này tổng hợp từ source và sơ đồ đã đối chiếu, không chạy lại hệ thống, không đổi model, cấu hình hoặc trạng thái task Jira.
