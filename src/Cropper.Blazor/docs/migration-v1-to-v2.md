# Cropper.Blazor v1 to v2 Migration Guide

This guide helps you upgrade an existing **Cropper.Blazor v1** application (wrapping Cropper.js 1.x) to **Cropper.Blazor v2** (wrapping [Cropper.js v2](https://github.com/fengyuanchen/cropperjs) custom elements).

It aligns directly with the [official Cropper.js v1-to-v2 Migration Guide](https://fengyuanchen.github.io/cropperjs/migration.html) and covers all Blazor-specific APIs, non-blocking async receivers, zero-copy file inputs, and ViewMode replacements.

---

## 1. Official Cropper.js v2 Reference Links

Cropper.js v2 is rebuilt on Web Components (Custom Elements) with Shadow DOM encapsulation:

- [Cropper.js GitHub Repository](https://github.com/fengyuanchen/cropperjs)
- [Official Cropper.js Migration Guide](https://fengyuanchen.github.io/cropperjs/migration.html)
- [Cropper.js v2 API Index](https://fengyuanchen.github.io/cropperjs/api/)
- [`<cropper-element>`](https://fengyuanchen.github.io/cropperjs/api/cropper-element.html) — base custom element
- [`<cropper-canvas>`](https://fengyuanchen.github.io/cropperjs/api/cropper-canvas.html) — interactive workspace container
- [`<cropper-image>`](https://fengyuanchen.github.io/cropperjs/api/cropper-image.html) — transformable image element
- [`<cropper-shade>`](https://fengyuanchen.github.io/cropperjs/api/cropper-shade.html) — translucent selection cutout mask
- [`<cropper-handle>`](https://fengyuanchen.github.io/cropperjs/api/cropper-handle.html) — drag, select, move, and resize handles
- [`<cropper-selection>`](https://fengyuanchen.github.io/cropperjs/api/cropper-selection.html) — crop selection area (single & multi-selection)
- [`<cropper-grid>`](https://fengyuanchen.github.io/cropperjs/api/cropper-grid.html) — structural rule-of-thirds grid overlay
- [`<cropper-crosshair>`](https://fengyuanchen.github.io/cropperjs/api/cropper-crosshair.html) — center alignment crosshair
- [`<cropper-viewer>`](https://fengyuanchen.github.io/cropperjs/api/cropper-viewer.html) — live synchronized preview element

---

## 2. Summary of Breaking Changes (v1 → v2)

| Area | Cropper.Blazor v1 (Cropper.js 1.x) | Cropper.Blazor v2 (Cropper.js v2) |
| :--- | :--- | :--- |
| **CSS Stylesheet** | Required `<link href="_content/Cropper.Blazor/cropper.min.css" rel="stylesheet" />` | **Removed** — Cropper.js v2 encapsulates core styles inside Shadow DOM. Remove the `cropper.min.css` link. |
| **Custom Shape CSS & Border Radius** | `.cropper-crop-box .cropper-face { border-radius: 50%; }` | Use `SelectionBorderRadius` / `ShadeBorderRadius` or target `<cropper-selection>` directly (`clip-path`, `border-radius`). |
| **Blocking `toDataURL` Exports** | `GetCroppedCanvasDataURLAsync(...)` / `canvas.toDataURL(...)` | **Removed** — Use 1-RTT zero-copy `GetCroppedCanvasObjectUrlInBackgroundAsync(...)`, `GetSelectionCanvasObjectUrlInBackgroundAsync(...)`, `GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(...)` (`await receiver.GetObjectUrlAsync()`), bounded-backpressure `GetCroppedCanvasDataInBackgroundAsync(...)` (`ImageReceiver`), or `GetCroppedCanvasInBackgroundAsync(...)` (`CroppedCanvasReceiver`, with optional `onError`). |
| **Synchronous Canvas References** | `GetCroppedCanvasAsync(...)` & `GetSelectionCanvasReferenceByIndexAsync(...)` | **Removed** — Use `GetCroppedCanvasInBackgroundAsync`, `GetSelectionCanvasInBackgroundAsync`, and `GetSelectionCanvasByIndexInBackgroundAsync` (`IDisposable`, cancelable, optional `onError`). |
| **URL / File Import & Replace** | Blocking `GetImageUsingStreamingAsync(...)`, forwarding shims, & unused `hasSameSize` parameter on `Replace*` | **Removed** — Inject `IUrlImageInterop` (`GetImageFromInputElementInBackgroundAsync` for zero-copy `<InputFile>`, `GetImageUsingStreamingInBackgroundAsync` for `IBrowserFile`/`Stream`, `RevokeObjectUrlAsync`, `RevokeObjectUrlFromElementAsync`) and use `CropperComponent.ReplaceAsync(url)`, `ReplaceFromInputElementInBackgroundAsync(element, revokePreviousBlobUrl: ...)`, or `ReplaceInBackgroundAsync(stream, revokePreviousBlobUrl: ...)` (`revokePreviousBlobUrl` defaults to `false` for v1 consistency) — all unified on **`ImageReceiver`**. |
| **Removed Dead v1 Options & Global Helpers** | `Responsive`, `Restore`, `CheckCrossOrigin`, `CheckOrientation`, `ToggleDragModeOnDblclick`, `MinContainerWidth`, `MinContainerHeight`, `NoConflictAsync()`, `SetDefaultsAsync(...)` | **Removed** — Cropper.js v2 custom elements handle layout responsiveness natively via CSS/Shadow DOM, modern browsers handle EXIF orientation natively, and global static defaults/noConflict no longer exist in v2. |
| **Async-Only Command API & Disposal** | Fire-and-forget `void` methods (`InitCropper`, `Crop`, `Clear`, `Reset`, `Destroy`, `Move`, `Zoom`, `Rotate`, `Scale`, `SetDragMode`, `SetAspectRatio`, etc.) & sync `IDisposable` | **All JS interop commands return `ValueTask` with `*Async` suffix** and accept `CancellationToken cancellationToken = default` (`await InitCropperAsync()`, `await RotateAsync(...)`, `await ZoomAsync(...)`, `await ResetAsync()`, `await DestroyAsync()`, `await SetDragModeAsync(...)`, `await SetAspectRatioAsync(...)`, etc.). `CropperComponent` implements **`IAsyncDisposable` only** (no sync `IDisposable` firing unawaited JS interop). |
| **Blazor Server SignalR & Teardown** | Manual chunk sizing & unguarded `DisposeAsync` | **Auto 30 KB Base64 Smart Chunking** (`22,848 B` raw/chunk + 256 B envelope reserve) protects default 32 KB SignalR hubs automatically (override via optional `maximumReceiveChunkSize`; on `.NET 6` keep `<= 42 * 1024` due to `RemoteJSRuntime`'s 32 KB `byte[]` cap; `.NET 7+` scales with `HubOptions.MaximumReceiveMessageSize`). Stream 100 MB+ payloads with flat RAM via `ImageReceiver.CopyToAsync(Stream)` / `GetImageStreamAsync()`. `CropperComponent.DisposeAsync()` safely handles `JSDisconnectedException` / `TaskCanceledException`. |
| **ViewMode (`viewMode` 0–3)** | Built-in `Options.ViewMode` | Removed in Cropper.js v2 — enforce boundaries via native `<cropper-image>` (`MinFit`, `MaxFit`, `MinInset`, `MaxInset`, `transform` event) and `<cropper-selection>` (`change` event, `MinInset`, `MaxInset`). |
| **Live Previews** | CSS `.preview` selector + `Options.Preview` | Use `<CropperViewer>` bound via `CropperState` (active or indexed selections, zero snapshot polling). |
| **Options Architecture** | Single flat option bag | Element-specific typed option classes (`CanvasElementOptions`, `ImageElementOptions`, `SelectionElementOptions`, `ShadeElementOptions`, `HandleElementOptions`, `ResizeHandleElementOptions`, `GridElementOptions`, `CrosshairElementOptions`) and declarative Razor element components (`<CropperCanvas>`, `<CropperImage>`, `<CropperSelection>`, etc.). |
| **Multi-Selection** | Single crop box only | Native multi-selection (`CreateSelectionAsync`, `ChangeSelectionByIndexAsync`, `RemoveSelectionByIndexAsync`, `SetSelectionShapeByIndexAsync`, `GetSelectionCountAsync`, `GetSelectionsDataAsync`, `GetSelectionCanvasByIndexInBackgroundAsync`). |
| **Cropped Image Resolution & Bounds (`GetCroppedCanvasOptions`)** | Cropper.js v1 exported natural source pixels & enforced `MinWidth`/`MaxWidth`/`MinHeight`/`MaxHeight` internally | Cropper.js v2 `$toCanvas()` defaults to CSS screen pixels and removed `min*`/`max*` options. **Cropper.Blazor v2 preserves exact v1.5.x parity automatically** via `resolveCanvasDimensions` (`selection / effectiveScale` + `cover` min / `contain` max clamping) across all zero-copy and chunked background export APIs. |

---

## 3. Remove `cropper.min.css` & Update Custom Selection CSS

### HTML (`index.html` / `_Host.cshtml` / `App.razor`)
Remove the legacy v1 stylesheet link (keep `cropper.min.js`):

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

## 4. Complete Options Migration (v1 → v2)

Matches the [official Cropper.js options migration table](https://fengyuanchen.github.io/cropperjs/migration.html):

| v1 Option | Cropper.js v2 Element & Property | Cropper.Blazor v2 Option / Component |
| :--- | :--- | :--- |
| `viewMode` | `<cropper-image>` (`minFit`, `maxInset`, `transform` event) & `<cropper-selection>` (`change` event) | Client-side boundary handler (see Section 5 & `/examples/viewmodes`) |
| `dragMode` | `<cropper-handle action="select\|move\|none">` | `Options.DragMode` / `HandleElementOptions.Action` (`CropperAction`) |
| `aspectRatio` | `<cropper-selection aspect-ratio>` | `Options.AspectRatio` / `SelectionElementOptions.AspectRatio` |
| `initialAspectRatio` | `<cropper-selection initial-aspect-ratio>` | `Options.InitialAspectRatio` / `SelectionElementOptions.InitialAspectRatio` |
| `data` | `<cropper-image>` `$setTransform` & `<cropper-selection>` `x, y, width, height` | `Options.SetDataOptions` / `SelectionElementOptions` (`X`, `Y`, `Width`, `Height`) |
| `preview` | `<cropper-viewer>` | `<CropperViewer CropperState="..." SelectionIndex="..." />` |
| `modal` | `<cropper-shade>` | `Options.Modal` / `ShadeElementOptions` (`Hidden`, `ThemeColor`, `BorderRadius`) |
| `guides` | `<cropper-grid>` | `Options.Guides` / `GridElementOptions` (`Rows`, `Columns`, `Bordered`, `Covered`) |
| `center` | `<cropper-crosshair>` | `Options.Center` / `CrosshairElementOptions` (`Centered`, `ThemeColor`) |
| `highlight` | `<cropper-handle action="move" theme-color>` | `Options.Highlight` / `MoveHandleOptions` |
| `background` | `<cropper-canvas background>` | `Options.Background` / `CanvasElementOptions.Background` |
| `autoCrop` / `autoCropArea` | `<cropper-selection initial-coverage>` | `Options.AutoCrop` / `Options.AutoCropArea` / `SelectionElementOptions.InitialCoverage` |
| `movable` | `<cropper-image translatable>` | `Options.Movable` / `ImageElementOptions.Translatable` |
| `rotatable` | `<cropper-image rotatable>` | `Options.Rotatable` / `ImageElementOptions.Rotatable` |
| `scalable` | `<cropper-image scalable>` | `Options.Scalable` / `ImageElementOptions.Scalable` |
| `cropBoxMovable` / `cropBoxResizable` | `<cropper-selection movable resizable>` | `SelectionElementOptions.Movable` / `Resizable` |
| `wheelZoomRatio` | `<cropper-canvas scale-step>` | `Options.WheelZoomRatio` / `CanvasElementOptions.ScaleStep` |
| `responsive`, `restore`, `minContainerWidth`, `minContainerHeight` | *(Removed — native CSS layout & Shadow DOM)* | **Removed** from `Options` — style `<CropperComponent Class="...">` with standard CSS (`width`, `height`, `min-width`, `min-height`) |
| `checkCrossOrigin`, `checkOrientation`, `toggleDragModeOnDblclick` | *(Removed in Cropper.js v2)* | **Removed** from `Options` — set `CrossOrigin` on `<cropper-image>` / `InputAttributes`, rely on browser EXIF orientation, and wire double-click drag-mode toggles via Blazor/DOM events |
| *(New in v2)* Fit & Insets | `<cropper-image>` `initialFit`, `minFit`, `maxFit`, `minInset`, `maxInset`, `zoomAroundCenter` | `ImageElementOptions` (`CropperImageFit` enum) |
| *(New in v2)* Selection Geometry | `<cropper-selection>` `borderRadius`, `linked`, `minInset`, `maxInset`, `resizeAroundCenter`, `zoomAroundCenter`, `multiple`, `precise` | `SelectionElementOptions` |

---

## 5. Migrating `viewMode` (VM0, VM1, VM2, VM3)

Cropper.js v2 intentionally removed `viewMode` so boundary rules are explicit and composable via custom element attributes and cancelable DOM events:

| View Mode | v1 Behavior | v2 Equivalent Implementation |
| :--- | :--- | :--- |
| **VM0** | Unrestricted canvas and selection | Default v2 behavior (`minFit = ""`, `maxInset = "auto"`, no selection clamping) |
| **VM1** | Restrict selection inside image/canvas bounds | Cancelable `<cropper-selection>` `change` listener + `<cropper-image>` `transform` clamp |
| **VM2** | Image fits within container (`contain`) + selection inside image | `image.minFit = "contain"` + `image.$center("contain")` + selection clamp |
| **VM3** | Image fills/covers container (`cover`) with zero gap + selection inside canvas | `image.minFit = "cover"`, `image.maxInset = "0"` + `image.$center("cover")` + canvas clamp |

```js
// Client-side boundary constraint pattern (matches official Cropper.js migration guide)
selection.addEventListener('change', (event) => {
  const { x, y, width, height } = event.detail;
  const bounds = getAllowedBounds(canvas, image, mode);
  const clamped = clampSelectionToBounds({ x, y, width, height }, bounds);

  if (clamped) {
    event.preventDefault();
    selection.$change(clamped.x, clamped.y, clamped.width, clamped.height);
  }
});
```

See the live interactive switcher in `/examples/viewmodes` and on the `/demo` Studio page.

---

## 6. Methods Migration & Non-Blocking Async Receivers

| v1 Method | Cropper.js v2 Element Method | Cropper.Blazor v2 Method |
| :--- | :--- | :--- |
| `getCroppedCanvas()` / `toDataURL()` | `selection.$toCanvas(options)` (async `Promise`) | **`GetCroppedCanvasDataInBackgroundAsync`** (`ImageReceiver`) or **`GetCroppedCanvasInBackgroundAsync`** (`CroppedCanvasReceiver`) |
| `move(x, y)` / `moveTo(x, y)` | `image.$move(x, y)` / `image.$moveTo(x, y)` | `await MoveAsync(x, y)` / `await MoveToAsync(x, y)` |
| `rotate(deg)` / `rotateTo(deg)` | `image.$rotate(deg)` / `image.$setTransform(...)` | `await RotateAsync(deg)` / `await RotateToAsync(deg)` |
| `scale(x, y)` / `zoom(ratio)` | `image.$scale(x, y)` / `image.$zoom(ratio)` | `await ScaleAsync(x, y)` / `await ZoomAsync(ratio)` / `await ZoomToAsync(ratio, px, py)` |
| `setDragMode(mode)` | `<cropper-handle>.action` | `await SetDragModeAsync(DragMode)` |
| `setAspectRatio(ratio)` | `<cropper-selection>.aspectRatio` | `await SetAspectRatioAsync(decimal)` |
| `clear()` / `reset()` / `destroy()` | `selection.$clear()` / `$reset()` / `cropper.destroy()` | `await ClearAsync()` / `await ResetAsync()` / `await DestroyAsync()` |
| `replace(url, hasSameSize)` / `GetImageUsingStreamingAsync` | `image.$image.src = url` + `URL.createObjectURL` | **`ReplaceAsync(url)`** / **`ReplaceFromInputElementInBackgroundAsync`** (zero-copy) / **`ReplaceInBackgroundAsync`** (`ImageReceiver`) — unused `hasSameSize` parameter removed |
| `noConflict()` / `setDefaults(options)` | *(Removed in Cropper.js v2)* | **Removed** — pass shared `Options` instances or defaults via DI/component parameters |

### Simple Image Bytes Export (`ImageReceiver` & Zero-LOH `CopyToAsync`)

```csharp
using ImageReceiver imageReceiver = await cropperComponent.GetCroppedCanvasDataInBackgroundAsync(
    options,
    type: "image/png",
    number: 1f,
    maximumReceiveChunkSize: null); // Auto 30 KB Base64 smart chunking (22,848 B raw/chunk) on Blazor Server

// Small/medium payloads:
using MemoryStream stream = await imageReceiver.GetImageChunkStreamAsync();
string dataUrl = "data:image/png;base64," + Convert.ToBase64String(stream.ToArray());

// Large / 100 MB+ payloads (bounded backpressure + zero LOH buffering — flat O(chunk) memory):
await using FileStream fileStream = File.Create(outputPath);
long totalBytes = await imageReceiver.CopyToAsync(fileStream);
```

> **Blazor Server `.NET 6` vs `.NET 7+` scaling:** Default automatic 30 KB smart chunking (`22,848 B` raw/chunk) works out of the box across `.NET 6`–`.NET 11`. When raising `HubOptions.MaximumReceiveMessageSize` (e.g., `2 MB` or `4 MB`), `.NET 7+` scales smoothly with larger `maximumReceiveChunkSize` values (`512 * 1024` → `393,024 B`, `2 * 1024 * 1024` → `1,572,672 B`). On `.NET 6`, ASP.NET Core's `RemoteJSRuntime.ReceiveByteArray` enforces a hardcoded `32,768 B` incoming `byte[]` ceiling, so keep `maximumReceiveChunkSize <= 42 * 1024` (`32,064 B`).

### Advanced Canvas Post-Processing (`CroppedCanvasReceiver` + `GetCanvasDataInBackgroundAsync`)

```csharp
await cropperComponent.GetCroppedCanvasInBackgroundAsync(
    options,
    async (croppedCanvas, ct) =>
    {
        try
        {
            using ImageReceiver receiver = await cropperComponent.GetCanvasDataInBackgroundAsync(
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
            await croppedCanvas.DisposeAsync();
        }
    },
    onError: async ex =>
    {
        // Reset loading indicator or show toast on JS canvas error
        await InvokeAsync(StateHasChanged);
    });
```

---

## 7. Zero-Copy & Chunked Non-Blocking File Import / Replace (`IUrlImageInterop` & `ImageReceiver`)

Blocking `GetImageUsingStreamingAsync` and obsolete forwarding helpers on `CropperComponent` / `ICropperJsInterop` have been removed. All upload, replace, and export flows now share a single pull-based **`ImageReceiver`** (`Channel<byte[]>`):

- **Zero-copy `<InputFile>`** (`GetImageFromInputElementInBackgroundAsync` / `ReplaceFromInputElementInBackgroundAsync`): calls `URL.createObjectURL(input.files[fileIndex])` directly in JS — **0 bytes copied** on Blazor WebAssembly, Blazor Server (zero SignalR file transfer), and Blazor Hybrid.
- **Chunked `IBrowserFile` / `Stream`** (`GetImageUsingStreamingInBackgroundAsync` / `ReplaceInBackgroundAsync`): streams via `DotNetStreamReference` + JS `ReadableStream` (`imageStream.stream()`) without buffering a contiguous `ArrayBuffer`.

```csharp
@inject IUrlImageInterop UrlImageInterop

// 1. Zero-copy background file import (0 bytes copied on WASM & Blazor Server; 1-RTT via GetObjectUrlAsync)
using ImageReceiver importReceiver = await UrlImageInterop.GetImageFromInputElementInBackgroundAsync(
    inputFile.Element!.Value);

string previousUrl = src;
src = await importReceiver.GetObjectUrlAsync();
await UrlImageInterop.RevokeObjectUrlAsync(previousUrl); // Zero-interop no-op for non-blob URLs

// 2. Zero-copy background in-place image replacement (opt-in revokePreviousBlobUrl: true; defaults to false)
using ImageReceiver replaceReceiver = await cropperComponent.ReplaceFromInputElementInBackgroundAsync(
    inputFile.Element!.Value,
    revokePreviousBlobUrl: true);

src = await replaceReceiver.GetObjectUrlAsync();

// 3. Chunked background replacement from any .NET Stream or IBrowserFile
using ImageReceiver streamReceiver = await cropperComponent.ReplaceInBackgroundAsync(
    browserFile,
    maxAllowedSize: browserFile.Size,
    revokePreviousBlobUrl: true);

src = await streamReceiver.GetObjectUrlAsync();
```

---

## 8. Events Migration & Multi-Instance Isolation (`CorrelationId`)

| v1 Event | Cropper.js v2 Element & DOM Event | Cropper.Blazor Callback |
| :--- | :--- | :--- |
| `ready` | `<cropper-image>` `$ready()` / initialization | `OnReadyEvent` (`JSEventData<CropReadyEvent>`) |
| `cropstart` | `<cropper-canvas>` `actionstart` | `OnCropStartEvent` (`JSEventData<CropStartEvent>`) |
| `cropmove` | `<cropper-canvas>` `actionmove` | `OnCropMoveEvent` (`JSEventData<CropMoveEvent>`) |
| `cropend` | `<cropper-canvas>` `actionend` | `OnCropEndEvent` (`JSEventData<CropEndEvent>`) |
| `crop` | `<cropper-canvas>` `action` / `<cropper-selection>` `change` | `OnCropEvent` (`JSEventData<CropEvent>`) |
| `zoom` | `<cropper-canvas>` `action` (`scale`) / `<cropper-image>` `transform` | `OnZoomEvent` (`JSEventData<ZoomEvent>`) |

When rendering multiple `<CropperComponent>` instances on the same page, assign distinct `CorrelationId` values in `Options` so `JSEventData<T>` callbacks remain cleanly isolated.

---

## 9. Live Previews with `<CropperViewer>` & Declarative Element Wrappers

Replace v1 `.preview` selectors with `<CropperViewer>` synchronized via `CropperState`:

```razor
<CropperComponent @ref="cropperComponent" Src="images/sample.jpg" Options="options" CropperState="cropperState" />
<CropperViewer CropperState="cropperState" Class="preview-box" />
```

For deeper coverage of async receivers and chunked streaming, see [`docs/async-canvas-receivers.md`](./async-canvas-receivers.md).
