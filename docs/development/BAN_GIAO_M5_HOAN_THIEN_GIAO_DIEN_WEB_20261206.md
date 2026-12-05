# BÀN GIAO M5 — HOÀN THIỆN GIAO DIỆN WEB AURA

**Ngày bàn giao:** 06/12/2026. **Người thực hiện:** M5. **Mục tiêu:** giao diện thống nhất, đẹp mắt, dễ tìm chức năng và có bố cục nút rõ ràng trên máy tính lẫn điện thoại.

## 1. Bản mã nguồn phải sử dụng

Bắt đầu từ `origin/develop` sau khi đồng bộ bản sửa toàn dự án `e8e34a2` và giao diện M5 đến `60d02bd`. Lấy SHA develop mới nhất khi bắt đầu; không làm tiếp từ checkout cũ chỉ có một trong hai phần.

```powershell
git fetch origin
git switch develop
git pull --ff-only origin develop
git switch -c feat/m5-web-ui-polish
```

Nếu đang có thay đổi chưa commit, lưu công việc trên nhánh hiện tại trước; không dùng reset/clean để bỏ mã nguồn. Khi chỉ sửa lỗi có thể dùng nhánh `fix/m5-...`. Không tạo nhánh `codex/`.

**Phần M5 đã có:** design system xanh ngọc, trang chủ/đăng nhập mới, dashboard theo vai trò, WorkspaceShell, bộ icon, thiết kế phòng khám/bác sĩ/admin, thanh toán, thông báo và chat nhanh. Giữ và hoàn thiện các phần này; không dựng lại một bộ giao diện song song.

**Phần chức năng đã sửa và cần bảo toàn:** worklist có cursor; đăng ký Email/phòng khám; lịch sử cá nhân; hồ sơ y tế tự khai; scope tài khoản/clinic; xung đột phiên bản; trạng thái thiếu AVR. Chi tiết tại [báo cáo sửa toàn dự án](../testing/project-completion-20261205/README.md). Bằng chứng trước merge giữ nguyên SHA/phạm vi cũ; không dùng số test cũ để tuyên bố bản UI mới đã đạt.

## 2. Thứ tự triển khai

| Thứ tự | Công việc | Khi nào chuyển bước |
|---|---|---|
| 1 | Rà design system, WorkspaceShell, menu theo quyền, quy tắc nút | Chốt được cách bố trí dùng chung; không còn mỗi trang một kiểu |
| 2 | Đồng bộ hai trang mới: đăng ký phòng khám và lịch sử cá nhân; phần y tế tự khai và đăng ký Email | Các luồng mới nhìn cùng một hệ thống, truy cập được từ menu đúng quyền |
| 3 | Hoàn thiện luồng demo chính: upload → tiến độ → kết quả → bác sĩ → tư vấn/thông báo | Thao tác chính dễ thấy, dữ liệu và nút không bị che/cắt |
| 4 | Rà phòng khám/admin/billing; mobile, bàn phím, loading/error/empty | Hoàn thành ma trận nghiệm thu cuối tài liệu và cung cấp bằng chứng |

M5 chủ động sửa UI/CSS/component frontend. Chỉ phối hợp M2/M6 khi phát hiện thiếu contract hoặc lỗi quyền phía API; phối hợp M4 khi cần giải thích dữ liệu AI. Không tự sửa payload/endpoint để phù hợp hình thức màn hình.

## 3. Nền giao diện phải tái sử dụng

| Thành phần | File hiện có | Cách làm |
|---|---|---|
| Màu, font, khoảng cách, radius, nút | [`src/index.css`](../../src/web/aura-web/src/index.css) | Dùng biến `--color-*`, `--space-*`, `--radius-*` và lớp `aura-btn*`; không chép mã màu khác vào từng trang |
| Khung làm việc/header/sidebar | [`WorkspaceShell.tsx`](../../src/web/aura-web/src/components/layout/WorkspaceShell.tsx), CSS cùng thư mục | Dùng cùng breadcrumb, title, subtitle và actions. Không bọc shell lần hai |
| Icon | [`AuraIcons.tsx`](../../src/web/aura-web/src/components/common/AuraIcons.tsx) | Dùng icon đã có; icon phụ đi cùng nhãn chữ, không thay toàn bộ nút bằng hình khó hiểu |
| Modal và form | [`components/common`](../../src/web/aura-web/src/components/common) | Tái dùng AppModal/FormField/DataTable khi phù hợp; giữ focus, Escape, label và trạng thái disabled |
| Routing | [`ApplicationRoutes.tsx`](../../src/web/aura-web/src/routes/ApplicationRoutes.tsx) | Giữ đường dẫn/ProtectedRoute hiện hành và deep-link. Không lấy `/demo` hoặc `/router-demo` làm luồng tài khoản thật |

