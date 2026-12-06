# Kiểm tra phần mềm CDS local — 07/12/2026

**Phạm vi:** nhận định sàng lọc DR, cảnh báo/đề nghị tự động, bác sĩ xác nhận/chỉnh sửa và báo cáo. Không thay weights, không kiểm định bệnh hệ thống. Xem [đối chiếu đề tài và các khoảng thiếu](../ai/DOI_CHIEU_DE_TAI_VA_CDS_20261207.md).

## Kiểm thử trước triển khai

- Backend Analysis: 523 passed / 43 skipped ở lượt toàn bộ đầu tiên; các ca DB yêu cầu fixture riêng được ghi dưới đây, không coi skip là đã kiểm.
- DB riêng chỉ sao chép cấu trúc: 26 passed / 0 skipped cho validation, lưu review/audit, immutable AI, concurrency, stale result/rule và projection; thêm một hồi quy thống kê risk đã red/green.
- Kiểm thử CDS/PDF/CSV tập trung: 25 passed / 0 skipped sau tích hợp ZIP summary và tách kết luận nguy cơ.
- Web: 622 passed / 5 skipped ở lượt toàn bộ; lượt tập trung cuối 73 passed / 0 failed cho parser/cross-source evidence và form phiên bản. TypeScript và production build Docker đều đạt.
- OpenAPI hiện hành, doctor review và schema CDS: hợp lệ; 13 DTO runtime được validate cùng các nhánh correction/không gán nguy cơ giả.
- Validator Analysis lịch sử `scripts/validate_analysis_contract.py` vẫn dừng ở example Profile `clinic-membership-add-201.json` ngoài mapping của script; không sửa baseline lịch sử đã pin hash để che lỗi. Kiểm CDS chuyên biệt: `scripts/validate_cds_contract.py`.
- Đã render/soi cả hai trang PDF kiểm thử có tiếng Việt và kết luận dài; không tràn/chồng văn bản. PDF kiểm thử là dữ liệu synthetic.

## Triển khai và kiểm tra trình duyệt thật

**Trạng thái: PASS phần mềm local ngày 07/12/2026.** Đây không phải nghiệm thu độ chính xác hoặc nguy cơ lâm sàng. Source build `707e392027764cdd5709ee89baa9190b9ffa78eb`, nhánh `feat/ai-clinical-decision-support`.

Checklist:

- [x] Snapshot cấu hình rollback, migration019 trên DB demo và API readiness đúng runtime role.
- [x] Chỉ cập nhật Analysis API/Web; giữ nguyên ảnh AI, model/config hashes và volumes. Số bản ghi nghiệp vụ trước/sau nâng cấp không đổi; các ca/review TEST sau đó được tạo riêng.
- [x] Đọc result cũ có CDS; so sánh toàn bộ result trước/sau review trên hai ca, không sửa metrics/research gốc. Score model tách khỏi clinical risk null.
- [x] Bác sĩ TEST xác nhận NO_DR và chỉnh ca DR thành UNDETERMINED kèm lý do; reload trang kết quả giữ kết luận. Tài khoản không liên quan bị từ chối đọc, chủ phòng khám không có vai trò bác sĩ bị từ chối ghi.
- [x] Sai phiên bản kết quả/rule trả 409, xác nhận ngược nhãn model trả 400.
- [x] PDF tải bằng UI và CSV/ZIP tải qua API thật. CSV và ZIP summary giống nhau; nhận định DR tách khỏi nguy cơ UNAVAILABLE; bốn snapshot DB pin đúng CDS/review, hash PDF khớp manifest ZIP.
- [x] Đã render và soi cả hai trang PDF thật; không tràn/chồng chữ, có tiếng Việt, nhận định AI và kết luận bác sĩ riêng biệt.
- [x] Bật lại AI/NiFi/camera. 13 dịch vụ ứng dụng đang chạy, readiness Analysis/AI và Web trả 200 qua TLS xác minh đầy đủ; 13 processor camera RUNNING, không có validation error. DB fixture tạm đã gỡ.

Ca có AVR dùng kết quả camera có sẵn `67712051-618e-5e9f-83a4-d556a2d1a49f`. Ca mới qua upload → worker → AI thật là `7d1fd0a5-312d-5396-957b-c476a8978c0a`: DR POSITIVE, AVR null vì `INSUFFICIENT_SIX_VESSEL_SETS`. Cả hai review đều có ghi chú **SYNTHETIC SOFTWARE TEST**, không phải xác nhận chuyên môn hoặc nhãn ground truth.

