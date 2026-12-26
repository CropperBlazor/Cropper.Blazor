# Cropper.Blazor v1 to v2 Migration Guide

This guide helps you upgrade an existing **Cropper.Blazor v1** application (wrapping Cropper.js 1.x) to **Cropper.Blazor v2** (wrapping [Cropper.js v2](https://github.com/fengyuanchen/cropperjs) custom elements).

It aligns directly with the [official Cropper.js v1-to-v2 Migration Guide](https://fengyuanchen.github.io/cropperjs/migration.html) and covers all Blazor-specific APIs, 1-line DX helpers, non-blocking async receivers, zero-copy file inputs, ViewMode replacements, and both v2 composition models.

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
| **Transparency, Checkerboard Background & `FillColor`** | `.cropper-bg` / `.cropper-modal` CSS classes | **Removed** — Shadow DOM `<cropper-canvas background>` renders the checkerboard and `<cropper-shade>` renders the modal overlay. Exported PNG/WebP outputs preserve alpha transparency (display them over a checkerboard container such as `background: repeating-conic-gradient(#80808033 0% 25%, transparent 0% 50%) 50% / 16px 16px`), while `image/jpeg` does not support alpha and requires `GetCroppedCanvasOptions.FillColor` (e.g., `"#ffffff"`) to avoid black backgrounds. |
| **Blocking `toDataURL` Exports** | `GetCroppedCanvasDataURLAsync(...)` / `canvas.toDataURL(...)` | **Removed** — Lead with the 1-line DX helpers (`GetCroppedCanvasObjectUrlAsync`, `GetSelectionCanvasObjectUrlAsync`, `GetSelectionCanvasObjectUrlByIndexAsync`, `GetCanvasObjectUrlAsync`, `GetCroppedCanvasBytesAsync`), or use the lower-level `ImageReceiver` (`GetCroppedCanvasObjectUrlInBackgroundAsync`, `GetCroppedCanvasDataInBackgroundAsync` with `CopyToAsync(Stream)` / `GetImageStreamAsync()`) and `CroppedCanvasReceiver` APIs. |
| **Synchronous Canvas References** | `GetCroppedCanvasAsync(...)` & `GetSelectionCanvasReferenceByIndexAsync(...)` | **Removed** — Use pull-based or callback-based `CroppedCanvasReceiver` via `GetCroppedCanvasInBackgroundAsync`, `GetSelectionCanvasInBackgroundAsync`, `GetSelectionCanvasByIndexInBackgroundAsync`, and `GetCanvasInBackgroundAsync` (`await using CroppedCanvas` via `await receiver.GetCroppedCanvasAsync()`, or optional `onReceive`/`onError` callbacks). |
| **URL / File Import & Replace** | Blocking `GetImageUsingStreamingAsync(...)`, forwarding shims, & unused `hasSameSize` parameter on `Replace*` | **Removed** — Bind `<CropperComponent @bind-Src="src" />` (`SrcChanged` + automatic `OnParametersSetAsync` `ReplaceAsync`), call 1-line zero-copy helpers (`UrlImageInterop.GetImageObjectUrlFromInputElementAsync`, `CropperComponent.ReplaceFromInputElementAsync`), or stream via `ImageReceiver` (`ReplaceFromInputElementInBackgroundAsync`, `ReplaceInBackgroundAsync`, `GetImageFromInputElementInBackgroundAsync`, `GetImageUsingStreamingInBackgroundAsync`). `revokePreviousBlobUrl` defaults to `false` for v1 consistency. |
| **Responsive Refitting (`Options.Responsive` & `<CropperCanvas Responsive>`)** | Built-in `responsive` option (default `true`) using `window.resize` | **Preserved via `ResizeObserver` (`Options.Responsive` & standalone `<CropperCanvas Responsive>`, default `true`)** — Cropper.js v2 removed `responsive`, so Cropper.Blazor v2 attaches a leak-free `ResizeObserver` to `<cropper-canvas>` and `<cropper-viewer>` that proportionally rescales and recenters `<cropper-image>` and `<cropper-selection>` elements with telescoping invertible scaling, fit-mode (`MinFit`)/aspect-ratio clamping, and `requestAnimationFrame` coalescing (opt out with `Responsive = false`), disconnecting deterministically on `DestroyAsync()` / `DisposeAsync()`. |
| **Removed Dead v1 Options & Global Helpers** | `Restore`, `CheckCrossOrigin`, `CheckOrientation`, `ToggleDragModeOnDblclick`, `MinContainerWidth`, `MinContainerHeight`, `NoConflictAsync()`, `SetDefaultsAsync(...)` | **Removed** — Use CSS sizing (`height` on `cropper-canvas`), browser-native EXIF orientation, DOM/Blazor events, and explicit `Options` instances. |
| **Async-Only Command API & Disposal** | Fire-and-forget `void` methods (`InitCropper`, `Crop`, `Clear`, `Reset`, `Destroy`, `Move`, `Zoom`, `Rotate`, `Scale`, `SetDragMode`, `SetAspectRatio`, etc.) & sync `IDisposable` | **All JS interop commands return `ValueTask` with `*Async` suffix** and accept `CancellationToken cancellationToken = default` (`await InitCropperAsync()`, `await RotateAsync(...)`, `await ZoomAsync(...)`, `await ResetAsync()`, `await DestroyAsync()`, `await SetDragModeAsync(...)`, `await SetAspectRatioAsync(...)`, etc.). `CropperComponent` implements **`IAsyncDisposable` only** (no sync `IDisposable` firing unawaited JS interop). |
| **Blazor Server SignalR & Teardown** | Manual chunk sizing & unguarded `DisposeAsync` | **Auto 30 KB Base64 Smart Chunking** (`22,848 B` raw/chunk + 256 B envelope reserve) protects default 32 KB SignalR hubs automatically (override via optional `maximumReceiveChunkSize`; on `.NET 6` keep `<= 42 * 1024` due to `RemoteJSRuntime`'s 32 KB `byte[]` cap; `.NET 7+` scales with `HubOptions.MaximumReceiveMessageSize`). Stream 100 MB+ payloads with flat RAM via `ImageReceiver.CopyToAsync(Stream)` / `GetImageStreamAsync()`. `CropperComponent.DisposeAsync()` safely handles `JSDisconnectedException` / `TaskCanceledException`. |
| **ViewMode (`viewMode` 0–3)** | Built-in `Options.ViewMode` | Removed in Cropper.js v2 — enforce boundaries via native `<cropper-image>` (`MinFit`, `MaxFit`, `MinInset`, `MaxInset`, `transform` event) and `<cropper-selection>` (`change` event, `MinInset`, `MaxInset`). |
| **Live Previews** | CSS `.preview` selector + `Options.Preview` | Use `<CropperViewer>` bound via `CropperState` (active or indexed selections via `SelectionIndex`) or standalone `Selection="#id"` — zero snapshot polling. |
| **Options & Component Architecture** | Single flat option bag | All **9** element-specific typed option classes (`CanvasElementOptions`, `ImageElementOptions`, `SelectionElementOptions`, `ShadeElementOptions`, `HandleElementOptions`, `ResizeHandleElementOptions`, `GridElementOptions`, `CrosshairElementOptions`, `ViewerElementOptions`), **declarative `<CropperComponent>` child config components** (`<CropperCanvasElement>`, `<CropperImageElement>`, `<CropperSelectionElement>`, `<CropperShadeElement>`, `<CropperHandleElement>`, `<CropperResizeHandleElement>`, `<CropperGridElement>`, `<CropperCrosshairElement>`), and **standalone custom element wrappers** (`<CropperCanvas>`, `<CropperImage>`, `<CropperSelection>`, `<CropperShade>`, `<CropperHandle>`, `<CropperGrid>`, `<CropperCrosshair>`, `<CropperViewer>`). |
| **Multi-Selection** | Single crop box only | Native multi-selection (`SelectionMaximumCount`, `SelectionsOptions`, `CreateSelectionAsync`, `ChangeSelectionByIndexAsync`, `RemoveSelectionByIndexAsync`, `SetSelectionShapeAsync`, `SetSelectionShapeByIndexAsync`, `GetSelectionCountAsync`, `GetSelectionsDataAsync`, `GetSelectionCanvasObjectUrlByIndexAsync`, `GetSelectionCanvasByIndexInBackgroundAsync`). |
| **Event Interop Performance (Active-Event Gating & rAF Coalescing)** | Unthrottled JS→.NET callbacks even when handlers weren't subscribed | **Active-Event Subscription Gating** (`CropperActiveEvents`) skips JS→.NET round-trips for unsubscribed `<CropperComponent>` callbacks (`OnReadyEvent`, `OnCropStartEvent`, `OnCropMoveEvent`, `OnCropEndEvent`, `OnCropEvent` / `CropperIsCropped`, `OnZoomEvent`) while keeping all DOM behavior listeners active; **`requestAnimationFrame` coalescing** throttles high-frequency drag/change/transform/resize events (with payload signature deduplication on `OnCropEvent` / `CropperIsCropped` and `cancelAnimationFrame` on unsubscribe/disposal). See [Architecture](architecture.md). |
| **Cropped Image Resolution & Bounds (`GetCroppedCanvasOptions`)** | Cropper.js v1 exported natural source pixels & enforced `MinWidth`/`MaxWidth`/`MinHeight`/`MaxHeight` internally | Cropper.js v2 `$toCanvas()` defaults to CSS screen pixels and removed `min*`/`max*` options. **Cropper.Blazor v2 preserves exact v1.5.x parity automatically** via `resolveCanvasDimensions` (`selection / effectiveScale` + `cover` min / `contain` max clamping) across all zero-copy and chunked background export APIs. |
| **Module URL Resolution (`IsActiveBaseUri`)** | Platform-dependent path concatenation | Cross-OS RFC 3986 `Uri` resolution preserving the v1 root-origin default (`IsActiveBaseUri = false`), with opt-in `IsActiveBaseUri = true` on `CropperJsInteropOptions` for multi-level IIS / subpath deployments. |

---

## 3. Remove `cropper.min.css`, Custom Selection CSS & Module URL Resolution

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
/* Cropper.js v2 <cropper-canvas> defaults to 100px height unless given an explicit CSS height */
.img-container cropper-canvas {
    height: 400px;
}

.img-container.cropper-face-circle cropper-selection {
    border-radius: 50%;
}

.img-container.cropper-face-pentagon cropper-selection {
    clip-path: polygon(50% 0%, 100% 38%, 82% 100%, 18% 100%, 0% 38%);
}
```

### Transparency, Checkerboard Background & `FillColor`
- The v1 `.cropper-bg` and `.cropper-modal` CSS classes were removed in v2. Shadow DOM `<cropper-canvas background>` renders the checkerboard backdrop and `<cropper-shade>` renders the modal overlay automatically.
- Cropped `image/png` and `image/webp` outputs preserve alpha transparency. Render exported previews inside a self-contained 1-line CSS checkerboard container (used in the copyable documentation examples) so transparent pixels stay visible in both light and dark themes:

```css
.transparency-checkerboard {
    background: repeating-conic-gradient(#80808033 0% 25%, transparent 0% 50%) 50% / 16px 16px;
}
```

- `image/jpeg` does not support an alpha channel — set `GetCroppedCanvasOptions.FillColor` (for example `"#ffffff"`) when exporting JPEG so transparent areas do not render black.

### Module URL Resolution (`IsActiveBaseUri`) for IIS Virtual Subdirectories / Sub-Paths
By default (`IsActiveBaseUri = false`), Cropper.Blazor resolves `_content/Cropper.Blazor/cropperJsInterop.min.js` relative to the root origin (preserving v1 behavior). If your app is hosted under an IIS virtual directory or sub-path (for example `https://example.com/apps/editor/`), enable `IsActiveBaseUri` in `Program.cs`:

```csharp
using Cropper.Blazor.Extensions;
using Cropper.Blazor.ModuleOptions;

builder.Services.AddCropper(new CropperJsInteropOptions
{
    IsActiveBaseUri = true
});
```

---

## 4. Complete Options Migration (v1 → v2)

Matches the [official Cropper.js options migration table](https://fengyuanchen.github.io/cropperjs/migration.html):

| v1 Option | Cropper.js v2 Element & Property | Cropper.Blazor v2 Option / Component |
| :--- | :--- | :--- |
| `viewMode` | `<cropper-image>` (`minFit`, `maxInset`, `transform` event) & `<cropper-selection>` (`change` event) | Client-side boundary handler (see Section 5 & [`/examples/viewmodes`](https://cropperblazor.github.io/examples/viewmodes)) |
| `dragMode` | `<cropper-handle action="select\|move\|none">` | `Options.DragMode` / `HandleElementOptions.Action` (`CropperAction`) |
| `aspectRatio` | `<cropper-selection aspect-ratio>` | `Options.AspectRatio` / `SelectionElementOptions.AspectRatio` |
| `initialAspectRatio` | `<cropper-selection initial-aspect-ratio>` | `Options.InitialAspectRatio` / `SelectionElementOptions.InitialAspectRatio` |
| `data` | `<cropper-image>` `$setTransform` & `<cropper-selection>` `x, y, width, height` | `Options.SetDataOptions` / `SelectionElementOptions` (`X`, `Y`, `Width`, `Height`) |
| `preview` | `<cropper-viewer>` | `<CropperViewer CropperState="..." SelectionIndex="..." />` or standalone `<CropperViewer Selection="#id" />` |
| `modal` | `<cropper-shade>` | `Options.Modal` / `ShadeElementOptions` (`Hidden`, `ThemeColor`, `BorderRadius`) |
| `guides` | `<cropper-grid>` | `Options.Guides` / `GridElementOptions` (`Rows`, `Columns`, `Bordered`, `Covered`) |
| `center` | `<cropper-crosshair>` | `Options.Center` / `CrosshairElementOptions` (`Centered`, `ThemeColor`) |
| `highlight` | `<cropper-handle action="move" theme-color>` | `Options.Highlight` / `MoveHandleOptions` |
| `background` | `<cropper-canvas background>` | `Options.Background` / `CanvasElementOptions.Background` |
| `autoCrop` / `autoCropArea` | `<cropper-selection initial-coverage>` | `Options.AutoCrop` / `Options.AutoCropArea` / `SelectionElementOptions.InitialCoverage` |
| `movable` | `<cropper-image translatable>` | `Options.Movable` / `ImageElementOptions.Translatable` |
| `rotatable` | `<cropper-image rotatable>` | `Options.Rotatable` / `ImageElementOptions.Rotatable` |
| `scalable` | `<cropper-image scalable>` | `Options.Scalable` / `ImageElementOptions.Scalable` (plus new `ImageElementOptions.Skewable`) |
| `cropBoxMovable` / `cropBoxResizable` | `<cropper-selection movable resizable>` | `SelectionElementOptions.Movable` / `Resizable` |
| `wheelZoomRatio` | `<cropper-canvas scale-step>` | `Options.WheelZoomRatio` / `CanvasElementOptions.ScaleStep` |
| `responsive` | *(Removed in Cropper.js v2)* | **`Options.Responsive` & `<CropperCanvas Responsive>` (default `true`)** — Cropper.Blazor v2 attaches a leak-free `ResizeObserver` to `<cropper-canvas>` and `<cropper-viewer>` to proportionally rescale/recenter `<cropper-image>` and `<cropper-selection>` with fit-mode (`MinFit`)/aspect-ratio clamping and `requestAnimationFrame` coalescing (opt out with `Responsive = false`), disconnecting deterministically on `DestroyAsync()` / `DisposeAsync()` |
| `restore`, `minContainerWidth`, `minContainerHeight` | *(Removed — native CSS layout & Shadow DOM)* | **Removed** from `Options` — style the wrapper / `cropper-canvas` with standard CSS (`width`, `height`, `min-width`, `min-height`) |
| `checkCrossOrigin`, `checkOrientation`, `toggleDragModeOnDblclick` | *(Removed in Cropper.js v2)* | **Removed** from `Options` — set `CrossOrigin` on `<cropper-image>` / `InputAttributes`, rely on browser EXIF orientation, and wire double-click drag-mode toggles via Blazor/DOM events |
| *(New in v2)* Fit & Insets | `<cropper-image>` `initialFit` (replaces deprecated `initialCenterSize` from `cropperjs@2.2.0`), `minFit`, `maxFit`, `minInset`, `maxInset`, `zoomAroundCenter` | `ImageElementOptions` (`InitialFit` via `CropperImageFit` enum) |
| *(New in v2)* Selection Geometry | `<cropper-selection>` `borderRadius`, `dynamic` (`linked` is deprecated in `cropperjs@2.3.1`), `minInset`, `maxInset`, `resizeAroundCenter`, `zoomAroundCenter`, `multiple`, `precise` | `SelectionElementOptions` |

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

See the live interactive switcher in [`/examples/viewmodes`](https://cropperblazor.github.io/examples/viewmodes) and on the [`/demo`](https://cropperblazor.github.io/demo) Studio page.

---

## 6. Methods Migration, 1-Line Export Helpers & Non-Blocking Async Receivers

| v1 Method | Cropper.js v2 Element Method | Cropper.Blazor v2 Method |
| :--- | :--- | :--- |
| `getCroppedCanvas()` / `toDataURL()` | `selection.$toCanvas(options)` (async `Promise`) | **1-line DX:** `GetCroppedCanvasObjectUrlAsync`, `GetSelectionCanvasObjectUrlAsync`, `GetSelectionCanvasObjectUrlByIndexAsync`, `GetCanvasObjectUrlAsync`, `GetCroppedCanvasBytesAsync` — or **streaming/post-processing:** `GetCroppedCanvasDataInBackgroundAsync` (`ImageReceiver`) & `GetCroppedCanvasInBackgroundAsync` (`CroppedCanvasReceiver`) |
| `initCropper()` / `crop()` / `clear()` / `reset()` / `destroy()` | `createCropper(...)` / `selection.$clear()` / `$reset()` / `cropper.destroy()` | `await InitCropperAsync()` / `await CropAsync()` / `await ClearAsync()` / `await ResetAsync()` / `await DestroyAsync()` |
| `enable()` / `disable()` / `setDragMode(mode)` / `setAspectRatio(ratio)` | `<cropper-canvas disabled>` / `<cropper-handle>.action` / `<cropper-selection>.aspectRatio` | `await EnableAsync()` / `await DisableAsync()` / `await SetDragModeAsync(DragMode)` / `await SetAspectRatioAsync(decimal)` |
| `move(x, y)` / `moveTo(x, y)` | `image.$move(x, y)` / `image.$moveTo(x, y)` | `await MoveAsync(x, y)` / `await MoveToAsync(x, y)` |
| `rotate(deg)` / `rotateTo(deg)` | `image.$rotate(deg, x?, y?)` / `image.$setTransform(...)` | `await RotateAsync(deg, cancellationToken, x, y)` / `await RotateToAsync(deg)` |
| `scale(x, y)` / `scaleX(x)` / `scaleY(y)` / `zoom(ratio)` | `image.$scale(x, y)` / `image.$zoom(ratio, x?, y?)` | `await ScaleAsync(x, y)` / `await ScaleXAsync(x)` / `await ScaleYAsync(y)` / `await ZoomAsync(ratio, cancellationToken, x, y)` / `await ZoomToAsync(ratio, px, py)` |
| `replace(url, hasSameSize)` / `GetImageUsingStreamingAsync` | `image.$image.src = url` + `URL.createObjectURL` | **`@bind-Src`**, **`ReplaceAsync(url)`**, **`ReplaceFromInputElementAsync`** (1-line zero-copy), **`ReplaceFromInputElementInBackgroundAsync`**, or **`ReplaceInBackgroundAsync`** (`ImageReceiver`) — unused `hasSameSize` parameter removed |
| `noConflict()` / `setDefaults(options)` | *(Removed in Cropper.js v2)* | **Removed** — pass shared `Options` instances or defaults via DI/component parameters |

### 1-Line v2 Export Helpers (Recommended Default)

For most apps, use the 1-line async helpers directly on `CropperComponent` — zero manual receiver boilerplate:

```csharp
// Injected via @inject IUrlImageInterop UrlImageInterop

// 1. Zero-copy cropped preview Object URL (0 image bytes transferred over SignalR / WASM interop)
string? previousPreviewUrl = croppedPreviewUrl;
croppedPreviewUrl = await cropperComponent.GetCroppedCanvasObjectUrlAsync(options, type: "image/png", quality: 1f);
await UrlImageInterop.RevokeObjectUrlAsync(previousPreviewUrl);

// 2. Active selection, indexed multi-selection, or full canvas Object URL
string activeSelectionUrl = await cropperComponent.GetSelectionCanvasObjectUrlAsync(options);
string secondSelectionUrl = await cropperComponent.GetSelectionCanvasObjectUrlByIndexAsync(selectionIndex: 1, options);
string fullCanvasUrl = await cropperComponent.GetCanvasObjectUrlAsync(options);

// 3. Encoded image bytes directly as byte[] (ideal for small/medium API uploads)
byte[] pngBytes = await cropperComponent.GetCroppedCanvasBytesAsync(options, type: "image/png", quality: 1f);
```

### Streaming Large Payloads (`ImageReceiver.CopyToAsync` & `GetImageStreamAsync`)

For multi-megabyte or 100 MB+ exports (disk, blob storage, or incremental hashing with flat O(chunk) memory and bounded backpressure), consume `ImageReceiver` directly:

```csharp
using ImageReceiver imageReceiver = await cropperComponent.GetCroppedCanvasDataInBackgroundAsync(
    options,
    type: "image/png",
    quality: 1f,
    maximumReceiveChunkSize: null); // Auto 30 KB Base64 smart chunking (22,848 B raw/chunk) on Blazor Server

// Option A: Stream directly to any writable Stream (zero LOH buffering)
await using FileStream fileStream = File.Create(outputPath);
long totalBytes = await imageReceiver.CopyToAsync(fileStream);

// Option B: Process chunks incrementally as IAsyncEnumerable<byte[]>
await foreach (byte[] chunk in imageReceiver.GetImageStreamAsync())
{
    hasher.AppendData(chunk);
}
```

> **Blazor Server `.NET 6` vs `.NET 7+` scaling:** Default automatic 30 KB smart chunking (`22,848 B` raw/chunk) works out of the box across `.NET 6`–`.NET 11`. When raising `HubOptions.MaximumReceiveMessageSize` (e.g., `2 MB` or `4 MB`), `.NET 7+` scales smoothly with larger `maximumReceiveChunkSize` values (`512 * 1024` → `393,024 B`, `2 * 1024 * 1024` → `1,572,672 B`). On `.NET 6`, ASP.NET Core's `RemoteJSRuntime.ReceiveByteArray` enforces a hardcoded `32,768 B` incoming `byte[]` ceiling, so keep `maximumReceiveChunkSize <= 42 * 1024` (`32,064 B`).

### Pull-Based & Callback Canvas Post-Processing (`CroppedCanvasReceiver`)

When you need the live browser `HTMLCanvasElement` reference (`CroppedCanvas`) before encoding (for example, watermarking or custom JS post-processing), prefer the pull-based `await using CroppedCanvas` pattern:

```csharp
// Pull-based pattern (clean linear async/await with deterministic JS disposal)
using CroppedCanvasReceiver canvasReceiver = await cropperComponent.GetCroppedCanvasInBackgroundAsync(options);
await using CroppedCanvas croppedCanvas = await canvasReceiver.GetCroppedCanvasAsync();

string objectUrl = await cropperComponent.GetCanvasObjectUrlAsync(croppedCanvas, type: "image/png", quality: 1f);
```

Callback-based delivery with optional `onError` is also supported (`GetCroppedCanvasInBackgroundAsync`, `GetSelectionCanvasInBackgroundAsync`, `GetSelectionCanvasByIndexInBackgroundAsync`, `GetCanvasInBackgroundAsync`):

```csharp
await cropperComponent.GetCroppedCanvasInBackgroundAsync(
    options,
    async (croppedCanvas, ct) =>
    {
        await using (croppedCanvas)
        {
            croppedPreviewUrl = await cropperComponent.GetCanvasObjectUrlAsync(
                croppedCanvas,
                type: "image/png",
                quality: 1f,
                cancellationToken: ct);
            await InvokeAsync(StateHasChanged);
        }
    },
    onError: async ex =>
    {
        // Reset loading indicator or show toast on JS canvas error
        await InvokeAsync(StateHasChanged);
    });
```

### New v2 Transform, Selection, Canvas & Shade Commands

Cropper.Blazor v2 exposes the full Cropper.js v2 element command surface directly on `CropperComponent` (all returning `ValueTask` / `ValueTask<T>` with `CancellationToken`):

| Category | New v2 Commands | Purpose |
| :--- | :--- | :--- |
| **Image Transforms & Fit** | `RotateAsync(deg, ct, x, y)`, `ZoomAsync(ratio, ct, x, y)` | Relative rotation/zoom around an optional pivot point `(x, y)` |
| **Image Fit & Zoom Limits** | `CenterAsync(string? size = null)` / `CenterAsync(CropperImageFit)`, `SetZoomLimitsAsync(minRatio, maxRatio)` | Center image without resizing (when `size` is omitted) or fit (`Contain` / `Cover`), and enforce zoom ratio bounds |
| **Affine Matrix & Skew** | `SkewAsync(x, y?)`, `TranslateAsync(x, y?)`, `TransformAsync(a, b, c, d, e, f)`, `SetTransformAsync(decimal[])`, `GetTransformAsync()`, `ResetTransformAsync()` | Direct 2D affine matrix manipulation (`[a, b, c, d, e, f]`) |
| **Selection Geometry** | `MoveSelectionAsync(x, y?)`, `MoveSelectionToAsync(x, y)`, `ResizeSelectionAsync(action, offsetX?, offsetY?, aspectRatio?)`, `ZoomSelectionAsync(scale, x?, y?)`, `ZoomSelectionByIndexAsync(index, scale, x?, y?)`, `ChangeSelectionAsync(x, y, w, h, aspectRatio?)`, `ChangeSelectionByIndexAsync(index, x, y, w?, h?, aspectRatio?)`, `SetSelectionAspectRatioByIndexAsync(index, aspectRatio)`, `SetSelectionZoomableByIndexAsync(index, zoomable)`, `CenterSelectionAsync()`, `ResetSelectionAsync()`, `ClearSelectionAsync()`, `RenderSelectionAsync()` | Programmatic control over the active or indexed `<cropper-selection>` |
| **Canvas & Shade** | `SetActionAsync(CropperAction)`, `ChangeShadeAsync(x, y, width?, height?)`, `ResetShadeAsync()`, `RenderShadeAsync()`, `GetCanvasInBackgroundAsync(...)`, `GetCanvasObjectUrlAsync(...)` | Switch canvas action, control `<cropper-shade>` geometry, and export the full `<cropper-canvas>` |

---

## 7. Zero-Copy & Chunked File Import / Replace (`@bind-Src`, 1-Liners & `ImageReceiver`)

Blocking `GetImageUsingStreamingAsync` and obsolete forwarding helpers on `CropperComponent` / `ICropperJsInterop` have been removed. v2 gives you three clean tiers:

1. **Two-way `@bind-Src`**: Bind `<CropperComponent @bind-Src="src" ... />`. Updating `src` automatically invokes `ReplaceAsync(src)` inside `OnParametersSetAsync`, and calling any `Replace*` method automatically notifies `SrcChanged`.
2. **1-line zero-copy `<InputFile>` helpers**: `UrlImageInterop.GetImageObjectUrlFromInputElementAsync(inputFile.Element!.Value)` and `CropperComponent.ReplaceFromInputElementAsync(inputFile.Element!.Value, revokePreviousBlobUrl: true)` create `URL.createObjectURL(input.files[fileIndex])` directly in JS — **0 bytes copied** across WASM, Blazor Server, or Hybrid.
3. **Background `ImageReceiver` streaming**: `GetImageUsingStreamingInBackgroundAsync` / `ReplaceInBackgroundAsync` stream any `IBrowserFile` or `.NET Stream` via `DotNetStreamReference` + JS `ReadableStream` without buffering a contiguous `ArrayBuffer`.

```razor
<InputFile @ref="inputFile" OnChange="OnFileSelectedAsync" accept="image/*" />
<div class="cropper-container">
    <CropperComponent @ref="cropperComponent" @bind-Src="src" Options="options" />
</div>

<style>
    .cropper-container cropper-canvas {
        height: 400px;
    }
</style>
```

```csharp
// Injected via @inject IUrlImageInterop UrlImageInterop

private InputFile? inputFile;
private CropperComponent? cropperComponent;
private string src = "images/sample.jpg";

// 1. 1-line zero-copy replace directly on the active cropper (0 bytes copied; auto-updates @bind-Src)
private async Task OnFileSelectedAsync(InputFileChangeEventArgs e)
{
    if (cropperComponent is not null && inputFile?.Element is { } element)
    {
        src = await cropperComponent.ReplaceFromInputElementAsync(
            element,
            revokePreviousBlobUrl: true);
    }
}

// 2. 1-line zero-copy Object URL before/outside CropperComponent (triggers @bind-Src ReplaceAsync)
private async Task ImportViaUrlInteropAsync()
{
    if (inputFile?.Element is { } element)
    {
        string previousUrl = src;
        src = await UrlImageInterop.GetImageObjectUrlFromInputElementAsync(element);
        await UrlImageInterop.RevokeObjectUrlAsync(previousUrl); // Zero-interop no-op for non-blob URLs
    }
}

// 3. Chunked background replacement from any .NET Stream or IBrowserFile (ImageReceiver)
private async Task ReplaceFromBrowserFileAsync(IBrowserFile browserFile)
{
    using ImageReceiver streamReceiver = await cropperComponent!.ReplaceInBackgroundAsync(
        browserFile,
        maxAllowedSize: browserFile.Size,
        revokePreviousBlobUrl: true);

    src = await streamReceiver.GetObjectUrlAsync();
}
```

---

## 8. Events Migration, Standalone Element Callbacks & Multi-Instance Isolation (`CorrelationId`)

### `<CropperComponent>` Event Callbacks

| v1 Event | Cropper.js v2 Element & DOM Event | Cropper.Blazor Callback |
| :--- | :--- | :--- |
| `ready` | `<cropper-image>` `$ready()` / initialization | `OnReadyEvent` (`JSEventData<CropReadyEvent>`) |
| `cropstart` | `<cropper-canvas>` `actionstart` | `OnCropStartEvent` (`JSEventData<CropStartEvent>`) |
| `cropmove` | `<cropper-canvas>` `actionmove` | `OnCropMoveEvent` (`JSEventData<CropMoveEvent>`) |
| `cropend` | `<cropper-canvas>` `actionend` | `OnCropEndEvent` (`JSEventData<CropEndEvent>`) |
| `crop` | `<cropper-canvas>` `action` / `<cropper-selection>` `change` | `OnCropEvent` (`[JSInvokable] CropperIsCropped`, `JSEventData<CropEvent>`) |
| `zoom` | `<cropper-canvas>` `action` (`scale`) / `<cropper-image>` `transform` | `OnZoomEvent` (`JSEventData<ZoomEvent>`) |

> **Runtime Performance (Active-Event Gating & `requestAnimationFrame` Coalescing):** `<CropperComponent>` inspects which of the 6 callbacks (`OnReadyEvent`, `OnCropStartEvent`, `OnCropMoveEvent`, `OnCropEndEvent`, `OnCropEvent` / `CropperIsCropped`, `OnZoomEvent`) are actually subscribed and gates JS→.NET dispatch via `CropperActiveEvents`, avoiding up to 120 wasted interop round-trips/sec during drags while keeping all DOM behavior listeners active. High-frequency drag/change/transform events (`OnCropMoveEvent`, `OnCropEvent` / `CropperIsCropped`, and standalone `OnActionMove`, `OnAction`, `OnChange`, `OnTransform`) are coalesced to display refresh rate via `requestAnimationFrame` (with payload signature deduplication on `OnCropEvent` / `CropperIsCropped` and automatic `cancelAnimationFrame` on unsubscribe/disposal). See [Architecture](architecture.md) for diagrams.

### Standalone Element `EventCallback`s

When composing standalone custom element wrappers directly (Approach 2 in Section 9), attach typed Blazor callbacks directly to each element — listeners are registered lazily only when a callback has a delegate:

| Standalone Component | EventCallback Parameters | Payload Type |
| :--- | :--- | :--- |
| `<CropperCanvas>` | `OnActionStart`, `OnActionMove`, `OnAction`, `OnActionEnd` | `JSEventData<CropperCanvasActionEvent>` |
| `<CropperImage>` | `OnTransform` | `JSEventData<CropperImageTransformEvent>` |
| `<CropperSelection>` | `OnChange` | `JSEventData<CropperSelectionChangeEvent>` |

### Multi-Instance Isolation (`Options.CorrelationId`)

When rendering multiple `<CropperComponent>` instances on the same page, assign distinct `CorrelationId` values in `Options` so `JSEventData<T>` callbacks remain cleanly isolated:

```razor
<div class="cropper-container">
    <CropperComponent Src="images/front.jpg" Options="frontOptions" OnCropEvent="OnCropChanged" />
    <CropperComponent Src="images/back.jpg" Options="backOptions" OnCropEvent="OnCropChanged" />
</div>

<style>
    .cropper-container cropper-canvas {
        height: 400px;
    }
</style>

@code {
    private readonly Options frontOptions = new() { CorrelationId = "front-cropper" };
    private readonly Options backOptions = new() { CorrelationId = "back-cropper" };

    private void OnCropChanged(JSEventData<CropEvent> evt)
    {
        if (evt.CorrelationId == "front-cropper")
        {
            // Handle front cropper update
        }
    }
}
```

---

## 9. Two Composition Approaches, Multi-Selection & Live Previews (`<CropperViewer>`)

Cropper.Blazor v2 supports **two distinct composition models** — choose the one that fits your scenario:

### Approach 1: `<CropperComponent>` + Declarative `<Cropper*Element>` Children (or `Options.Template`)

Use `<CropperComponent>` when you want managed initialization, v1-compatible commands (`RotateAsync`, `ZoomAsync`, `GetCroppedCanvasObjectUrlAsync`), `Options` / `Options.Template`, and zero-markup declarative child configuration components (`<CropperCanvasElement>`, `<CropperImageElement>`, `<CropperSelectionElement>`, `<CropperShadeElement>`, `<CropperHandleElement>`, `<CropperResizeHandleElement>`, `<CropperGridElement>`, `<CropperCrosshairElement>`):

```razor
<div class="cropper-container">
    <CropperComponent @ref="cropperComponent" Src="images/sample.jpg" Options="options" CropperState="cropperState">
        <CropperCanvasElement Background="true" ScaleStep="0.1m" />
        <CropperImageElement Rotatable="true" Scalable="true" Translatable="true" InitialFit="CropperImageFit.Contain" />
        <CropperShadeElement ThemeColor="rgba(0, 0, 0, 0.55)" />
        <CropperSelectionElement InitialCoverage="0.6m" Movable="true" Resizable="true" Outlined="true">
            <CropperGridElement Rows="3" Columns="3" Bordered="true" Covered="true" />
            <CropperCrosshairElement Centered="true" />
        </CropperSelectionElement>
    </CropperComponent>
</div>

<style>
    .cropper-container cropper-canvas {
        height: 400px;
    }
</style>
```

> You can also supply a raw Cropper.js v2 HTML template string via `Options.Template` when migrating custom JS templates directly.

### Approach 2: Standalone Custom Element Wrappers (`<CropperCanvas>`, `<CropperImage>`, `<CropperSelection>`, …)

Use the standalone custom element components (`<CropperCanvas>`, `<CropperImage>`, `<CropperSelection>`, `<CropperShade>`, `<CropperHandle>`, `<CropperGrid>`, `<CropperCrosshair>`, `<CropperViewer>`) when you want direct 1:1 control over the Cropper.js v2 custom-element DOM tree, `@ref` element methods, and element-level `EventCallback`s:

```razor
<CropperCanvas Background="true" Responsive="true" OnAction="OnCanvasAction" style="height: 420px;">
    <CropperImage Src="images/sample.jpg" Alt="Sample" Rotatable="true" Scalable="true" Translatable="true" OnTransform="OnImageTransform" />
    <CropperShade />
    <CropperHandle Action="CropperAction.Select" Plain="true" />
    <CropperSelection id="standalone-selection" InitialCoverage="0.5m" Movable="true" Resizable="true" Outlined="true" OnChange="OnSelectionChange">
        <CropperGrid Rows="3" Columns="3" Bordered="true" Covered="true" />
        <CropperCrosshair Centered="true" />
        <CropperHandle Action="CropperAction.Move" Plain="true" />
        <CropperHandle Action="CropperAction.ResizeNorthEast" />
        <CropperHandle Action="CropperAction.ResizeNorthWest" />
        <CropperHandle Action="CropperAction.ResizeSouthEast" />
        <CropperHandle Action="CropperAction.ResizeSouthWest" />
    </CropperSelection>
</CropperCanvas>

<CropperViewer Selection="#standalone-selection" Class="preview-box" />
```

### Multi-Selection CRUD

Enable multiple independent crop regions via `SelectionElementOptions.Multiple = true` (or `Options.SelectionsOptions` with `Options.SelectionMaximumCount`), then manage and export selections by zero-based index:

```csharp
Options options = new()
{
    SelectionMaximumCount = 4,
    SelectionsOptions =
    [
        new SelectionElementOptions { X = 20, Y = 20, Width = 180, Height = 180, Multiple = true, Movable = true, Resizable = true },
        new SelectionElementOptions { X = 240, Y = 40, Width = 160, Height = 160, Multiple = true, Movable = true, Resizable = true }
    ]
};

await cropperComponent.CreateSelectionAsync(x: 60, y: 220, width: 140, height: 140);
await cropperComponent.ChangeSelectionByIndexAsync(selectionIndex: 1, x: 260, y: 50, width: 180, height: 180);
await cropperComponent.SetSelectionShapeAsync("circle");
await cropperComponent.SetSelectionShapeByIndexAsync(selectionIndex: 1, shape: "pentagon");
int count = await cropperComponent.GetSelectionCountAsync();
IReadOnlyList<CropperSelectionData> allSelections = await cropperComponent.GetSelectionsDataAsync();
string regionUrl = await cropperComponent.GetSelectionCanvasObjectUrlByIndexAsync(selectionIndex: 0);
await cropperComponent.RemoveSelectionByIndexAsync(selectionIndex: 2);
```

### Live Previews with `<CropperViewer>`

Replace v1 `.preview` selectors with `<CropperViewer>` — either synchronized via `CropperState` (active or indexed selection) or bound standalone to a CSS selector:

```razor
<!-- Approach 1: Synchronized via CropperState (active selection & indexed multi-selection) -->
<div class="cropper-container">
    <CropperComponent @ref="cropperComponent" Src="images/sample.jpg" Options="options" CropperState="cropperState" />
</div>
<CropperViewer CropperState="cropperState" Class="preview-box" />
<CropperViewer CropperState="cropperState" SelectionIndex="0" Class="preview-box" />

<!-- Approach 2: Standalone binding to any <CropperSelection id="..."> -->
<CropperViewer Selection="#standalone-selection" Class="preview-box" />

<style>
    .cropper-container cropper-canvas {
        height: 400px;
    }

    .preview-box {
        width: 240px;
        height: 135px;
        overflow: hidden;
    }
</style>
```

---

## 10. Target Frameworks, Platform Examples, Demo Studio & Interactive Docs

### Supported Target Frameworks (`.NET 6` – `.NET 11`)
Cropper.Blazor v2 multi-targets **`.NET 6.0`, `.NET 7.0`, `.NET 8.0`, `.NET 9.0`, `.NET 10.0`, and `.NET 11.0`** across Blazor Web App (Interactive Server / WASM / Auto), Blazor WebAssembly, Blazor Server, ASP.NET Core MVC + Blazor Server Hybrid, and .NET MAUI / WPF / WinForms BlazorWebView.

### Platform Example Projects (`examples/`)
- **`Cropper.Blazor.Server`** — Blazor Server sample demonstrating automatic 30 KB SignalR smart chunking, zero-copy `<InputFile>` imports, and large payload streaming.
- **`Cropper.Blazor.MAUI`** — .NET MAUI Blazor Hybrid sample (Android, iOS, macOS Catalyst, Windows).
- **`Cropper.Blazor.WPF.Net6`** — WPF `BlazorWebView` desktop sample.
- **`Cropper.Blazor.WebView.Net6`** — Shared Razor class library (`Microsoft.NET.Sdk.Razor`) referenced by the WPF `BlazorWebView` sample (`Cropper.Blazor.WPF.Net6`).
- **`Cropper.MVC.With.Blazor.Server.Net7`** — ASP.NET Core MVC hosting Blazor Server components.

### Demo Studio & Interactive Documentation Pages
- [**Demo Studio (`/demo`)**](https://cropperblazor.github.io/demo) — Full interactive playground with live ViewMode switcher, aspect ratios, transforms, shapes, multi-selection, live `<CropperViewer>`, and zero-copy export.
- [**Elements Composition (`/examples/elements`)**](https://cropperblazor.github.io/examples/elements) — Declarative `<Cropper*Element>` children vs. standalone custom element wrappers.
- [**Multi-Selection (`/examples/multiselection`)**](https://cropperblazor.github.io/examples/multiselection) — Creating, styling, indexing, and exporting multiple crop selections.
- [**Transforms (`/examples/transforms`)**](https://cropperblazor.github.io/examples/transforms) — Pivot rotate/zoom, skew, translate, and 2D affine matrix controls.
- [**Events (`/examples/events`)**](https://cropperblazor.github.io/examples/events) — `<CropperComponent>` events, standalone element callbacks, and multi-instance `CorrelationId`.
- [**ViewModes (`/examples/viewmodes`)**](https://cropperblazor.github.io/examples/viewmodes) — Interactive v1 VM0–VM3 boundary constraint recipes in v2.
- [**Cropping (`/examples/cropping`)**](https://cropperblazor.github.io/examples/cropping) — 1-line Object URL/bytes exports, `ImageReceiver`, `CroppedCanvasReceiver`, and transparency handling.
- [**Preview (`/examples/preview`)**](https://cropperblazor.github.io/examples/preview) — Real-time `<CropperViewer>` previews.
- [**Replacing (`/examples/replacing`)**](https://cropperblazor.github.io/examples/replacing) — `@bind-Src`, zero-copy `<InputFile>` replacement, and chunked streaming.

For deeper coverage of async receivers, active-event gating, rAF coalescing, and deterministic teardown, see [`docs/async-canvas-receivers.md`](./async-canvas-receivers.md) and [`docs/architecture.md`](./architecture.md).
