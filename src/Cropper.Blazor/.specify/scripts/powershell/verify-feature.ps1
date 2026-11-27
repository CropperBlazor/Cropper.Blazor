param(
    [switch]$SkipClientBuild,
    [switch]$NoRestore
)

$ErrorActionPreference = "Stop"
$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1"

$WorkspaceRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..\..")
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

Invoke-Step "TypeScript ESLint" {
    Push-Location $LibDir
    try { npm.cmd run lint } finally { Pop-Location }
}

Invoke-Step "Webpack Build & Declarations" {
    Push-Location $LibDir
    try { npm.cmd run build:debug } finally { Pop-Location }
}

Invoke-Step "Vitest Coverage Suite" {
    Push-Location $LibDir
    try { npm.cmd run coverage } finally { Pop-Location }
}

Invoke-Step "Vitest Unit Suite (Cropper.Blazor.Tests)" {
    Push-Location $LibDir
    try { npm.cmd test } finally { Pop-Location }
}

$dotnetArgs = @("-p:EnableSourceControlManagerQueries=false")
if ($NoRestore) { $dotnetArgs += "--no-restore" }

Invoke-Step "C# Unit Tests (excluding E2E)" {
    dotnet test $UnitTestsProj @dotnetArgs
}

if (-not $SkipClientBuild) {
    Invoke-Step "Client Blazor WebAssembly & Docs Build" {
        dotnet build $ClientProj @dotnetArgs
    }
}

Write-Host "`nAll non-E2E verification gates passed." -ForegroundColor Green

