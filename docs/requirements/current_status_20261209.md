# Đối chiếu yêu cầu hiện hành — 09/12/2026

Nguồn yêu cầu: đề tài SP26SE025 do chủ dự án cung cấp (39 FR + 23 NFR), SRS v0.2 và sửa đổi NFR-9 được chấp nhận. Nền mã `develop@992f7e6`; các thay đổi bổ sung ở `fix/project-readiness-20261209` (commit `31886c8`) đã merge vào develop ngày 09/12/2026, chưa push remote. Bản Docker vẫn từ `476de67` (992f7e6 chỉ tài liệu), chưa tự rollout web của nhánh fix.

Đây là đối chiếu implementation/bằng chứng, không thay đổi scope hoặc trạng thái Jira. “Có triển khai” không có nghĩa toàn bộ test đã chạy trên cùng candidate/máy nhận. Kết quả test của đợt sửa xem [biên bản nhánh](../development/project_readiness_fixes_20261209.md).

**Mục tiêu đề tài:** dùng ảnh võng mạc để hỗ trợ sàng lọc bất thường/nguy cơ và cho bác sĩ đối chiếu, xác nhận/chỉnh sửa. Chỉ số mạch là một phần của CDS. Kết luận bệnh giả lập có nhãn phục vụ trình diễn, không phải mô hình đã cải thiện hay bằng chứng hoàn thành FR-3.

## 39 yêu cầu chức năng

| ID | Trạng thái / phạm vi | Đối chiếu hiện hành |
|---|---|---|
| FR-1 | Có triển khai | Đăng ký email, đăng nhập email/Google; kiểm phiên qua Identity/Profile. |
| FR-2 | Một phần phạm vi | Upload đơn/bulk FUNDUS JPEG/PNG; OCT bị từ chối rõ, còn DEFERRED. |
| FR-3 | PARTIAL — nghiên cứu | DR thật; số đo mạch khi đủ điều kiện; V1/HTN tín hiệu nghiên cứu, CAD V2 gợi ý xem lại, stroke withheld; clinical risk chưa kiểm định. Kết luận giả lập không hoàn thành FR-3. |
| FR-4 | Có triển khai nghiên cứu | Ảnh gốc, mask/overlay, Grad-CAM; không tự coi heatmap là mask tổn thương lâm sàng. |
| FR-5 | Có triển khai nghiên cứu | Khuyến nghị/cảnh báo theo từng đầu ra thật, thiếu phép đo và CAD; API/web/PDF cùng quy tắc; không tự gán mức nguy cơ hoặc điều trị. |
| FR-6 | Có triển khai | Lịch sử cá nhân và lịch sử bệnh nhân phòng khám, có phân trang/kiểm quyền. |
| FR-7 | Có triển khai | PDF/CSV và snapshot có phiên bản. PDF kịch bản là đường riêng, có nhãn từng trang. |
| FR-8 | Có triển khai | Hồ sơ cá nhân và thông tin y tế; kiểm version/xung đột khi lưu. |
| FR-9 | Có bằng chứng local | Inbox/FCM; foreground/background/click thật đã kiểm ở các lượt local trước. |
| FR-10 | Có bằng chứng local | Chat với bác sĩ có assignment; đọc/gửi/reconnect/revoke/regrant đã kiểm local. |
| FR-11 | SANDBOX | Mua/gia hạn theo luồng TEST, không chuyển tiền LIVE. |
| FR-12 | Có triển khai | Lịch sử order/ledger, credit/usage; replay không thanh toán hai lần. |
| FR-13 | Có triển khai; bổ sung UI | Doctor workspace chỉ đọc bệnh nhân được phân công; giao diện quản trị phân công mới trên nhánh fix này, chưa rollout Docker. |
| FR-14 | Có bằng chứng live | Bác sĩ xem đầu ra AI, ảnh và nguồn model; ca mới ngày09/12 đã kiểm. |
| FR-15 | Có bằng chứng live | Xác nhận/chỉnh sửa có version, không ghi đè AI; review kịch bản lưu riêng. |
| FR-16 | Có bằng chứng live | Lưu nhận định/khuyến nghị bác sĩ; đọc lại và đưa vào PDF. |
| FR-17 | Có triển khai | Lịch sử/xu hướng chỉ số có thể null; cần đọc model/config và đơn vị từng ca. |
| FR-18 | Có triển khai | Tìm ID/tên trên server trước phân trang, lọc trong phạm vi assignment; không biến AI thiếu risk thành LOW. |
| FR-19 | Có feedback; chưa nghiệm thu vòng train | Có API/UI/export. Nhãn feedback dùng train cần consent/quyền sử dụng, tuyển nhãn, đánh giá và rollout riêng; không tự học từ nút xác nhận. |
| FR-20 | Có bằng chứng local | Chat hai chiều có kiểm quyền hiện hành, xử lý reconnect/revocation. |
| FR-21 | Có triển khai | Doctor activity/analytics; kiểm theo scope, không dùng số liệu lâm sàng giả lập. |
| FR-22 | Có triển khai | Form đăng ký clinic và admin phê duyệt; không coi form đăng ký là xác minh giấy tờ thực tế tự động. |
| FR-23 | Có triển khai; bổ sung UI | Registry bệnh nhân/membership/invitation; UI phân công, thu hồi và chuyển bác sĩ qua API hiện có. Liên kết tự phục vụ hồ sơ clinic với tài khoản bệnh nhân chưa có. |
| FR-24 | Có bằng chứng batch lịch sử | Upload nhóm, per-image state, queue/settlement; có 100 ảnh native đã chạy, chưa đại diện hiệu năng bản cuối. |
| FR-25 | Một phần về nguy cơ AI | Báo cáo clinic có; nguy cơ phải từ nguồn hợp lệ/bác sĩ, không suy từ điểm AI chưa kiểm định. |
| FR-26 | Có triển khai | Campaign report/export có scope từng bệnh nhân; các lỗi audit05/12 đã được vá, không ghi lại là lỗi đang mở. |
| FR-27 | Có triển khai | Clinic usage và entitlement/credit. |
| FR-28 | SANDBOX | Gói tổ chức TEST; production payment ngoài release môn học. |
| FR-29 | Một phần về nguy cơ AI | Alert/rules có và có thể dùng mức do bác sĩ ghi; chưa tự dự báo nguy cơ bệnh hệ thống đã kiểm định. |
| FR-30 | Có triển khai theo policy | Export thống kê pseudonymized; không cấp raw image/mask train khi thiếu căn cứ cho phép. |
| FR-31 | Có triển khai | Admin quản lý account/trạng thái; không wildcard quyền PHI. |
| FR-32 | Có triển khai | Global/clinic roles, resource authority và thu hồi quyền. |
| FR-33 | Có cấu hình; train thực chưa nghiệm thu | Versioned config/threshold/rollback; không tự promote candidate hoặc tự train từ feedback. |
| FR-34 | Có triển khai SANDBOX | Quản lý catalog/giá/package có version và billing TEST. |
| FR-35 | Có triển khai; chưa đo đủ | Dashboard usage/revenue/AI performance; chưa có phép đo positive-control SYSTEM_ADMIN cho bản cuối. |
| FR-36 | Một phần về nguy cơ AI | Counts/error/metrics có; risk distribution chỉ dùng nguồn được phép, không trộn kịch bản. |
| FR-37 | Có controls; chưa nghiệm thu đầy đủ vận hành | Audit/privacy/retention/erase/export và restore reconcile; không tự khẳng định tuân thủ đầy đủ luật y tế. |
| FR-38 | Có triển khai | Approve/suspend clinic, ràng buộc authority theo trạng thái. |
| FR-39 | Có triển khai | Safe versioned templates/device subscriptions; cần diễn lại chính sách/delivery nếu nghiệm thu toàn bộ trên máy nhận. |

