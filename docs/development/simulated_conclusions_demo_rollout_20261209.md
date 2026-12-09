# Docker demo: kết luận giả lập trên AI thật — 09/12/2026

## Kết quả

**PASS** — đã merge `feat/m4-simulated-results` vào `develop` tại `476de6725dd08c7fd9ee461724f62baf85b2babc`, bật tính năng trên project Docker `aura-retinal-screening` và kiểm thử một ca mới qua trình duyệt/Firebase thật.

Demo: **https://localhost:5320**. Cấu hình khởi động mặc định tại `%USERPROFILE%\.aura\ops\systemic-v1\active.compose.private.json` đã trỏ tới bản mới. Chỉ API/web và cờ `Analysis__EnableSimulatedConclusions=true` thay đổi; cả 11 container còn lại, model, mount, TLS và dữ liệu có sẵn được giữ nguyên.

## Ca đã nghiệm thu

- Hồ sơ **TEST mới**, ảnh nghiên cứu `AVRDB__IM001192`; không tái dùng kết quả AI của ca cũ.
- Analysis ID: `06ddc8d3-f364-510b-b7cd-a0f2c3a928c0`.
- Patient ID TEST: `8a588f0f-dc62-406d-92b5-6f8ae9913ef1`.
- Trạng thái cuối: `COMPLETED`, `REVIEWED`, `isMock=false`.
- Thời gian AI của lượt này: **28.947,25 ms**.
- [Mở ca trên demo](https://localhost:5320/analyses/06ddc8d3-f364-510b-b7cd-a0f2c3a928c0?clinicContextId=ea0df41d-4f72-47e7-b0b4-26577d3a60a4) — cần tài khoản được cấp quyền xem ca.

| Số đo thật | Kết quả |
|---|---:|
| Mật độ mạch | 0,037194 |
| Độ ngoằn ngoèo | 1,0866 |
| AVR | 0,8695068532 |
| CRAE | 12,307 px |
| CRVE | 14,154 px |

DR thật của ca này: `NEGATIVE` — chưa có tín hiệu vượt ngưỡng nghiên cứu. Trạng thái này không chứng minh người bệnh khỏe mạnh. Đầu ra V1/V2 và các trạng thái chưa đủ bằng chứng được giữ nguyên.

Kịch bản riêng: `SIM-04`, hiển thị nhãn **Kết quả giả lập** cho kết luận tăng huyết áp, CAD và tiền sử đột quỵ. Các kết luận kịch bản không được suy ra từ ảnh.

## Luồng đã chạy thật

1. Đăng nhập tài khoản TEST qua Firebase, tạo hồ sơ TEST mới và phân công bác sĩ.
2. Gửi ảnh bằng giao diện phòng khám; tiếp nhận 202, đi qua queue → worker → AI thật → PostgreSQL.
3. Đối chiếu model hash và `isMock=false` sau khi hoàn tất.
4. Bác sĩ xác nhận kết luận giả lập v1, sau đó chỉnh sửa và lưu v2; tải lại trang vẫn đọc đúng v2.
5. Bác sĩ lưu đánh giá DR/systemic thật qua form hiện hành, độc lập với review giả lập. Các mục “chưa đủ bằng chứng” không bị chuyển thành có bệnh; CAD V2 được ghi “chưa đánh giá” trong ca kiểm thử này.
6. Tải PDF AI thật và PDF có kết luận giả lập bằng trình duyệt; chủ hồ sơ cũng tải lại được kết quả.
7. Replay bản ghi cũ bị từ chối 409; tài khoản không phải bác sĩ bị từ chối 403; tài khoản không liên quan không đọc được ca.

Kết quả DB: một review thật v1, một dòng review giả lập v2, hai snapshot PDF cùng trỏ đúng result ID nguồn. So với trước triển khai chỉ tăng đúng một hồ sơ TEST, một ảnh, một kết quả và một review thật; không tạo tài khoản Firebase mới.

SHA-256 của JSON đầu ra AI trước/sau cả hai luồng review giống nhau:

`9ac84edfebffaf3c5866be7b7da15966aeec0d4c67ce16ecd5c5e7e26c66efba`

## PDF đã kiểm tra

| Báo cáo | Trang | Dung lượng | Kiểm tra |
|---|---:|---:|---|
| Có kết luận giả lập | 5 | 188.416 byte | Nhãn lặp đủ 5 trang, có nhận xét chỉnh sửa v2, ảnh và số đo thật |
| AI thật | 4 | 181.578 byte | Không có nhãn/kết luận giả lập; có đánh giá thật đã lưu |

Đã đọc toàn bộ nội dung bằng pypdf và xem đủ 5 trang PDF có kết luận giả lập sau khi render PNG. Hai bản dưới giới hạn 1,2 MB. Không dùng nhận xét TEST của bác sĩ làm bằng chứng chẩn đoán hoặc nhãn huấn luyện.

## Model và rollback

Đã đọc hash trực tiếp trong container AI đang chạy:

| Thành phần | SHA-256 |
|---|---|
| ResNet34 A | `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494` |
| RRWNet runtime manifest | `a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa` |
| RRWNet weights | `32d93fa770f2f1c52359cc30ae524346043443b972b108974dbf524db8104485` |
| Optic-disc weights | `f72f6c9ea2ade798b80539de77fa610bb6553bb0fd7fcb78d1e841982cae0b5f` |
| Systemic V1 | `867e2221828f1813da849d84ccf5c9c18b4ed7e6ee4c7d9af6934ae73419f23d` |
| CAD V2 | `e7939b279403461200d456e36c97fdc2dea8ff464edf40e661c7dbe1797654f5` |

Hash “model AVR” trong API là hash **runtime.json**; weights được xác minh riêng theo manifest. Không nhầm hai loại hash này.

Đã thử chuyển ứng viên → API/web cũ → ứng viên và kiểm TLS, 13 service chạy, 11 container không đổi, mount và số dòng nghiệp vụ giữ nguyên trước khi tạo ca TEST.

Các file vận hành nằm tại `%USERPROFILE%\.aura\ops\simulated-conclusions-20261209`:

- `Start-AuraDemo.ps1`: mở bản mới và đồng bộ pointer khởi động.
- `Rollback-AuraDemo.ps1`: phục hồi API/web cũ và pointer; giữ dữ liệu/volumes.
- `active.compose.private.json`, `rollback.compose.private.json` và các manifest.
- Image API/web cũ được giữ bằng tag `aura-rollback/*:pre-simulated-20261209`.

## Bằng chứng local và phạm vi

Thư mục `.review-evidence/simulated-rollout-20261209/` trong worktree triển khai chứa `build.json`, `activation.json`, `live-verification.json`, `pdf-verification.json`, `final-verification.json`, ảnh chụp màn hình và hai PDF.

Đây là nghiệm thu luồng phần mềm trên một ca TEST. Không chạy lại toàn bộ gate tải, kiểm định lâm sàng hoặc đánh giá độ chính xác; kết luận giả lập không cải thiện model và không làm FR-3 trở thành đã kiểm định.