Phong cách tiếp tục theo nền sáng, xanh ngọc làm màu hành động chính, typography rõ và khoảng trắng đều. Ưu tiên khả năng đọc bảng và xem ảnh đáy mắt; hiệu ứng trang trí không được làm chậm thao tác, gây chói hoặc giảm tương phản. Font phải có fallback nếu không tải được từ mạng. Tôn trọng reduced-motion, không thêm thư viện UI/animation chỉ để làm đẹp vài thành phần.

## 4. Bố cục và quy tắc nút

### 4.1. Khung một trang nghiệp vụ

```text
Sidebar | Breadcrumb
        | Tiêu đề + mô tả ngắn             [Thao tác chính]
        | Chọn phòng khám / bộ lọc         [Áp dụng] [Đặt lại]
        | Thông báo đang tải/lỗi/kết quả thao tác
        | Nội dung chính: bảng / ảnh / form
        | Phân trang hoặc footer của đúng khối nội dung
```

Không bắt người dùng kéo xuống cuối trang chỉ để tìm nút chính. Một màn hình có thể có nhiều form độc lập, nhưng mỗi form/khối thao tác chỉ nên có **một nút chính nổi bật**. Đưa nút lưu cạnh form; nút lọc cạnh bộ lọc; nút phân trang ngay dưới bảng. Không gom mọi nút vào cùng một hàng dài trên header.

### 4.2. Phân cấp thao tác

| Loại | Ví dụ | Cách hiển thị |
|---|---|---|
| Chính | Gửi ảnh phân tích, Lưu thay đổi, Xác nhận đánh giá | Nút xanh ngọc, nhãn động từ rõ ràng |
| Phụ | Làm mới, Xem lịch sử, Tải báo cáo | Nút viền/nhạt hoặc liên kết phù hợp; không cạnh tranh màu với nút chính |
| Điều hướng | Về danh sách, Xem chi tiết | Link hoặc nút phụ; không dùng nút submit |
| Nguy hiểm | Yêu cầu xóa dữ liệu, Thu hồi quyền, Đình chỉ | Màu nguy hiểm, tách khỏi nút Lưu; xác nhận nêu đúng đối tượng và ảnh hưởng |

Các nút trong cùng nhóm có chiều cao/padding đồng nhất, vùng bấm tối thiểu 44×44px và cách nhau ít nhất 8px. Footer modal đặt `Hủy/Đóng` trước và hành động chính sau; mobile có thể xếp dọc, không co nhãn đến mức không đọc được. Icon-only phải có accessible name, tooltip khi cần; không dùng tooltip thay label bắt buộc.

Khi gửi request: chống bấm lặp, hiện đúng trạng thái như `Đang lưu…`, giữ chiều rộng đủ ổn định. Nút bị vô hiệu hóa phải có ngữ cảnh giải thích; không tạo nút trông bấm được nhưng không làm gì. Sau thành công/lỗi có thông báo gần thao tác, không chỉ đổi màu thoáng qua.

## 5. Hạng mục theo màn hình