Bằng chứng thực thi trong `.review-evidence/cds-20261207/`:

| Tệp | Kết quả |
|---|---|
| `build.json`, `deployment.json` | Build API/Web đúng source; migration/rollback; giữ images khác, volumes và bản ghi nghiệp vụ khi nâng cấp |
| `live-check-initial-locator-timeout.json` | Guard 400/409 và xác nhận UI đã đạt; harness dừng do khớp nhãn select quá chặt |
| `live-check-pending-worklist-check.json` | Chỉnh sửa UI đã lưu; harness ban đầu tìm ca đã xong trong worklist chỉ chứa PENDING |
| `live-check.json` | Lượt cuối PASS; dùng lại các review TEST đã ghi để đối chiếu, không ghi đè; reload, quyền truy cập, PDF/CSV/ZIP và AI bất biến |
| `export-check.json` | CSV/ZIP summary, hash PDF và bốn snapshot đã đối soát |
| `doctor-approved.png`, `doctor-corrected.png`, `live-result.png`, `live-pdf-1.png`, `live-pdf-2.png` | Ảnh chụp UI/báo cáo thật đã xem |
| `final-health.json` | API/Web/AI/TLS camera và NiFi khôi phục đạt |

Schema còn được kiểm trực tiếp với hai Analysis DTO và hai DoctorReview DTO lấy từ API đã triển khai: 4/4 đạt. Các lần sửa harness không thay mã ứng dụng hoặc hủy review đã lưu.

Evidence local nằm ở `.review-evidence/cds-20261207/`; credentials, raw ảnh và session tokens không commit.

## Vận hành sau triển khai

Web demo: `https://localhost:5320`. Sử dụng `.review-evidence/cds-20261207/compose.private.json` của bộ `aura-retinal-screening`; cấu hình canonical ở `.review-evidence/docker-project-rename-20261206/compose.private.json` cũng đã đồng bộ. Không dùng Compose ResNet rollout lịch sử để tạo lại image cũ. Lệnh khởi động:

```powershell
docker compose -p aura-retinal-screening -f .review-evidence/cds-20261207/compose.private.json up -d --no-build --pull never
```

1. Gửi ảnh FUNDUS trong đúng phòng khám/bệnh nhân và phân công bác sĩ.
2. Trang kết quả hiển thị nhận định DR, ưu tiên xem xét, score chưa hiệu chuẩn, cảnh báo và đề nghị đối chiếu. Không có AVR vẫn hoàn tất luồng.
3. Bác sĩ mở ca PENDING trong Không gian bác sĩ; chọn đồng ý hoặc điều chỉnh, nhập kết luận/khuyến nghị; điều chỉnh cần lý do. Sai phiên bản phải tải lại trước khi lưu.
4. Sau lưu, xem kết luận trong trang kết quả hoặc lịch sử bệnh nhân và tải PDF. Worklist chỉ chứa ca chờ duyệt nên ca hoàn tất sẽ rời danh sách sau tải lại; đây không phải mất review.

Luồng camera vẫn dùng [hướng dẫn camera local](../nifi/CAMERA_SIMULATOR_DEMO.md). Lần này kiểm khôi phục camera/TLS/processors; không gửi lại ảnh camera đã xử lý để tránh tạo dữ liệu trùng.

Migration019 chỉ thêm cột nullable và mở rộng constraint review; không sửa kết quả AI hoặc dữ liệu review lịch sử. Rollback ứng dụng dùng image/config snapshot trước nâng cấp, có thể giữ migration additive; không xóa rows/volumes để rollback.

## Kết luận phạm vi

Luồng nhận định/cảnh báo/khuyến nghị và bác sĩ xác nhận/chỉnh sửa hoạt động trên phần mềm local trong phạm vi sàng lọc DR nghiên cứu. FR-3 toàn phạm vi đề tài vẫn PARTIAL vì chưa có mô hình/ngưỡng lâm sàng được đánh giá cho bệnh hệ thống; FR-5 đã có quy tắc phần mềm trong phạm vi DR, chưa có khuyến nghị bệnh hệ thống. Không lấy kết quả kiểm thử phần mềm này thay nghiệm thu khoa học, hiệu năng SLA, đánh giá trên máy sạch hoặc nghiệm thu toàn bộ dự án.
