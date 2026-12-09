$ErrorActionPreference = 'Stop'
$fixture = Join-Path ([IO.Path]::GetTempPath()) ('.stage-aura-schedule-' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $fixture | Out-Null
try {
    $secretFile = Join-Path $fixture 'private.xml'
    @{ BackupKey = (ConvertTo-SecureString ([Convert]::ToBase64String((New-Object byte[] 32))) -AsPlainText -Force);
       PostgresPassword = (ConvertTo-SecureString 'synthetic-only' -AsPlainText -Force) } | Export-Clixml -LiteralPath $secretFile
    $settingsFile = Join-Path $fixture "settings'fixture.json"
    @{ Database='aura_test';User='postgres';Container='owned-test-fixture';StorageProvider='Local';AssetRoot=$fixture;
       BackupDir=(Join-Path $fixture 'backups');SecretFile=$secretFile } | ConvertTo-Json | Set-Content -LiteralPath $settingsFile
    $capture = [Collections.Generic.List[object]]::new()
    function New-ScheduledTaskAction { param($Execute,$Argument,$WorkingDirectory) [pscustomobject]@{Execute=$Execute;Arguments=$Argument;WorkingDirectory=$WorkingDirectory} }
    function New-ScheduledTaskTrigger { param([switch]$Daily,$At) [pscustomobject]@{Daily=$Daily;At=$At} }
    function New-ScheduledTaskPrincipal { param($UserId,$LogonType,$RunLevel) [pscustomobject]@{UserId=$UserId;LogonType=$LogonType;RunLevel=$RunLevel} }
    function New-ScheduledTaskSettingsSet { param([switch]$StartWhenAvailable,$MultipleInstances,$ExecutionTimeLimit) [pscustomobject]@{StartWhenAvailable=$StartWhenAvailable;MultipleInstances=$MultipleInstances} }
    function Register-ScheduledTask { param($TaskName,$Action,$Trigger,$Principal,$Settings,$Description,[switch]$Force) $capture.Add(@{Name=$TaskName;Action=$Action;Trigger=$Trigger;Principal=$Principal;Settings=$Settings}) }
    & (Join-Path $PSScriptRoot 'Install-AuraDailyBackup.ps1') -SettingsFile $settingsFile -At '02:30' -TaskName 'AURA-FixtureBackup' | Out-Null
    if ($capture.Count -ne 1 -or -not $capture[0].Trigger.Daily) { throw 'Daily task was not registered' }
    if ($capture[0].Principal.LogonType -ne 'Interactive' -or $capture[0].Principal.RunLevel -ne 'Limited') { throw 'Task must run as limited current user without storing account password' }
    $encoded = ($capture[0].Action.Arguments -split ' ')[-1]
    $command = [Text.Encoding]::Unicode.GetString([Convert]::FromBase64String($encoded))
    if ($command -notlike '*settings''''fixture.json*' -or $command -match 'synthetic-only|AURA_BACKUP_KEY|Password=') { throw 'Unsafe scheduled command or secret in arguments' }
    if (-not $capture[0].Settings.StartWhenAvailable -or $capture[0].Settings.MultipleInstances -ne 'IgnoreNew') { throw 'Missed run/overlap policy missing' }
    if ($capture[0].Action.Execute -match '[\\/]WindowsApps[\\/]' -or -not (Test-Path -LiteralPath $capture[0].Action.Execute)) { throw 'Task executable is not stable' }
    if ($capture[0].Action.WorkingDirectory -ne $PSScriptRoot) { throw 'Task working directory was not pinned' }
    $capture.Clear()
    foreach ($badPath in @((Join-Path $fixture 'missing/pwsh.exe'), (Join-Path $fixture 'WindowsApps/old-runtime/pwsh.exe'))) {
        if ($badPath -like '*WindowsApps*') { New-Item -ItemType Directory -Path (Split-Path $badPath) -Force | Out-Null; New-Item -ItemType File -Path $badPath | Out-Null }
        $rejected = $false
        try { & (Join-Path $PSScriptRoot 'Install-AuraDailyBackup.ps1') -SettingsFile $settingsFile -PowerShellPath $badPath | Out-Null }
        catch { $rejected=$true }
        if (-not $rejected -or $capture.Count -ne 0) { throw 'Missing or app-version executable was registered' }
    }
    & (Join-Path $PSScriptRoot 'Install-AuraDailyBackup.ps1') -SettingsFile $settingsFile -WhatIf | Out-Null
    if ($capture.Count -ne 0) { throw 'WhatIf unexpectedly registered a task' }
    $valid = Get-Content -LiteralPath $settingsFile -Raw | ConvertFrom-Json -AsHashtable
    foreach ($retention in @(0, 3651, 'not-days', 1.5)) {
        $invalidRetention = $valid.Clone()
        $invalidRetention.RetentionDays = $retention
        $invalidRetention | ConvertTo-Json | Set-Content -LiteralPath $settingsFile
        $rejected = $false
        try { & (Join-Path $PSScriptRoot 'Install-AuraDailyBackup.ps1') -SettingsFile $settingsFile | Out-Null }
        catch { $rejected = $true }
        if (-not $rejected -or $capture.Count -ne 0) { throw 'Invalid retention registered a daily task' }
    }
    $valid | ConvertTo-Json | Set-Content -LiteralPath $settingsFile
    $invalid = Get-Content -LiteralPath $settingsFile -Raw | ConvertFrom-Json -AsHashtable
    $invalid.Password = 'must-never-be-configured-in-json'
    $invalid | ConvertTo-Json | Set-Content -LiteralPath $settingsFile
    $rejected = $false
    try { & (Join-Path $PSScriptRoot 'Invoke-AuraScheduledBackup.ps1') -SettingsFile $settingsFile -ValidateOnly | Out-Null }
    catch { $rejected=$true }
    if (-not $rejected) { throw 'Plaintext settings password accepted' }
    $azure = $valid.Clone(); $azure.StorageProvider='AzureBlob'; $azure.Remove('AssetRoot')
    $azure.StorageContainers='aura-originals,aura-annotations,aura-reports'
    $azure | ConvertTo-Json | Set-Content -LiteralPath $settingsFile
    $previousStorage = $env:AURA_STORAGE_CONNECTION_STRING
    $rejected = $false
    try { & (Join-Path $PSScriptRoot 'Invoke-AuraScheduledBackup.ps1') -SettingsFile $settingsFile -ValidateOnly | Out-Null }
    catch { $rejected=$true }
    if (-not $rejected) { throw 'Azure schedule accepted missing protected storage credentials' }
    $private = Import-Clixml -LiteralPath $secretFile
    $private.StorageConnectionString = ConvertTo-SecureString 'synthetic-storage-only' -AsPlainText -Force
    $private | Export-Clixml -LiteralPath $secretFile
    & (Join-Path $PSScriptRoot 'Invoke-AuraScheduledBackup.ps1') -SettingsFile $settingsFile -ValidateOnly | Out-Null
    if ($env:AURA_STORAGE_CONNECTION_STRING -cne $previousStorage) { throw 'Storage environment leaked after validation' }
    Write-Output 'PASS: daily scheduler registration, private secret validation, quoting, least privilege, overlap, WhatIf and plaintext rejection (no OS task created)'
}
finally {
    $absolute = [IO.Path]::GetFullPath($fixture)
    if (-not $absolute.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()), [StringComparison]::OrdinalIgnoreCase) -or
        -not [IO.Path]::GetFileName($absolute).StartsWith('.stage-aura-schedule-')) { throw 'Unsafe fixture cleanup path' }
    Remove-Item -LiteralPath $absolute -Recurse -Force
}
