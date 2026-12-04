[CmdletBinding()]
param(
    [switch]$IncludeCodecov,
    [switch]$IncludeE2E,
    [switch]$IncludeSuperLinter,
    [switch]$IncludeSonarLint,
    [switch]$All,
    [switch]$NoRestore
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

if ($All) {
    $IncludeCodecov = $true
    $IncludeE2E = $true
    $IncludeSuperLinter = $true
    $IncludeSonarLint = $true
}

$WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path

function Wait-JobsFailFast {
    param(
        [Parameter(Mandatory = $true)]
        [System.Management.Automation.Job[]]$Jobs,
        [Parameter(Mandatory = $true)]
        [string]$PhaseName
    )

    $failedJob = $null

    while ($Jobs | Where-Object { $_.State -eq 'Running' -or $_.State -eq 'NotStarted' }) {
        foreach ($job in $Jobs) {
            if ($job.State -eq 'Failed' -or $job.State -eq 'Stopped') {
                $failedJob = $job
                break
            }
        }

        if ($null -ne $failedJob) {
            Write-Host "`n[$PhaseName] Fail-fast triggered by job: $($failedJob.Name). Cancelling remaining jobs..." -ForegroundColor Red
            $Jobs | Where-Object { $_.State -eq 'Running' -or $_.State -eq 'NotStarted' } | Stop-Job -PassThru | Out-Null
            break
        }

        Start-Sleep -Seconds 2
    }

    $hadFailure = $false

    foreach ($job in $Jobs) {
        Write-Host "`n=== [$PhaseName] $($job.Name) ($($job.State)) ===" -ForegroundColor Cyan
        $output = Receive-Job -Job $job -ErrorAction Continue 2>&1
        if ($output) {
            $output | ForEach-Object { Write-Host $_ }
        }

        if ($job.State -ne 'Completed') {
            $hadFailure = $true
        }
    }

    $Jobs | Remove-Job -Force -ErrorAction SilentlyContinue

    if ($hadFailure) {
        throw "[$PhaseName] One or more parallel verification jobs failed."
    }
}

Write-Host "=== Phase 1: Parallel TypeScript + .NET Build & Coverage Generation ===" -ForegroundColor Green

$phase1Jobs = @(
    Start-Job -Name 'TypeScript-Lint-Build-Coverage-Unit' -ScriptBlock {
        $ErrorActionPreference = 'Stop'
        $libDir = Join-Path $using:WorkspaceRoot 'Cropper.Blazor'
        $testsDir = Join-Path $using:WorkspaceRoot 'Cropper.Blazor.Tests'

        Push-Location $libDir
        try {
            npm.cmd run lint
            if ($LASTEXITCODE -ne 0) { throw "ESLint failed ($LASTEXITCODE)" }

            npx.cmd tsc --noEmit
            if ($LASTEXITCODE -ne 0) { throw "Library tsc failed ($LASTEXITCODE)" }

            Push-Location $testsDir
            try {
                npx.cmd tsc --noEmit
                if ($LASTEXITCODE -ne 0) { throw "Tests tsc failed ($LASTEXITCODE)" }
            }
            finally { Pop-Location }

            npm.cmd run build:debug
            if ($LASTEXITCODE -ne 0) { throw "Webpack build:debug failed ($LASTEXITCODE)" }

            # Generates Cropper.Blazor/coverage/cobertura-coverage.xml required by Cropper.Blazor.Codecov
            npm.cmd run coverage
            if ($LASTEXITCODE -ne 0) { throw "Vitest coverage failed ($LASTEXITCODE)" }

            npm.cmd test
            if ($LASTEXITCODE -ne 0) { throw "Vitest unit tests failed ($LASTEXITCODE)" }
        }
        finally { Pop-Location }
    }

    Start-Job -Name 'DotNet-Build-And-UnitCoverage' -ScriptBlock {
        $ErrorActionPreference = 'Stop'
        $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
        Set-Location $using:WorkspaceRoot

        $buildArgs = @('Cropper.Blazor.sln', '-p:EnableSourceControlManagerQueries=false')
        if ($using:NoRestore) { $buildArgs += '--no-restore' }

        dotnet build @buildArgs
        if ($LASTEXITCODE -ne 0) { throw "Solution build failed ($LASTEXITCODE)" }

        # Generates Cropper.Blazor.UnitTests/coverage.net{6..11}.0.cobertura.xml required by Cropper.Blazor.Codecov
        Push-Location (Join-Path $using:WorkspaceRoot 'Cropper.Blazor.UnitTests')
        try {
            dotnet test --no-build --verbosity minimal /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura /p:ExcludeByAttribute='ExcludeFromCodeCoverage' /p:SkipAutoProps=true '/p:Exclude="[*]Cropper.Blazor.Testing.*"'
            if ($LASTEXITCODE -ne 0) { throw "C# unit tests with coverage failed ($LASTEXITCODE)" }
        }
        finally { Pop-Location }
    }
)

Wait-JobsFailFast -Jobs $phase1Jobs -PhaseName 'Phase 1'

$phase2Jobs = [System.Collections.Generic.List[System.Management.Automation.Job]]::new()

if ($IncludeCodecov) {
    $phase2Jobs.Add((Start-Job -Name 'Codecov-Verification' -ScriptBlock {
        $ErrorActionPreference = 'Stop'
        $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        $env:CODECOV_RUN_JS_TESTS = 'true'
        Set-Location $using:WorkspaceRoot

        dotnet test Cropper.Blazor.Codecov/Cropper.Blazor.Codecov.csproj --no-build --verbosity minimal
        if ($LASTEXITCODE -ne 0) { throw "Codecov verification failed ($LASTEXITCODE)" }
    }))
}

if ($IncludeE2E) {
    Write-Host 'Pre-building example hosts once for parallel E2E shards...' -ForegroundColor Cyan
    dotnet build ..\..\examples\Cropper.Blazor.Server\Cropper.Blazor.Server.csproj -c Debug --nologo --verbosity minimal
    if ($LASTEXITCODE -ne 0) { throw "Failed to pre-build examples/Cropper.Blazor.Server ($LASTEXITCODE)" }
    dotnet build ..\..\examples\Cropper.MVC.With.Blazor.Server.Net7\Cropper.MVC.With.Blazor.Server.Net7.csproj -c Debug --nologo --verbosity minimal
    if ($LASTEXITCODE -ne 0) { throw "Failed to pre-build examples/Cropper.MVC.With.Blazor.Server.Net7 ($LASTEXITCODE)" }

    $e2eShards = @(
        @{ Name = 'DocsPageTests-Examples'; Filter = 'FullyQualifiedName~DocsPageTests&FullyQualifiedName!~ApiPage_' },
        @{ Name = 'DocsPageTests-Api'; Filter = 'FullyQualifiedName~DocsPageTests&FullyQualifiedName~ApiPage_' },
        @{ Name = 'CropperDemoTests'; Filter = 'FullyQualifiedName~CropperDemoTests' },
        @{ Name = 'SmartChunking-Net6-Net7'; Filter = 'FullyQualifiedName~BlazorServerSmartChunkingTests_Net6_Net7' },
        @{ Name = 'SmartChunking-Net8-Net9'; Filter = 'FullyQualifiedName~BlazorServerSmartChunkingTests_Net8_Net9' },
        @{ Name = 'SmartChunking-Net10-Net11'; Filter = 'FullyQualifiedName~BlazorServerSmartChunkingTests_Net10_Net11' },
        @{ Name = 'ExamplesDemoE2ETests'; Filter = 'FullyQualifiedName~ExamplesDemoE2ETests' }
    )

    foreach ($shard in $e2eShards) {
        $phase2Jobs.Add((Start-Job -Name "E2E-$($shard.Name)" -ArgumentList $shard.Name, $shard.Filter -ScriptBlock {
            param([string]$SuiteName, [string]$FilterExpression)
            $ErrorActionPreference = 'Stop'
            $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
            $env:CROPPER_BLAZOR_TEST_SKIP_BUILD = 'true'
            if (-not $env:CROPPER_BLAZOR_TEST_UI_WAIT_SECONDS) {
                $env:CROPPER_BLAZOR_TEST_UI_WAIT_SECONDS = '15'
            }
            Set-Location $using:WorkspaceRoot

            dotnet test Cropper.Blazor.IntegrationTests/Cropper.Blazor.IntegrationTests.csproj --no-build --filter $FilterExpression --blame-hang-timeout 5m --verbosity minimal -- xUnit.MaxParallelThreads=2
            if ($LASTEXITCODE -ne 0) { throw "E2E shard $SuiteName failed ($LASTEXITCODE)" }
        }))
    }
}

if ($IncludeSuperLinter) {
    foreach ($linterClass in @('NativeDotNetLintTests', 'NativeWebAndConfigLintTests')) {
        $phase2Jobs.Add((Start-Job -Name "LintTests-$linterClass" -ArgumentList $linterClass -ScriptBlock {
            param([string]$ClassName)
            $ErrorActionPreference = 'Stop'
            $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
            Set-Location $using:WorkspaceRoot

            dotnet test Cropper.Blazor.LintTests/Cropper.Blazor.LintTests.csproj --no-build --filter "FullyQualifiedName~$ClassName" --verbosity minimal
            if ($LASTEXITCODE -ne 0) { throw "LintTests class $ClassName failed ($LASTEXITCODE)" }
        }))
    }
}

if ($IncludeSonarLint) {
    $phase2Jobs.Add((Start-Job -Name 'SonarLint-Analysis' -ScriptBlock {
        $ErrorActionPreference = 'Stop'
        $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
        Set-Location $using:WorkspaceRoot

        if ($env:SONARQUBE_TOKEN -and $env:SONARQUBE_ORG -and $env:SONARQUBE_PROJECT_KEY -and (Get-Command dotnet-sonarscanner -ErrorAction SilentlyContinue)) {
            dotnet-sonarscanner begin /k:"$env:SONARQUBE_PROJECT_KEY" /o:"$env:SONARQUBE_ORG" /d:sonar.token="$env:SONARQUBE_TOKEN" /d:sonar.host.url="https://sonarcloud.io"
            if ($LASTEXITCODE -ne 0) { throw "SonarScanner begin failed ($LASTEXITCODE)" }

            # Use Release configuration to avoid locking Debug binaries used by concurrent --no-build Phase 2 runners
            dotnet build Cropper.Blazor/Cropper.Blazor.csproj -c Release --no-restore -p:EnableSourceControlManagerQueries=false
            if ($LASTEXITCODE -ne 0) { throw "SonarScanner build failed ($LASTEXITCODE)" }

            dotnet-sonarscanner end /d:sonar.token="$env:SONARQUBE_TOKEN"
            if ($LASTEXITCODE -ne 0) { throw "SonarScanner end failed ($LASTEXITCODE)" }
        }
        else {
            # Fallback: run Roslyn/Sonar analyzers in Release configuration so Debug test runners never hit file locks
            Write-Host "SONARQUBE_TOKEN/SONARQUBE_ORG/SONARQUBE_PROJECT_KEY or dotnet-sonarscanner not configured; running Roslyn analyzer verification." -ForegroundColor Yellow
            dotnet build Cropper.Blazor/Cropper.Blazor.csproj -c Release --no-restore -p:EnableSourceControlManagerQueries=false -p:RunAnalyzers=true -p:TreatWarningsAsErrors=false --verbosity minimal
            if ($LASTEXITCODE -ne 0) { throw "Analyzer verification failed ($LASTEXITCODE)" }
        }
    }))
}

if ($phase2Jobs.Count -gt 0) {
    Write-Host "`n=== Phase 2: Parallel Fail-Fast Fan-Out ($($phase2Jobs.Count) jobs) ===" -ForegroundColor Green
    Wait-JobsFailFast -Jobs $phase2Jobs.ToArray() -PhaseName 'Phase 2'
}

Write-Host "`nAll requested parallel verification phases passed." -ForegroundColor Green
