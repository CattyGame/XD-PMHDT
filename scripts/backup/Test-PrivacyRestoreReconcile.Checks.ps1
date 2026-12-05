$ErrorActionPreference = 'Stop'
$restoreCheck = Join-Path $PSScriptRoot 'Test-PrivacyRestoreReconcile.ps1'

function docker { throw 'Fixture validation must run before Docker commands.' }

foreach ($incompleteFixture in @(
    @{},
    @{ RedisConnection = '127.0.0.1:56379' },
    @{ RedisContainer = 'test-redis' }
)) {
    $failure = try {
        & $restoreCheck -Container 'test-postgres' @incompleteFixture
    } catch {
        $_.Exception.Message
    }
    if ($failure -ne 'Redis verification requires both -RedisContainer and -RedisConnection for the same isolated fixture.') {
        throw "Expected rejection of an incomplete Redis fixture before service access. Got: $failure"
    }
}

Write-Output 'PASS: Incomplete Redis restore fixtures are rejected before service access.'