| Mức | Trang / file | Việc M5 phải hoàn thiện | Nút và bố cục mong muốn |
|---|---|---|---|
| P1 | [`ClinicRegistrationPage.tsx`](../../src/web/aura-web/src/pages/ClinicRegistrationPage.tsx), `/clinics/register` | Trang mới hiện dùng form đơn giản; đưa vào shell/theme hiện có. Chia thông tin phòng khám và liên hệ, validation sát trường, receipt PENDING rõ ràng | Header có quay lại; cuối form `Gửi đăng ký` chính. Thành công thay form bằng receipt; không hiển thị như đã được duyệt |
| P1 | [`PersonalHistoryPage.tsx`](../../src/web/aura-web/src/pages/PersonalHistoryPage.tsx), `/analyses/history` | Đồng bộ shell và bảng/card mobile; thêm đường vào từ menu, giữ cursor thật và scope tài khoản | `Xem kết quả` ở đúng dòng; `Các lượt cũ hơn` dưới bảng, `Lượt mới nhất / Tải lại` là phụ |
| P1 | [`ProfilePage.tsx`](../../src/web/aura-web/src/pages/ProfilePage.tsx), `/profile` | Sắp phần y tế tự khai mới thành các nhóm dễ đọc. Dữ liệu định danh kỹ thuật để vùng chi tiết chỉ đọc; riêng tư tách khỏi form chỉnh sửa | `Lưu thay đổi` ngay cuối form; `Làm mới` phụ; thao tác xóa dữ liệu phải tách và cảnh báo, không dùng cùng màu với lưu |
| P1 | [`LoginPage.tsx`](../../src/web/aura-web/src/pages/LoginPage.tsx), `/login` | Đồng bộ chế độ tạo tài khoản mới với khung đăng nhập; tiêu đề/CTA thay theo chế độ. Giữ Google, hiện/ẩn mật khẩu và trạng thái bootstrap | Phân biệt rõ `Đăng nhập bằng Email`, `Đăng ký bằng Email`, chuyển chế độ và Google; không có hai CTA cùng ý nghĩa |
| P1 | [`WorkspaceShell.tsx`](../../src/web/aura-web/src/components/layout/WorkspaceShell.tsx), [`SessionHomePage.tsx`](../../src/web/aura-web/src/pages/SessionHomePage.tsx) | Bổ sung/đồng bộ đường vào lịch sử cá nhân, đăng ký phòng khám; active menu đúng. Rà người có global PATIENT nhưng là thành viên clinic | Menu dựa đúng session/quyền/membership hiện có; không tự cấp quyền bằng UI. Nếu không được truy cập, thông báo rõ thay vì giấu lỗi API |
| P1 | [`UploadPage.tsx`](../../src/web/aura-web/src/pages/UploadPage.tsx), [`ClinicUploadPage.tsx`](../../src/web/aura-web/src/pages/ClinicUploadPage.tsx) | Tách chọn nguồn → preview/kiểm tra → gửi; hiển thị bệnh nhân/clinic đang chọn. Rà upload đơn/nhóm/camera, ảnh lỗi, retry | Một nút gửi chính có số lượng khi phù hợp; xóa ảnh/hủy là phụ; không để vùng kéo thả đẩy CTA ra ngoài màn hình |
| P1 | [`BatchProgressPage.tsx`](../../src/web/aura-web/src/pages/BatchProgressPage.tsx), [`AnalysisResultPage.tsx`](../../src/web/aura-web/src/pages/AnalysisResultPage.tsx) | Tiến độ/số thành công/lỗi rõ, có trạng thái kết thúc; ảnh chính đủ lớn; kết quả và giới hạn dễ đọc | `Xem kết quả`, `Thử lại mục lỗi`, `Tải báo cáo` đúng trạng thái; không chạy spinner mãi khi lỗi/thiếu AVR |
| P1 | [`DoctorWorkspacePage.tsx`](../../src/web/aura-web/src/pages/doctor/DoctorWorkspacePage.tsx) | Giữ clinic discovery mới và cursor vừa sửa; bố trí bộ lọc ID/ngày/trạng thái, tải thêm. Tách chọn ca, ảnh đa lớp, kết luận và phản hồi AI | `Mở chi tiết` từng dòng; `Tải thêm ca` dưới danh sách. `Xác nhận đánh giá` khác `Gửi phản hồi AI`; không trộn hai thao tác |
| P2 | [`ClinicPatientPage.tsx`](../../src/web/aura-web/src/pages/ClinicPatientPage.tsx), [`ClinicMemberPage.tsx`](../../src/web/aura-web/src/pages/ClinicMemberPage.tsx), [`PatientHistoryPage.tsx`](../../src/web/aura-web/src/pages/PatientHistoryPage.tsx) | Rà bảng dài, tìm kiếm, bệnh nhân đang chọn, modal tạo/mời và trạng thái rỗng/lỗi. Giữ sửa lỗi registration scope | `Thêm bệnh nhân`/`Mời thành viên` ở header khối đúng quyền; `Lịch sử`/`Gửi ảnh` gắn đúng bệnh nhân |
| P2 | Billing, order, payment | Rà nhãn TEST/Sandbox, số dư, trạng thái UNKNOWN và retry/reconcile; căn badge và giá/credit | `Chọn gói` → `Xác nhận` rõ; không bật lại tạo đơn mới khi chưa biết đơn cũ đã thành công hay chưa |
| P2 | Notifications, consultations, [`QuickConsultationWidget.tsx`](../../src/web/aura-web/src/components/QuickConsultationWidget.tsx) và CSS | Giữ chat nhanh/API thật đã thêm. Kiểm z-index, mở/thu gọn, cuộn tin nhắn và bàn phím mobile; không đè CTA/modal | Gửi tin cạnh ô soạn; đóng/thu gọn dễ tìm. Thông báo dẫn đến trang được phép, không mở nhầm dữ liệu sau logout/revoke |
| P2 | Admin/campaign/analytics | Giữ thiết kế admin đã có; nhóm bộ lọc, bảng, hành động theo hàng; trường kỹ thuật chuyển vùng chi tiết có nhãn | Phê duyệt/đình chỉ/thu hồi phân biệt rõ; xung đột409 yêu cầu tải lại, không giả báo lưu thành công |

