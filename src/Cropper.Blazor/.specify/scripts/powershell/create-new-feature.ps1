param(
    [Parameter(Mandatory = $true)]
    [string]$Slug,

    [ValidateSet("feature-per-feature", "hybrid")]
    [string]$Mode = "feature-per-feature",

    [string]$Title = ""
)

$ErrorActionPreference = "Stop"

$WorkspaceRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..\..")
$TemplatesDir = Join-Path $WorkspaceRoot ".specify\templates"
$FeatureStatePath = Join-Path $WorkspaceRoot ".specify\feature.json"

$cleanSlug = ($Slug.ToLowerInvariant() -replace '[^a-z0-9\-]', '-' -replace '-+', '-').Trim('-')
if ([string]::IsNullOrWhiteSpace($cleanSlug)) {
    throw "Slug must contain alphanumeric characters."
}

if ([string]::IsNullOrWhiteSpace($Title)) {
    $Title = ($cleanSlug -split '-' | ForEach-Object { $_.Substring(0, 1).ToUpperInvariant() + $_.Substring(1) }) -join ' '
}

if ($Mode -eq "feature-per-feature") {
    $specsRoot = Join-Path $WorkspaceRoot "specs"
    New-Item -ItemType Directory -Force -Path $specsRoot | Out-Null

    $existingNumbers = Get-ChildItem -Path $specsRoot -Directory -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^(\d{3})-' } |
        ForEach-Object { [int]$Matches[1] }
    $nextNumber = if ($existingNumbers) { ($existingNumbers | Measure-Object -Maximum).Maximum + 1 } else { 1 }
    $featureId = "{0:D3}-{1}" -f $nextNumber, $cleanSlug
    $featureDir = Join-Path $specsRoot $featureId

    New-Item -ItemType Directory -Force -Path $featureDir | Out-Null

    foreach ($pair in @(
        @{ Template = "spec-template.md"; Target = "spec.md" },
        @{ Template = "plan-template.md"; Target = "plan.md" },
        @{ Template = "tasks-template.md"; Target = "tasks.md" },
        @{ Template = "checklist-template.md"; Target = "checklist.md" }
    )) {
        $content = Get-Content -Raw -Path (Join-Path $TemplatesDir $pair.Template)
        $content = $content.Replace("<Feature Title>", $Title).Replace("<NNN>-<feature-slug>", $featureId)
        Set-Content -Path (Join-Path $featureDir $pair.Target) -Value $content -Encoding UTF8
    }

    $relativePath = "specs/$featureId"
}
else {
    $hybridRoot = Join-Path $WorkspaceRoot "specs\hybrid"
    New-Item -ItemType Directory -Force -Path $hybridRoot | Out-Null

    $existingNumbers = Get-ChildItem -Path $hybridRoot -File -Filter "*.md" -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^(\d{3})-' } |
        ForEach-Object { [int]$Matches[1] }
    $nextNumber = if ($existingNumbers) { ($existingNumbers | Measure-Object -Maximum).Maximum + 1 } else { 1 }
    $featureId = "hybrid-{0:D3}-{1}" -f $nextNumber, $cleanSlug
    $fileName = "{0:D3}-{1}.md" -f $nextNumber, $cleanSlug
    $targetPath = Join-Path $hybridRoot $fileName

    $content = Get-Content -Raw -Path (Join-Path $TemplatesDir "hybrid-delta-template.md")
    $content = $content.Replace("<Change Title>", $Title).Replace("hybrid-<NNN>-<slug>", $featureId)
    Set-Content -Path $targetPath -Value $content -Encoding UTF8

    $relativePath = "specs/hybrid/$fileName"
}

if (Test-Path $FeatureStatePath) {
    $state = Get-Content -Raw -Path $FeatureStatePath | ConvertFrom-Json
}
else {
    $state = [PSCustomObject]@{
        activeMode        = $Mode
        activeFeature     = $featureId
        activeFeaturePath = $relativePath
        features          = @()
    }
}

$state.activeMode = $Mode
$state.activeFeature = $featureId
$state.activeFeaturePath = $relativePath
$features = @($state.features)
$features += [PSCustomObject]@{
    id     = $featureId
    mode   = $Mode
    status = "in_progress"
    path   = $relativePath
}
$state.features = $features

$state | ConvertTo-Json -Depth 5 | Set-Content -Path $FeatureStatePath -Encoding UTF8
Write-Host "Created Spec-Kit artifact: $relativePath (mode: $Mode)"

