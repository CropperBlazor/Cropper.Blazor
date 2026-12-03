param(
    [switch]$SkipDotNetFormat,
    [switch]$SkipEditorConfig
)

$ErrorActionPreference = 'Stop'
$solutionRoot = Split-Path -Parent (Split-Path -Parent (Split-Path -Parent $PSScriptRoot))
$repoRoot = Split-Path -Parent (Split-Path -Parent $solutionRoot)

Write-Host "=== 0. Cleaning auto-generated artifacts ===" -ForegroundColor Cyan
& (Join-Path $PSScriptRoot 'clean-generated.ps1')

Write-Host "=== 1. ESLint + Prettier (library eslint.config.cjs) + TypeScript typecheck ===" -ForegroundColor Cyan
Push-Location (Join-Path $solutionRoot 'Cropper.Blazor')
try {
    npm.cmd run lint
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    npx.cmd tsc --noEmit
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
} finally { Pop-Location }

Push-Location (Join-Path $solutionRoot 'Cropper.Blazor.Tests')
try {
    npx.cmd tsc --noEmit
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
} finally { Pop-Location }

Push-Location $repoRoot
try {
    Write-Host "=== 2. Stylelint (.github/linters/.stylelintrc.json) ===" -ForegroundColor Cyan
    npx.cmd --yes -p stylelint -p stylelint-config-standard -p stylelint-config-standard-scss -- node .github/linters/run-stylelint.cjs
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    Write-Host "=== 3. HTMLHint (.github/linters/.htmlhintrc) ===" -ForegroundColor Cyan
    npx.cmd --yes htmlhint --config .github/linters/.htmlhintrc "src/Cropper.Blazor/Client/wwwroot/*.html"
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    Write-Host "=== 4. JSCPD (.github/linters/.jscpd.json) ===" -ForegroundColor Cyan
    npx.cmd --yes jscpd --config .github/linters/.jscpd.json src/Cropper.Blazor/Cropper.Blazor
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    Write-Host "=== 5. JSON & Merge Conflict Markers (.github/linters/check-json-and-conflicts.cjs) ===" -ForegroundColor Cyan
    node .github/linters/check-json-and-conflicts.cjs
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    if (-not $SkipEditorConfig) {
        Write-Host "=== 6. EditorConfig Checker (non-C# files, root .editorconfig) ===" -ForegroundColor Cyan
        npx.cmd --yes editorconfig-checker -exclude '(^|/|\\)(\.vs|\.idea|node_modules|bin|obj|TestResults|Reports|coverage|examples|\.git)(/|\\)|\.cs$|\.min\.(js|css)$|\.generated\.cs$|Cropper\.Blazor\.Client\.css$|package-lock\.json$'
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
} finally { Pop-Location }

if (-not $SkipDotNetFormat) {
    Write-Host "=== 7. dotnet format whitespace & IDE0005 unused/sorted usings ===" -ForegroundColor Cyan
    Push-Location $solutionRoot
    try {
        dotnet format whitespace Cropper.Blazor.sln --verify-no-changes --no-restore
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        dotnet format style Cropper.Blazor.sln --diagnostics IDE0005 --verify-no-changes --no-restore
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    } finally { Pop-Location }
}

Write-Host "ALL NATIVE LINT CHECKS PASSED!" -ForegroundColor Green
