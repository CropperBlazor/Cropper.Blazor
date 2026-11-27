# Cropper.Blazor v1 to v2 Migration Guide

This guide helps you upgrade an existing **Cropper.Blazor v1** application (wrapping Cropper.js 1.x) to **Cropper.Blazor v2** (wrapping Cropper.js 2.3.1 custom elements).

---

## 1. Summary of Breaking Changes

| Area | Cropper.Blazor v1 (Cropper.js 1.x) | Cropper.Blazor v2 (Cropper.js 2.3.1) |
| :--- | :--- | :--- |
| **CSS Stylesheet** | Required `<link href="_content/Cropper.Blazor/cropper.min.css" rel="stylesheet" />` | **Removed** — Cropper.js v2 uses Shadow DOM with built-in styles. Remove the `cropper.min.css` link. |
| **Custom Shape CSS & Border Radius** | `.cropper-crop-box .cropper-face { border-radius: 50%; }` | Use native Cropper.js 2.3 `SelectionBorderRadius` / `ShadeBorderRadius` (`border-radius`) or target `<cropper-selection>` directly (`clip-path`, `data-cropper-face`). |
| **Blocking `toDataURL` Exports** | `GetCroppedCanvasDataURLAsync(...)` / `selectionToCanvasDataURL(...)` | **Removed** — Use non-blocking `GetCroppedCanvasDataInBackgroundAsync(...)` (`ImageReceiver`) or `GetCroppedCanvasInBackgroundAsync(...)` (`CroppedCanvasReceiver`). |
| **Synchronous Canvas Reference** | `GetCroppedCanvasAsync(...)` & `GetSelectionCanvasReferenceByIndexAsync(...)` | **Removed** — Use `GetCroppedCanvasInBackgroundAsync(...)`, `GetSelectionCanvasInBackgroundAsync(...)`, and `GetSelectionCanvasByIndexInBackgroundAsync(...)`. |
| **URL / File Streaming & Replace** | `cropperComponent.GetImageUsingStreamingAsync(...)` & `cropperComponent.RevokeObjectUrlAsync(...)` | **Removed from `CropperComponent` & `ICropperJsInterop`** — Inject `IUrlImageInterop` (`GetImageUsingStreamingInBackgroundAsync` with `ImageUrlReceiver`, `RevokeObjectUrlAsync`) and use `cropperComponent.ReplaceInBackgroundAsync(...)` for non-blocking file replacement. |
| **Live Previews** | CSS `.preview` selector + `Options.Preview` | Use `<CropperViewer>` bound via `CropperState` (active or indexed selections, zero snapshot polling). |
| **Element Options & Cropper.js 2.3 APIs** | Single flat option bag (`initialCenterSize` deprecated in 2.2) | Element-specific typed option classes (`CanvasElementOptions`, `ImageElementOptions`, `SelectionElementOptions`, `GridElementOptions`, `CrosshairElementOptions`, `ShadeElementOptions`, `HandleElementOptions`, `ResizeHandleElementOptions`) and Cropper.js 2.3 properties (`CropperImageFit`: `InitialFit`/`MinFit`/`MaxFit`, `MinInset`/`MaxInset`, `ZoomAroundCenter`, `ResizeAroundCenter`, `BorderRadius`, `Linked`). |
| **ViewMode Constraints** | Built-in `viewMode` numeric flag | Implement boundary constraints via native Cropper.js v2 custom element events (`cropper-image` / `cropper-selection`) or Cropper.js 2.3 `MinFit`/`MaxFit`/`MinInset`/`MaxInset`. |
| **Multi-Selection** | Single crop box only | Built-in multi-selection (`CreateSelection`, `ChangeSelectionByIndex`, `SetSelectionShapeByIndex`, `GetSelectionCountAsync`, `GetSelectionsDataAsync`, `GetSelectionCanvasByIndexInBackgroundAsync`). |

---

## 2. Remove `cropper.min.css` & Update Custom Selection CSS

### HTML (`index.html` / `_Host.cshtml` / `App.razor`)
Remove the obsolete v1 stylesheet link (keep `cropper.min.js`):

```html
<!-- REMOVE in v2 (Cropper.js v2 uses Shadow DOM built-in styles) -->
<!-- <link href="_content/Cropper.Blazor/cropper.min.css" rel="stylesheet" /> -->

<!-- KEEP in v2 -->
<script src="_content/Cropper.Blazor/cropper.min.js"></script>
```

### Custom Selection Shapes (Circle / Polygon)
**Before (v1):**
```css
.img-container.cropper-face-circle .cropper-crop-box .cropper-face {
    border-radius: 50%;
}
```

**After (v2):**
```css
.img-container.cropper-face-circle cropper-selection {
    border-radius: 50%;
}

.img-container.cropper-face-pentagon cropper-selection {
    clip-path: polygon(50% 0%, 100% 38%, 82% 100%, 18% 100%, 0% 38%);
}
```

---

## 3. Replace Blocking `toDataURL` & Sync Canvas Calls with Async Receivers

Cropper.Blazor v2 completely eliminates synchronous blocking `HTMLCanvasElement.toDataURL(...)` calls and obsolete synchronous `GetCroppedCanvasAsync` / `GetSelectionCanvasReferenceByIndexAsync` endpoints so the browser UI stays responsive even for large high-DPI images.

### Simple Image Bytes Export (`ImageReceiver`)

**Before (v1):**
```csharp
string dataUrl = await cropperComponent.GetCroppedCanvasDataURLAsync(options);
```

**After (v2):**
```csharp
ImageReceiver imageReceiver = await cropperComponent.GetCroppedCanvasDataInBackgroundAsync(
    options,
    type: "image/png",
    number: 1f,
    maximumReceiveChunkSize: 65536);

using MemoryStream stream = await imageReceiver.GetImageChunkStreamAsync();
string dataUrl = "data:image/png;base64," + Convert.ToBase64String(stream.ToArray());
```

