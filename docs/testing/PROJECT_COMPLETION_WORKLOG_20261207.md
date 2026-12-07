# Hoàn thiện hệ thống trong lúc chờ RET V2 — 07/12/2026

Nhánh `fix/project-completion-20261207`, phát triển từ `develop` đã có gate Iowa v1.2. Danh sách trong ảnh người dùng được đối chiếu với báo cáo audit ngày 07/12; không tự coi mọi giới hạn nghiên cứu hoặc điều kiện cần máy khác là lỗi đã sửa bằng mã.

## Phạm vi và tiến độ

| Mục | Xử lý / bằng chứng hiện tại |
|---|---|
| Iowa / SCRUM-373 | Đã merge develop trước đợt này: `PASS_RESEARCH_WITH_LIMITATIONS`, đúng phạm vi 35/40 được chủ dự án chấp nhận. Không thay model. |
| Nền mã và CDS | Đã hợp nhất 9 commit sơ đồ/camera/CDS/research đang tồn tại vào nhánh sửa này để đối soát cùng nền; chưa tự merge develop toàn bộ đợt sửa. |
| API / CI | Sửa nullable object trong hai alias AI bằng union null rõ ràng; fixture membership được validate theo Profile, UUID ví dụ hợp lệ. Tách hai artifact W1 đã tiến hóa vào snapshot đúng commit/hash gốc. Validator hiện hành kiểm 10 OpenAPI, 27 REST + 4 event + 1 job fixture, 79 embedded examples và 31 hash W1. Thêm regression CI. |
| Danh bạ clinic | Đã thêm trang trước/tiếp, offset 100, reset khi đổi tìm kiếm/clinic, hủy request cũ; test có 101 hồ sơ. Thu hồi quyền dọn chi tiết đang mở. |
| Worklist bác sĩ | Tìm tên phía server thông qua Profile assignment, lọc trước khi phân trang, vẫn recheck từng ca. Cursor gắn bác sĩ/clinic/hash của query, không nhúng tên bệnh nhân. Đã qua kiểm thử cả DB, API client và web; 501 phân công được đọc qua nhiều trang, không bị cắt ở 500. |
| Backup theo lịch | Chủ dự án đã cho phép cài và chạy thử. Đã cài tác vụ `AURA-DailyBackup-RetinalScreening` lúc 02:00, limited current user, StartWhenAvailable, giữ 14 ngày. Lượt chạy Windows kết thúc 0; backup mã hóa 371.523.992 byte + HMAC. Khóa/kết nối ở DPAPI của Windows, không ở Git/command arguments. |
| Restore thực | Đã khôi phục backup thật vào hai container mới cùng máy: 77 bảng, 1.355 private objects, SHA từng object được kiểm trước/sau upload; 133,95 giây. Không sửa DB/kho ảnh demo. Đây không phải kiểm máy vật lý khác. |
| Hiệu năng | Đã đo theo quyền dùng phiên TEST/Firebase và ảnh Iowa thật. AI warm p95 xử lý 39,71 giây, chưa đạt 20 giây. Dashboard bác sĩ warm p95 HTTP 1,96 giây; dashboard clinic 1,42 giây. Đo Analytics PostgreSQL với 10.000 phân tích/2.000 tài khoản/20 reader đạt dưới 3 giây trong phạm vi repository/service. Chi tiết ở dưới. |
| Feedback → model | API/UI/export và công cụ train/rollout có sẵn. Export nghiên cứu hiện chỉ có chỉ số ẩn danh, chặn raw mask vì chưa có nguồn chấp thuận. Không biến review TEST/SYNTHETIC hoặc comment tự do thành ground truth. Cần vòng tuyển nhãn có quyền sử dụng/thẩm định trước khi train model từ feedback thật. |
| RET V2 / FR-3 toàn phạm vi | Đang train ngoài máy; chờ artifact và đánh giá so V1. Không promote CAD/stroke yếu hoặc chuyển nhãn tiền sử thành dự báo biến cố. |
| Bàn giao máy khác / uptime dài hạn | Còn cần người nhận/môi trường khác và cửa sổ theo dõi phù hợp. Chỉ ghi đúng các kiểm local/fixture thực hiện được. |

## Kiểm thử và đo lường đã thực hiện

