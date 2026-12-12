# Phần 1 — Từ trình duyệt đến web AURA

Bạn sẽ học cách một thao tác trên màn hình biến thành yêu cầu gửi tới máy chủ. Đọc [hướng dẫn bắt đầu](README.md) trước để mở đúng bản mã develop. Mọi đường dẫn bên dưới tính từ gốc bản mã đó.

## Bài 1 — File, chương trình, terminal và Git

**File** chứa dữ liệu hoặc mã. **Thư mục** gom file. **Chương trình** là mã đã được một môi trường thực thi. Một file .tsx không tự xuất hiện trên trình duyệt; nó phải được bộ công cụ web biến thành JavaScript mà trình duyệt chạy được.

Phân biệt các đuôi thường gặp:

| Đuôi | Ý nghĩa ở AURA |
|---|---|
| .ts / .tsx | TypeScript; .tsx cho phép viết JSX để mô tả giao diện |
| .css | Quy tắc trình bày giao diện |
| .cs / .csproj | Mã C# / cấu hình một project .NET |
| .py | Mã Python, gồm AI và công cụ hỗ trợ |
| .json / .yaml | Dữ liệu hoặc cấu hình; phải xem nội dung và nơi dùng mới biết vai trò |
| .sql | Lệnh định nghĩa, truy vấn hoặc thay đổi cơ sở dữ liệu |
| .md | Tài liệu Markdown |
| .ps1 / .bat | Script PowerShell / batch trên Windows |
| .pt / .safetensors / .onnx | Artifact mô hình, không phải ảnh hoặc mã web |

**Git** ghi lịch sử mã. Commit là một mốc; branch là tên trỏ tới mốc; develop là nhánh tích hợp; origin là tên remote chứ không phải nhánh main. Worktree là một thư mục checkout khác dùng chung kho Git. Hai thư mục cùng tên XD-PMHDT có thể chứa hai bản mã khác nhau.

Thực hành trong thư mục source đã nêu ở README; các lệnh sau chỉ đọc:

~~~powershell
Get-Location
git branch --show-current
git log -1 --oneline
git status --short
~~~

Mở AURA.sln, global.json, src/web/aura-web/package.json. Chỉ cần nhận ra: solution gom project .NET; global.json chọn SDK; package.json mô tả thư viện và các lệnh web. Chưa cần hiểu toàn bộ nội dung.

**Tự kiểm:** vì sao mở nhầm checkout có thể làm bạn học nhầm model cũ? Vì mã, cấu hình, route và dependency có thể khác dù tên dự án giống nhau.

## Bài 2 — Trình duyệt, máy chủ, HTTP và JSON

Trình duyệt hiển thị giao diện. Máy chủ nhận yêu cầu và xử lý công việc. Localhost là chính máy hiện tại nhìn từ tiến trình đang gọi; localhost trong container không mặc định là máy Windows hoặc container khác.

Một HTTP request có method, đường dẫn, header và có thể có body. Response có status, header và dữ liệu trả về.

| Thành phần | Ví dụ và cách hiểu |
|---|---|
| GET | Đọc kết quả/lịch sử |
| POST | Tạo yêu cầu hoặc thực hiện một hành động |
| PUT | Gửi/cập nhật một tài nguyên theo hợp đồng API |
| 200 | Request đã hoàn thành theo ý nghĩa endpoint |
| 202 | Đã tiếp nhận; công việc nền có thể chưa hoàn thành |
| 400 / 401 / 403 | Đầu vào sai / chưa xác thực hợp lệ / không đủ quyền |
| 409 / 429 / 5xx | Xung đột / bị giới hạn / lỗi phía máy chủ hoặc phụ thuộc |

JSON là cách biểu diễn dữ liệu. Ví dụ **minh họa đã giản lược, không phải toàn bộ response AURA**:

~~~json
{"processingStatus":"COMPLETED","avr":null,"unavailableReason":"Không đủ mạch đo hợp lệ"}
~~~