P1 ở tài liệu này là thứ tự ưu tiên hoàn thiện giao diện, không phải khẳng định mọi trang trong bảng đang có lỗi bảo mật hoặc chưa được triển khai.

## 6. Các quy tắc chức năng không được làm mất

1. `null`/không đo được phải có lý do; không đổi thành `0`, không gán nguy cơ thấp, không dùng badge xanh như kết quả bình thường. Hiển thị DR nhị phân đúng ý nghĩa, không tự chuyển thành mức ICDR hoặc chẩn đoán.
2. Giữ `riskAvailable`, `processingStatus`, `reviewVersion`, model identity và disclaimer từ API. Không sửa dữ liệu để tạo ảnh demo đẹp.
3. Đổi clinic/tài khoản/logout/revoke phải hủy request cũ, bỏ ảnh/object URL và dữ liệu thuộc scope cũ. Giữ abort/race guards khi tách component.
4. Worklist/history không chỉ hiển thị trang đầu; giữ `nextCursor`, phát hiện cursor lặp, thông báo bộ lọc áp dụng trên những trang đã tải.
5. PATCH Profile dùng If-Match, đánh giá bác sĩ dùng version/idempotency hiện hành. Không bỏ409, không tự retry mutation theo cách có thể nhân đôi đơn/đánh giá/tin nhắn.
6. 401/403/404/409/503 và UNKNOWN phải phân biệt. Lỗi xác thực/quyền không được render thành “không có dữ liệu” hoặc tự rơi sang dữ liệu demo.
7. Không lưu bearer/ảnh bệnh nhân/PHI vào localStorage để làm cache UI; ảnh riêng tư vẫn theo luồng protected content hiện có.
8. Tiền sử y tế có ba trạng thái: Có / Không / Chưa rõ. Giữ `null` khi chưa biết; dữ liệu tự khai không được ghi thành bác sĩ đã duyệt. API cũ thiếu capability thì không báo đã lưu phần y tế.
9. Không xóa/bỏ qua test cũ chỉ vì thay class/markup. Ưu tiên giữ accessible name/role; cập nhật selector khi ý nghĩa UI thực sự thay đổi, kèm bằng chứng hành vi tương đương.

## 7. Responsive và khả năng sử dụng

- Kiểm ở 360, 390, 768, 1024 và 1366px. Không có tràn ngang toàn trang; bảng quá rộng chỉ cuộn trong container có nhãn, cột hành động vẫn truy cập được.
- Mobile có menu mở/đóng rõ ràng; header/footer/quick chat không che nội dung hay nút. Modal vừa màn hình, nội dung cuộn được và nút không biến mất khi bàn phím mở.
- Chữ nội dung dễ đọc; không thu nhỏ font để nhét đủ cột. Nhãn nút tiếng Việt nhất quán, hạn chế thuật ngữ kỹ thuật ở luồng người bệnh.
- Tab/Shift+Tab theo thứ tự nhìn thấy; focus rõ; Enter/Space hoạt động; modal đóng bằng Escape khi được phép, trả focus đúng nơi; không bẫy focus ngoài modal.
- Không dựa riêng màu đỏ/xanh để diễn đạt trạng thái. Mỗi trạng thái có chữ; kiểm tương phản thực tế trước bàn giao. Giữ label/aria-live/role đúng ý nghĩa, không gắn cùng một role thông báo cho mọi card.
- Mỗi màn hình có đủ loading, empty, error, success và disabled khi phù hợp. Empty sau lọc khác empty chưa có dữ liệu; lỗi API không phải empty.

