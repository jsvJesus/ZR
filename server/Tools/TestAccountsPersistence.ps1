param(
    [ValidateRange(1, 2147483647)]
    [long]$AccountId = 3
)

$ErrorActionPreference = "Stop"

$projectRoot = (
    Resolve-Path (
        Join-Path $PSScriptRoot "..\.."
    )
).Path

$serverPath = Join-Path $projectRoot "bin\Server.exe"

if (-not (Test-Path -LiteralPath $serverPath)) {
    throw "Server.exe was not found. Build Server first."
}

if (Get-Process -Name "Server" -ErrorAction SilentlyContinue) {
    throw "Stop the running Server.exe before testing."
}

$tests = @(
    @{
        Name = "Account Sessions"
        Arguments = @("--account-test", "$AccountId")
    }
    @{
        Name = "Character Persistence Write"
        Arguments = @("--persistence-test", "write", "$AccountId")
    }
    @{
        Name = "Character Persistence Verify"
        Arguments = @("--persistence-test", "verify", "$AccountId")
    }
    @{
        Name = "Character Persistence Reset"
        Arguments = @("--persistence-test", "reset", "$AccountId")
    }
    @{
        Name = "Duplicate Session Protection"
        Arguments = @("--lease-test", "$AccountId")
    }
    @{
        Name = "Character Auto Save"
        Arguments = @("--autosave-test", "$AccountId")
    }
)

$results = @()

$stopwatch = [System.Diagnostics.Stopwatch]::StartNew()

Push-Location -LiteralPath $projectRoot

try {
    Write-Host ""
    Write-Host "========================================"
    Write-Host "ACCOUNTS AND PERSISTENCE TESTS"
    Write-Host "========================================"
    Write-Host "Test account: $AccountId"
    Write-Host ""

    foreach ($test in $tests) {
        Write-Host ""
        Write-Host "----------------------------------------"
        Write-Host "RUNNING: $($test.Name)" -ForegroundColor Cyan
        Write-Host "----------------------------------------"

        $arguments = $test.Arguments

        $testTimer = [System.Diagnostics.Stopwatch]::StartNew()

        & $serverPath @arguments

        $exitCode = $LASTEXITCODE

        $testTimer.Stop()

        $passed = $exitCode -eq 0

        $results += [PSCustomObject]@{
            Test = $test.Name
            Result = if ($passed) { "PASS" } else { "FAIL" }
            ExitCode = $exitCode
            Seconds = [Math]::Round(
                $testTimer.Elapsed.TotalSeconds,
                2
            )
        }

        if (-not $passed) {
            Write-Host ""
            Write-Host "TEST FAILED: $($test.Name)" -ForegroundColor Red

            break
        }

        Write-Host ""
        Write-Host "TEST PASSED: $($test.Name)" -ForegroundColor Green
    }
}
finally {
    Pop-Location

    $stopwatch.Stop()
}

Write-Host ""
Write-Host "========================================"
Write-Host "TEST SUMMARY"
Write-Host "========================================"

$results | Format-Table -AutoSize

$passedCount = @(
    $results | Where-Object { $_.Result -eq "PASS" }
).Count

Write-Host "Passed: $passedCount / $($tests.Count)"

Write-Host "Duration: $(
    [Math]::Round($stopwatch.Elapsed.TotalSeconds, 2)
) seconds"

if ($passedCount -ne $tests.Count) {
    Write-Host ""
    Write-Host "ACCOUNTS AND PERSISTENCE TESTS FAILED" -ForegroundColor Red

    exit 1
}

Write-Host ""
Write-Host "ALL ACCOUNTS AND PERSISTENCE TESTS PASSED" -ForegroundColor Green

exit 0