null là chưa có/không có giá trị theo hợp đồng. Nó không phải số 0 và không có nghĩa nguy cơ thấp. Hoàn tất xử lý cũng khác bác sĩ đã duyệt.

**Thực hành:** mở một ca synthetic có sẵn trên web → F12 → Network → Fetch/XHR → tải lại trang. Ghi method, phần đường dẫn, status và các tên trường response. Không ghi token/header bí mật. Một lỗi đỏ ở Network chưa đủ xác định lỗi AI: phải xem request thuộc dịch vụ nào.

**Mở mã:** contracts/analysis-openapi-0.9.yaml; contracts/ai-response-1.4.schema.json. OpenAPI là bản mô tả cách gọi API; JSON Schema mô tả cấu trúc dữ liệu. TypeScript không tự kiểm tra toàn bộ JSON từ mạng ở runtime.

## Bài 3 — HTML, CSS và khả năng sử dụng

HTML mô tả ý nghĩa nội dung; CSS mô tả hình thức. Nút là button, liên kết là a, ô nhập gắn với label. Một thành phần trông giống nút nhưng chỉ là div có thể khó dùng bằng bàn phím.

Ví dụ học riêng, không dán vào ứng dụng đang demo:

~~~html
<label for="patient-search">Tìm bệnh nhân</label>
<input id="patient-search" type="search" />
<button type="button">Tìm kiếm</button>
~~~

Mở src/web/aura-web/src/components/common/FormField.tsx, DataTable.tsx và các file CSS cùng tên. Tìm nội dung hiển thị, props truyền vào, className và CSS tương ứng. Tiếp theo mở components/layout/WorkspaceShell.tsx và WorkspaceShell.css để hiểu khung trang.

**Thực hành:** dùng DevTools đổi tạm padding hoặc màu một nút. Tải lại để thấy sửa trong DevTools không sửa source. Dùng Tab đi qua các nút; thử màn hình nhỏ và chú ý nút bị che hoặc bảng tràn. Chỉ ghi nhận, không thay CSS của bộ demo để làm bài học.

**Tự kiểm:** tại sao có cả HTML và CSS? Vì cấu trúc/ý nghĩa và cách trình bày là hai trách nhiệm khác nhau.

## Bài 4 — JavaScript rồi mới TypeScript

Học theo thứ tự: biến → kiểu giá trị → object/array → điều kiện → vòng lặp/map → hàm → module import/export → Promise và async/await → kiểu TypeScript.

Một object có nhiều thuộc tính; array chứa nhiều phần tử; hàm nhận đầu vào và trả kết quả. Promise đại diện công việc chưa hoàn thành. await chờ Promise trong hàm async; nó không biến request mạng thành xử lý tức thời.

Ví dụ TypeScript để học cách giữ null:

~~~ts
type Measurement = { avr: number | null; reason?: string }

function showAvr(result: Measurement): string {
  if (result.avr === null) return result.reason ?? 'Chưa đo được'
  return result.avr.toFixed(3)
}
~~~

Dấu | nghĩa là chấp nhận một trong các kiểu; ? trên thuộc tính nghĩa có thể không xuất hiện; ?? chỉ lấy giá trị thay thế khi null/undefined. Không dùng avr || 0 cho ca thiếu vì sẽ bịa ra số 0.

**Mở mã:** src/web/aura-web/src/api/analysisResult.ts. Tìm type/interface, mapping dữ liệu và cách xử lý thiếu trường. Đọc test cùng tên để xem đầu vào nào phải được hỗ trợ. Chưa cần hiểu mọi cú pháp; ghi lại kiểu dữ liệu vào bảng tên trường/ý nghĩa/có thể thiếu không.

**Bài tập:** viết trong một file nháp riêng ba trường hợp: AVR có số; AVR null; request lỗi. Nêu vì sao ba trường hợp cần ba cách trình bày khác nhau.

## Bài 5 — React: component, props, state và effect