## 8. Kiểm thử và bằng chứng M5 phải bàn giao

Chạy từ `src/web/aura-web` trên source cuối. Các config Playwright mock tự mở server riêng; chạy tuần tự để tránh tranh cổng. Nếu máy thiếu RAM, giảm Vitest còn một worker.

```powershell
npm ci
npm run build
npm run lint
npm test -- --maxWorkers=2
npx playwright test --config playwright.m5-mock.config.ts
npx playwright test --config playwright.w7-m6-04.config.ts
npx playwright test --config playwright.w8-m6-03.config.ts
```

Chỉ cần `npm ci` khi mới clone hoặc lockfile thay đổi; không thêm dependency nếu CSS/component hiện có đáp ứng. Ghi skip/warning thật; không coi test bị skip là pass. Browser mock chứng minh UI/contract fixture, chưa chứng minh Firebase/FCM/backend tích hợp thật.

| Nghiệm thu | Bằng chứng cần có |
|---|---|
| Bốn vai trò | Mỗi vai trò PATIENT/DOCTOR/CLINIC_ADMIN/SYSTEM_ADMIN có luồng điều hướng thật, positive trước negative; kiểm membership clinic, không chỉ global role |
| Luồng chính | Upload → tiến độ → kết quả; bác sĩ xem/thẩm định; đăng ký clinic; self history/profile; billing TEST; chat/thông báo |
| Màn hình nhỏ | Ảnh 390px và 1366px của từng nhóm trang; kiểm cuộn ngang/CTA/modal/widget. Thêm kiểm360px và keyboard ghi trong checklist |
| Mất mạng/quyền | Request lỗi,401/403/409/503, timeout/UNKNOWN, đổi clinic và logout; không còn ảnh/kết quả cũ bị giữ sai scope |
| Chất lượng mã | Build không lỗi, unit/E2E không fail; lint warning được giải thích; không commit dist, node_modules, token, key hoặc dữ liệu bệnh nhân |
| Bàn giao cuối | Commit/PR, bảng file thay đổi, kết quả lệnh và số test, screenshots trước/sau, các hạn chế còn lại. Dùng dữ liệu tổng hợp có nhãn cho ảnh kiểm thử |

## 9. Checklist chốt M5

**Baseline đã kiểm khi hợp nhất 06/12:** frontend 595 pass/5 skip tùy chọn; build pass; lint không có lỗi chặn, còn warnings; browser M5 19/19, W7 bốn vai trò 4/4, W8 đa vai trò 4/4; DevEnvironment 69 checks pass. Backend/AI/release source không đổi so với bản sửa `e8e34a2` đã kiểm trước đó. Các số này không thay kiểm thử trên commit UI mới của M5. Chưa rollout runtime hoặc nghiệm thu máy nhận sạch ở lượt merge này.

- [ ] Đã cập nhật từ develop chứa cả bản sửa chức năng và thiết kế M5 mới.
- [ ] Hai trang mới và phần y tế tự khai đã theo cùng shell/theme.
- [ ] Menu/CTA rõ cho từng vai trò và membership; không có link cụt/nút giả.
- [ ] Nút chính/phụ/nguy hiểm phân biệt, vị trí nhất quán; mobile không che nút.
- [ ] Loading/empty/error/UNKNOWN/null và xung đột giữ đúng ý nghĩa.
- [ ] Cursor, abort, scope quyền và version/idempotency không bị mất sau refactor.
- [ ] Đã kiểm bàn phím, modal, bảng dài, font fallback và quick chat.
- [ ] Build/test/E2E được chạy trên commit cuối và có ảnh bằng chứng.
- [ ] Các luồng dùng API thật đã được owner chạy thử; những phần mới chỉ kiểm mock được ghi riêng.

**Điều kiện hoàn tất:** người dùng mới nhìn màn hình biết đang ở đâu, cần bấm gì tiếp theo và kết quả thao tác là gì; giao diện thống nhất và không làm thay đổi nghiệp vụ/phân quyền. Không chốt chỉ bằng ảnh dashboard đẹp hoặc một lượt `npm run build` thành công.
