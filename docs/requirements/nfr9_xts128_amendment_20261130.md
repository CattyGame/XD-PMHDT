# NFR-9 / SCRUM-398 — sửa đổi yêu cầu mã hóa

Ngày quyết định: **30/11/2026**. Người dùng chốt: **“Tôi chuyển yêu cầu sang XTS-AES 128”**.

SRS v0.2 và RTM v0.2 áp dụng **XTS-AES 128 tối thiểu, chấp nhận XTS-AES 256**, chuyển đổi hoàn tất 100% và Protection On cho từng volume chứa dữ liệu thực tế. Không yêu cầu đổi Windows, giải mã lại ổ hoặc hạ cipher của ổ đang dùng XTS-AES 256. Các bản SRS/ZIP và báo cáo lịch sử giữ nguyên; khi sử dụng phải gửi kèm sửa đổi này.

## Phạm vi

- Đối chiếu Docker/WSL VHDX, database, blob, annotation/PDF, persistence của broker/cache, AI state, backup và secrets với ổ thực tế. Không bỏ ổ khỏi kiểm tra để tạo PASS.
- TLS **1.2 trở lên**, quản lý khóa, phân quyền và scan source/dependencies/images giữ nguyên. Backup AES-256 và token AES-256-GCM hiện có không thay đổi; backup mã hóa không chứng minh active volume đã mã hóa.
- WMI encryption method **6** là XTS-AES 128, **7** là XTS-AES 256. Chỉ đạt khi conversion status 1, encryptedPercent 100 và protection status 1. Cipher ngoài profile, protection tắt hoặc chưa hoàn tất đều không đạt; không truy vấn được trả NOT_TESTED.

## Thu bằng chứng chỉ đọc

Windows PowerShell **Run as administrator**, tại repo:

```powershell
& .\scripts\release\Test-AuraAtRestEncryption.ps1 `
    -MountPoint @('C:', 'D:') `
    -OutputFile "$env:USERPROFILE\Downloads\AURA_M1_AT_REST_EVIDENCE.json"
```

Không thu recovery key/password/protector. Test doubles trong `Test-AuraAtRestEncryption.Checks.ps1` kiểm logic collector; chỉ JSON từ host thật mới là bằng chứng mã hóa host.

## Đối soát ngày 01/12/2026

Bằng chứng quản trị lúc **2026-12-01T13:29:19.5462690Z**: C/D đều method 6, conversion 1, 100%, protection 1 → **PASS theo yêu cầu mới**. Bảng mapping thực tế xác nhận 33 mount của target TEST `aura-resnet34-a`: named volumes/layers/logs trong VHDX trên D, bind mounts trên C. Phạm vi này không chứng nhận remote storage hoặc một môi trường khác.

Xem [báo cáo và SHA bằng chứng SCRUM-398](../testing/scrum398_security_completion_20261201.md). Mã hóa là một phần của task; không tự suy ra source/images/TLS/application acceptance hay tự chuyển Jira Done từ JSON mã hóa.
