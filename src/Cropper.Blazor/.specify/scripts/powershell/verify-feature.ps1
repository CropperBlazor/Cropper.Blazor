param(
    [switch]$SkipClientBuild,
    [switch]$NoRestore
)

$ErrorActionPreference = "Stop"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1"

$WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..\..")).Path
$LibDir = Join-Path $WorkspaceRoot "Cropper.Blazor"
$TsTestsDir = Join-Path $WorkspaceRoot "Cropper.Blazor.Tests"
$UnitTestsProj = Join-Path $WorkspaceRoot "Cropper.Blazor.UnitTests\Cropper.Blazor.UnitTests.csproj"
$ClientProj = Join-Path $WorkspaceRoot "Client\Cropper.Blazor.Client.csproj"

function Invoke-Step {
    param([string]$Name, [scriptblock]$Action)
    Write-Host "`n=== [Verify] $Name ===" -ForegroundColor Cyan
    & $Action
    if ($LASTEXITCODE -ne 0) {
        throw "Verification step failed: $Name (exit code $LASTEXITCODE)"
    }
}

# Phase 0 (fail-fast & race-free): lint, typecheck, and webpack bundle before parallel .NET/Vitest runs
Invoke-Step "TypeScript ESLint" {
    Push-Location $LibDir
    try { npm.cmd run lint } finally { Pop-Location }
}

Invoke-Step "TypeScript Type Check (Library & Tests)" {
    Push-Location $LibDir
    try { npx.cmd tsc --noEmit } finally { Pop-Location }
    if ($LASTEXITCODE -ne 0) { return }
    Push-Location $TsTestsDir
    try { npx.cmd tsc --noEmit } finally { Pop-Location }
}

Invoke-Step "Webpack Build & Declarations" {
    Push-Location $LibDir
    try { npm.cmd run build:debug } finally { Pop-Location }
}

# Phase 1: run Vitest (coverage + unit) in parallel with C# unit tests (+ optional Client build)
Write-Host "`n=== [Verify] Parallel Vitest + .NET Unit Tests ===" -ForegroundColor Cyan

$jobs = @(
    Start-Job -Name "Vitest-Coverage-And-Unit" -ScriptBlock {
        $ErrorActionPreference = "Stop"
        Push-Location $using:LibDir
        try {
            npm.cmd run coverage
            if ($LASTEXITCODE -ne 0) { throw "Vitest coverage suite failed ($LASTEXITCODE)" }

            npm.cmd test
            if ($LASTEXITCODE -ne 0) { throw "Vitest unit suite failed ($LASTEXITCODE)" }
        }
        finally { Pop-Location }
    }

    Start-Job -Name "DotNet-UnitTests-And-Client" -ScriptBlock {
        $ErrorActionPreference = "Stop"
        $env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
        $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1"

        $dotnetArgs = @("-p:EnableSourceControlManagerQueries=false", "--nologo", "--verbosity", "minimal")
        if ($using:NoRestore) { $dotnetArgs += "--no-restore" }

        dotnet test $using:UnitTestsProj @dotnetArgs
        if ($LASTEXITCODE -ne 0) { throw "C# unit tests failed ($LASTEXITCODE)" }

        if (-not $using:SkipClientBuild) {
            dotnet build $using:ClientProj @dotnetArgs
            if ($LASTEXITCODE -ne 0) { throw "Client Blazor WebAssembly build failed ($LASTEXITCODE)" }
        }
    }
)

$failedJob = $null
while ($jobs | Where-Object { $_.State -eq "Running" -or $_.State -eq "NotStarted" }) {
    foreach ($job in $jobs) {
        if ($job.State -eq "Failed" -or $job.State -eq "Stopped") {
            $failedJob = $job
            break
        }
    }

    if ($null -ne $failedJob) {
        Write-Host "`n[Verify] Fail-fast triggered by $($failedJob.Name). Cancelling remaining jobs..." -ForegroundColor Red
        $jobs | Where-Object { $_.State -eq "Running" -or $_.State -eq "NotStarted" } | Stop-Job -PassThru | Out-Null
        break
    }

    Start-Sleep -Seconds 1
}

$hadFailure = $false
foreach ($job in $jobs) {
    Write-Host "`n=== [Verify] $($job.Name) ($($job.State)) ===" -ForegroundColor Cyan
    $output = Receive-Job -Job $job -ErrorAction Continue 2>&1
    if ($output) { $output | ForEach-Object { Write-Host $_ } }
    if ($job.State -ne "Completed") { $hadFailure = $true }
}

$jobs | Remove-Job -Force -ErrorAction SilentlyContinue

if ($hadFailure) {
    throw "One or more parallel verification gates failed."
}

Write-Host "`nAll non-E2E verification gates passed." -ForegroundColor Green
