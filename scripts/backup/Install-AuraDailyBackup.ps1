[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$SettingsFile,
    [ValidatePattern('^(?:[01][0-9]|2[0-3]):[0-5][0-9]$')][string]$At='02:00',
    [ValidatePattern('^AURA-[A-Za-z0-9-]+$')][string]$TaskName='AURA-DailyBackup'
)
$ErrorActionPreference = 'Stop'
$settingsPath = (Resolve-Path -LiteralPath $SettingsFile).Path
$runner = Join-Path $PSScriptRoot 'Invoke-AuraScheduledBackup.ps1'
& $runner -SettingsFile $settingsPath -ValidateOnly | Out-Null
$command = "& '$($runner.Replace("'", "''"))' -SettingsFile '$($settingsPath.Replace("'", "''"))'"
$encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
if ($PSCmdlet.ShouldProcess($TaskName, 'Register daily encrypted backup as current limited Windows user')) {
    $action = New-ScheduledTaskAction -Execute (Get-Command pwsh -ErrorAction Stop).Source -Argument "-NoProfile -NonInteractive -EncodedCommand $encoded"
    $trigger = New-ScheduledTaskTrigger -Daily -At $At
    $principal = New-ScheduledTaskPrincipal -UserId ([Security.Principal.WindowsIdentity]::GetCurrent().Name) -LogonType Interactive -RunLevel Limited
    $settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -MultipleInstances IgnoreNew -ExecutionTimeLimit (New-TimeSpan -Hours 4)
    Register-ScheduledTask -TaskName $TaskName -Action $action -Trigger $trigger -Principal $principal -Settings $settings -Description 'AURA encrypted DB/private-assets backup; secrets stay in current-user protected file'
}
