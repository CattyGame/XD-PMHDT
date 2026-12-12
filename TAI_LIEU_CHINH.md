# AURA — Tài liệu chính để học và báo cáo

Cập nhật ngày **12/12/2026**. Mở mục lục này để chọn đúng tài liệu hiện hành.

## Báo cáo phân tích và thiết kế

| Nội dung | Tệp chính |
|---|---|
| Chương 1 và Chương 2 — bản Word | [AURA_PTTK_Chuong_1_2.docx](docs/design/pttk_bao_cao_20261212/AURA_PTTK_Chuong_1_2.docx) |
| Chương 1 và Chương 2 — bản PDF 112 trang | [AURA_PTTK_Chuong_1_2.pdf](docs/design/pttk_bao_cao_20261212/AURA_PTTK_Chuong_1_2.pdf) |
| Trình chiếu Use Case và sơ đồ | [Mở trang HTML](docs/design/pttk_bao_cao_20261212/AURA_Trinh_chieu_Use_Case.html) |
| Danh mục và nguồn sơ đồ | [Hướng dẫn bộ PTTK chính](docs/design/pttk_bao_cao_20261212/README.md) |

## Demo và ôn vấn đáp

| Nội dung | Tệp chính |
|---|---|
| Một lượt demo, 5 tài khoản và lời trình bày | [Kịch bản demo và lời trình bày](docs/demo/QUY_TRINH_DEMO_MOT_LUOT.md) |
| Báo cáo cá nhân M1 | [BAO_CAO_CA_NHAN_M1_AURA.md](docs/design/BAO_CAO_CA_NHAN_M1_AURA.md) |
| Ôn luồng hệ thống và câu hỏi vấn đáp | [VAN_DAP_LUONG_HE_THONG_AURA.md](docs/design/VAN_DAP_LUONG_HE_THONG_AURA.md) |
| Học công nghệ qua 3 phần | [docs/learning/README.md](docs/learning/README.md) |
| Activity và Sequence theo chức năng | [Danh mục sơ đồ](docs/design/diagrams/README.md) |
| Luồng NiFi từ khi gửi ảnh | [Sơ đồ NiFi](docs/nifi/diagrams/README.md) |

Bản hướng dẫn có mật khẩu được cấp riêng và giữ cục bộ trong `.review-evidence/`, thuộc danh sách Git ignore. Bản trên GitHub dùng placeholder. Web demo: [https://localhost:5320](https://localhost:5320).

## Tài liệu kỹ thuật cần giữ

- [SRS v0.2](docs/requirements/srs_v0.2.md) và [ma trận truy vết v0.2](docs/requirements/requirements_traceability_matrix_v0.2.md).
- [SAD — kiến trúc hệ thống](docs/design/sad_v1.0.md), [thiết kế backend và OOP](docs/design/scrum404_backend_oop_design.md).
- [Các quyết định kiến trúc ADR](docs/adr/ADR-005-shared-design-decisions-d1-d6.md).
- `contracts/`: hợp đồng API và schema; `infra/`: triển khai, bảo mật và migration; `tests/` và tài liệu kiểm thử: chứng cứ hành vi phần mềm.
- `data-assets/` và metadata/giấy phép dữ liệu, `model-artifacts/` và manifest model: phục vụ truy xuất nguồn dữ liệu, tái lập và đối chiếu kết quả.

Các quyết định kiến trúc, migration, giấy phép và bằng chứng kiểm thử có giá trị lịch sử được giữ cùng tài liệu hiện hành để bảo toàn truy vết.

## Phiên bản và phạm vi tài liệu

- Báo cáo, sơ đồ và lời giải thích được đối chiếu nền `develop@610462a` ngày 12/12/2026.
- Bản sửa nút Chi tiết `c6cf7e7` được tích hợp trong lượt đồng bộ này; model và dữ liệu demo giữ nguyên.
- Các tài liệu ghi ngày cũ là snapshot theo thời điểm. Đối chiếu [trạng thái yêu cầu hiện hành](docs/requirements/current_status_20261209.md) và manifest triển khai khi đọc trạng thái runtime.
- Các đường dẫn Windows trong tài liệu ôn tập hoặc biên bản là ví dụ/nguồn đối chiếu của máy đã nghiệm thu; dùng đường dẫn checkout thực tế khi áp dụng trên máy khác.

Biên bản dọn file và các nhóm được giữ lại: [BAO_CAO_DON_DEP_20261212.md](BAO_CAO_DON_DEP_20261212.md).