**Component** là hàm mô tả một phần giao diện. **Props** là đầu vào từ component cha. **State** là dữ liệu component nhớ qua các lần render. Khi state đổi, React tính lại giao diện. **Effect** đồng bộ với thế giới ngoài như request hoặc kết nối; tác vụ đăng ký cần cleanup thích hợp khi unmount hoặc đổi phiên.

Ví dụ minh họa:

~~~tsx
function Counter() {
  const [count, setCount] = useState(0)
  return <button onClick={() => setCount(count + 1)}>{count}</button>
}
~~~

Đoạn trên cần import useState nếu chạy riêng. Không sửa state trực tiếp bằng count = ...; dùng hàm setter để React biết cần cập nhật.

**Đường đọc đúng trong AURA:**

~~~text
src/web/aura-web/index.html
→ src/main.tsx
→ auth/BackendSessionProvider.tsx + BrowserRouter
→ routes/ApplicationRoutes.tsx
→ pages/... và components/...
~~~

main.tsx là điểm khởi tạo đang dùng. App.tsx và AppRouter.tsx cũng tồn tại nhưng phải xem điều kiện route gọi chúng; không mặc định mọi dữ liệu mẫu trong chúng là kết quả hệ thống thật. Điều kiện demo/mock cần đọc nơi bật, không suy từ tên file.

**Mở mã:** pages/AnalysisResultPage.tsx, components/ClinicalDecisionSupportCard.tsx, components/common/LoadingState.tsx. Vẽ cây cha/con và ghi component nào chỉ hiển thị, component nào gọi hook/API.

**Tự kiểm:** dữ liệu bác sĩ duyệt có nên chỉ nằm trong useState? Không. State phục vụ giao diện; quyết định phải được backend kiểm tra quyền và lưu bền vững.

## Bài 6 — Routing, API và trạng thái tải

Router ánh xạ URL sang màn hình. URL chứa ID không làm tài nguyên trở nên công khai. Đọc routes/ApplicationRoutes.tsx và ProtectedRoute.tsx để hiểu điều kiện hiển thị, rồi xem backendSessionProvider xử lý phiên.

Trong AURA, mã gọi API được chia theo chức năng: api/analysisUpload.ts, api/itemUpload.ts, api/analysisResult.ts, api/doctorReview.ts và api/backendContext.ts. Không phải mọi request đi qua duy nhất api/client.ts; hãy lần theo import của chức năng đang học.

Màn hình có ít nhất các trạng thái: chưa bắt đầu; đang gửi/đang tải; có dữ liệu; thất bại; không có dữ liệu. Trạng thái kết quả thiếu AVR là dữ liệu hợp lệ cần trình bày rõ, không phải lý do để spinner quay mãi.

**Thực hành:** mở lịch sử synthetic rồi chọn một ca. Viết riêng ba thời điểm: browser nhận 202; job hoàn tất; bác sĩ xác nhận. Dùng Network xem frontend có gọi lại status/result không. Chưa cần gửi ảnh mới. Đọc pages/BatchProgressPage.tsx và api/batchProgress.ts để tìm điều kiện kết thúc theo dõi.

**Tự kiểm:** một đoạn try/catch dùng làm gì? Để chuyển lỗi mạng/response thành trạng thái có kiểm soát; không phải để giấu mọi lỗi và luôn hiển thị thành công.

## Bài 7 — Firebase, phiên đăng nhập và phân quyền

Firebase Authentication xác minh tài khoản và phát token. AURA còn phải xác nhận account/profile và quyền nghiệp vụ. Vì vậy đăng nhập Firebase thành công chưa chắc frontend đã sẵn sàng vào workspace.

Đọc theo thứ tự:

1. firebase/config.ts: khởi tạo Firebase theo cấu hình.
2. firebase/auth.ts và firebase/tokenLifecycle.ts: thao tác đăng nhập và vòng đời token.
3. auth/BackendSessionProvider.tsx và backendSession.ts: trạng thái phiên của ứng dụng.
4. api/backendContext.ts: ngữ cảnh dùng khi gọi backend.
5. routes/ProtectedRoute.tsx: kiểm soát điều hướng phía web.