### Advanced Canvas Processing (`CroppedCanvasReceiver` + `GetCanvasDataInBackgroundAsync`)

**Before (v1):**
```csharp
CroppedCanvas croppedCanvas = await cropperComponent.GetCroppedCanvasAsync(options);
// ... process croppedCanvas.JSRuntimeObjectRef ...
```

**After (v2):**
```csharp
await cropperComponent.GetCroppedCanvasInBackgroundAsync(
    options,
    async (croppedCanvas, ct) =>
    {
        try
        {
            ImageReceiver receiver = await cropperComponent.GetCanvasDataInBackgroundAsync(
                croppedCanvas,
                type: "image/png",
                number: 1f,
                cancellationToken: ct);

            using MemoryStream stream = await receiver.GetImageChunkStreamAsync(ct);
            croppedCanvasDataUrl = "data:image/png;base64," + Convert.ToBase64String(stream.ToArray());
            await InvokeAsync(StateHasChanged);
        }
        finally
        {
            croppedCanvas.Dispose();
        }
    });
```

### Multi-Selection Export by Index

```csharp
await cropperComponent.GetSelectionCanvasByIndexInBackgroundAsync(
    selectionIndex,
    options,
    async (croppedCanvas, ct) =>
    {
        try
        {
            ImageReceiver receiver = await cropperComponent.GetCanvasDataInBackgroundAsync(
                croppedCanvas,
                type: "image/png",
                number: 1f,
                cancellationToken: ct);

            using MemoryStream stream = await receiver.GetImageChunkStreamAsync(ct);
            // handle streamed bytes
        }
        finally
        {
            croppedCanvas.Dispose();
        }
    });
```

---

## 4. Non-Blocking File Import & Replace (`IUrlImageInterop` & `ImageUrlReceiver`)

The obsolete forwarding methods on `CropperComponent` and `ICropperJsInterop` (`GetImageUsingStreamingAsync` and `RevokeObjectUrlAsync`) have been removed. Inject `IUrlImageInterop` directly (already registered by `services.AddCropper()`), and prefer the non-blocking background `ImageUrlReceiver` APIs for large files:

**Before (v1):**
```csharp
string objectUrl = await cropperComponent.GetImageUsingStreamingAsync(browserFile, maxAllowedSize);
await cropperComponent.ReplaceAsync(objectUrl, hasSameSize: false);
await cropperComponent.RevokeObjectUrlAsync(oldUrl);
```

**After (v2 — Non-Blocking Background Import / Replace):**
```csharp
@inject IUrlImageInterop UrlImageInterop

// 1. Background file import (rebuild pattern)
await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(
    browserFile,
    async (receiver, ct) =>
    {
        if (receiver.IsSuccess && !string.IsNullOrEmpty(receiver.ObjectUrl))
        {
            string previousUrl = src;
            src = receiver.ObjectUrl;
            await UrlImageInterop.RevokeObjectUrlAsync(previousUrl, ct);
            await InvokeAsync(StateHasChanged);
        }
    },
    maxAllowedSize);

// 2. Background in-place image replacement
await cropperComponent.ReplaceInBackgroundAsync(
    browserFile,
    async (receiver, ct) =>
    {
        if (receiver.IsSuccess && !string.IsNullOrEmpty(receiver.ObjectUrl))
        {
            await UrlImageInterop.RevokeObjectUrlAsync(previousUrl, ct);
            previousUrl = receiver.ObjectUrl;
            await InvokeAsync(StateHasChanged);
        }
    },
    onlyColorChanged: false,
    maxAllowedSize: maxAllowedSize);
```

---

## 5. Migrate Live Previews to `<CropperViewer>`

Instead of CSS `.preview` selectors or periodic canvas snapshots, attach one or more `<CropperViewer>` components to your cropper:

```razor
<CropperComponent @ref="cropperComponent" Src="images/sample.jpg" Options="options" />
<CropperViewer CropperState="@cropperComponent?.State" Class="preview-box" />
```

---

## 6. Element-Specific Options & Cropper.js 2.3.1 APIs

Prefer the element-specific option classes in `Cropper.Blazor.Models` and enum properties:
- `CanvasElementOptions`, `ImageElementOptions`, `SelectionElementOptions`, `GridElementOptions`, `CrosshairElementOptions`, `ShadeElementOptions`, `HandleElementOptions`, `ResizeHandleElementOptions`
- `CropperAction` (`Select`, `Move`, `Scale`, `None`, resize directions)
- `CropperImageFit` (`Contain`, `Cover`, `Fill`, `None`, `ScaleDown`) — replaces deprecated `CropperImageInitialCenterSize` / `InitialCenterSize` with `InitialFit`, plus new `MinFit` and `MaxFit` constraints
- New Cropper.js 2.2/2.3 options: `ImageElementOptions` (`MinInset`, `MaxInset`, `ZoomAroundCenter`), `SelectionElementOptions` (`BorderRadius`, `Linked`, `MinInset`, `MaxInset`, `ResizeAroundCenter`, `ZoomAroundCenter`), and `ShadeElementOptions` (`BorderRadius`)
- `DragMode`, `ImageSmoothingQuality`

---

## 7. Multi-Instance Event Isolation (`CorrelationId`)

When rendering multiple `<CropperComponent>` instances on the same page, assign distinct `CorrelationId` values in `Options` and inspect `JSEventData<T>` callbacks cleanly without cross-talk.

For deeper coverage of async receivers and chunked streaming, see [`docs/async-canvas-receivers.md`](./async-canvas-receivers.md).

