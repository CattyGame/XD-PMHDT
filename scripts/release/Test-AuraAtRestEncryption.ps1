[CmdletBinding()]
param(
    [ValidateNotNullOrEmpty()][string[]]$MountPoint = @('C:', 'D:'),
    [string]$OutputFile
)

# Read only: never collect protectors/recovery keys or change disk encryption.
function Get-AuraAtRestEvidence {
    param([ValidateNotNullOrEmpty()][string[]]$Drives)
    $rows = foreach ($drive in $Drives) {
        if ($drive -notmatch '^[A-Za-z]:$') { throw 'Use an explicit drive letter such as D:.' }
        try {
            $volume = @(Get-CimInstance -Namespace 'root/CIMV2/Security/MicrosoftVolumeEncryption' `
                -ClassName Win32_EncryptableVolume -Filter "DriveLetter='$drive'" -ErrorAction Stop)
            if ($volume.Count -ne 1) { throw 'Volume unavailable.' }
            $method = Invoke-CimMethod -InputObject $volume[0] -MethodName GetEncryptionMethod -ErrorAction Stop
            $conversion = Invoke-CimMethod -InputObject $volume[0] -MethodName GetConversionStatus -ErrorAction Stop
            $protection = Invoke-CimMethod -InputObject $volume[0] -MethodName GetProtectionStatus -ErrorAction Stop
            if ($method.ReturnValue -ne 0 -or $conversion.ReturnValue -ne 0 -or $protection.ReturnValue -ne 0) {
                throw 'BitLocker query failed.'
            }
            # WMI enum values differ from manage-bde/FVE registry policy values.
            $pass = $method.EncryptionMethod -in @(6, 7) -and $conversion.ConversionStatus -eq 1 `
                -and $conversion.EncryptionPercentage -eq 100 -and $protection.ProtectionStatus -eq 1
            [pscustomobject]@{
                mountPoint = $drive.ToUpperInvariant()
                status = $(if ($pass) { 'PASS' } else { 'FAIL' })
                encryptionMethodCode = $method.EncryptionMethod
                conversionStatusCode = $conversion.ConversionStatus
                encryptedPercent = $conversion.EncryptionPercentage
                protectionStatusCode = $protection.ProtectionStatus
            }
        } catch {
            [pscustomobject]@{ mountPoint = $drive.ToUpperInvariant(); status = 'NOT_TESTED'
                reason = 'Cannot query BitLocker; run Windows PowerShell as administrator on the deployment host.' }
        }
    }
    $rows = @($rows)
    if ($rows.Count -eq 0) { throw 'At least one explicit storage drive is required.' }
    [pscustomobject]@{
        schemaVersion = 2
        collectedAtUtc = [DateTime]::UtcNow.ToString('o')
        status = $(if ($rows.status -contains 'FAIL') { 'FAIL' }
            elseif ($rows.status -contains 'NOT_TESTED') { 'NOT_TESTED' } else { 'PASS' })
        requirement = 'XTS-AES 128 minimum at rest (XTS-AES 256 accepted), fully encrypted and Protection On for every declared storage drive; approved 2026-11-30'
        scope = 'Windows volume queries only; separately bind Docker/data/backup/secret paths to these drives. Not a TLS or application acceptance.'
        volumes = $rows
    }
}

if ($MyInvocation.InvocationName -ne '.') {
    if ([string]::IsNullOrWhiteSpace($OutputFile)) { throw 'An explicit OutputFile is required.' }
    $result = Get-AuraAtRestEvidence -Drives $MountPoint
    $json = $result | ConvertTo-Json -Depth 5
    [IO.File]::WriteAllText($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputFile), $json)
    Write-Output $json
    if ($result.status -ne 'PASS') { exit 1 }
}