## 23 yêu cầu phi chức năng

| ID | Trạng thái / phạm vi | Đối chiếu hiện hành |
|---|---|---|
| NFR-1 | NOT MET trên CPU demo | AI median28,65s, p95 xử lý39,71s (07/12); ca mới09/12 28,95s, chưa đạt10–20s. |
| NFR-2 | Có bằng chứng lịch sử; cần final acceptance | Đã chạy100 ảnh native với1/4 worker; không lấy kiểm admission thay cho tất cả throughput bản cuối. |
| NFR-3 | PARTIAL bằng chứng | Dashboard doctor p95HTTP1,96s, clinic1,42s; chưa toàn bộ UI/network/SYSTEM_ADMIN. |
| NFR-4 | NOT_TESTED dài hạn | Probe local/ngắn không chứng minh uptime>=99%. |
| NFR-5 | Có triển khai | Quality/error/retry rõ ràng và giữ originals; không gán số đo giả khi fail. |
| NFR-6 | Đã sửa và kiểm chạy tác vụ thật | Lỗi09/12 02:00: executable Codex WindowsApps bị gỡ. Đổi PowerShell ổn định, task02:00/StartWhenAvailable/IgnoreNew/current-user, chạy thử exit0; máy/tài khoản/Docker phải sẵn sàng. |
| NFR-7 | Kiến trúc hỗ trợ; chưa đủ tải nghiệm thu | Có scale worker/AI admission; chưa chứng minh SLO ngang trên phần cứng mục tiêu. |
| NFR-8 | PARTIAL bằng chứng | Benchmark10.000 analyses/2.000 accounts/20 reader là dữ liệu và tải giới hạn; chưa chứng minh toàn hệ thống không suy giảm ở tải triển khai mục tiêu. |
| NFR-9 | AMENDED; có bằng chứng local | User chấp nhận XTS-AES128; C/D100% Protection On kiểm01/12, TLS xác minh09/12. Cần gắn security scan đúng final images, không tái dùng scan cũ làm scan mới. |
| NFR-10 | PARTIAL quy trình | Có controls bảo mật/riêng tư; chưa đủ đánh giá vận hành/yêu cầu pháp lý môi trường y tế thật. |
| NFR-11 | PARTIAL dữ liệu | Public dataset manifests/provenance có; feedback train cần phép dùng, de-identification và kiểm trùng/độc lập bệnh nhân. |
| NFR-12 | Có triển khai | RBAC + resource/assignment hiện hành; UI không cấp quyền, server luôn kiểm lại. |
| NFR-13 | PARTIAL nghiệm thu | Responsive/keyboard/component/browser checks có; manual assistive-tech toàn hành trình chưa đầy đủ. |
| NFR-14 | PARTIAL phạm vi đo | Luồng gửi ảnh từ bệnh nhân đã chọn có shortcut; cần thống nhất điểm bắt đầu và kiểm<=3click đầy đủ trên bản nhận. |
| NFR-15 | Nghiên cứu | Nguồn/geometry/giới hạn giải thích rõ; không có kiểm định lâm sàng cho heatmap/nguy cơ. |
| NFR-16 | PARTIAL nghiệm thu | Versioned registry/atomic state/rollback có; chưa chứng minh zero-downtime dưới tải. |
| NFR-17 | Có triển khai | Microservices/common contracts/migrations; đồng bộ tài liệu hiện hành thay cho dùng snapshot cũ. |
| NFR-18 | Có thành phần; cần final acceptance | Audit/redaction/outbox và monitoring profile có; chưa thay kiểm trace/alert-delivery toàn hệ thống dưới tải bằng health check. |
| NFR-19 | PARTIAL thiết bị | Simulator/NiFi/delegated cloud upload có; chưa diễn tập camera vendor thật. |
| NFR-20 | Có PDF/CSV; chuẩn y tế hoãn | DICOM/FHIR DEFERRED; đề tài ghi chuẩn y tế where possible, không yêu cầu mọi định dạng. |
| NFR-21 | Có bằng chứng live | AI REST có service auth/contract, worker gọi engine thật. |
| NFR-22 | Có triển khai nghiên cứu | Mask/annotated vessels/Grad-CAM thật; không là bản đồ tổn thương đã thẩm định. |
| NFR-23 | Có bằng chứng live | Model/config/threshold/result/review/report snapshot pinning và hash đã đối chiếu09/12. |

