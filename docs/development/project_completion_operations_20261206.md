# Vận hành bản sửa toàn dự án — 06/12/2026

> Cập nhật09/12: tác vụ cần PowerShell7.3+ cài độc lập hoặc portable ở đường dẫn ổn định, không dùng WindowsApps của Codex. Thêm `-PowerShellPath` nếu khác vị trí mặc định; lịch cũ được cập nhật cùng TaskName. Xem [biên bản sửa hiện hành](project_readiness_fixes_20261209.md).

Áp dụng cho nhánh `fix/project-completion-20261205`, FUNDUS nghiên cứu V2, Billing TEST. [Báo cáo và giới hạn kiểm chứng](../testing/project-completion-20261205/README.md). Không dùng bằng chứng image cũ để ký release source mới.

## 1. Triển khai API và web cùng phiên bản

Build Profile API, Analysis API, Worker, AI Core và web từ cùng source. Không có migration mới cho thông tin y tế: các cột đã tồn tại; initializer hiện có 54 entries. Contract Profile tăng lên `0.2.1`, thay đổi bổ sung `medicalDetails`. GET/PATCH `/api/v1/profiles/me` vẫn dùng bearer và `If-Match`; không cho client gửi account/tenant/role. API cũ thiếu trường này làm web ẩn phần y tế và từ chối xác nhận lưu nếu đã gửi yêu cầu y tế.

Các luồng cần owner kiểm sau rollout:

| Luồng | Cách kiểm | Kết quả mong đợi |
|---|---|---|
| Tự đăng ký Email | Bật Email/Password trong Firebase Authentication của project, cấu hình authorized domain; mở `/login`, chọn tạo tài khoản | Firebase tạo người dùng, Identity bootstrap và Profile phải READY trước khi vào ứng dụng. Không tự cấp vai trò bác sĩ/admin |
| Đăng ký phòng khám | Từ trang chủ mở `/clinics/register`, gửi tên và thông tin liên hệ | Nhận mã cùng trạng thái PENDING; chỉ quản trị viên phê duyệt qua luồng hiện có |
| Lịch sử cá nhân | Mở `/analyses/history`, tải lượt cũ hơn | API `/api/v1/analyses/me/history` chỉ trả dữ liệu được phép; đổi tài khoản không giữ dữ liệu phiên trước |
| Hồ sơ y tế tự khai | Mở hồ sơ cá nhân, sửa DOB/giới tính/tiền sử; thử hai tab cùng phiên bản | Lưu đúng ETag; xung đột yêu cầu tải lại. Chưa biết về tiểu đường/huyết áp giữ `null`, không tự đổi thành "Không" |
| Bác sĩ | Tải worklist hơn 20 ca, tải thêm, lọc theo ID; dùng liên kết danh bạ để tìm theo tên | Giữ cursor, không mất các trang sau; đổi clinic/thu hồi quyền xóa dữ liệu cũ |
| Xóa dữ liệu | Export trước, erase tài khoản TEST rồi thử sửa lại | Không khôi phục PHI cá nhân; không xóa nhầm bệnh án do phòng khám sở hữu |

Firebase thật chưa được tạo tài khoản mới trong lượt kiểm này; unit/browser fixtures không thay receipt từ project thật. Không sửa cấu hình Firebase của nhóm mà chưa có owner vận hành.

## 2. Monitoring cần nơi nhận thật

Hai Compose monitoring đều yêu cầu cấu hình riêng; không còn gửi về localhost sink trong container. Tạo các file ngoài Git, giới hạn ACL cho operator và container cần đọc:

- `AURA_MONITORING_WEBHOOK_URL_FILE`: một HTTPS URL nhận webhook Alertmanager, không nhúng credentials.
- `AURA_MONITORING_WEBHOOK_TOKEN_FILE`: bearer token do receiver kiểm tra.
- `AURA_MONITORING_WEBHOOK_CA_FILE`: CA PEM tin cậy cho receiver; hostname/SAN phải khớp URL.
- `AURA_MONITORING_POSTGRES_USER`, `AURA_MONITORING_POSTGRES_PASSWORD_FILE`: user riêng chỉ có CONNECT và quyền `pg_monitor` cần thiết; không dùng superuser/app owner.
- `AURA_MONITORING_POSTGRES_CA_FILE`: CA PostgreSQL; server phải bật TLS và chứng chỉ có SAN `postgres` theo hostname trong Compose.
- `GRAFANA_ADMIN_PASSWORD`: mật khẩu riêng, không dùng admin/admin.
- `AURA_DOCKER_NETWORK`: network đúng deployment. Không trỏ exporter tới cơ sở dữ liệu khác.

Kiểm trước khi bật, không in resolved Compose hoặc nội dung file private:

