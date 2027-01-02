param(
    [switch]$SkipDotNetFormat,
    [switch]$SkipEditorConfig
)

$ErrorActionPreference = 'Stop'
$solutionRoot = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
$repoRoot = Split-Path -Parent (Split-Path -Parent $solutionRoot)

Write-Host "=== 0. Cleaning auto-generated artifacts ===" -ForegroundColor Cyan
& (Join-Path $PSScriptRoot 'clean-generated.ps1')

Write-Host "=== Launching all native linters in parallel (fail-fast) ===" -ForegroundColor Cyan
$jobs = [System.Collections.Generic.List[System.Management.Automation.Job]]::new()

$jobs.Add((Start-Job -Name 'ESLint-TypeCheck' -ScriptBlock {
    $ErrorActionPreference = 'Stop'
    Push-Location (Join-Path $using:solutionRoot 'Cropper.Blazor')
    try {
        npm.cmd install --package-lock-only --dry-run --no-audit --no-fund
        if ($LASTEXITCODE -ne 0) { throw "npm dry-run failed ($LASTEXITCODE)" }
        npm.cmd run lint
        if ($LASTEXITCODE -ne 0) { throw "ESLint failed ($LASTEXITCODE)" }
        npx.cmd tsc --noEmit
        if ($LASTEXITCODE -ne 0) { throw "Library tsc failed ($LASTEXITCODE)" }
    } finally { Pop-Location }

    Push-Location (Join-Path $using:solutionRoot 'Cropper.Blazor.Tests')
    try {
        npx.cmd tsc --noEmit
        if ($LASTEXITCODE -ne 0) { throw "Tests tsc failed ($LASTEXITCODE)" }
    } finally { Pop-Location }
}))

$jobs.Add((Start-Job -Name 'Stylelint' -ScriptBlock {
    Set-Location $using:repoRoot
    npx.cmd --yes -p stylelint -p stylelint-config-standard -p stylelint-config-standard-scss -- node .github/linters/run-stylelint.cjs
    if ($LASTEXITCODE -ne 0) { throw "Stylelint failed ($LASTEXITCODE)" }
}))

$jobs.Add((Start-Job -Name 'HTMLHint' -ScriptBlock {
    Set-Location $using:repoRoot
    npx.cmd --yes htmlhint --config .github/linters/.htmlhintrc "src/Cropper.Blazor/Client/wwwroot/*.html"
    if ($LASTEXITCODE -ne 0) { throw "HTMLHint failed ($LASTEXITCODE)" }
}))

$jobs.Add((Start-Job -Name 'JSCPD' -ScriptBlock {
    Set-Location $using:repoRoot
    npx.cmd --yes jscpd --config .github/linters/.jscpd.json src/Cropper.Blazor/Cropper.Blazor
    if ($LASTEXITCODE -ne 0) { throw "JSCPD failed ($LASTEXITCODE)" }
}))

$jobs.Add((Start-Job -Name 'JSON-And-Workflows' -ScriptBlock {
    Set-Location $using:repoRoot
    node .github/linters/check-json-and-conflicts.cjs
    if ($LASTEXITCODE -ne 0) { throw "JSON/Conflict check failed ($LASTEXITCODE)" }
    node .github/linters/check-workflows.cjs
    if ($LASTEXITCODE -ne 0) { throw "GitHub Workflows check failed ($LASTEXITCODE)" }
}))

if (-not $SkipEditorConfig) {
    $jobs.Add((Start-Job -Name 'EditorConfig' -ScriptBlock {
        Set-Location $using:repoRoot
        npx.cmd --yes editorconfig-checker -exclude '(^|/|\\)(\.vs|\.idea|node_modules|bin|obj|TestResults|Reports|coverage|examples|\.git)(/|\\)|\.cs$|\.min\.(js|css)$|\.generated\.cs$|Cropper\.Blazor\.Client\.css$|package-lock\.json$'
        if ($LASTEXITCODE -ne 0) { throw "EditorConfig check failed ($LASTEXITCODE)" }
    }))
}

if (-not $SkipDotNetFormat) {
    $jobs.Add((Start-Job -Name 'DotNet-Format' -ScriptBlock {
        Set-Location $using:solutionRoot
        dotnet format whitespace Cropper.Blazor.sln --verify-no-changes --no-restore
        if ($LASTEXITCODE -ne 0) { throw "dotnet format whitespace failed ($LASTEXITCODE)" }
        dotnet format style Cropper.Blazor.sln --diagnostics IDE0005 --verify-no-changes --no-restore
        if ($LASTEXITCODE -ne 0) { throw "dotnet format IDE0005 failed ($LASTEXITCODE)" }
    }))
}

$pending = [System.Collections.Generic.List[System.Management.Automation.Job]]::new($jobs)
try {
    while ($pending.Count -gt 0) {
        $completed = Wait-Job -Job $pending -Any
        $null = $pending.Remove($completed)
        $output = Receive-Job -Job $completed -ErrorAction SilentlyContinue -ErrorVariable jobErr
        if ($completed.State -ne 'Completed' -or $jobErr) {
            Write-Host "FAILED: $($completed.Name)" -ForegroundColor Red
            if ($output) { $output | ForEach-Object { Write-Host $_ } }
            if ($jobErr) { $jobErr | ForEach-Object { Write-Host $_.Exception.Message -ForegroundColor Red } }
            foreach ($other in $pending) { Stop-Job -Job $other -ErrorAction SilentlyContinue }
            exit 1
        }
        Write-Host "PASSED: $($completed.Name)" -ForegroundColor Green
    }
}
finally {
    $jobs | Remove-Job -Force -ErrorAction SilentlyContinue
}

Write-Host "ALL NATIVE LINT CHECKS PASSED IN PARALLEL!" -ForegroundColor Green
