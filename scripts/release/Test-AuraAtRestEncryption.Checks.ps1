$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/Test-AuraAtRestEncryption.ps1"
$script:Method = 7
$script:Conversion = 1
$script:Percent = 100
$script:Protection = 1
$script:UnavailableDrive = $null
function Get-CimInstance {
    param($Namespace, $ClassName, $Filter, $ErrorAction)
    if ($Filter -eq "DriveLetter='$script:UnavailableDrive'") { throw 'Fixture access denied' }
    [pscustomobject]@{ Fixture = $true }
}
function Invoke-CimMethod {
    param($InputObject, $MethodName, $ErrorAction)
    switch ($MethodName) {
        GetEncryptionMethod { [pscustomobject]@{ ReturnValue = 0; EncryptionMethod = $script:Method } }
        GetConversionStatus { [pscustomobject]@{ ReturnValue = 0; ConversionStatus = $script:Conversion; EncryptionPercentage = $script:Percent } }
        GetProtectionStatus { [pscustomobject]@{ ReturnValue = 0; ProtectionStatus = $script:Protection } }
        default { throw 'Unexpected method; collector must not mutate encryption or access protectors.' }
    }
}
function Assert-Status($Expected) {
    $evidence = Get-AuraAtRestEvidence -Drives @('C:', 'D:')
    if ($evidence.status -ne $Expected -or $evidence.volumes.Count -ne 2) { throw "Expected $Expected" }
    if (($evidence | ConvertTo-Json -Depth 5) -match 'RecoveryPassword|KeyProtector') { throw 'Sensitive field exported' }
}
Assert-Status 'PASS'
$script:Method = 6; Assert-Status 'FAIL' # XTS-AES 128 is not an exception.
$script:Method = 7; $script:Protection = 0; Assert-Status 'FAIL'
$script:Protection = 1; $script:Conversion = 2; Assert-Status 'FAIL' # Rounded 100% is insufficient.
$script:Conversion = 1; $script:UnavailableDrive = 'D:'; Assert-Status 'NOT_TESTED'
$invalidDenied = $false
try { Get-AuraAtRestEvidence -Drives @('D:\data') | Out-Null } catch { $invalidDenied = $true }
if (-not $invalidDenied) { throw 'Invalid drive accepted' }
$emptyDenied = $false
try { Get-AuraAtRestEvidence | Out-Null } catch { $emptyDenied = $true }
if (-not $emptyDenied) { throw 'Omitted drive list accepted' }
Write-Output 'PASS: AES-256, AES-128 rejection, suspended protection, incomplete conversion, access denied and invalid drive; CIM methods are test doubles.'
