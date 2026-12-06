# Kiểm tra phần mềm CDS local — 07/12/2026

**Phạm vi:** nhận định sàng lọc DR, cảnh báo/đề nghị tự động, bác sĩ xác nhận/chỉnh sửa và báo cáo. Không thay weights, không kiểm định bệnh hệ thống. Xem [đối chiếu đề tài và các khoảng thiếu](../ai/DOI_CHIEU_DE_TAI_VA_CDS_20261207.md).

## Kiểm thử trước triển khai

- Backend Analysis: 523 passed / 43 skipped ở lượt toàn bộ đầu tiên; các ca DB yêu cầu fixture riêng được ghi dưới đây, không coi skip là đã kiểm.
- DB riêng chỉ sao chép cấu trúc: 26 passed / 0 skipped cho validation, lưu review/audit, immutable AI, concurrency, stale result/rule và projection; thêm một hồi quy thống kê risk đã red/green.
- Kiểm thử CDS/PDF/CSV tập trung: 25 passed / 0 skipped sau tích hợp ZIP summary và tách kết luận nguy cơ.
- Web: 622 passed / 5 skipped ở lượt toàn bộ; có kiểm thử tập trung tiếp cho parser/cross-source evidence và form phiên bản. TypeScript/production build được kiểm riêng.
- OpenAPI hiện hành, doctor review và schema CDS: hợp lệ; 13 DTO runtime được validate cùng các nhánh correction/không gán nguy cơ giả.
- Validator Analysis lịch sử `scripts/validate_analysis_contract.py` vẫn dừng ở example Profile `clinic-membership-add-201.json` ngoài mapping của script; không sửa hash-pinned baseline0.6 để che lỗi. Kiểm CDS chuyên biệt: `scripts/validate_cds_contract.py`.
- Đã render/soi cả hai trang PDF kiểm thử có tiếng Việt và kết luận dài; không tràn/chồng văn bản. PDF kiểm thử là dữ liệu synthetic.

## Triển khai và kiểm tra trình duyệt thật

**Trạng thái khi tạo tài liệu: PENDING.** Chỉ đổi phần này sau khi có bằng chứng thực thi; unit tests không thay bằng chứng triển khai.

Checklist:

- [ ] Snapshot cấu hình rollback, migration019 trên DB demo và API readiness đúng runtime role.
- [ ] Chỉ cập nhật Analysis API/Web; giữ nguyên ảnh AI, model/config hashes và volumes.
- [ ] Đọc result cũ có CDS, không sửa raw metrics; score model tách khỏi clinical risk null.
- [ ] Bác sĩ có quyền xác nhận/chỉnh sửa trên UI; reload giữ kết luận, người không có quyền bị từ chối.
- [ ] Sai phiên bản/rule hoặc xác nhận ngược đầu ra bị từ chối.
- [ ] PDF/snapshot/CSV/ZIP nhất quán giữa nhận định AI và kết luận bác sĩ.
- [ ] Bật lại AI/camera đã tạm dừng để build và kiểm health cuối.

Evidence local nằm ở `.review-evidence/cds-20261207/`; credentials, raw ảnh và session tokens không commit.

## Vận hành sau triển khai

Sử dụng private Compose đã kiểm cho bộ `aura-retinal-screening`; không dùng cấu hình lịch sử để tạo lại container cũ. Lệnh khởi động được chốt cùng deployment receipt ở phần trên. Luồng camera vẫn dùng [hướng dẫn camera local](../nifi/CAMERA_SIMULATOR_DEMO.md).

Migration019 chỉ thêm cột nullable và mở rộng constraint review; không sửa kết quả AI hoặc dữ liệu review lịch sử. Rollback ứng dụng dùng image/config snapshot trước nâng cấp, có thể giữ migration additive; không xóa rows/volumes để rollback.