| Phép kiểm | Kết quả | Phạm vi thực tế |
|---|---|---|
| Backend Analysis toàn bộ | 569 passed, 1 skipped ở lượt chung | Bài hiệu năng cần biến môi trường riêng được chạy tiếp bên dưới; không tính skip thành pass. |
| Analytics SCRUM-402 | 1 passed riêng | PostgreSQL 17.12, 10.000 phân tích, 2.000 tài khoản, 20 reader đồng thời, 5 vòng. Query p95: summary 882,07 ms; trends 181,18 ms; history 100,21 ms. Service p95: summary 782,78 ms; trends 102,66 ms. Profile authority là fixture cục bộ; không phải thời gian tải giao diện. |
| Profile / tìm tên | Kiểm thử DB hồi quy passed | Kiểm phân công đúng bác sĩ/clinic, thu hồi quyền, ký tự `%` là ký tự tìm kiếm thường và phân trang. |
| Web toàn bộ | 629 passed, 5 skipped | Năm bài replay artifact APTOS/rollout cần thư mục input ngoài repo, không thay bằng dữ liệu giả để tuyên bố pass. |
| TypeScript | `tsc -b` passed | Kiểm kiểu cho toàn bộ bản web mới. |
| AI / registry / Iowa | 57 passed | Pipeline tích hợp, null AVR, giới hạn clinical risk, artifact handoff, registry và đối chiếu bằng chứng Iowa riêng tư. Không train lại hay chạy lại benchmark 40 ảnh trong lượt này. |
| API contract | PASS | 10 OpenAPI; 27 REST + 4 event + 1 job fixture; 79 embedded examples; 31 hash W1 bất biến; 2 regression test. |
| Sơ đồ | Catalog/source/budget/FR coverage PASS | Đồng bộ 36 luồng/72 bản HTML. Hai hình doctor-review đổi nội dung đã xuất SVG và kiểm hiển thị trực tiếp; các hình còn lại giữ hình học cũ. |
| Build production và triển khai | PASS | Ba image Profile/Analysis/Web build từ commit `0d8d539d1830081a321f5c5bb026f45db09817f5`; health HTTPS đều 200. Model/AI image, volumes và số bản ghi nghiệp vụ không thay đổi khi triển khai. |
| Giao diện demo trực tiếp | PASS | Edge, Firebase TEST thật, gateway/Profile/Analysis thật; không mock request hoặc bỏ TLS. Điều khiển phân trang và tìm tên danh bạ có phản hồi server. Worklist tìm đúng một ca chờ và tên không khớp trả rỗng; không có page error. |

### Độ trễ trên bộ demo thật

Gửi 21 request AI tuần tự qua HTTPS xác minh chứng chỉ: request đầu của lượt đo được ghi riêng, 20 request warm dùng image1–image10 Iowa lặp hai vòng. Toàn bộ trả HTTP 200; không thay model, không gửi ảnh ra ngoài máy và không sửa kết quả đã lưu. Ảnh Iowa native lớn, khoảng 2392×2048 px. Đây là cohort tải đo, không đại diện mọi kích thước ảnh.

- Warm HTTP: median 29,07 giây; p95 nearest-rank 40,20 giây; max 42,40 giây.
- Warm xử lý do AI báo: median 28,65 giây; p95 39,71 giây; max 41,70 giây. **NFR 10–20 giây chưa đạt trong cấu hình CPU này.**
- Request đầu: HTTP 70,63 giây. Service đã hoạt động trước đó; không gọi đây là phép đo process cold-start chuẩn.
- Pipeline cố ý chạy Frangi trước neural inference để các mảng ảnh lớn không cùng chiếm RAM với CNN. Không thêm suy luận song song hoặc hạ độ phân giải để ép đạt thời gian mà thiếu đo RAM/sai số mới; pin model và nguồn AVR của gate Iowa được giữ nguyên.
- Dashboard bác sĩ: 20 request warm qua HTTPS loopback IPv4, median 1,29 giây, p95 1,96 giây khi AI đang chạy. Dashboard clinic: 20 warm, median 1,21 giây, p95 1,42 giây sau cập nhật, không có tải AI đồng thời ở lượt này. Tài khoản TEST mang tên `admin` ban đầu không có scope, trả 403; đã giữ log và tìm đúng tài khoản TEST có membership `CLINIC_ADMIN` sẵn để đo thành công, không cấp thêm quyền. Chưa đo positive-control dashboard tổng hợp `SYSTEM_ADMIN`; không dùng số clinic thay cho toàn hệ thống.
- Readiness web/AI có 98/98 probe thành công trong cửa sổ đo ngắn; **không chứng minh uptime 99% dài hạn**.

Hai lượt đầu của công cụ đo có request thiếu khoảng ngày và sai casing `eye_side`, hoặc thêm độ trễ IPv6 fallback từ client `localhost`. Đã sửa harness và giữ log cũ; không dùng các lượt này làm bằng chứng lỗi ứng dụng hay SLA.

## Bằng chứng riêng tư

Trong `.review-evidence/project-completion-20261207/`: `backup-setup.json`, `actual-restore.json`, `actual-restore.log`, logs contract/web/backend. Tệp chứa tokens, khóa, dump hoặc dữ liệu riêng tư luôn ở ngoài Git.

