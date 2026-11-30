# M1 Sprint 8 — trạng thái bàn giao ngày30/11/2026

Nhánh `feat/m1-sprint8`, draft [PR124](https://github.com/CattyGame/XD-PMHDT/pull/124). Các key lấy từ Jira thực tế; placeholder trong kế hoạch cũ không phải key hiện hành. Ngày thực thi sau hạn kế hoạch không đồng nghĩa hạn nộp đã được gia hạn.

| Jira / phạm vi | Phần đã triển khai và bằng chứng | Còn để nghiệm thu |
|---|---|---|
| SCRUM-416 — release/rollback | Manifest source/image/model/config/contracts/migrations; rollback TEST32,671s, protected rows/schema không đổi; [report](m1_sprint8_scrum416_rollback_20261129.md) | Các prerequisite/review và gate release; current/target app source giống nhau nên chưa chứng minh rollback khác business behavior/schema |
| SCRUM-427 — fresh-machine handoff | Installer/readiness/native/PDF; new volumes trên host có cache136,547s; offline images/models/runbook; [report](m1_sprint8_scrum427_rehearsal_20261130.md) | Máy/VM sạch, người nhận khác, transfer/load/cache timings và prerequisite416/423/426 |
| SCRUM-417 — SAD/ADR/release notes | SAD4+1, ADR005D1–D6 provenance, OOP→source/test, README và RTM limitations; [checklist](../testing/w8_m1_architecture_acceptance.md) | Team review/prerequisite416; chưa có SRS/RTMv0.2 ngoài repo để đối chiếu toàn bộ |
| SCRUM-428 — business smoke | Real native/PDF, corrupt reject không charge, Worker outage/recovery, settlement/inbox/replay; PASS64,984s; [report](../testing/m1_sprint8_scrum428_rehearsal_20261130.md) | Prerequisite427/418; không thay load/clinical/fresh-machine hoặc đầy đủ browser journeys |
| SCRUM-422 — demo Sandbox/Chat/FCM | [Runbook](../testing/m1_sprint8_demo_runbook.md), receipt template/fallback có nhãn; real Firebase/Sandbox success/replay/failure+ledger và58UI tests; [report](../testing/m1_sprint8_scrum422_rehearsal_20261130.md) | Hai phiên tài khoản/thiết bị thật, foreground/background/click/revoke và thành viên khác diễn lại; prerequisite383/394/411 |

**M1 chưa đủ điều kiện xác nhận tất cả Sprint8 Done.** Core tooling/tài liệu và các phép thử nêu trên đã có bằng chứng theo phạm vi. Các trường chưa quan sát giữ null/PENDING; không gán receipt, xác nhận operator, model approval hoặc clinical sign-off giả.

## Tách các gate để không xử lý sai thứ tự

1. Team review và nghiệp vụ hiện có có thể tiếp tục trên candidate đã khóa; chỉ đánh dấu đúng phạm vi bằng chứng, không auto-close Jira hoặc merge develop.
2. Người nhận chạy [fresh-install runbook](m1_sprint8_fresh_install_runbook.md) trên môi trường sạch; installer trên host cũ/new volumes không thay bước này.
3. Hai phiên/tài khoản cùng operator thực hiện [demo runbook](../testing/m1_sprint8_demo_runbook.md); receipt FCM/device/click phải thuộc chính SHA/profile của lượt đó.
4. [Sửa đổi 30/11](../requirements/nfr9_xts128_amendment_20261130.md) chấp nhận volume XTS-AES 128/256, 100%, Protection On. Evidence quản trị/mapping storage còn cần xác minh; latency/capacity, security findings Sprint7 và SCRUM-373 vẫn độc lập. Sprint7 đang tạm dừng ngoài sửa đổi cipher này. Không tự mua/nâng Windows, thay mã hóa, promote checkpoint Kaggle hoặc sửa số đo để vượt gate.

Source ứng dụng thực tế đã chạy vẫn `1f559e8a7f1e7403a42e4798800e38b3e58b07d0`, tree `160838239f9d02df6f58d9b740b0faaf0ffe68f3`; host tools/docs có commit riêng ghi trong PR/evidence. Candidate `releaseReady=false`. Xem [release notes](../releases/m1_sprint8_research_candidate_20261130.md) và [SAD](../design/sad_v1.0.md). Tác giả tự review; không có reviewer độc lập.
