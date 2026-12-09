[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$SettingsFile,
    [ValidatePattern('^(?:[01][0-9]|2[0-3]):[0-5][0-9]$')][string]$At='02:00',
    [ValidatePattern('^AURA-[A-Za-z0-9-]+$')][string]$TaskName='AURA-DailyBackup',
    [string]$PowerShellPath=''
)
$ErrorActionPreference = 'Stop'
if (-not $PowerShellPath) {
    $systemPowerShell = Join-Path $env:ProgramFiles 'PowerShell/7/pwsh.exe'
    $PowerShellPath = if (Test-Path -LiteralPath $systemPowerShell -PathType Leaf) { $systemPowerShell }
        else { Join-Path $env:USERPROFILE '.aura/tools/powershell/7/pwsh.exe' }
}
$powerShell = (Resolve-Path -LiteralPath $PowerShellPath -ErrorAction Stop).Path
# App-version paths disappear on upgrades; scheduled jobs must use an independently installed PowerShell.
if ($powerShell -match '[\\/]WindowsApps[\\/]' -or [IO.Path]::GetFileName($powerShell) -ine 'pwsh.exe') {
    throw 'Use a stable installed/portable PowerShell 7 path outside WindowsApps.'
}
& $powerShell -NoProfile -NonInteractive -Command 'if ($PSVersionTable.PSVersion -lt [version]"7.3") { exit 1 }'
if ($LASTEXITCODE -ne 0) { throw 'Scheduled backup requires PowerShell 7.3 or newer.' }
$settingsPath = (Resolve-Path -LiteralPath $SettingsFile).Path
$runner = Join-Path $PSScriptRoot 'Invoke-AuraScheduledBackup.ps1'
$toolPaths = @((Join-Path $env:LOCALAPPDATA 'Programs/DockerDesktop/resources/bin'),
    (Join-Path $env:ProgramFiles 'Docker/Docker/resources/bin'), (Join-Path $env:ProgramFiles 'dotnet')) |
    Where-Object { Test-Path -LiteralPath $_ -PathType Container }
$toolPrefix = ($toolPaths -join ';') + ';'
$previousPath = $env:PATH
try { $env:PATH = $toolPrefix + $env:PATH; & $runner -SettingsFile $settingsPath -ValidateOnly | Out-Null }
finally { $env:PATH = $previousPath }
$command = "& '$($runner.Replace("'", "''"))' -SettingsFile '$($settingsPath.Replace("'", "''"))'"
$command = '$env:PATH = ' + "'$($toolPrefix.Replace("'", "''"))'" + ' + $env:PATH; ' + $command
$encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
if ($PSCmdlet.ShouldProcess($TaskName, 'Register/update daily encrypted backup as current limited Windows user')) {
    $action = New-ScheduledTaskAction -Execute $powerShell -Argument "-NoProfile -NonInteractive -EncodedCommand $encoded" -WorkingDirectory $PSScriptRoot
    $trigger = New-ScheduledTaskTrigger -Daily -At $At
    $principal = New-ScheduledTaskPrincipal -UserId ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -LogonType Interactive -RunLevel Limited
    $settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Hours 4)
    Register-ScheduledTask -TaskName $TaskName -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Force -Description 'AURA encrypted DB/private-assets backup; secrets stay in current-user protected file'
}