JWT có dữ liệu claim và chữ ký. Decode payload để đọc không đồng nghĩa xác minh token. Không đặt secret vào mã frontend; biến VITE_* được dùng khi build web có thể xuất hiện trong bundle. Firebase web config không thay thế các khóa quản trị server.

**Bài tập:** phân biệt 401 với 403 bằng lời. Vẽ hai cổng: đăng nhập hợp lệ → có quyền với bệnh nhân/clinic hiện tại. Không tự cấp role để thử. Dùng tài khoản TEST đã được nhóm cấp và ca synthetic.

## Bài 8 — npm, Vite, build và NGINX

package.json liệt kê dependency và script. package-lock.json khóa cây phiên bản. npm là công cụ cài và chạy script; Vite chạy môi trường phát triển và đóng gói web; TypeScript compiler kiểm tra kiểu; Oxlint kiểm tra quy tắc mã. NGINX phục vụ bộ web đã build trong container.

~~~text
Mã TS/TSX + CSS → kiểm tra kiểu/build → dist/ → NGINX → trình duyệt
~~~

Trong thư mục src/web/aura-web, các lệnh có trong package.json:

~~~powershell
npm run build
npm run lint
npm test -- src/api/analysisResult.test.ts
~~~

Chỉ chạy khi Node/dependency đã có trên checkout học; nếu thiếu thì dùng quy trình cài của nhóm. Build có thể tạo dist và dùng tài nguyên; không cần khởi động thêm toàn bộ Docker để đọc bài. Không xóa package-lock hoặc nâng hàng loạt dependency khi gặp một lỗi cài đặt.

Mở Dockerfile của web: stage Node dùng để build; stage NGINX dùng để chạy. Server Node phát triển và NGINX triển khai không phải một thứ.

## Bài 9 — Kiểm thử web

| Công cụ | Hiểu đơn giản | Đọc ví dụ |
|---|---|---|
| Vitest | Chạy các bài test JavaScript/TypeScript | api/analysisResult.test.ts |
| React Testing Library | Kiểm tra component qua hành vi người dùng | pages/AnalysisResultPage.test.tsx |
| jsdom | Mô phỏng môi trường DOM cho test Node | Xem cấu hình test của web |
| MSW | Chặn request và trả dữ liệu test | src/mocks/handlers.ts và các test |
| Playwright | Điều khiển trình duyệt để kiểm tra luồng | Thư mục e2e/ của web |

Mock trong test giúp tạo tình huống lỗi có chủ đích; không có nghĩa AI đang phục vụ là mock. Test giao diện dùng API giả không chứng minh Firebase, RabbitMQ hoặc model thật đang chạy. Muốn kiểm hệ thống thật cần ghi rõ bộ runtime và dữ liệu đã dùng.

**Bài tập:** tìm một test kết quả thiếu AVR. Ghi ba phần: chuẩn bị đầu vào; thao tác; điều cần đúng. Nghĩ thêm trường hợp response thành công nhưng bác sĩ chưa duyệt. Đừng viết test chỉ kiểm tra một hàm tự trả đúng hằng số do chính test cung cấp.

## Kết thúc phần 1

Tự trình bày trong hai phút: HTML/CSS dựng giao diện; React tổ chức component; TypeScript mô tả dữ liệu; Router chọn trang; Firebase hỗ trợ xác thực; API gửi yêu cầu tới backend. Trình duyệt không trực tiếp truy cập PostgreSQL hoặc chạy toàn bộ pipeline AI.

Bài bàn giao: một trang ghi đường đọc main.tsx → ApplicationRoutes → một page → API tương ứng, cùng request/response đã bỏ dữ liệu bí mật. Sau đó học [phần 2](02_BACKEND_VA_DU_LIEU.md).
