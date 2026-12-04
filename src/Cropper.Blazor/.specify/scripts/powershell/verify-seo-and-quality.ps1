<#
.SYNOPSIS
    Verifies SEO metadata, AI crawler files (robots.txt, llms.txt), GitHub Pages performance settings,
    and sitemap.xml generation for Cropper.Blazor.Client.
#>
[CmdletBinding()]
param(
    [switch]$SkipSitemapRun
)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..\..\..')
$clientRoot = Join-Path $root 'Client'
$wwwroot = Join-Path $clientRoot 'wwwroot'
$failures = New-Object System.Collections.Generic.List[string]

function Add-Failure([string]$Message) {
    $failures.Add($Message)
    Write-Host "  [FAIL] $Message" -ForegroundColor Red
}

function Add-Pass([string]$Message) {
    Write-Host "  [PASS] $Message" -ForegroundColor Green
}

Write-Host '=== 1. AI & Crawler Discovery Files ===' -ForegroundColor Cyan
$robotsPath = Join-Path $wwwroot 'robots.txt'
if (-not (Test-Path $robotsPath)) {
    Add-Failure 'Missing Client/wwwroot/robots.txt.'
} else {
    $robots = Get-Content $robotsPath -Raw
    if ($robots -notmatch 'Sitemap:\s*https://cropperblazor\.github\.io/sitemap\.xml') {
        Add-Failure 'robots.txt is missing the production Sitemap directive.'
    } else {
        Add-Pass 'robots.txt exists and declares sitemap.xml.'
    }
}

$llmsPath = Join-Path $wwwroot 'llms.txt'
if (-not (Test-Path $llmsPath)) {
    Add-Failure 'Missing Client/wwwroot/llms.txt for AI crawler discovery.'
} else {
    $llms = Get-Content $llmsPath -Raw
    if ($llms -notmatch 'https://cropperblazor\.github\.io/sitemap\.xml') {
        Add-Failure 'llms.txt must reference sitemap.xml.'
    } else {
        Add-Pass 'llms.txt exists and references documentation & sitemap.'
    }
}

Write-Host '=== 2. SeoHeader & Index.html Performance / Structured Data ===' -ForegroundColor Cyan
$seoHeaderPath = Join-Path $clientRoot 'Shared\SeoHeader.razor'
$seoHeader = Get-Content $seoHeaderPath -Raw
if ($seoHeader -notmatch 'name="twitter:card"\s+content="summary_large_image"') {
    Add-Failure 'SeoHeader.razor must set twitter:card to summary_large_image.'
} else {
    Add-Pass 'SeoHeader.razor uses valid twitter:card="summary_large_image".'
}

if ($seoHeader -notmatch 'rel="canonical"') {
    Add-Failure 'SeoHeader.razor must emit a <link rel="canonical" ... /> tag.'
} else {
    Add-Pass 'SeoHeader.razor emits dynamic canonical link.'
}

$indexPath = Join-Path $wwwroot 'index.html'
$indexHtml = Get-Content $indexPath -Raw
if ($indexHtml -notmatch 'application/ld\+json') {
    Add-Failure 'index.html is missing JSON-LD structured data.'
} else {
    Add-Pass 'index.html contains JSON-LD structured data.'
}

if ($indexHtml -match "cache:\s*'no-cache'") {
    Add-Failure "index.html loadBootResource still uses cache: 'no-cache' (degrades GitHub Pages reload performance)."
} else {
    Add-Pass 'index.html loadBootResource uses cache-friendly fetch policy.'
}

$csprojPath = Join-Path $clientRoot 'Cropper.Blazor.Client.csproj'
$csproj = Get-Content $csprojPath -Raw
if ($csproj -notmatch '<InvariantGlobalization>true</InvariantGlobalization>') {
    Add-Failure 'Cropper.Blazor.Client.csproj should enable <InvariantGlobalization>true</InvariantGlobalization> to drop unused ICU payloads.'
} else {
    Add-Pass 'Cropper.Blazor.Client.csproj enables InvariantGlobalization.'
}

Write-Host '=== 3. Routable Page SEO Coverage (<SeoHeader> & [SitemapUrl]) ===' -ForegroundColor Cyan
$pageFiles = Get-ChildItem -Path (Join-Path $clientRoot 'Pages') -Recurse -Filter '*.razor' | Where-Object {
    (Get-Content $_.FullName -Raw) -match '(?m)^@page\s+"'
}

foreach ($page in $pageFiles) {
    $content = Get-Content $page.FullName -Raw
    $rel = $page.FullName.Substring($root.Path.Length + 1)

    if ($content -notmatch '<SeoHeader\b') {
        Add-Failure "Routable page '$rel' is missing <SeoHeader ... />."
    }

    if ($content -notmatch '\[SitemapUrl\(') {
        Add-Failure "Routable page '$rel' is missing @attribute [SitemapUrl(...)]."
    }
}

if ($failures.Count -eq 0) {
    Add-Pass "All $($pageFiles.Count) routable @page components declare <SeoHeader> and [SitemapUrl]."
}

if (-not $SkipSitemapRun) {
    Write-Host '=== 4. Sitemap Generator & XML Validation ===' -ForegroundColor Cyan
    Push-Location (Join-Path $root 'Cropper.Blazor.Sitemap.Generator')
    try {
        dotnet run --nologo | Out-Host
        if ($LASTEXITCODE -ne 0) {
            Add-Failure 'Cropper.Blazor.Sitemap.Generator exited with non-zero code.'
        }
    }
    finally {
        Pop-Location
    }

    $sitemapPath = Join-Path $wwwroot 'sitemap.xml'
    if (-not (Test-Path $sitemapPath)) {
        Add-Failure 'sitemap.xml was not generated.'
    } else {
        $sitemapRaw = Get-Content $sitemapPath -Raw
        if ($sitemapRaw -match '<priority>\d+,\d+</priority>') {
            Add-Failure 'sitemap.xml contains locale comma decimal in <priority>.'
        } elseif ($sitemapRaw -match '\{[^}]+\}') {
            Add-Failure 'sitemap.xml contains unexpanded route template placeholder {param}.'
        } else {
            [xml]$xml = $sitemapRaw
            $ns = New-Object System.Xml.XmlNamespaceManager($xml.NameTable)
            $ns.AddNamespace('sm', 'http://www.sitemaps.org/schemas/sitemap/0.9')
            $locs = $xml.SelectNodes('//sm:url/sm:loc', $ns) | ForEach-Object { $_.InnerText }
            $uniqueCount = ($locs | Sort-Object -Unique).Count
            if ($locs.Count -eq 0 -or $locs.Count -ne $uniqueCount) {
                Add-Failure "sitemap.xml URL count ($($locs.Count)) invalid or contains duplicates ($uniqueCount unique)."
            } else {
                Add-Pass "sitemap.xml generated and validated ($($locs.Count) unique URLs, invariant XML formatting)."
            }
        }
    }
}

if ($failures.Count -gt 0) {
    Write-Host "`nSEO & Quality Check FAILED with $($failures.Count) issue(s)." -ForegroundColor Red
    exit 1
}

Write-Host "`nSEO, AI Discovery, Performance & Sitemap verification PASSED!" -ForegroundColor Green
exit 0

