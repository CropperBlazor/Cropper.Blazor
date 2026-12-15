[CmdletBinding()]
param(
    [switch]$DryRun,
    [switch]$IncludeBuildOutputs
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
Push-Location $repoRoot

try {
    $exactFiles = @(
        'Client\Models\ApiDocs.generated.cs',
        'Client\Models\DataContract.Sitemap.generated.cs',
        'Client\Models\Snippets.generated.cs',
        'Client\NewFilesToBuild.txt',
        'Client\Styles\Cropper.Blazor.Client.css',
        'Client\Styles\Cropper.Blazor.Client.min.css',
        'Client\wwwroot\Cropper.Blazor.Client.css',
        'Client\wwwroot\Cropper.Blazor.Client.min.css',
        'Client\wwwroot\helper.min.js',
        'Client\wwwroot\service-worker.min.js',
        'Client\wwwroot\service-worker.published.min.js',
        'Client\wwwroot\sw-registrator.min.js',
        'Client\wwwroot\sitemap.xml',
        'Cropper.Blazor\wwwroot\cropper.min.css',
        'Cropper.Blazor\wwwroot\cropper.min.js',
        'Cropper.Blazor\wwwroot\cropper.min.js.map',
        'Cropper.Blazor\wwwroot\cropperJsInterop.min.js',
        'Cropper.Blazor\wwwroot\cropperJsInterop.min.js.map'
    )

    $targets = [System.Collections.Generic.List[string]]::new()

    foreach ($rel in $exactFiles) {
        $full = Join-Path $repoRoot $rel
        if (Test-Path -LiteralPath $full) {
            $targets.Add($full)
        }
    }

    # Client auto-generated *ExampleCode.html
    $exampleCodeFiles = Get-ChildItem -Path (Join-Path $repoRoot 'Client\Pages') -Recurse -File -Filter '*ExampleCode.html' -ErrorAction SilentlyContinue
    foreach ($f in $exampleCodeFiles) { $targets.Add($f.FullName) }

    # Library auto-generated wwwroot/*.d.ts and Cropper/**/*.js, *.js.map, *.d.ts (excluding *.custom.d.ts)
    $wwwrootDts = Get-ChildItem -Path (Join-Path $repoRoot 'Cropper.Blazor\wwwroot') -File -Filter '*.d.ts' -ErrorAction SilentlyContinue
    foreach ($f in $wwwrootDts) { $targets.Add($f.FullName) }

    $cropperGenerated = Get-ChildItem -Path (Join-Path $repoRoot 'Cropper.Blazor\Cropper') -Recurse -File -ErrorAction SilentlyContinue |
        Where-Object {
            $_.Name -like '*.js' -or
            $_.Name -like '*.js.map' -or
            ($_.Name -like '*.d.ts' -and $_.Name -notlike '*.custom.d.ts')
        }
    foreach ($f in $cropperGenerated) { $targets.Add($f.FullName) }

    # Coverage folder and Cobertura XML outputs
    $coverageDir = Join-Path $repoRoot 'Cropper.Blazor\coverage'
    if (Test-Path -LiteralPath $coverageDir) {
        $targets.Add($coverageDir)
    }

    $coberturaFiles = Get-ChildItem -Path (Join-Path $repoRoot 'Cropper.Blazor.UnitTests') -File -Filter 'coverage.*.cobertura.xml' -ErrorAction SilentlyContinue
    foreach ($f in $coberturaFiles) { $targets.Add($f.FullName) }

    # Optional bin/obj cleanup
    if ($IncludeBuildOutputs) {
        $buildDirs = Get-ChildItem -Path $repoRoot -Recurse -Directory -ErrorAction SilentlyContinue |
            Where-Object { ($_.Name -eq 'bin' -or $_.Name -eq 'obj') -and $_.FullName -notmatch '\\node_modules\\' }
        foreach ($d in $buildDirs) { $targets.Add($d.FullName) }
    }

    $uniqueTargets = $targets | Select-Object -Unique | Sort-Object

    if ($uniqueTargets.Count -eq 0) {
        Write-Host 'Workspace is already clean (no auto-generated artifacts found).' -ForegroundColor Green
        exit 0
    }

    Write-Host ("{0} {1} auto-generated path(s):" -f ($(if ($DryRun) { '[DryRun] Would remove' } else { 'Removing' }), $uniqueTargets.Count)) -ForegroundColor Cyan
    foreach ($path in $uniqueTargets) {
        $display = $path.Replace($repoRoot + '\', '')
        Write-Host "  - $display"
        if (-not $DryRun) {
            Remove-Item -LiteralPath $path -Recurse -Force -ErrorAction SilentlyContinue
        }
    }

    Write-Host ($(if ($DryRun) { 'Dry run complete.' } else { 'Auto-generated artifact cleanup complete.' })) -ForegroundColor Green
}
finally {
    Pop-Location
}

