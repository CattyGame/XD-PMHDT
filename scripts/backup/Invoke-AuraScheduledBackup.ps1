[CmdletBinding()]
param([Parameter(Mandatory)][string]$SettingsFile, [switch]$ValidateOnly)
$ErrorActionPreference = 'Stop'
$settingsPath = (Resolve-Path -LiteralPath $SettingsFile).Path
$settings = Get-Content -LiteralPath $settingsPath -Raw | ConvertFrom-Json -AsHashtable
$allowed = @('Database','User','Container','StorageProvider','StorageContainers','StorageServiceContainer','AssetRoot','BackupDir','SecretFile','RetentionDays')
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
$previousStorage = $env:AURA_STORAGE_CONNECTION_STRING
$previousContainers = $env:AURA_STORAGE_CONTAINERS
try {
    if ($settings.StorageProvider -eq 'AzureBlob') {
        if ($settings.StorageContainers -isnot [string] -or
            @($settings.StorageContainers.Split(',') | Where-Object { $_ -notmatch '^[a-z0-9](?!.*--)[a-z0-9-]{1,61}[a-z0-9]$' }).Count -gt 0) {
            throw 'AzureBlob backup requires an explicit valid StorageContainers inventory'
        }
        if ($private.StorageConnectionString -isnot [Security.SecureString]) {
            throw 'AzureBlob backup requires a current-user encrypted StorageConnectionString'
        }
        $env:AURA_STORAGE_CONNECTION_STRING = [Net.NetworkCredential]::new('', $private.StorageConnectionString).Password
        $env:AURA_STORAGE_CONTAINERS = $settings.StorageContainers
        if ($settings.StorageServiceContainer) {
            if ($settings.StorageServiceContainer -notmatch '^[A-Za-z0-9][A-Za-z0-9_.-]+$') { throw 'Invalid storage service container' }
            $binding = (& docker port $settings.StorageServiceContainer '10000/tcp') -join ''
            if ($LASTEXITCODE -ne 0 -or $binding -notmatch '^127\.0\.0\.1:([0-9]+)$') { throw 'Storage service must publish a loopback-only port' }
            $port = $Matches[1]
            $env:AURA_STORAGE_CONNECTION_STRING = $env:AURA_STORAGE_CONNECTION_STRING -replace '(BlobEndpoint=https://)[^/;]+/',"`${1}127.0.0.1:$port/"
            if ($env:AURA_STORAGE_CONNECTION_STRING -notmatch 'BlobEndpoint=https://127\.0\.0\.1:') { throw 'Local backup requires the verified HTTPS endpoint' }
        }
    }
    . (Join-Path $PSScriptRoot 'Backup.Common.ps1')
    $keys = Get-BackupKeys $key
    [Security.Cryptography.CryptographicOperations]::ZeroMemory($keys.Enc)
    [Security.Cryptography.CryptographicOperations]::ZeroMemory($keys.Mac)
    if ($ValidateOnly) { Write-Output 'PASS: scheduled backup settings and current-user encrypted secrets'; return }
    $settings.Remove('SecretFile')
    $settings.Remove('StorageContainers')
    $settings.Remove('StorageServiceContainer')
    & (Join-Path $PSScriptRoot 'Backup-AuraDatabase.ps1') @settings -Password $password -EncryptionKey $key
}
finally { $env:AURA_STORAGE_CONNECTION_STRING=$previousStorage; $env:AURA_STORAGE_CONTAINERS=$previousContainers; $key=$null; $password=$null; $private=$null }