```powershell
python scripts/dev/validate_monitoring.py `
  --url-file $env:AURA_MONITORING_WEBHOOK_URL_FILE `
  --token-file $env:AURA_MONITORING_WEBHOOK_TOKEN_FILE `
  --ca-file $env:AURA_MONITORING_WEBHOOK_CA_FILE
```

Sau khi owner cấu hình, chạy đúng Compose monitoring của deployment, gửi alert TEST có nhãn synthetic và giữ receipt không chứa token. Cần thấy receiver nhận firing với bearer/TLS, exporter `pg_up=1`; thử sai hostname phải bị từ chối. Validator PASS chỉ xác nhận file cấu hình, không xác nhận thông báo đã đến.

Lượt local này đã kiểm parser Alertmanager 0.27, HTTPS/bearer thật và exporter PostgreSQL `verify-full`; các receiver/CA đó chỉ là fixture đã thu dọn. Cấu hình: [Alertmanager](https://prometheus.io/docs/alerting/latest/configuration/), [postgres_exporter v0.15](https://github.com/prometheus-community/postgres_exporter/tree/v0.15.0).

## 3. Backup hằng ngày bằng tài khoản Windows hiện tại

Script tái sử dụng backup DB/private assets có mã hóa của dự án. Không tự đăng ký task trên máy nhóm khi chưa có settings/secret/đích sao lưu thật. Cần PowerShell 7, Docker hoạt động và quyền đọc đúng private storage; đích backup nằm ngoài AssetRoot. Với AzureBlob, giữ cấu hình private storage hiện hành của công cụ backup.

Tạo file secret trên **chính tài khoản Windows sẽ chạy task**, ngoài Git. Key do CSPRNG tạo; lưu bản khôi phục key qua kênh riêng, không đưa vào log/comment:

```powershell
$secretPath = '<absolute-private-directory>/backup-secrets.xml'
$keyBytes = [Security.Cryptography.RandomNumberGenerator]::GetBytes(32)
@{
  BackupKey = ConvertTo-SecureString ([Convert]::ToBase64String($keyBytes)) -AsPlainText -Force
  PostgresPassword = Read-Host 'PostgreSQL backup password' -AsSecureString
} | Export-Clixml -LiteralPath $secretPath
[Security.Cryptography.CryptographicOperations]::ZeroMemory($keyBytes)
```

`Export-Clixml` dùng bảo vệ current-user trên Windows; không chuyển file này sang user/máy khác để mong giải mã được. Giới hạn ACL thư mục private. Không chạy lại đoạn tạo key nếu đã có backup cần khôi phục bằng key cũ.

Settings JSON không chứa mật khẩu, ví dụ thay toàn bộ placeholder:

```json
{
  "Database": "aura_dev",
  "User": "<backup-database-user>",
  "Container": "<actual-owned-postgres-container>",
  "StorageProvider": "Local",
  "AssetRoot": "D:/AURA/private-assets",
  "BackupDir": "D:/AURA-Backups",
  "SecretFile": "D:/AURA-private/backup-secrets.xml",
  "RetentionDays": 30
}
```

```powershell
pwsh -File scripts/backup/Invoke-AuraScheduledBackup.ps1 -SettingsFile '<settings.json>' -ValidateOnly
pwsh -File scripts/backup/Invoke-AuraScheduledBackup.ps1 -SettingsFile '<settings.json>'
pwsh -File scripts/backup/Install-AuraDailyBackup.ps1 -PowerShellPath 'C:\Program Files\PowerShell\7\pwsh.exe' -SettingsFile '<settings.json>' -At '02:00' -WhatIf
pwsh -File scripts/backup/Install-AuraDailyBackup.ps1 -PowerShellPath 'C:\Program Files\PowerShell\7\pwsh.exe' -SettingsFile '<settings.json>' -At '02:00'
```

Chỉ cài lịch sau khi backup thủ công và restore vào tài nguyên mới đã đạt. Task chạy limited/current-user, không lưu password trong argv, không chồng lượt; `StartWhenAvailable` chạy bù khi có thể. Máy phải bật, user phải đăng nhập và Docker phải sẵn sàng; đây không phải lịch chạy trên server luôn bật. Giữ log backup/restore cùng mã băm gói mã hóa; không coi đăng ký task thành công là đã có backup.

## 4. Candidate mới

Dùng [release runbook](m1_sprint8_release_runbook.md) và [fresh install](m1_sprint8_fresh_install_runbook.md). Candidate cần registry hiện hành, đúng 5 artifact ngoài Git (kể cả license), image labels khớp SHA/tree, kiểm tra không SKIP và evidence đúng phiên bản. Không sửa `releaseReady`, không lấy hash model tùy ý thay artifact serving, không đổi kết quả thiếu AVR thành 0 hay nguy cơ thấp.