Backup vận hành dùng bản script tại `C:\Users\nguye\.aura\ops\backup-20261207`, tách khỏi vòng đời worktree Git; thư mục được giới hạn quyền tài khoản hiện tại và SYSTEM. Backup tại `C:\Users\nguye\.aura\backups\daily-retinal-screening`. Tác vụ chạy khi máy/tài khoản/Docker sẵn sàng; không cam kết backup trong lúc máy tắt. DPAPI hiện gắn với tài khoản Windows, cần quy trình giữ khóa riêng trước khi bàn giao sang máy khác.

SHA-256 của archive backup đã restore: `508d36c97d2a544d1f6a6caba81cdb7d96ef80cbb559d4a2cc1c266f2e931241`. Restore không dùng lại DB/storage demo; hai container kiểm thử đã được gỡ sau thu bằng chứng. Không chạy prune volumes dùng chung.

## Bộ demo sau cập nhật và cách bàn giao

- Địa chỉ giữ nguyên: `https://localhost:5320`. Compose project `aura-retinal-screening`, 13 dịch vụ ứng dụng đều chạy; profile camera riêng được giữ nguyên. CA đã được chủ dự án chọn giữ lại để demo.
- Chỉ cập nhật `profile-api`, `analysis-api`, `aura-web` cùng nhau vì giao thức tìm tên phụ thuộc cả Profile và Analysis. Worker, Identity, Billing, Notification, gateway, DB, broker, storage và model AI giữ image cũ đã chạy.
- Cấu hình trước cập nhật và ba image cũ được giữ để rollback; không hạ DB hay viết lại báo cáo đã lưu. Cấu hình vận hành riêng tư hiện hành đã đồng bộ sang bản mới.
- Tạo thêm đúng một ca phân tích TEST từ Iowa image19 trên bệnh nhân TEST đã được phân công để có positive control đang chờ duyệt. Luồng upload → worker → AI thật trả `COMPLETED`, nonmock, `PENDING`; không đổi kết quả hoặc xác nhận/chỉnh sửa bác sĩ cũ. Đây không phải nhãn bác sĩ hay bằng chứng lâm sàng mới.
- Mã đã chốt trên `fix/project-completion-20261207`; lượt này chưa merge nhánh vào `develop`, không tự đổi trạng thái Jira. Nhánh chứa phần tích hợp CDS/camera/tài liệu đang thiếu ở nền develop trước đó và các bản sửa nêu trên. Không ghi đè các thay đổi chưa commit ở checkout làm việc cũ của chủ dự án.

## Vòng feedback → model: điều kiện để nghiệm thu thật

1. Bác sĩ lưu feedback kèm result/model/review version. Comment là đầu vào rà soát, chưa phải nhãn huấn luyện.
2. Chỉ chọn ca có căn cứ cho phép dùng nghiên cứu và nguồn ảnh/mask hợp lệ. Research export hiện là bảng chỉ số ẩn danh; yêu cầu xuất raw mask vẫn bị từ chối khi thiếu nguồn chấp thuận.
3. Người tuyển nhãn chuyển nhận xét thành mask/nhãn có schema, kiểm chất lượng và lưu nguồn gốc. Không đưa tài khoản TEST, dữ liệu SYNTHETIC hoặc nhãn giả `PSEUDO_MODEL` vào tập ground truth bác sĩ.
4. Khóa inventory/split, tránh chồng train/validation/holdout; train candidate riêng, đối chiếu V1/serving trên cùng tập chưa dùng chọn cấu hình. Không dùng nút xác nhận của bác sĩ để tự train hay tự promote.
5. Chỉ rollout artifact đã qua kiểm hash, hợp đồng, CPU/RAM, kết quả và phạm vi khoa học được chấp nhận; giữ registry, audit và bản rollback. RET V2 cũng đi qua các bước này sau khi có gói kết quả.

Mã phần mềm hỗ trợ các bước riêng đã có; **chưa nghiệm thu một vòng train từ nhãn feedback thật** khi chưa có dữ liệu được phép dùng và bộ nhãn đã tuyển. Đây là đầu vào còn thiếu, không phải một vòng tự học đang chạy ngầm.

## Công việc còn cần đầu vào hoặc môi trường khác

1. Nhận artifact RET V2, so V1 và quyết định riêng từng nhánh; chưa kích hoạt CAD/stroke thiếu bằng chứng.
2. Cung cấp bộ nhãn feedback có quyền sử dụng và tuyển nhãn chuyên môn để chạy vòng huấn luyện thực.
3. Đo/tối ưu tiếp NFR AI trên cấu hình triển khai mục tiêu; phép đo hiện tại chưa đạt 20 giây. Dashboard tổng hợp SYSTEM_ADMIN cần phép đo riêng nếu nghiệm thu phạm vi đó.
4. Người nhận chạy cài/restore trên máy khác với quy trình giữ khóa và theo dõi uptime đủ dài. Restore vào container mới cùng máy chỉ xác minh phần local.
