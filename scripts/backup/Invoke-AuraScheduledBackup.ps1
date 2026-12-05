[CmdletBinding()]
param([Parameter(Mandatory)][string]$SettingsFile, [switch]$ValidateOnly)
$ErrorActionPreference = 'Stop'
$settingsPath = (Resolve-Path -LiteralPath $SettingsFile).Path
$settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json -AsHashtable
$allowed = @('Database','User','Container','StorageProvider','AssetRoot','BackupDir','SecretFile','RetentionDays')
if ($settings.Keys | Where-Object { $_ -notin $allowed }) { throw 'Backup settings contain unsupported or plaintext credential fields' }
foreach ($required in @('Database','User','Container','StorageProvider','BackupDir','SecretFile')) {
    if ($settings[$required] -isnot [string] -or [string]::IsNullOrWhiteSpace($settings[$required])) { throw "Missing backup setting: $required" }
}
if ($settings.StorageProvider -notin @('Local','AzureBlob')) { throw 'Unknown private storage provider' }
if ($settings.ContainsKey('RetentionDays') -and
    (($settings.RetentionDays -isnot [int] -and $settings.RetentionDays -isnot [long]) -or
     $settings.RetentionDays -lt 1 -or $settings.RetentionDays -gt 3650)) { throw 'RetentionDays must be an integer from 1 to 3650' }
foreach ($field in @('BackupDir','AssetRoot','SecretFile')) {
    if ($settings[$field] -and -not [IO.Path]::IsPathRooted($settings[$field])) {
        $settings[$field] = [IO.Path]::GetFullPath((Join-Path (Split-Path $settingsPath) $settings[$field]))
    }
}
if ($settings.StorageProvider -eq 'Local' -and (-not $settings.AssetRoot -or -not (Test-Path -LiteralPath $settings.AssetRoot -PathType Container))) { throw 'Local backup requires an existing private AssetRoot' }
$private = Import-Clixml -LiteralPath $settings.SecretFile
if ($private.BackupKey -isnot [Security.SecureString] -or $private.PostgresPassword -isnot [Security.SecureString]) { throw 'Backup secrets must be encrypted SecureString values from the current Windows account' }
$key = [Net.NetworkCredential]::new('', $private.BackupKey).Password
$password = [Net.NetworkCredential]::new('', $private.PostgresPassword).Password
try {
    . (Join-Path $PSScriptRoot 'Backup.Common.ps1')
    $keys = Get-BackupKeys $key
    [Security.Cryptography.CryptographicOperations]::ZeroMemory($keys.Enc)
    [Security.Cryptography.CryptographicOperations]::ZeroMemory($keys.Mac)
    if ($ValidateOnly) { Write-Output 'PASS: scheduled backup settings and current-user encrypted secrets'; return }
    $settings.Remove('SecretFile')
    & (Join-Path $PSScriptRoot 'Backup-AuraDatabase.ps1') @settings -Password $password -EncryptionKey $key
}
finally { $key=$null; $password=$null; $private=$null }
