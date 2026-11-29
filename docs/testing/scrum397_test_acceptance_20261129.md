# SCRUM-397 — candidate TEST, đối soát ngày 29/11/2026

Phạm vi nghiệm thu là phần mềm môn học V2 FUNDUS + Sandbox, với trạng thái
unavailable rõ ràng. Đây không phải nghiệm thu lâm sàng/production. SCRUM-373 vẫn
OPEN, OCT vẫn DEFERRED. Không promote RRWNet V4 hoặc đổi model từ nhánh AI khác.
Các mốc kế hoạch 20, 25 và 28/11 được giữ nguyên; bằng chứng này ghi nhận kiểm tra
muộn ngày 29/11, không chứng minh đã đạt feature freeze đúng ngày 20/11.

## Thay đổi để đóng gate

- Web có image production Nginx không đặc quyền, proxy API/SignalR cùng origin và
  reload được route SPA. Build không lấy `.env`, node_modules hoặc dữ liệu nghiên cứu.
- Manifest/gate kiểm tra cả image ID và labels revision/tree đúng candidate sạch.
  Image cũ hoặc thiếu nhãn không thể thay thế image của candidate.
- Kiểm thử live tìm được lỗi worklist: Profile trả 404 cho clinic không tồn tại,
  adapter Analysis lại chuyển thành 503 retryable. Client dùng chung đã sửa, giữ
  nguyên 401/403 và chỉ coi lỗi dependency là retryable. Contract và test cập nhật.

## Bằng chứng đã quan sát

| Hạng mục | Kết quả/phạm vi |
|---|---|
| Analysis sau sửa adapter | 508/508 PASS, 0 skip; bốn trường hợp 401/403/404/500 |
| Gate regression | 13/13 PASS, có kiểm tra candidate/image khác nguồn |
| Contract Analysis | OpenAPI validator nghiêm ngặt PASS |
| AI image | 64 file nguồn/config/script khớp hash; 29 phiên bản package đã khóa khớp |
| Pipeline thật | Gateway, Firebase dev, Profile, Billing, Analysis, RabbitMQ, Worker, AI, PostgreSQL, private Azurite, Redis |
| Hai ảnh native | IM000001 và IM000024: COMPLETED; isMock=false; 2 kết quả, 8 annotation, 0 trùng, 1 attempt/job |
| Ảnh chất lượng thấp | IM001031: LOW_QUALITY; không sinh kết quả AI giả |
| AVR | Một ca có AVR, một ca null + INSUFFICIENT_SIX_VESSEL_SETS; không suy ra nguy cơ thấp |
| Credit TEST | 3 RESERVE, 2 CAPTURE, 1 RELEASE; số dư 100 → 98; upload/finalize replay không nhân đôi |
| Vai trò trên deployment | PATIENT đọc kết quả/PDF của mình; SYSTEM_ADMIN đọc accounts/analytics và duyệt clinic; CLINIC_ADMIN đọc membership; DOCTOR đọc worklist; có kiểm tra từ chối admin/clinic khác và thu hồi quyền với cùng bearer |
| Inbox quản trị | Quyết định clinic qua Profile → Notification thật; generic title/own target, không lộ reason riêng |
| PDF | Tạo/tải PDF từ kết quả AVR null; anonymous bị 401 |
| Web thật | Production SPA + Firebase session + API thật, không MSW: null AVR/reason, không nhãn nguy cơ lâm sàng, ảnh Grad-CAM có bảo vệ 224px, batch 3/3 kết thúc 100% |

Số đo AI hai ảnh là 74,109.44 ms cold và 65,853.60 ms warm. Đây chỉ là timing
smoke (một mẫu warm), không phải benchmark p95 đủ cỡ mẫu hoặc bằng chứng độ chính xác.
Quyền bác sĩ trong kiểm thử là fixture phần mềm trong DB TEST riêng; không tạo
nhãn hay quyết định chuyên gia lâm sàng cho dữ liệu nghiên cứu.

Các kết quả thành phần trước đó vẫn được giữ với phạm vi riêng: M1 53/53,
Billing 32/32, Worker 37/37, Profile HTTP 21/21 + DB 47/47, Notification 27/27,
consultation sáu nhóm, Vitest 574/574, browser mock 16/16, AI Sprint 6 15/15,
registry bốn cohort, migration fresh/upgrade 45 bước. Mock/socket spy không được
gọi là nhận push trên thiết bị. NiFi/TLS live drill và FCM thiết bị không chạy lại;
nguồn/bằng chứng cũ được ghi rõ trong runbook Sprint 6, không đổi ngày kiểm thử.

## Danh tính và bàn giao

Candidate cuối phải có đúng một Git SHA/tree sạch. Tất cả chín image ứng dụng
được build với labels `org.opencontainers.image.revision` và `org.aura.source-tree`;
manifest lưu image IDs, model bytes/hash, contract/config/dependency và migration
plan cùng các bằng chứng/TRX. AI được đóng gói từ nguồn hiện tại trên lớp thư viện
CNN cache có ID đã kiểm tra; package lock và nguồn image được đối chiếu lại.

Credential, service registry chứa secret, Firebase session và resolved compose
giữ ngoài Git. Gói chứng cứ chỉ xuất danh sách file được chọn, không xuất thư mục
private hoặc model/data ảnh hàng loạt.

Sau khi build/deploy image đúng SHA, chạy `scripts/release/create_candidate_manifest.py`
với mode TEST, đủ `--image`, `--model-artifact`, `--evidence`, bốn nhóm `--trx` và
`--require-release`; tiếp theo chạy `scripts/release/verify_sprint7_entry_gate.py`
với `--candidate-manifest ... --strict`. JSON cuối trong gói chứng cứ là quyết
định gate; kết quả thành phần hoặc văn bản này không thay thế lệnh strict.

Không merge develop hoặc tự chuyển trạng thái Jira trong lượt nghiệm thu này.
Tự review thay đổi: adapter giữ ranh giới phân quyền; contract/caller thống nhất;
Docker build không lấy credential; image/candidate sai nguồn bị từ chối.

## P2 không chặn được ghi nhận

Child batch của item-upload có thể ghi warning Redis progress chưa được khởi tạo
trước lần đọc progress. Database là nguồn quyết định trạng thái, batch web vẫn
kết thúc 100%, không ảnh hưởng ledger trong kiểm thử. Owner M1; hướng xử lý tiếp
là khởi tạo cache chủ động cho child batch. Không có P0/P1 mở trong defect log của
candidate này; các giới hạn khoa học nêu trên vẫn được giữ nguyên.
