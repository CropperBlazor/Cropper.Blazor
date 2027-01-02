# Cropper.Blazor

Modern Blazor image cropping library wrapping [Cropper.js](https://github.com/fengyuanchen/cropperjs) **v2.3.1** Web Components.

[![Deploy to NuGet](https://github.com/CropperBlazor/Cropper.Blazor/actions/workflows/release.yml/badge.svg?event=push)](https://github.com/CropperBlazor/Cropper.Blazor/actions/workflows/release.yml)
[![Deploy to GitHub Pages](https://github.com/CropperBlazor/Cropper.Blazor/actions/workflows/cd.yml/badge.svg?event=push)](https://github.com/CropperBlazor/Cropper.Blazor/actions/workflows/cd.yml)
[![coverage](https://codecov.io/github/CropperBlazor/Cropper.Blazor/branch/dev/graph/badge.svg?token=39M66DO85T)](https://codecov.io/github/CropperBlazor/Cropper.Blazor)
[![GitHub](https://img.shields.io/github/license/CropperBlazor/Cropper.Blazor?color=ff5c9b)](https://github.com/CropperBlazor/Cropper.Blazor/blob/dev/LICENSE)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Cropper.Blazor?logo=nuget&label=nuget%20downloads&color=ff5c9b)](https://www.nuget.org/packages/Cropper.Blazor)
[![NuGet Version](https://img.shields.io/nuget/v/Cropper.Blazor?logo=nuget&label=nuget%20version&color=009DEA)](https://www.nuget.org/packages/Cropper.Blazor)

**Cropper.Blazor** is a full-featured, non-blocking image cropping and manipulation library for **Blazor Web App**, **Blazor WebAssembly**, **Blazor Server**, **Blazor Server Hybrid with MVC**, and **MAUI Blazor Hybrid**.

Built on **Cropper.js v2 (`2.3.1`)** custom elements with Shadow DOM encapsulation, zero-copy Object URLs, and automatic SignalR smart chunking, Cropper.Blazor handles everything from avatar thumbnails to 100 MB+ images smoothly without blocking the UI thread or breaking Blazor Server's default 32 KB SignalR limit.

## Resources

- **Live Demo:** [cropperblazor.github.io/demo](https://CropperBlazor.github.io/demo)
- **API Reference:** [cropperblazor.github.io/api](https://cropperblazor.github.io/api)
- **Examples:** [cropperblazor.github.io/examples/cropperusage](https://cropperblazor.github.io/examples/cropperusage)
- **v1 to v2 Migration Guide:** [cropperblazor.github.io/migration](https://cropperblazor.github.io/migration)

## Prerequisites & .NET Support

| Cropper.Blazor | Supported .NET Versions | Support |
| :--- | :--- | :---: |
| - | .NET 3.1, .NET 5 | Not supported |
| 1.1.x | [.NET 6](https://dotnet.microsoft.com/download/dotnet/6.0) | Supported |
| 1.2.x | [.NET 6](https://dotnet.microsoft.com/download/dotnet/6.0), [.NET 7](https://dotnet.microsoft.com/en-us/download/dotnet/7.0) | Supported |
| 1.3.x | [.NET 6](https://dotnet.microsoft.com/download/dotnet/6.0), [.NET 7](https://dotnet.microsoft.com/en-us/download/dotnet/7.0), [.NET 8](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) | Supported |
| 1.4.x | [.NET 6](https://dotnet.microsoft.com/download/dotnet/6.0), [.NET 7](https://dotnet.microsoft.com/en-us/download/dotnet/7.0), [.NET 8](https://dotnet.microsoft.com/en-us/download/dotnet/8.0), [.NET 9](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) | Supported |
| 1.5.x | [.NET 6](https://dotnet.microsoft.com/download/dotnet/6.0), [.NET 7](https://dotnet.microsoft.com/en-us/download/dotnet/7.0), [.NET 8](https://dotnet.microsoft.com/en-us/download/dotnet/8.0), [.NET 9](https://dotnet.microsoft.com/en-us/download/dotnet/9.0), [.NET 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), [.NET 11](https://dotnet.microsoft.com/en-us/download/dotnet/11.0) | Supported |
| 2.0.x | [.NET 6](https://dotnet.microsoft.com/download/dotnet/6.0), [.NET 7](https://dotnet.microsoft.com/en-us/download/dotnet/7.0), [.NET 8](https://dotnet.microsoft.com/en-us/download/dotnet/8.0), [.NET 9](https://dotnet.microsoft.com/en-us/download/dotnet/9.0), [.NET 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0), [.NET 11](https://dotnet.microsoft.com/en-us/download/dotnet/11.0) | Supported |

Supported platforms across `.NET 6.0` through `.NET 11.0`:
- Blazor Web App (Interactive Server / Interactive WebAssembly / Auto)
- Blazor WebAssembly
- Blazor Server
- Blazor Server Hybrid with ASP.NET Core MVC
- .NET MAUI Blazor Hybrid (and WPF / WinForms BlazorWebView)

> **MAUI note:** If you encounter package dependency conflicts in a MAUI project, run `dotnet workload update` and rebuild, or add a package override such as `<PackageReference Include="Microsoft.Extensions.Logging.Abstractions" VersionOverride="7.0.1" />`.

## Key Features

- **Cropper.js v2 Custom Elements & Shadow DOM:** Wraps `<cropper-canvas>`, `<cropper-image>`, `<cropper-shade>`, `<cropper-handle>`, `<cropper-selection>`, `<cropper-grid>`, `<cropper-crosshair>`, and `<cropper-viewer>` with built-in Shadow DOM styles — **no `cropper.min.css` stylesheet required**.
- **Zero-Copy File Import & 1-Line Cropped Exports:** Import local files directly from `<InputFile>` (`GetImageObjectUrlFromInputElementAsync` / `ReplaceFromInputElementAsync`, plus 1-line `ReplaceFromFileAsync` / `ReplaceFromStreamAsync` / `GetImageObjectUrlUsingStreamingAsync`) and export previews via `GetCroppedCanvasObjectUrlAsync` (or bytes via `GetCroppedCanvasBytesAsync` / `ImageReceiver.GetBytesAsync`) using `blob:` Object URLs with **0 image bytes transferred over SignalR or WASM interop**.
- **Built-In Shape & Multi-Selection Presets:** Configure 1:1 circular avatars (`Options.CircularAvatar()` + `GetCroppedCanvasOptions { Rounded = true }`), square avatars (`Options.SquareAvatar()`), native zero-JS polygons (`CropperShapePresets.Pentagon` / `Diamond` / `Octagon` + `GetCroppedCanvasOptions { Polygon = ... }`), and multi-selection stages (`Options.MultiSelection(...)`) in 1 line.
- **Non-Blocking Async Receivers & Blazor Server Smart Chunking:** Stream binary cropped bytes asynchronously via `ImageReceiver` (`Channel<byte[]>`) and post-process canvases via `CroppedCanvasReceiver` without blocking the UI thread. On Blazor Server, automatic 30 KB smart chunking protects the default 32 KB SignalR `MaximumReceiveMessageSize` even for 100 MB+ images, and scales cleanly via the optional `maximumReceiveChunkSize` parameter when you raise SignalR limits.
- **Multi-Selection & Live `<CropperViewer>` Previews:** Manage multiple styled selections simultaneously and render real-time synchronized previews with `<CropperViewer>` bound to `CropperState`.
- **Strongly-Typed Element Options & Two Composition Modes:** Configure each Cropper.js v2 element with strongly-typed `Options` classes (`Options.*Options`, `Options.SelectionsOptions`, or `Options.Template`) on `<CropperComponent>`, or compose standalone custom-element wrappers (`<CropperCanvas>`, `<CropperImage>`, `<CropperSelection>`, `<CropperShade>`, `<CropperViewer>`) with typed `@ref` commands and Blazor `EventCallback`s.
- **Full Transform & Geometry Control:** Zoom, rotate, scale, skew, move, flip, aspect ratio locking, custom circle/polygon shapes (`border-radius` & `clip-path`), and multi-instance isolation via `CorrelationId`.
- **Responsive Refitting (`Options.Responsive` & `<CropperCanvas Responsive>`, default `true`):** Attaches a leak-free `ResizeObserver` to `<cropper-canvas>` (both managed `<CropperComponent>` and standalone `<CropperCanvas>`) and `<cropper-viewer>` so resizing the viewport or container proportionally rescales and recenters `<cropper-image>` and `<cropper-selection>` elements with fit-mode (`MinFit`)/aspect-ratio clamping and `requestAnimationFrame` coalescing (opt out with `Responsive = false`), disconnecting deterministically on `DestroyAsync()` / `DisposeAsync()`.
- **Resilient Lifecycle:** `CropperComponent.DisposeAsync()` gracefully handles `JSDisconnectedException` and `TaskCanceledException` during Blazor Server circuit teardown.

## Installation

```bash
dotnet add package Cropper.Blazor
```

## Quick Setup

### 1. Register Services (`Program.cs`)

```csharp
using Cropper.Blazor.Extensions;

builder.Services.AddCropper();
```

Optional module path customization if hosting static assets under an IIS virtual subdirectory, custom base path, or CDN:

```csharp
using Cropper.Blazor.Extensions;
using Cropper.Blazor.ModuleOptions;

// Resolve relative to NavigationManager.BaseUri (recommended for IIS virtual subdirectories)
builder.Services.AddCropper(new CropperJsInteropOptions
{
    IsActiveBaseUri = true
});
```

Or override the internal relative path from the root origin:

```csharp
using Cropper.Blazor.Extensions;
using Cropper.Blazor.ModuleOptions;

builder.Services.AddCropper(new CropperJsInteropOptions
{
    DefaultInternalPathToCropperModule = "<YourPath>/_content/Cropper.Blazor/cropperJsInterop.min.js"
});
```

Or using an absolute URL:

```csharp
using Cropper.Blazor.Extensions;
using Cropper.Blazor.ModuleOptions;

builder.Services.AddCropper(new CropperJsInteropOptions
{
    IsActiveGlobalPath = true,
    GlobalPathToCropperModule = "https://cdn.example.com/_content/Cropper.Blazor/cropperJsInterop.min.js"
});
```

### 2. Include the Cropper Script

**Built-in Shadow DOM styles (no `cropper.min.css` required):** Remove any legacy v1 `cropper.min.css` `<link>` tag. Add only `cropper.min.js` to `wwwroot/index.html` (Blazor WebAssembly / MAUI) or `Pages/_Host.cshtml` / `Components/App.razor` (Blazor Server / Blazor Web App / MVC):

```html
<script src="_content/Cropper.Blazor/cropper.min.js"></script>
```

### 3. Blazor Server SignalR Configuration

Cropper.Blazor v2 works out of the box with Blazor Server's default **32 KB** `MaximumReceiveMessageSize` via zero-copy Object URLs and automatic 30 KB smart chunking. You can optionally raise `MaximumReceiveMessageSize` (and pass `maximumReceiveChunkSize`) for higher binary streaming throughput:

```csharp
builder.Services.AddServerSideBlazor()
    .AddHubOptions(options =>
    {
        options.MaximumReceiveMessageSize = 2 * 1024 * 1024;
    });
```

## Basic Usage

```razor
@using Cropper.Blazor.Components
@using Cropper.Blazor.Models
@using Cropper.Blazor.Services
@inject IUrlImageInterop UrlImageInterop
@implements IAsyncDisposable

<InputFile @ref="inputFile" OnChange="OnFileSelectedAsync" accept="image/*" />
<button @onclick="ExportZeroCopyPreviewAsync">Preview Crop (Zero-Copy)</button>
<button @onclick="ExportBytesAsync">Export PNG Bytes (Smart Chunks)</button>

<div class="cropper-container">
    <CropperComponent @ref="cropperComponent"
                      Src="@imageSrc"
                      Options="options"
                      CropperState="cropperState" />
</div>

<CropperViewer CropperState="cropperState" Class="preview-box" />

<style>
    /* Cropper.js v2 <cropper-canvas> requires an explicit CSS height to avoid collapsing to 100px */
    .cropper-container cropper-canvas {
        height: 400px;
    }

    .preview-box {
        width: 240px;
        height: 135px;
        overflow: hidden;
    }
</style>

@if (!string.IsNullOrEmpty(croppedPreviewUrl))
{
    <img src="@croppedPreviewUrl" alt="Cropped result" />
}

@code {
    private CropperComponent? cropperComponent;
    private InputFile? inputFile;
    private readonly CropperState cropperState = new();
    private string imageSrc = "images/sample.jpg";
    private string? croppedPreviewUrl;

    private readonly Options options = new()
    {
        SelectionOptions = new SelectionElementOptions
        {
            AspectRatio = 16m / 9m,
            InitialCoverage = 0.8m
        }
    };

    private async Task OnFileSelectedAsync(InputFileChangeEventArgs e)
    {
        if (inputFile?.Element is not ElementReference inputElement)
        {
            return;
        }

        string previousSrc = imageSrc;
        imageSrc = await UrlImageInterop.GetImageObjectUrlFromInputElementAsync(inputElement);
        await UrlImageInterop.RevokeObjectUrlAsync(previousSrc);
    }

    private async Task ExportZeroCopyPreviewAsync()
    {
        string? previousPreview = croppedPreviewUrl;
        croppedPreviewUrl = await cropperComponent!.GetCroppedCanvasObjectUrlAsync(
            new GetCroppedCanvasOptions { MaxWidth = 1920, MaxHeight = 1080, FillColor = "#ffffff" },
            type: "image/jpeg");

        await UrlImageInterop.RevokeObjectUrlAsync(previousPreview);
    }

    private async Task ExportBytesAsync()
    {
        byte[] pngBytes = await cropperComponent!.GetCroppedCanvasBytesAsync(
            new GetCroppedCanvasOptions { Width = 800, Height = 450 },
            type: "image/png");
        // Process pngBytes or stream 100 MB+ payloads via GetCroppedCanvasDataInBackgroundAsync + receiver.CopyToAsync(stream)
    }

    public async ValueTask DisposeAsync()
    {
        await UrlImageInterop.RevokeObjectUrlAsync(imageSrc);
        await UrlImageInterop.RevokeObjectUrlAsync(croppedPreviewUrl);
    }
}
```

## Composition Modes (Typed `Options` Multi-Selection & Standalone Elements)

### Way A: `<CropperComponent>` with Typed `Options.SelectionsOptions`

```razor
<div class="cropper-container">
    <CropperComponent Src="images/sample.jpg" CropperState="cropperState" Options="options" />
</div>

<style>
    .cropper-container cropper-canvas {
        height: 400px;
    }
</style>

@code {
    private readonly CropperState cropperState = new();

    private readonly Options options = new()
    {
        SelectionsOptions =
        [
            new SelectionElementOptions
            {
                X = 20, Y = 20, Width = 160, Height = 160,
                Multiple = true, Movable = true, Resizable = true, Outlined = true,
                GridOptions = new GridElementOptions { Rows = 3, Columns = 3, Bordered = true, Covered = true },
                CrosshairOptions = new CrosshairElementOptions { Centered = true }
            },
            new SelectionElementOptions
            {
                X = 210, Y = 40, Width = 180, Height = 120,
                Multiple = true, Movable = true, Resizable = true, Outlined = true,
                GridOptions = new GridElementOptions { Rows = 2, Columns = 2, Bordered = true, Covered = true },
                CrosshairOptions = new CrosshairElementOptions { Centered = true }
            }
        ]
    };
}
```

### Way B: Standalone `<CropperCanvas>` with `@ref` Commands & Typed `EventCallback`s

```razor
@inject IUrlImageInterop UrlImageInterop
@implements IAsyncDisposable

<button @onclick="async () => await imageRef!.RotateAsync(45)">Rotate +45°</button>
<button @onclick="async () => await selectionRef!.CenterAsync()">Center Selection</button>
<button @onclick="ExportObjectUrlAsync">Export Object URL</button>

<CropperCanvas Background="true" Responsive="true" style="height: 400px;">
    <CropperImage @ref="imageRef"
                  Src="images/sample.jpg"
                  Rotatable="true"
                  Scalable="true"
                  Translatable="true"
                  OnTransform="OnImageTransform" />
    <CropperShade Hidden="true" />
    <CropperHandle Action="CropperAction.Select" Plain="true" />
    <CropperSelection @ref="selectionRef"
                      id="primary-selection"
                      DefaultHandles="true"
                      InitialCoverage="0.6m"
                      Movable="true"
                      Resizable="true"
                      Outlined="true"
                      OnChange="OnSelectionChange">
        <CropperGrid Rows="3" Columns="3" Bordered="true" Covered="true" />
        <CropperCrosshair Centered="true" />
    </CropperSelection>
</CropperCanvas>

<CropperViewer Selection="#primary-selection" />

@code {
    private CropperImage? imageRef;
    private CropperSelection? selectionRef;
    private string? previewObjectUrl;

    private async Task ExportObjectUrlAsync()
    {
        string? previousUrl = previewObjectUrl;
        previewObjectUrl = await selectionRef!.GetCanvasObjectUrlAsync();
        await UrlImageInterop.RevokeObjectUrlAsync(previousUrl);
    }

    private void OnImageTransform(JSEventData<CropperImageTransformEvent> args) { /* args.Detail?.Matrix */ }
    private void OnSelectionChange(JSEventData<CropperSelectionChangeEvent> args) { /* args.Detail?.X / Y / Width / Height */ }

    public ValueTask DisposeAsync() => UrlImageInterop.RevokeObjectUrlAsync(previewObjectUrl);
}
```

## Zoom, Selection Limits & Typed v2 Events

Enforce synchronous client-side zoom, dimension, and aspect-ratio hard-stop bounds directly from Blazor without round-trip blinking or custom JS overrides:

```csharp
// Clamp wheel and programmatic image zoom between 0.5x and 3.0x (pass null to remove a bound)
await cropperComponent.SetZoomLimitsAsync(minRatio: 0.5m, maxRatio: 3.0m);

// Global zero-blink selection dimension & aspect-ratio limits
await cropperComponent.SetSelectionLimitsAsync(new SelectionLimits
{
    MinWidth = 120,
    MaxWidth = 480,
    MinHeight = 90,
    MaxHeight = 360,
    MinAspectRatio = 1m,
    MaxAspectRatio = 2m
});

// Override limits for a single selection in multi-selection mode (null properties inherit global limits)
await cropperComponent.SetSelectionLimitsByIndexAsync(0, new SelectionLimits { MinWidth = 80, MaxWidth = 200 });
```

Subscribe to native Cropper.js v2 DOM events with strongly typed Blazor `EventCallback`s on standalone elements (or `OnReadyEvent` / `OnCropStartEvent` / `OnCropMoveEvent` / `OnCropEndEvent` / `OnCropEvent` / `OnZoomEvent` on `<CropperComponent>` with `Options.CorrelationId` for multi-instance isolation):

```razor
<CropperCanvas Background="true" OnAction="OnCanvasAction" style="height: 400px;">
    <CropperImage Src="images/sample.jpg" Rotatable="true" Scalable="true" Translatable="true" OnTransform="OnImageTransform" />
    <CropperShade Hidden="true" />
    <CropperHandle Action="CropperAction.Select" Plain="true" />
    <CropperSelection DefaultHandles="true" InitialCoverage="0.6m" Movable="true" Resizable="true" OnChange="OnSelectionChange" />
</CropperCanvas>

@code {
    private void OnCanvasAction(JSEventData<CropperCanvasActionEvent> args) { /* args.Detail?.Action */ }
    private void OnImageTransform(JSEventData<CropperImageTransformEvent> args) { /* args.Detail?.Matrix */ }
    private void OnSelectionChange(JSEventData<CropperSelectionChangeEvent> args) { /* args.Detail?.X / Y / Width / Height */ }
}
```

## Upgrading from v1

See the complete [v1 to v2 Migration Guide](https://cropperblazor.github.io/migration) for removed v1 stylesheets/options/methods, ViewMode replacements, zero-copy `IUrlImageInterop`, and non-blocking async receivers.
