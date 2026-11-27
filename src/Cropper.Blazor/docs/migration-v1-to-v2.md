# Cropper.Blazor v1 to v2 Migration Guide

This guide helps you upgrade an existing **Cropper.Blazor v1** application (wrapping Cropper.js 1.x) to **Cropper.Blazor v2** (wrapping Cropper.js 2.1.1 custom elements).

---

## 1. Summary of Breaking Changes

| Area | Cropper.Blazor v1 (Cropper.js 1.x) | Cropper.Blazor v2 (Cropper.js 2.1.1) |
| :--- | :--- | :--- |
| **CSS Stylesheet** | Required `<link href="_content/Cropper.Blazor/cropper.min.css" rel="stylesheet" />` | **Removed** — Cropper.js v2 uses Shadow DOM with built-in styles. Remove the `cropper.min.css` link. |
| **Custom Shape CSS** | `.cropper-crop-box .cropper-face { border-radius: 50%; }` | Target `<cropper-selection>` directly: `.img-container.cropper-face-circle cropper-selection { border-radius: 50%; }` or `data-cropper-face`. |
| **Blocking `toDataURL` Exports** | `GetCroppedCanvasDataURLAsync(...)` / `selectionToCanvasDataURL(...)` | **Removed** — Use non-blocking `GetCroppedCanvasDataInBackgroundAsync(...)` (`ImageReceiver`) or `GetCroppedCanvasInBackgroundAsync(...)` (`CroppedCanvasReceiver`). |
| **Synchronous Canvas Reference** | `GetCroppedCanvasAsync(...)` & `GetSelectionCanvasReferenceByIndexAsync(...)` | **Removed** — Use `GetCroppedCanvasInBackgroundAsync(...)`, `GetSelectionCanvasInBackgroundAsync(...)`, and `GetSelectionCanvasByIndexInBackgroundAsync(...)`. |
| **URL / Stream Helpers** | `cropperComponent.GetImageUsingStreamingAsync(...)` & `cropperComponent.RevokeObjectUrlAsync(...)` | **Removed from `CropperComponent` & `ICropperJsInterop`** — Inject `IUrlImageInterop` directly. |
| **Live Previews** | CSS `.preview` selector + `Options.Preview` | Use `<CropperViewer>` bound via `CropperState` (active or indexed selections, zero snapshot polling). |
| **Element Options** | Single flat option bag | Element-specific typed option classes (`CanvasElementOptions`, `ImageElementOptions`, `SelectionElementOptions`, `GridElementOptions`, `CrosshairElementOptions`, `ShadeElementOptions`, `HandleElementOptions`, `ResizeHandleElementOptions`) and enum-backed APIs (`CropperAction`, `CropperImageInitialCenterSize`, `DragMode`, `ImageSmoothingQuality`). |
| **ViewMode Constraints** | Built-in `viewMode` numeric flag | Implement boundary constraints via native Cropper.js v2 custom element events (`cropper-image` / `cropper-selection`). |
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

## 4. Inject `IUrlImageInterop` Directly

The obsolete forwarding methods on `CropperComponent` and `ICropperJsInterop` (`GetImageUsingStreamingAsync` and `RevokeObjectUrlAsync`) have been removed. Inject `IUrlImageInterop` directly (already registered by `services.AddCropper()`):

**Before (v1):**
```csharp
string objectUrl = await cropperComponent.GetImageUsingStreamingAsync(browserFile, maxAllowedSize);
await cropperComponent.RevokeObjectUrlAsync(oldUrl);
```

**After (v2):**
```csharp
@inject IUrlImageInterop UrlImageInterop

string objectUrl = await UrlImageInterop.GetImageUsingStreamingAsync(browserFile, maxAllowedSize);
await UrlImageInterop.RevokeObjectUrlAsync(oldUrl);
```

---

## 5. Migrate Live Previews to `<CropperViewer>`

Instead of CSS `.preview` selectors or periodic canvas snapshots, attach one or more `<CropperViewer>` components to your cropper:

```razor
<CropperComponent @ref="cropperComponent" Src="images/sample.jpg" Options="options" />
<CropperViewer CropperState="@cropperComponent?.State" Class="preview-box" />
```

---

## 6. Element-Specific Options & Enum APIs

Prefer the element-specific option classes in `Cropper.Blazor.Models` and enum properties:
- `CanvasElementOptions`, `ImageElementOptions`, `SelectionElementOptions`, `GridElementOptions`, `CrosshairElementOptions`, `ShadeElementOptions`, `HandleElementOptions`, `ResizeHandleElementOptions`
- `CropperAction` (`Select`, `Move`, `Scale`, `None`, resize directions)
- `CropperImageInitialCenterSize` (`Contain`, `Cover`)
- `DragMode`, `ImageSmoothingQuality`

---

## 7. Multi-Instance Event Isolation (`CorrelationId`)

When rendering multiple `<CropperComponent>` instances on the same page, assign distinct `CorrelationId` values in `Options` and inspect `JSEventData<T>` callbacks cleanly without cross-talk.

For deeper coverage of async receivers and chunked streaming, see [`docs/async-canvas-receivers.md`](./async-canvas-receivers.md).

