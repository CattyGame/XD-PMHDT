# M1 Sprint 8 — candidate nghiên cứu hiện hành, 02/12/2026

> Release notes lịch sử, khóa identity 02/12. [Đối soát 04/12](../development/m1_sprint8_handoff_status_20261204.md) ghi runtime mới, các sửa transport/FCM/dependency và những gate còn thiếu; không tái sử dụng số đo cũ cho source mới.

## Identity và phạm vi

Nhánh sửa: `fix/m1-sprint8-completion`, tích hợp `origin/develop@5ce676a0aa2943373fe9a45f3c6d4266cc75ca0f` vào công cụ Sprint8. **Source baseline không phải image digest hoặc kết quả runtime**; manifest/receipt mới khóa full SHA/tree thực tế sau commit, image IDs và model/config/contracts/migrations.

Phạm vi: FUNDUS, Billing Sandbox/TEST, private result/report và AI nghiên cứu có abstention. Không đổi clinical gate SCRUM-373, không bổ sung OCT/DICOM/FHIR, không promote RRWNet V4/SSL. Đo lại hiệu năng được hoãn theo quyết định chủ dự án; giữ ngưỡng/known limitation.

## Artifact serving phải khóa

| Tên trong manifest | Artifact | SHA-256 |
|---|---|---|
| dr-resnet34 | ResNet34 APTOS A, `model.pt`, FOV pad384 | `25e2fb41f73539e9796716e9980f0c908bae7845efb78e7f06fc3cdff2ec7494` |
| rrwnet | RITE `model.safetensors` | `32d93fa770f2f1c52359cc30ae524346043443b972b108974dbf524db8104485` |
| optic-disc | LU-Net v2 `lunetv2_odc.onnx` | `f72f6c9ea2ade798b80539de77fa610bb6553bb0fd7fcb78d1e841982cae0b5f` |
| avr-descriptor | `runtime.json` xác minh weights AVR | `a0b4a83af4c65ab32aafbaee6eff1eec2964bc6e63c92e536d353b05628b66aa` |

AI API1.4.0, Grad-CAM `FUNDUS_FOV_PAD_384_V1`; historical AI1.3/HRF224 chỉ đọc lại kết quả. **50 migration entries** lấy từ initializer, giữ order/checksum kể cả reapply role hardening. Model/artifacts ở ngoài Git; khả năng phân phối theo giấy phép từng artifact, RITE weights CC-BY-NC-4.0. Không kèm dataset Iowa/APTOS gốc hoặc private config vào gói công khai.

## Công cụ đã cập nhật

- Installer kiểm ready/API1.4/engine/JWT và profile integrated A; từ chối HRF/implicit DR trước deploy.
- Scheme probe lấy từ Gateway private profile; TLS giữ HTTPS và default certificate trust, không verify=false.
- Smoke kiểm descriptor AVR, checkpoint DR và geometry/model provenance A384; giữ null+reason và non-mock.
- Package/rollback tiếp tục fail closed với wrong SHA/image/model/migration, required tests skip, unsafe archive, foreign fixture hoặc dữ liệu đang xử lý.
- Rollback chỉ đổi application images khi model/config/contracts/migrations tương thích; không down migration hoặc xóa volume.

## Bằng chứng và trạng thái

[Trạng thái năm task](../development/m1_sprint8_handoff_status_20261202.md) là index hiện hành. Raw RED/GREEN và controls nằm tại `.review-evidence/m1-sprint8-completion-20261202/` trên máy thực hiện. Raw folder có thể chứa cấu hình private của fixture; chỉ chia sẻ whitelist đã lọc, không nén toàn bộ.

Các số **32,671s rollback / 136,547s cached install / 64,984s smoke** trong [report30/11](m1_sprint8_research_candidate_20261130.md) giữ nguyên là historical HRF224/45-migration evidence. Không đổi SHA của các số đó sang candidate mới.

Candidate R2 khóa source `ce69ef7f2e91ac5192ee10f72d1c34ccd47c545e`, ZIP SHA-256 `d3a6fb6efb3e0150c53b55ecf51b09754c96b72c504952b5adb1417260b3250c`. [Runtime report](../testing/m1_sprint8_runtime_rehearsal_20261202.md) ghi cài đặt191,250s, smoke60,406s, rollback33,938s, Sandbox API và scan13 image/source PASS. Rollback dùng đích `5ce676a` có cùng mã ứng dụng; không gọi đây là thử tương thích giữa hai phiên bản nghiệp vụ.

Đã xuất archive22 image identities cho current/compatible target và khôi phục13 container dùng chung. Trạng thái vẫn **DRAFT, releaseReady=false**: required acceptance/TRX chưa gom đủ; hiệu năng hoãn đo lại; chưa có máy sạch/người nhận khác, hai-browser/device FCM hoặc release approval. CI xanh và runtime rehearsal không tự đóng những phần này.

## Nhận và diễn lại

- [Release/rollback](../development/m1_sprint8_release_runbook.md).
- [Fresh-machine](../development/m1_sprint8_fresh_install_runbook.md): download/load/setup đo riêng, nguyên liệu private chuyển qua kênh riêng.
- [Smoke nghiệp vụ](../testing/m1_sprint8_smoke_runbook.md): không thay benchmark hoặc clinical gate.
- [Demo Sandbox/Chat/FCM](../testing/m1_sprint8_demo_runbook.md): hai session/account, receipt thiết bị và revoke; video có nhãn dự phòng.
- [SAD](../design/sad_v1.0.md), [ADR005](../adr/ADR-005-shared-design-decisions-d1-d6.md), [SRS v0.2](../requirements/srs_v0.2.md), [RTM v0.2](../requirements/requirements_traceability_matrix_v0.2.md).

Cipher hiện hành: XTS-AES128 tối thiểu, host C/D đã có bằng chứng quản trị01/12 trong amendment. Ánh xạ storage/candidate mới, TLS và scan image vẫn kiểm theo target thật. Không yêu cầu nâng Windows hoặc bật lại AES256.
