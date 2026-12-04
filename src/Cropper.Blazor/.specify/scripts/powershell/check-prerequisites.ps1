$ErrorActionPreference = "Stop"

$WorkspaceRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..\..")
$requiredPaths = @(
    ".specify\memory\constitution.md",
    ".specify\config.json",
    ".specify\feature.json",
    ".specify\templates\spec-template.md",
    ".specify\templates\plan-template.md",
    ".specify\templates\tasks-template.md",
    ".specify\templates\checklist-template.md",
    ".specify\templates\hybrid-delta-template.md"
)

$missing = @()
foreach ($rel in $requiredPaths) {
    $full = Join-Path $WorkspaceRoot $rel
    if (-not (Test-Path $full)) {
        $missing += $rel
    }
}

if ($missing.Count -gt 0) {
    Write-Error ("Missing Spec-Kit prerequisites: " + ($missing -join ", "))
    exit 1
}

foreach ($tool in @("dotnet", "node", "npm.cmd")) {
    if (-not (Get-Command $tool -ErrorAction SilentlyContinue)) {
        Write-Warning "Tool '$tool' was not found on PATH."
    }
}

$state = Get-Content -Raw -Path (Join-Path $WorkspaceRoot ".specify\feature.json") | ConvertFrom-Json
$activeLabel = if ($state.activeFeature) { "$($state.activeFeature) ($($state.activeFeaturePath))" } else { "none" }
Write-Host "Spec-Kit ready. Active mode: $($state.activeMode) | Active feature: $activeLabel"

