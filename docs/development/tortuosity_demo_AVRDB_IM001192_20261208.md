# Nghiệm thu độ ngoằn ngoèo trong demo — 08/12/2026

Đã tính độ ngoằn ngoèo trong luồng integrated research, độc lập với đánh giá nguy cơ lâm sàng. Model và dữ liệu kết quả cũ được giữ nguyên.

## Phép đo

- Dùng lại thuật toán skeleton/arc-to-chord hiện có trên mask **Frangi**, cùng nguồn mask với mật độ mạch. AVR/CRAE/CRVE vẫn do RRWNet cung cấp.
- Tách đoạn tại các pixel junction; nhận đoạn có đúng hai endpoint, tối thiểu 10 pixel và dây cung ít nhất 3 pixel.
- Chỉ số = tổng độ dài đường trung tâm của các đoạn được nhận / tổng dây cung của chúng. Bước ngang/dọc dài 1, bước chéo dài căn 2; không đếm lặp đường chéo tại góc L.
- Giá trị làm tròn 4 chữ số thập phân. Không có đoạn hợp lệ → `null` và cảnh báo `TORTUOSITY_UNAVAILABLE`; giao diện/PDF ghi “Chưa đo được”. Không thay bằng 0 hoặc 1.
- Giữ hành vi cũ cho những caller heuristic cũ; chỉ bật chế độ đo hợp lệ trong luồng demo integrated.
- Không áp ngưỡng “bình thường/bệnh”, không bật risk heuristic. `riskAvailable=false`, risk level/score vẫn null.

## Ca thử thật

Ảnh `AVRDB__IM001192` dùng đúng byte ảnh gốc, SHA-256:

`1167dc15c89ae7a919cb0b018117314062007436543b45afa3dbbf7dea34728e`

Tạo hồ sơ **SYNTHETIC TORTUOSITY SOFTWARE TEST** mới để tránh trả lại kết quả dedupe của lần cũ. Không tạo nhãn bệnh hoặc đánh giá bác sĩ giả lập. Ca mới đang **PENDING**, bác sĩ chưa lưu kết luận.

| Số đo | API lưu | PDF hiển thị |
| --- | ---: | ---: |
| Mật độ mạch | 0.037194 | 0.0372 |
| Độ ngoằn ngoèo | 1.0866 | 1.0866 |
| AVR | 0.8695068531863784 | 0.8695 |
| CRAE | 12.307 px | 12.307 px |
| CRVE | 14.154 px | 14.154 px |

- Ca: `0eee8a4b-1870-538d-bf27-4a04022bc4cc`.
- Mở trên demo: https://localhost:5320/analyses/0eee8a4b-1870-538d-bf27-4a04022bc4cc?clinicContextId=ea0df41d-4f72-47e7-b0b4-26577d3a60a4 (cần tài khoản bác sĩ được phân công).
- Ca tham chiếu cũ `af427420-5b4f-55d4-9e89-cc19c99df79c` giữ nguyên kết quả AI và đánh giá đã lưu.
- Mật độ, AVR, CRAE và CRVE khớp kết quả tham chiếu. Tính lại độ ngoằn ngoèo từ mask đầu ra cũng trả 1.0866.
- Luồng đã chạy: HTTPS gateway → manifest/upload/finalize → hàng đợi → worker → AI thật → Postgres → giao diện bác sĩ → PDF.
- Một lượt cold đo được 49.466 giây. Đây là quan sát một ca, không phải nghiệm thu SLA 10–20 giây.

## Kiểm tra và triển khai

- 21 kiểm thử AI đạt, 49 kiểm thử web đạt, 18 kiểm thử PDF/CAD đạt; TypeScript và production web build đạt.
- Kiểm tra trình duyệt desktop 1440px, mobile 390px và màn hình bác sĩ: hiển thị số đo, không tràn ngang, không có page error.
- PDF 3 trang được trích xuất kiểm đủ 5 số đo và hash model, render và xem cả 3 trang. Số đo ở trang 2; nguồn kỹ thuật ở trang 3.
- AI, Analysis API và web build từ commit `24949a3e61d867182f2c6a6fedaf0d63dff02147`. Worker không đổi.
- Đã bật trên `https://localhost:5320`; giữ nguyên environment, model mounts và volumes.
- ResNet34 A, RRWNet, systemic V1 và CAD V2 giữ nguyên hash. Không train, ensemble hoặc thay trọng số.
- Cấu hình vận hành và bản cũ: `%USERPROFILE%\.aura\ops\tortuosity-demo-20261208\`. Có `Start-AuraDemo.ps1` và `Rollback-AuraDemo.ps1`. Đã giữ image/config rollback; chưa chạy diễn tập rollback trong lượt này.
- Bằng chứng cục bộ: `.review-evidence/tortuosity-demo/` tại checkout `sprint6-completion`: `native-check.log`, `ai-tests-local.log`, `web-tests.log`, `pdf-tests.log`, `live-verification.json`, `pdf-check.json`, `deployment.json`, `final-smoke.json` và PDF mẫu. Các tệp private/token không đưa vào Git.

## Giới hạn

Đây là chỉ số hình học phụ thuộc chất lượng mask và độ phân giải, chưa được kiểm định như chỉ dấu chẩn đoán. Một ca có đủ 5 số đo không bảo đảm mọi ảnh đều đo được. Không tự diễn giải kết quả thiếu thành nguy cơ thấp. Các kết quả cũ không được backfill; khi mở ca cũ, độ ngoằn ngoèo có thể vẫn null.

Phạm vi thay đổi không gồm fractal dimension hoặc đếm nhánh giải phẫu; các trường đó giữ nguyên trạng thái chưa đo. Chưa merge/push nhánh `fix/doctor-ai-report-layout` vào `develop` trong yêu cầu này.