## Nghiệm thu và hạn chế còn mở

- Chốt phạm vi môn học: FUNDUS, tài chính Sandbox, CDS nghiên cứu; OCT/production payment hoãn; Flutter là tùy chọn, không là phần thiếu bắt buộc.
- Iowa/SCRUM-373 đã PASS_RESEARCH_WITH_LIMITATIONS theo quyết định của chủ dự án:35/40 đo được,5 unavailable, bias+0,01359013, MAE0,06818635. Không gọi đây là xác nhận đo đúng trên mọi ảnh hoặc kiểm định bệnh.
- Giữ nguyên ResNet34 A, RRWNet RITE, LU-Net, Frangi, systemic V1 chính và CAD V2 bổ sung. Không chuyển null thành LOW, không dùng kết luận kịch bản vào analytics/feedback/ground truth.
- Cần người nhận khác cài/restore trên máy/VM sạch, khóa candidate/source/images/model/migration và ký đúng phạm vi; restore container mới cùng máy chưa đáp ứng bước này.
- M1 resolver dưới tải còn p95 6,51/5,83ms so ngưỡng5ms (02/12); chủ dự án hoãn đo lại. Không đổi ngưỡng hoặc tự ký PASS.

## Nguồn bằng chứng

- [Lượt live upload → AI → review → hai PDF09/12](../development/simulated_conclusions_demo_rollout_20261209.md).
- [Đo hiệu năng, backup/restore và các bản sửa07/12](../testing/PROJECT_COMPLETION_WORKLOG_20261207.md); lỗi scheduler phát hiện09/12 và sửa ở biên bản nhánh mới.
- [Chat/FCM local R2](../development/m1_sprint8_local_completion_20261204_r2.md).
- [Gate Iowa hiện hành](../benchmarks/w8_current_serving_registry_v1.2.json) và [sửa đổi NFR-9](nfr9_xts128_amendment_20261130.md).
- [RTM v0.2](requirements_traceability_matrix_v0.2.md) giữ bảng bằng chứng lịch sử; các số0 VERIFIED/53 PARTIAL/8 PLANNED không phải thống kê trạng thái hiện tại.
