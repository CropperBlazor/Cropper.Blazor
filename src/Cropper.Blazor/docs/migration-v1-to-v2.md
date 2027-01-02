# Cropper.Blazor v1 to v2 Migration Guide

This guide helps you upgrade an existing **Cropper.Blazor v1** application (wrapping Cropper.js 1.x) to **Cropper.Blazor v2** (wrapping [Cropper.js v2](https://github.com/fengyuanchen/cropperjs) custom elements).

It aligns directly with the [official Cropper.js v1-to-v2 Migration Guide](https://fengyuanchen.github.io/cropperjs/migration.html) and covers all Blazor-specific APIs, behavioral breaking changes, 1-line DX helpers, non-blocking async receivers, zero-copy file inputs, ViewMode replacements, and both v2 composition models.

---

## Quick Upgrade Checklist (5-Minute Step-by-Step)

1. **Remove `cropper.min.css` & update custom selection CSS**: Delete `<link href="_content/Cropper.Blazor/cropper.min.css" rel="stylesheet" />` (keep `cropper.min.js`) and replace `.cropper-crop-box .cropper-face` selectors with `cropper-selection`, `Options.SelectionBorderRadius`, or `Options.ShadeBorderRadius`.
2. **Add an explicit height on `cropper-canvas`**: Cropper.js v2 defaults `<cropper-canvas>` to `100px` height unless styled explicitly (`cropper-canvas { display: block; height: 400px; width: 100%; }`; use `::deep cropper-canvas` inside scoped `.razor.css` files).
3. **Update `void` commands to `await *Async()` & switch to `IAsyncDisposable`**: Every command on `CropperComponent` now returns `ValueTask` with an `*Async` suffix. In Razor `@onclick` lambdas, wrap `ValueTask` calls as `async () => await cropper.ResetAsync()` (Blazor `EventCallback` accepts `Action` or `Func<Task>`, not `Func<ValueTask>`), and implement `IAsyncDisposable` instead of `IDisposable`.
4. **Replace removed `GetCroppedCanvasDataURLAsync` / `GetCroppedCanvasAsync`**: Use the 1-line non-blocking helpers `GetCroppedCanvasObjectUrlAsync` or `GetCroppedCanvasBytesAsync` (or `GetCanvasBytesAsync` / `GetCanvasObjectUrlAsync` on standalone `<CropperCanvas>` / `<CropperSelection>`), and always revoke created `blob:` URLs via `UrlImageInterop.RevokeObjectUrlAsync(...)` on replacement and inside `IAsyncDisposable.DisposeAsync()`.
5. **Audit the 7 behavioral breaking changes**:
   - `Options.Zoomable` (selection zoom, default `false`) vs `Options.Scalable` (image zoom, default `true`);
   - Multiplicative `ScaleXAsync(-1m)` / `ScaleYAsync(-1m)` flip toggles (`1m` is a no-op);
   - `Options.AutoCropArea` default changed from `0.8` to `0.5`;
   - Legacy `viewMode` replaced by zero-JS native Cropper.js v2 `ImageInitialFit` / `ImageMinFit` / `ImageMaxInset` / `SelectionMinInset` / `RestrictSelectionToImage` options (or standalone `<CropperImage>` / `<CropperSelection>` elements);
   - `MinCropBoxWidth`/`MinCropBoxHeight` & async `OnCropEvent` clamping replaced by synchronous client-side `SelectionLimits` (`SetSelectionLimitsAsync` / `SetSelectionLimitsByIndexAsync`);
   - `Options` precedence (`*Options` > flat v2 shortcuts > v1), `HandleAction = null` default, and `Options.Template` bypass;
   - Built-in circular & polygon export via `GetCroppedCanvasOptions.Rounded = true` / `GetCroppedCanvasOptions.Polygon` (`CropperShapePresets`) and `Options.CircularAvatar()` / `Options.SquareAvatar()`.
6. **Enable `IsActiveBaseUri = true` for subpath hosting**: When hosting under an IIS virtual directory or non-root base path, configure `builder.Services.AddCropper(new CropperJsInteropOptions { IsActiveBaseUri = true });`.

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
| **CSS Stylesheet & Canvas Height** | Required `<link href="_content/Cropper.Blazor/cropper.min.css" rel="stylesheet" />` | **Removed** — Cropper.js v2 encapsulates core styles inside Shadow DOM. Remove `cropper.min.css` and set an explicit CSS `height` on `cropper-canvas` (using `::deep cropper-canvas` in scoped `.razor.css`). |
| **Custom Shape CSS & Built-In Circular/Polygon Export** | `.cropper-crop-box .cropper-face { border-radius: 50%; }` + custom JS canvas clipping | Use `Options.CircularAvatar()`, `Options.SquareAvatar()`, `SelectionBorderRadius` / `ShadeBorderRadius`, or `cropper-selection` CSS, plus built-in `GetCroppedCanvasOptions.Rounded = true` or `GetCroppedCanvasOptions.Polygon` (`CropperShapePresets`) for circular/polygon export without custom JS. |
| **Transparency, Checkerboard Background & `FillColor`** | `.cropper-bg` / `.cropper-modal` CSS classes | **Removed** — Shadow DOM `<cropper-canvas background>` renders the checkerboard and `<cropper-shade>` renders the modal overlay. Exported PNG/WebP outputs preserve alpha transparency (display over a checkerboard container such as `background: repeating-conic-gradient(#80808033 0% 25%, transparent 0% 50%) 50% / 16px 16px`), while `image/jpeg` does not support alpha and requires `GetCroppedCanvasOptions.FillColor` (e.g., `"#ffffff"`) to avoid black backgrounds. |
| **Cropped Image Resolution & Bounds (`GetCroppedCanvasOptions`)** | Exported natural source pixels & enforced `MinWidth`/`MaxWidth`/`MinHeight`/`MaxHeight` internally | Raw Cropper.js v2 `$toCanvas()` defaults to CSS display pixels and removed `min*`/`max*` options. **Cropper.Blazor v2 preserves exact v1.5.x parity automatically** via `resolveCanvasDimensions` (`selection / effectiveScale` + `cover` min / `contain` max clamping) across all zero-copy and chunked background export APIs. |
| **Blocking `toDataURL` Exports** | `GetCroppedCanvasDataURLAsync(...)` / `canvas.toDataURL(...)` | **Removed** — Lead with 1-line DX helpers (`GetCroppedCanvasObjectUrlAsync`, `GetSelectionCanvasObjectUrlAsync`, `GetSelectionCanvasObjectUrlByIndexAsync`, `GetCanvasObjectUrlAsync` [1-hop full canvas], `GetCroppedCanvasBytesAsync`, plus `CropperCanvas`/`CropperSelection` `GetCanvasBytesAsync` & `GetCanvasDataInBackgroundAsync`), or drop down to `ImageReceiver` (`GetCroppedCanvasObjectUrlInBackgroundAsync`, `GetSelectionCanvasObjectUrlInBackgroundAsync`, `GetSelectionCanvasObjectUrlByIndexInBackgroundAsync`, `GetCanvasObjectUrlInBackgroundAsync(CroppedCanvas)` [2-hop], `GetCroppedCanvasDataInBackgroundAsync`, `GetCanvasDataInBackgroundAsync(CroppedCanvas)` with `GetBytesAsync()` / `CopyToAsync(Stream)` / `GetImageStreamAsync()`). |
| **Synchronous Canvas References** | `GetCroppedCanvasAsync(...)` & `GetSelectionCanvasReferenceByIndexAsync(...)` | **Removed** — Use pull-based (`await using CroppedCanvas`) or callback-based (with optional `onError`) `CroppedCanvasReceiver` via `GetCroppedCanvasInBackgroundAsync`, `GetSelectionCanvasInBackgroundAsync`, `GetSelectionCanvasByIndexInBackgroundAsync`, and `GetCanvasInBackgroundAsync`. |
| **URL / File Import & Replace** | Blocking `GetImageUsingStreamingAsync(...)`, forwarding shims, & unused `hasSameSize` parameter on `Replace*` | **Removed** — Bind `<CropperComponent @bind-Src="src" />` (`SrcChanged` + automatic `OnParametersSetAsync` `ReplaceAsync`), call 1-line helpers (`UrlImageInterop.GetImageObjectUrlFromInputElementAsync`, `UrlImageInterop.GetImageObjectUrlUsingStreamingAsync`, `CropperComponent.ReplaceFromInputElementAsync`, `CropperComponent.ReplaceFromFileAsync`, `CropperComponent.ReplaceFromStreamAsync`), or stream via `ImageReceiver` (`ReplaceFromInputElementInBackgroundAsync`, `ReplaceInBackgroundAsync`, `GetImageFromInputElementInBackgroundAsync`, `GetImageUsingStreamingInBackgroundAsync`, `ReadInputFileInChunksInBackgroundAsync`). `revokePreviousBlobUrl` defaults to `false` for v1 consistency. |
| **Behavioral Option & Transform Changes** | `Zoomable` zoomed image (`true`); `ScaleX`/`ScaleY` set absolute scale; `AutoCropArea` defaulted to `0.8`; `OnCropEvent` async clamping | **`Zoomable` defaults to `false` (selection zoom; required for `ZoomSelectionAsync`) while `Scalable` defaults to `true` (image zoom)**; `ScaleXAsync`/`ScaleYAsync`/`ScaleAsync` are **multiplicative** (`-1m` toggles flip, `1m` is a no-op); **`AutoCropArea` defaults to `0.5`**; synchronous zero-blink **`SelectionLimits`** replaces async `OnCropEvent` clamping; `Options` follow `*Options` > flat shortcuts > v1 precedence (`HandleAction = null` default; `Options.Template` bypasses element options). |
| **Async-Only Commands, `@onclick` & Disposal** | Fire-and-forget `void` methods (`Rotate`, `Zoom`, `Reset`, `Destroy`, etc.) & sync `IDisposable` | **All commands return `ValueTask` with `*Async` suffix** and `CancellationToken` (`async () => await cropper.ResetAsync()` in Razor `@onclick` lambdas). `CropperComponent` implements **`IAsyncDisposable` only** and deterministically destroys the JS instance on `IsErrorLoadImage = true` transition and `DisposeAsync()`. |
| **Responsive Refitting (`Options.Responsive` & `<CropperCanvas Responsive>`)** | Built-in `responsive` option (default `true`) using `window.resize` | **Preserved via `ResizeObserver` (`Options.Responsive` & standalone `<CropperCanvas Responsive>`, default `true`)** — Cropper.Blazor v2 attaches a leak-free `ResizeObserver` to `<cropper-canvas>` and `<cropper-viewer>` that proportionally rescales and recenters `<cropper-image>` and `<cropper-selection>` with fit-mode (`MinFit`)/aspect-ratio clamping and `requestAnimationFrame` coalescing (opt out with `Responsive = false`), disconnecting deterministically on `DestroyAsync()` / `DisposeAsync()`. |
| **Removed Dead v1 Options & Global Helpers** | `Restore`, `CheckCrossOrigin`, `CheckOrientation`, `ToggleDragModeOnDblclick`, `MinContainerWidth`, `MinContainerHeight`, `NoConflictAsync()`, `SetDefaultsAsync(...)` | **Removed** — Use CSS sizing (`height` on `cropper-canvas`), browser-native EXIF orientation, DOM/Blazor events, and explicit `Options` instances. |
| **Blazor Server SignalR & Teardown** | Manual chunk sizing & unguarded `DisposeAsync` | **Auto 30 KB Base64 Smart Chunking** (`22,848 B` raw/chunk + 256 B envelope reserve) protects default 32 KB SignalR hubs automatically (on `.NET 6` keep `maximumReceiveChunkSize <= 42 * 1024` due to `RemoteJSRuntime`'s 32 KB `byte[]` cap; `.NET 7+` scales with `HubOptions.MaximumReceiveMessageSize`: e.g. `512 KB → 393,024 B`, `2 MB → 1,572,672 B`). Stream 100 MB+ payloads with flat RAM via `ImageReceiver.CopyToAsync(Stream)` / `GetImageStreamAsync()`. `CropperComponent.DisposeAsync()` safely handles `JSDisconnectedException` / `TaskCanceledException`. |
| **ViewMode (`viewMode` 0–3)** | Built-in `Options.ViewMode` | Removed in Cropper.js v2 — use **zero-JS declarative fit/inset options** (`ImageInitialFit`, `ImageMinFit`, `ImageMaxInset`, `SelectionMinInset`, `SelectionDynamic`, `RestrictSelectionToImage`) or standalone `<CropperImage>` / `<CropperSelection>` elements. |
| **Live Previews & Multi-Selection** | CSS `.preview` selector + single crop box only | `<CropperViewer>` bound via `CropperState` (active or indexed via `SelectionIndex`) or standalone `Selection="#id"`, plus native multi-selection (`Options.MultiSelection(...)`, `SelectionMaximumCount`, `SelectionsOptions`, `CreateSelectionAsync`, `ChangeSelectionByIndexAsync`, `RemoveSelectionByIndexAsync`, `SetSelectionShapeAsync`, `SetSelectionShapeByIndexAsync`, `GetSelectionCountAsync`, `GetSelectionsDataAsync`, `GetSelectionCanvasObjectUrlByIndexAsync`, `GetSelectionCanvasByIndexInBackgroundAsync`). |
| **Two Primary Composition Models** | Single `<CropperComponent>` with flat options | **Model 1:** Managed `<CropperComponent>` with strongly-typed `Options` (all 9 element option classes, `Options.CircularAvatar()`, `Options.MultiSelection(...)`, or raw `Options.Template`). **Model 2:** Standalone custom element wrappers (`<CropperCanvas>`, `<CropperImage>`, `<CropperShade>`, `<CropperSelection DefaultHandles="true">`, `<CropperHandle>`, `<CropperGrid>`, `<CropperCrosshair>`, `<CropperViewer>`). |
| **Automatic Active-Event Gating & rAF Coalescing** | Unthrottled JS→.NET callbacks even when handlers weren't subscribed | **Automatic active-event subscription gating** (backed by internal `CropperActiveEvents`) skips JS→.NET round-trips for unsubscribed `<CropperComponent>` callbacks while keeping all DOM behavior listeners active; **`requestAnimationFrame` coalescing** throttles high-frequency drag/change/transform/resize events (with payload signature deduplication on `OnCropEvent` and `cancelAnimationFrame` on unsubscribe/disposal). See [Architecture](architecture.md). |
| **Module URL Resolution (`IsActiveBaseUri`)** | Platform-dependent path concatenation | Cross-OS RFC 3986 `Uri` resolution preserving the v1 root-origin default (`IsActiveBaseUri = false`), with opt-in `IsActiveBaseUri = true` on `CropperJsInteropOptions` for multi-level IIS / subpath deployments. |

---

## 3. Remove `cropper.min.css`, Explicit `cropper-canvas` Height, Selection CSS & Transparency

### HTML (`index.html` / `_Host.cshtml` / `App.razor`)
Remove the legacy v1 stylesheet link (keep `cropper.min.js`):

```html
<!-- REMOVE in v2 (Cropper.js v2 uses Shadow DOM built-in styles) -->
<!-- <link href="_content/Cropper.Blazor/cropper.min.css" rel="stylesheet" /> -->

<!-- KEEP in v2 -->
<script src="_content/Cropper.Blazor/cropper.min.js"></script>
```

### Explicit `<cropper-canvas>` Height & Custom Selection Shapes
**Before (v1):**
```css
.img-container.cropper-face-circle .cropper-crop-box .cropper-face {
    border-radius: 50%;
}
```

**After (v2):**
```css
/* 1. Give <cropper-canvas> an explicit height (defaults to 100px in Cropper.js v2).
      Inside a scoped .razor.css file, prefix with ::deep (e.g. ::deep cropper-canvas). */
.img-container cropper-canvas {
    display: block;
    height: 400px;
    width: 100%;
}

/* 2. Replace v1 .cropper-crop-box .cropper-face with cropper-selection (or SelectionBorderRadius) */
.img-container.cropper-face-circle cropper-selection {
    border-radius: 50%;
}

.img-container.cropper-face-pentagon cropper-selection {
    clip-path: polygon(50% 0%, 100% 38%, 82% 100%, 18% 100%, 0% 38%);
}

/* 3. Self-contained checkerboard backdrop for transparent PNG/WebP previews */
.transparency-checkerboard {
    background: repeating-conic-gradient(#80808033 0% 25%, transparent 0% 50%) 50% / 16px 16px;
}
```

### Transparency, Checkerboard Background & `FillColor`
- The v1 `.cropper-bg` and `.cropper-modal` CSS classes were removed in v2. Shadow DOM `<cropper-canvas background>` renders the checkerboard backdrop and `<cropper-shade>` renders the modal overlay automatically.
- Cropped `image/png` and `image/webp` outputs preserve alpha transparency — wrap exported previews in `.transparency-checkerboard` so transparent pixels stay visible in both light and dark themes.
- `image/jpeg` does not support an alpha channel — set `GetCroppedCanvasOptions.FillColor` (for example `"#ffffff"`) when exporting JPEG so transparent regions do not render black.

---

## 4. Complete Options Migration, Precedence Rules & Behavioral Gotchas

Matches the [official Cropper.js options migration table](https://fengyuanchen.github.io/cropperjs/migration.html):

| v1 Option | Cropper.js v2 Element & Property | Cropper.Blazor v2 Option / Component |
| :--- | :--- | :--- |
| `viewMode` | `<cropper-image>` (`initialFit`, `minFit`, `maxInset`) & `<cropper-selection>` (`minInset`, `dynamic`) | Zero-JS `ImageInitialFit`/`ImageMinFit`/`ImageMaxInset`/`SelectionMinInset`/`SelectionDynamic`/`RestrictSelectionToImage` or standalone elements (see Section 5 & [`/examples/viewmodes`](https://cropperblazor.github.io/examples/viewmodes)) |
| `dragMode` | `<cropper-handle action="select\|move\|none">` | `Options.DragMode` / `Options.HandleAction` (defaults to `null` so `DragMode` is not shadowed) / `HandleElementOptions.Action` (`CropperAction`) |
| `aspectRatio` | `<cropper-selection aspect-ratio>` | `Options.AspectRatio` / `SelectionElementOptions.AspectRatio` |
| `initialAspectRatio` | `<cropper-selection initial-aspect-ratio>` | `Options.InitialAspectRatio` / `SelectionElementOptions.InitialAspectRatio` |
| `data` | `<cropper-image>` `$setTransform` & `<cropper-selection>` `x, y, width, height` | `Options.SetDataOptions` / `SelectionElementOptions` (`X`, `Y`, `Width`, `Height`) |
| `preview` | `<cropper-viewer>` | `<CropperViewer CropperState="..." SelectionIndex="..." />` or standalone `<CropperViewer Selection="#id" />` |
| `modal` | `<cropper-shade>` | `Options.Modal` / `ShadeElementOptions` (`Hidden`, `ThemeColor`, `BorderRadius`) |
| `guides` | `<cropper-grid>` | `Options.Guides` / `GridElementOptions` (`Rows`, `Columns`, `Bordered`, `Covered`) |
| `center` | `<cropper-crosshair>` | `Options.Center` / `CrosshairElementOptions` (`Centered`, `ThemeColor`) |
| `highlight` | `<cropper-handle action="move" theme-color>` | `Options.Highlight` / `MoveHandleOptions` |
| `background` | `<cropper-canvas background>` | `Options.Background` / `CanvasElementOptions.Background` |
| `autoCrop` / `autoCropArea` | `<cropper-selection initial-coverage>` | `Options.AutoCrop` / **`Options.AutoCropArea` (default changed from `0.8` to `0.5`)** / `SelectionElementOptions.InitialCoverage` |
| `movable` | `<cropper-image translatable>` | `Options.Movable` / `ImageElementOptions.Translatable` |
| `rotatable` | `<cropper-image rotatable>` | `Options.Rotatable` / `ImageElementOptions.Rotatable` |
| `scalable` | `<cropper-image scalable>` | **`Options.Scalable` (default `true`, controls image zoom & scaling alongside `ZoomOnWheel`/`ZoomOnTouch`)** / `ImageElementOptions.Scalable` (plus new `ImageElementOptions.Skewable`) |
| `zoomable` | `<cropper-selection zoomable>` | **`Options.Zoomable` (default `false`, controls selection zoom — required for `ZoomSelectionAsync`, `ZoomSelectionByIndexAsync`, and `CropperSelection.ZoomAsync`)** / `SelectionElementOptions.Zoomable` |
| `cropBoxMovable` / `cropBoxResizable` | `<cropper-selection movable resizable>` | `SelectionElementOptions.Movable` / `Resizable` |
| `minCropBoxWidth` / `minCropBoxHeight` | *(Synchronous `<cropper-selection>` `change` guard)* | **`SelectionLimits`** via `SetSelectionLimitsAsync` / `SetSelectionLimitsByIndexAsync` (`MinWidth`, `MaxWidth`, `MinHeight`, `MaxHeight`, `MinAspectRatio`, `MaxAspectRatio` — `Options.MinCropBoxWidth`/`MinCropBoxHeight` auto-seed initial global min limits; see [`/examples/dimensions`](https://cropperblazor.github.io/examples/dimensions)) |
| `wheelZoomRatio` | `<cropper-canvas scale-step>` | `Options.WheelZoomRatio` / `CanvasElementOptions.ScaleStep` (see [`/examples/zooming`](https://cropperblazor.github.io/examples/zooming)) |
| `responsive` | *(Removed in Cropper.js v2)* | **`Options.Responsive` & `<CropperCanvas Responsive>` (default `true`)** — `ResizeObserver` rescales/recenters `<cropper-image>` and `<cropper-selection>` with fit-mode/aspect-ratio clamping and rAF coalescing (opt out with `Responsive = false`) |
| `restore`, `minContainerWidth`, `minContainerHeight` | *(Removed — native CSS layout & Shadow DOM)* | **Removed** from `Options` — style the wrapper / `cropper-canvas` with standard CSS (`width`, `height`, `min-width`, `min-height`) |
| `checkCrossOrigin`, `checkOrientation`, `toggleDragModeOnDblclick` | *(Removed in Cropper.js v2)* | **Removed** from `Options` — set `CrossOrigin` on `<cropper-image>` / `InputAttributes`, rely on browser EXIF orientation, and wire double-click drag-mode toggles via Blazor/DOM events |
| *(New in v2)* Fit & Insets | `<cropper-image>` `initialFit` (replaces deprecated `initialCenterSize` from `cropperjs@2.2.0`), `minFit`, `maxFit`, `minInset`, `maxInset`, `zoomAroundCenter` | `ImageElementOptions` (`InitialFit` via `CropperImageFit` enum) & flat shortcuts (`ImageInitialFit`, `ImageMinFit`, `ImageMaxFit`, `ImageMinInset`, `ImageMaxInset`, `ImageZoomAroundCenter`) |
| *(New in v2)* Selection Geometry & Presets | `<cropper-selection>` `borderRadius`, **`dynamic` (preferred over deprecated `linked` in `cropperjs@2.3.1`)**, `minInset`, `maxInset`, `resizeAroundCenter`, `zoomAroundCenter`, `multiple`, `precise` | `SelectionElementOptions`, `Options.CircularAvatar()`, `Options.SquareAvatar()`, `Options.MultiSelection(...)`, `CropperShapePresets` |

### Critical Behavioral Breaking Changes & Gotchas (7 Items to Audit)

1. **`Options.Zoomable` vs `Options.Scalable` & `ZoomSelectionAsync` Prerequisite**:
   - In v1, `Zoomable` enabled image zooming. In v2, **`Options.Scalable` (default `true`)** controls **image** zooming (together with `ZoomOnWheel` and `ZoomOnTouch`), whereas **`Options.Zoomable` (default `false`)** maps to `<cropper-selection zoomable>` and controls **selection** zooming.
   - Programmatic `ZoomSelectionAsync`, `ZoomSelectionByIndexAsync`, and standalone `CropperSelection.ZoomAsync` require `Zoomable = true` on the target selection (otherwise Cropper.js v2 ignores `$zoom` calls). Use `SetSelectionZoomableByIndexAsync(index, true)` to toggle per selection at runtime. See [`/examples/zooming`](https://cropperblazor.github.io/examples/zooming).
2. **Multiplicative `ScaleXAsync` / `ScaleYAsync` / `ScaleAsync`**:
   - In v1, `scaleX(-1)` set the absolute scale to `-1` and `scaleX(1)` restored normal orientation. In Cropper.js v2, `$scale(x, y)` **multiplies** the current transform matrix: `ScaleXAsync(1m)` is a **no-op**, and `ScaleXAsync(-1m)` / `ScaleYAsync(-1m)` **toggles** horizontal/vertical flip on every call.
3. **`Options.AutoCropArea` Default Changed (`0.8` → `0.5`)**:
   - Cropper.js v2 `<cropper-selection>` defaults `initial-coverage` to `0.5` (50%), so `Options.AutoCropArea` now defaults to `0.5` instead of v1's `0.8`. Set `AutoCropArea = 0.8m` (or `SelectionOptions.InitialCoverage = 0.8m`) if you want v1's initial 80% selection coverage.
4. **Migrating `MinCropBoxWidth`/`MinCropBoxHeight` & Async `OnCropEvent` Clamping → Synchronous `SelectionLimits`**:
   - In v1 Blazor apps, clamping crop-box dimensions inside `OnCropEvent` caused visible blinking and overshoot because C# round-trips happen asynchronously after the browser paints.
   - In v2, call **`SetSelectionLimitsAsync(SelectionLimits?)`** (global) and **`SetSelectionLimitsByIndexAsync(int index, SelectionLimits?)`** (per-selection overrides; omitted properties inherit the global limit) to enforce `MinWidth`, `MaxWidth`, `MinHeight`, `MaxHeight`, `MinAspectRatio`, and `MaxAspectRatio` synchronously inside JavaScript `<cropper-selection>` `change` events with **zero blinking or overshoot**. Setting `Options.MinCropBoxWidth` / `Options.MinCropBoxHeight` automatically seeds initial global `MinWidth` / `MinHeight`. See [`/examples/dimensions`](https://cropperblazor.github.io/examples/dimensions).
5. **Razor `@onclick` `ValueTask` Lambda Break**:
   - Because all commands now return `ValueTask` instead of `void` / `Task`, writing `@onclick="() => cropper.ResetAsync()"` fails to compile (`EventCallback` accepts `Action` or `Func<Task>`, not `Func<ValueTask>`). Always write `@onclick="async () => await cropper.ResetAsync()"` (or bind to an `async Task` method).
6. **`Options` Precedence (`*Options` > Flat Shortcuts > v1), `HandleAction = null` Default & `Options.Template` Bypass**:
   - When multiple properties configure the same attribute, Cropper.Blazor v2 resolves them in strict priority order: **typed element objects** (`CanvasOptions`, `ImageOptions`, `SelectionOptions`, `ShadeOptions`, `HandleOptions`, `GridOptions`, `CrosshairOptions`, `MoveHandleOptions`, `ResizeHandleOptions`) **>** **flat v2 shortcuts** (`ImageInitialFit`, `SelectionBorderRadius`, `HandleAction`, `GridRows`, etc.) **>** **v1 options** (`DragMode`, `AspectRatio`, `AutoCropArea`, `Movable`, etc.).
   - `Options.HandleAction` intentionally defaults to `null` so `Options.DragMode` controls canvas drag behavior unless you explicitly override `HandleAction` or `HandleOptions.Action`.
   - Setting **`Options.Template`** provides a raw Cropper.js v2 HTML template string and **bypasses** both auto-template generation and element-level option application (`AspectRatio`, `DragMode`, `ImageOptions`, `SelectionOptions`, etc. are not applied over your custom template; only runtime `SetDataOptions`, `Preview`, `MinCropBoxWidth`/`MinCropBoxHeight`, and instance flags such as `ZoomOnWheel`/`ZoomOnTouch`/`SelectionMaximumCount` still apply).
   - Setting **`CropperComponent.IsErrorLoadImage = true`** deterministically destroys the active JS cropper instance so stale custom elements and listeners never linger behind error fallback UI.
7. **Built-In Circular/Polygon Export & New v2 DX Helpers**:
   - Use **`Options.CircularAvatar(initialCoverage: 0.8m)`** with **`GetCroppedCanvasOptions { Rounded = true }`** for zero-JS circular avatar cropping and export, or **`Options.SquareAvatar(initialCoverage: 0.8m)`** with **`GetCroppedCanvasOptions { Polygon = CropperShapePresets.Pentagon }`** (or `Diamond`, `Octagon`, custom vertices) for zero-JS polygon masking.
   - Use **`Options.MultiSelection(...)`** for declarative multi-selection initialization.
   - Use **`<CropperSelection DefaultHandles="true">`** on standalone custom elements to render the default move + 8 resize `<cropper-handle>` children automatically (without `DefaultHandles="true"` or explicit child `<CropperHandle>` elements, a standalone `<CropperSelection>` is non-interactive).
   - New 1-line DX helpers across library surfaces: `CropperCanvas`/`CropperSelection` `GetCanvasBytesAsync` & `GetCanvasDataInBackgroundAsync`, `ImageReceiver.GetBytesAsync()`, `CropperComponent.ReplaceFromFileAsync` / `ReplaceFromStreamAsync`, `IUrlImageInterop.GetImageObjectUrlUsingStreamingAsync` / `ReadInputFileInChunksInBackgroundAsync`, and `CropperComponent.GetCanvasDataInBackgroundAsync(CroppedCanvas)`.

### Before (v1) → After (v2) Quick Recipes

#### Flip Toggle (Absolute → Multiplicative)
```csharp
// Before (v1): tracked flip state and passed +1 / -1
scaleX = -scaleX;
cropper.ScaleX(scaleX);

// After (v2): ScaleXAsync / ScaleYAsync are multiplicative — always pass -1m to toggle
await cropper.ScaleXAsync(-1m);
await cropper.ScaleYAsync(-1m);
```

#### `Zoomable` vs `Scalable`
```csharp
// Before (v1): Zoomable controlled image zoom
Options v1Options = new() { Zoomable = true };

// After (v2): Scalable controls image zoom (default true); Zoomable enables selection zoom (default false)
Options v2Options = new()
{
    Scalable = true,   // image zoom (wheel/touch/ZoomAsync)
    Zoomable = true    // required for ZoomSelectionAsync / ZoomSelectionByIndexAsync
};
```

#### Circular Avatar Export + Deterministic `blob:` Cleanup
```razor
@using Cropper.Blazor.Components
@using Cropper.Blazor.Models
@using Cropper.Blazor.Services
@implements IAsyncDisposable
@inject IUrlImageInterop UrlImageInterop

@* Before (v1): custom .cropper-face CSS + JS canvas arc clip + blocking GetCroppedCanvasDataURLAsync *@
@* After (v2): built-in preset + GetCroppedCanvasOptions.Rounded + zero-copy Object URL *@
<button type="button" @onclick="ExportAvatarAsync">Export Avatar</button>
<CropperComponent @ref="cropper" Src="images/avatar.jpg" Options="_avatarOptions" />

@code {
    private CropperComponent? cropper;
    private readonly Options _avatarOptions = Options.CircularAvatar(initialCoverage: 0.8m);
    private string? avatarUrl;

    private async Task ExportAvatarAsync()
    {
        string? previousUrl = avatarUrl;
        avatarUrl = await cropper!.GetCroppedCanvasObjectUrlAsync(
            new GetCroppedCanvasOptions { Width = 256m, Height = 256m, Rounded = true },
            type: "image/png",
            quality: 1f);
        await UrlImageInterop.RevokeObjectUrlAsync(previousUrl);
    }

    public async ValueTask DisposeAsync()
    {
        await UrlImageInterop.RevokeObjectUrlAsync(avatarUrl);
        GC.SuppressFinalize(this);
    }
}
```

#### Synchronous `SelectionLimits` (Replacing Async `OnCropEvent` Clamping)
```csharp
// Before (v1): async C# clamping inside OnCropEvent caused visible flicker/overshoot
// After (v2): synchronous client-side hard-stop bounds in JS
await cropper.SetSelectionLimitsAsync(new SelectionLimits
{
    MinWidth = 100m,
    MaxWidth = 400m,
    MinHeight = 100m,
    MaxHeight = 400m,
    MinAspectRatio = 0.5m,
    MaxAspectRatio = 2.0m
});

// Optional per-selection override (null properties inherit global limits)
await cropper.SetSelectionLimitsByIndexAsync(0, new SelectionLimits { MinWidth = 120m, MinHeight = 120m });
```

#### Razor `@onclick` `ValueTask` Lambda + `@bind-Src` + Zero-Copy Upload
```razor
@* Before (v1): @onclick="() => cropper.Reset()" + blocking GetImageUsingStreamingAsync *@
@* After (v2): async () => await ... for ValueTask commands + @bind-Src + zero-copy ReplaceFromInputElementAsync *@
<InputFile @ref="inputFile" OnChange="OnFileSelectedAsync" accept="image/*" />
<button type="button" @onclick="async () => await cropper!.ResetAsync()">Reset</button>
<CropperComponent @ref="cropper" @bind-Src="src" Options="options" />
```

---

## 5. Migrating `viewMode` (VM0–VM3): Zero-JS Fit/Inset & Standalone Elements

Cropper.js v2 intentionally removed `viewMode` so boundary rules are explicit and composable. Configure them with **zero custom JavaScript** via `Options` (`ImageInitialFit`, `ImageMinFit`, `ImageMaxInset`, `SelectionMinInset`, `SelectionDynamic`, `RestrictSelectionToImage`) or directly on standalone `<CropperImage>` / `<CropperSelection>` elements.

| View Mode | v1 Behavior | v2 Equivalent Implementation (Zero JS) |
| :--- | :--- | :--- |
| **VM0** | Unrestricted canvas and selection | Default v2 behavior (`ImageInitialFit = Contain`, `ImageMinFit = null`, `ImageMaxInset = "auto"`, no selection inset) |
| **VM1** | Restrict selection inside image bounds | `ImageInitialFit = Contain`, `SelectionMinInset = "0"`, `SelectionDynamic = true`, `RestrictSelectionToImage = true` |
| **VM2** | Image fits within container (`contain`) + selection inside image | `ImageInitialFit = Contain`, `ImageMinFit = Contain`, `ImageMaxInset = "auto"`, `SelectionMinInset = "0"`, `SelectionDynamic = true`, `RestrictSelectionToImage = true` |
| **VM3** | Image fills/covers container (`cover`) with zero gap + selection inside canvas | `ImageInitialFit = Cover`, `ImageMinFit = Cover`, `ImageMaxInset = "0"`, `SelectionMinInset = "0"`, `SelectionDynamic = true`, `RestrictSelectionToImage = true` |

### Option A (Recommended): Zero-JS Declarative VM2 / VM3 Options

```csharp
// VM2-like: keep image at least "contain" inside canvas and selections strictly inside image (zero JS)
Options vm2Options = new()
{
    ImageInitialFit = CropperImageFit.Contain,
    ImageMinFit = CropperImageFit.Contain,
    ImageMaxInset = "auto",
    SelectionMinInset = "0",
    SelectionDynamic = true,
    RestrictSelectionToImage = true
};

// VM3-like: fill canvas with zero gap ("cover" + maxInset "0") and keep selections inside image/canvas (zero JS)
Options vm3Options = new()
{
    ImageInitialFit = CropperImageFit.Cover,
    ImageMinFit = CropperImageFit.Cover,
    ImageMaxInset = "0",
    SelectionMinInset = "0",
    SelectionDynamic = true,
    RestrictSelectionToImage = true
};
```

### Option B: Standalone Web Components (Maximum Customization, Zero JS)

```razor
<CropperCanvas Background="true">
    <CropperImage Src="images/Rivne.jpg"
                  InitialFit="CropperImageFit.Cover"
                  MinFit="CropperImageFit.Cover"
                  MaxInset="0"
                  Rotatable="true"
                  Scalable="true"
                  Translatable="true" />
    <CropperShade Hidden="true" />
    <CropperHandle Action="CropperAction.Select" Plain="true" />
    <CropperSelection InitialCoverage="0.5m"
                      MinInset="0"
                      Dynamic="true"
                      Movable="true"
                      Resizable="true"
                      Outlined="true">
        <CropperGrid Role="grid" Covered="true" />
        <CropperCrosshair Centered="true" />
        <CropperHandle Action="CropperAction.Move" ThemeColor="rgba(255, 255, 255, 0.35)" />
        <CropperHandle Action="CropperAction.ResizeNorth" />
        <CropperHandle Action="CropperAction.ResizeEast" />
        <CropperHandle Action="CropperAction.ResizeSouth" />
        <CropperHandle Action="CropperAction.ResizeWest" />
        <CropperHandle Action="CropperAction.ResizeNorthEast" />
        <CropperHandle Action="CropperAction.ResizeNorthWest" />
        <CropperHandle Action="CropperAction.ResizeSouthEast" />
        <CropperHandle Action="CropperAction.ResizeSouthWest" />
    </CropperSelection>
</CropperCanvas>
```

See the live interactive switcher in [`/examples/viewmodes`](https://cropperblazor.github.io/examples/viewmodes) and on the [`/demo`](https://cropperblazor.github.io/demo) Studio page.

---

## 6. Methods Migration, 1-Line Export Helpers & Non-Blocking Async Receivers

| v1 Method | Cropper.js v2 Element Method | Cropper.Blazor v2 Method |
| :--- | :--- | :--- |
| `getCroppedCanvas()` / `toDataURL()` | `selection.$toCanvas(options)` (async `Promise`) | **1-line DX:** `GetCroppedCanvasObjectUrlAsync`, `GetSelectionCanvasObjectUrlAsync`, `GetSelectionCanvasObjectUrlByIndexAsync`, `GetCanvasObjectUrlAsync` (1-hop full canvas), `GetCroppedCanvasBytesAsync`, `CropperCanvas`/`CropperSelection` `GetCanvasBytesAsync` — or **streaming/post-processing:** `GetCroppedCanvasDataInBackgroundAsync` (`ImageReceiver`), `GetCanvasDataInBackgroundAsync(CroppedCanvas)`, `GetCanvasObjectUrlInBackgroundAsync(CroppedCanvas)` (2-hop), & `GetCroppedCanvasInBackgroundAsync` (`CroppedCanvasReceiver`) |
| `initCropper()` / `crop()` / `clear()` / `reset()` / `destroy()` | `createCropper(...)` / `selection.$clear()` / `$reset()` / `cropper.destroy()` | `await InitCropperAsync()` / `await CropAsync()` / `await ClearAsync()` / `await ResetAsync()` / `await DestroyAsync()` |
| `enable()` / `disable()` / `setDragMode(mode)` / `setAspectRatio(ratio)` | `<cropper-canvas disabled>` / `<cropper-handle>.action` / `<cropper-selection>.aspectRatio` | `await EnableAsync()` / `await DisableAsync()` / `await SetDragModeAsync(DragMode)` / `await SetAspectRatioAsync(decimal)` |
| `move(x, y)` / `moveTo(x, y)` | `image.$move(x, y)` / `image.$moveTo(x, y)` | `await MoveAsync(x, y)` / `await MoveToAsync(x, y)` |
| `rotate(deg)` / `rotateTo(deg)` | `image.$rotate(deg, x?, y?)` / `image.$setTransform(...)` | `await RotateAsync(deg, cancellationToken, x, y)` / `await RotateToAsync(deg)` |
| `scale(x, y)` / `scaleX(x)` / `scaleY(y)` / `zoom(ratio)` | `image.$scale(x, y)` **(multiplicative)** / `image.$zoom(ratio, x?, y?)` | `await ScaleAsync(x, y)` / `await ScaleXAsync(-1m)` / `await ScaleYAsync(-1m)` / `await ZoomAsync(ratio, cancellationToken, x, y)` / `await ZoomToAsync(ratio, px, py)` |
| `replace(url, hasSameSize)` / `GetImageUsingStreamingAsync` | `image.$image.src = url` + `URL.createObjectURL` | **`@bind-Src`**, **`ReplaceAsync(url)`**, **`ReplaceFromInputElementAsync`** (1-line zero-copy), **`ReplaceFromFileAsync`**, **`ReplaceFromStreamAsync`**, **`ReplaceFromInputElementInBackgroundAsync`**, or **`ReplaceInBackgroundAsync`** (`ImageReceiver`) — unused `hasSameSize` parameter removed |
| `noConflict()` / `setDefaults(options)` | *(Removed in Cropper.js v2)* | **Removed** — pass shared `Options` instances or presets (`Options.CircularAvatar()`, `Options.MultiSelection(...)`) |

### 1-Line v2 Export Helpers (Recommended Default)

For most apps, use the 1-line async helpers directly on `CropperComponent` (or on standalone `<CropperCanvas>` / `<CropperSelection>`) — zero manual receiver boilerplate. Always inject `IUrlImageInterop` and revoke `blob:` URLs on replacement and inside `IAsyncDisposable.DisposeAsync()`:

```csharp
// 1. Zero-copy cropped preview Object URL (0 image bytes transferred over SignalR / WASM interop)
string? previousPreviewUrl = croppedPreviewUrl;
croppedPreviewUrl = await cropperComponent.GetCroppedCanvasObjectUrlAsync(options, type: "image/png", quality: 1f);
await urlImageInterop.RevokeObjectUrlAsync(previousPreviewUrl);

// 2. Built-in circular/elliptical export clipping (no custom JS required)
string? previousAvatarUrl = avatarBlobUrl;
avatarBlobUrl = await cropperComponent.GetCroppedCanvasObjectUrlAsync(
    new GetCroppedCanvasOptions { Width = 256m, Height = 256m, Rounded = true },
    type: "image/png",
    quality: 1f);
await urlImageInterop.RevokeObjectUrlAsync(previousAvatarUrl);

// 3. Active selection, indexed multi-selection, or 1-hop full canvas Object URL
string activeSelectionUrl = await cropperComponent.GetSelectionCanvasObjectUrlAsync(options);
string secondSelectionUrl = await cropperComponent.GetSelectionCanvasObjectUrlByIndexAsync(selectionIndex: 1, options);
string fullCanvasUrl = await cropperComponent.GetCanvasObjectUrlAsync(options); // 1-hop full canvas

// 4. Encoded image bytes directly as byte[] (ideal for small/medium API uploads)
byte[] pngBytes = await cropperComponent.GetCroppedCanvasBytesAsync(options, type: "image/png", quality: 1f);
// Standalone elements expose the same 1-line helper:
// byte[] selectionBytes = await selectionRef.GetCanvasBytesAsync(type: "image/png", quality: 1f);
// byte[] canvasBytes = await canvasRef.GetCanvasBytesAsync(type: "image/webp", quality: 0.9f);
```

### Streaming Large Payloads (`ImageReceiver.GetBytesAsync`, `CopyToAsync` & `GetImageStreamAsync`)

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

// Option C: Collect all streamed chunks into a byte[] (when working with an ImageReceiver directly)
// byte[] allBytes = await imageReceiver.GetBytesAsync();
```

> **Blazor Server `.NET 6` vs `.NET 7+` scaling:** Default automatic 30 KB smart chunking (`22,848 B` raw/chunk) works out of the box across `.NET 6`–`.NET 11`. When raising `HubOptions.MaximumReceiveMessageSize` (e.g., `2 MB` or `4 MB`), `.NET 7+` scales smoothly with larger `maximumReceiveChunkSize` values (**`512 KB → 393,024 B`**, **`2 MB → 1,572,672 B`**). On `.NET 6`, ASP.NET Core's `RemoteJSRuntime.ReceiveByteArray` enforces a hardcoded `32,768 B` incoming `byte[]` ceiling, so keep `maximumReceiveChunkSize <= 42 * 1024` (`32,064 B`).

### Pull-Based & Callback Canvas Post-Processing (`CroppedCanvasReceiver`)

When you need the live browser `HTMLCanvasElement` reference (`CroppedCanvas`) before encoding (for example, watermarking or custom JS post-processing), prefer the pull-based `await using CroppedCanvas` pattern. Note the distinction between 1-hop and 2-hop methods:
- **`GetCanvasObjectUrlAsync(GetCroppedCanvasOptions?)`** — **1-hop** full `<cropper-canvas>` export directly to a `blob:` URL.
- **`GetCanvasObjectUrlInBackgroundAsync(CroppedCanvas)`** & **`GetCanvasDataInBackgroundAsync(CroppedCanvas)`** — **2-hop** helpers that encode an **already-received `CroppedCanvas`** into an `ImageReceiver` (or call `GetCanvasObjectUrlAsync(croppedCanvas)` for the 1-line wrapper).

```csharp
// Pull-based pattern (clean linear async/await with deterministic JS disposal)
using CroppedCanvasReceiver canvasReceiver = await cropperComponent.GetCroppedCanvasInBackgroundAsync(options);
await using CroppedCanvas croppedCanvas = await canvasReceiver.GetCroppedCanvasAsync();

// 2-hop Object URL or chunked byte streaming from the already-received CroppedCanvas
string objectUrl = await cropperComponent.GetCanvasObjectUrlAsync(croppedCanvas, type: "image/png", quality: 1f);
using ImageReceiver canvasDataReceiver = await cropperComponent.GetCanvasDataInBackgroundAsync(croppedCanvas, type: "image/png", quality: 1f);
byte[] canvasBytes = await canvasDataReceiver.GetBytesAsync();
```

Callback-based delivery with optional `onError` is also supported (`GetCroppedCanvasInBackgroundAsync`, `GetSelectionCanvasInBackgroundAsync`, `GetSelectionCanvasByIndexInBackgroundAsync`, `GetCanvasInBackgroundAsync`):

```csharp
await cropperComponent.GetCroppedCanvasInBackgroundAsync(
    options,
    async (croppedCanvas, ct) =>
    {
        await using (croppedCanvas)
        {
            string? previousUrl = croppedPreviewUrl;
            croppedPreviewUrl = await cropperComponent.GetCanvasObjectUrlAsync(
                croppedCanvas,
                type: "image/png",
                quality: 1f,
                cancellationToken: ct);
            await urlImageInterop.RevokeObjectUrlAsync(previousUrl, ct);
            await InvokeAsync(StateHasChanged);
        }
    },
    onError: async ex =>
    {
        lastErrorMessage = ex.Message;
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
| **Selection Geometry & Hard-Stop Limits** | `MoveSelectionAsync(x, y?)`, `MoveSelectionToAsync(x, y)`, `ResizeSelectionAsync(action, offsetX?, offsetY?, aspectRatio?)`, `ZoomSelectionAsync(scale, x?, y?)`, `ZoomSelectionByIndexAsync(index, scale, x?, y?)` *(requires `Zoomable = true`)*, `ChangeSelectionAsync(x, y, w, h, aspectRatio?)`, `ChangeSelectionByIndexAsync(index, x, y, w?, h?, aspectRatio?)`, `SetSelectionAspectRatioByIndexAsync(index, aspectRatio)`, `SetSelectionZoomableByIndexAsync(index, zoomable)`, `SetSelectionLimitsAsync(SelectionLimits?)`, `SetSelectionLimitsByIndexAsync(index, SelectionLimits?)`, `CenterSelectionAsync()`, `ResetSelectionAsync()`, `ClearSelectionAsync()`, `RenderSelectionAsync()` | Programmatic control and synchronous client-side zero-blink hard-stop size & aspect-ratio clamping over active or indexed `<cropper-selection>` elements |
| **Canvas & Shade** | `SetActionAsync(CropperAction)`, `ChangeShadeAsync(x, y, width?, height?)`, `ResetShadeAsync()`, `RenderShadeAsync()`, `GetCanvasInBackgroundAsync(...)`, `GetCanvasObjectUrlAsync(...)`, `GetCanvasObjectUrlInBackgroundAsync(CroppedCanvas)`, `GetCanvasDataInBackgroundAsync(CroppedCanvas)` | Switch canvas action, control `<cropper-shade>` geometry, and export full `<cropper-canvas>` or post-processed `CroppedCanvas` references |

---

## 7. Zero-Copy & Chunked File Import / Replace (`@bind-Src`, 1-Liners & `ImageReceiver`)

Blocking `GetImageUsingStreamingAsync` and obsolete forwarding helpers on `CropperComponent` / `ICropperJsInterop` have been removed. v2 gives you three clean tiers:

1. **Two-way `@bind-Src`**: Bind `<CropperComponent @bind-Src="src" ... />`. Updating `src` automatically invokes `ReplaceAsync(src)` inside `OnParametersSetAsync`, and calling any `Replace*` method automatically notifies `SrcChanged`.
2. **1-line zero-copy & streaming helpers**:
   - Zero-copy `<InputFile>` (`0` image bytes transferred across WASM, Blazor Server, or Hybrid): `UrlImageInterop.GetImageObjectUrlFromInputElementAsync(inputFile.Element!.Value)` and `CropperComponent.ReplaceFromInputElementAsync(inputFile.Element!.Value, revokePreviousBlobUrl: true)`.
   - 1-line streaming from `IBrowserFile` or `.NET Stream`: `UrlImageInterop.GetImageObjectUrlUsingStreamingAsync(...)`, `CropperComponent.ReplaceFromFileAsync(...)`, and `CropperComponent.ReplaceFromStreamAsync(...)`.
3. **Low-level `ImageReceiver` streaming**: `GetImageUsingStreamingInBackgroundAsync`, `ReplaceInBackgroundAsync`, `GetImageFromInputElementInBackgroundAsync`, and `ReadInputFileInChunksInBackgroundAsync` (streams raw bytes directly from an `<InputFile>` element in chunks without blocking the UI thread).

```razor
@using Cropper.Blazor.Components
@using Cropper.Blazor.Models
@using Cropper.Blazor.Services
@implements IAsyncDisposable
@inject IUrlImageInterop UrlImageInterop

<InputFile @ref="inputFile" OnChange="OnFileSelectedAsync" accept="image/*" />
<div class="cropper-container">
    <CropperComponent @ref="cropperComponent" @bind-Src="src" Options="options" />
</div>

<style>
    .cropper-container cropper-canvas {
        display: block;
        height: 400px;
        width: 100%;
    }
</style>

@code {
    private InputFile? inputFile;
    private CropperComponent? cropperComponent;
    private string src = "images/sample.jpg";
    private readonly Options options = new();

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

    // 3. 1-line streaming from IBrowserFile / Stream, or raw chunked file reading
    private async Task StreamFileAlternativesAsync(IBrowserFile browserFile, Stream imageStream)
    {
        string previousUrl = src;
        src = await UrlImageInterop.GetImageObjectUrlUsingStreamingAsync(browserFile, maxAllowedSize: browserFile.Size);
        await UrlImageInterop.RevokeObjectUrlAsync(previousUrl);

        src = await cropperComponent!.ReplaceFromFileAsync(browserFile, maxAllowedSize: browserFile.Size, revokePreviousBlobUrl: true);
        src = await cropperComponent.ReplaceFromStreamAsync(imageStream, leaveOpen: true, revokePreviousBlobUrl: true);

        if (inputFile?.Element is { } element)
        {
            using ImageReceiver rawReceiver = await UrlImageInterop.ReadInputFileInChunksInBackgroundAsync(element);
            byte[] rawFileBytes = await rawReceiver.GetBytesAsync();
            ArgumentNullException.ThrowIfNull(rawFileBytes);
        }
    }

    public async ValueTask DisposeAsync()
    {
        await UrlImageInterop.RevokeObjectUrlAsync(src);
        GC.SuppressFinalize(this);
    }
}
```

---

## 8. Events Migration, Automatic Active-Event Gating & Multi-Instance Isolation (`CorrelationId`)

### `<CropperComponent>` Event Callbacks

| v1 Event | Cropper.js v2 Element & DOM Event | Cropper.Blazor Callback |
| :--- | :--- | :--- |
| `ready` | `<cropper-image>` `$ready()` / initialization | `OnReadyEvent` (`JSEventData<CropReadyEvent>`) |
| `cropstart` | `<cropper-canvas>` `actionstart` | `OnCropStartEvent` (`JSEventData<CropStartEvent>`) |
| `cropmove` | `<cropper-canvas>` `actionmove` | `OnCropMoveEvent` (`JSEventData<CropMoveEvent>`) |
| `cropend` | `<cropper-canvas>` `actionend` | `OnCropEndEvent` (`JSEventData<CropEndEvent>`) |
| `crop` | `<cropper-canvas>` `action` / `<cropper-selection>` `change` | `OnCropEvent` (`[JSInvokable] CropperIsCropped`, `JSEventData<CropEvent>`) |
| `zoom` | `<cropper-canvas>` `action` (`scale`) / `<cropper-image>` `transform` | `OnZoomEvent` (`JSEventData<ZoomEvent>`) |

> **Runtime Performance (Automatic Active-Event Gating & `requestAnimationFrame` Coalescing):** `<CropperComponent>` automatically inspects which of the 6 callbacks (`OnReadyEvent`, `OnCropStartEvent`, `OnCropMoveEvent`, `OnCropEndEvent`, `OnCropEvent`, `OnZoomEvent`) are subscribed and populates the `internal` `CropperActiveEvents` mask for you — no manual configuration is required. Unsubscribed callbacks incur zero JS→.NET round-trips while all DOM behavior listeners remain active, and high-frequency drag/change/transform events (`OnCropMoveEvent`, `OnCropEvent`, plus standalone `OnActionMove`, `OnAction`, `OnChange`, `OnTransform`) are coalesced via `requestAnimationFrame` with payload signature deduplication and `cancelAnimationFrame` on unsubscribe/disposal. See [Architecture](architecture.md) for diagrams.

### Standalone Element `EventCallback`s

When composing standalone custom element wrappers directly (Model 2 in Section 9), attach typed Blazor callbacks directly to each element — listeners are registered lazily only when a callback has a delegate:

| Standalone Component | EventCallback Parameters | Payload Type |
| :--- | :--- | :--- |
| `<CropperCanvas>` | `OnActionStart`, `OnActionMove`, `OnAction`, `OnActionEnd` | `JSEventData<CropperCanvasActionEvent>` |
| `<CropperImage>` | `OnTransform`, **`OnChange`** | `JSEventData<CropperImageTransformEvent>` / `JSEventData<CropperSelectionChangeEvent>` |
| `<CropperSelection>` | `OnChange` | `JSEventData<CropperSelectionChangeEvent>` |

### Multi-Instance Isolation (`Options.CorrelationId`)

When rendering multiple `<CropperComponent>` instances on the same page, assign distinct `CorrelationId` values in `Options` so `JSEventData<T>` callbacks remain cleanly isolated:

```razor
@using Cropper.Blazor.Components
@using Cropper.Blazor.Events
@using Cropper.Blazor.Events.CropEvent
@using Cropper.Blazor.Models

<div class="cropper-container">
    <CropperComponent Src="images/front.jpg" Options="frontOptions" OnCropEvent="OnCropChanged" />
    <CropperComponent Src="images/back.jpg" Options="backOptions" OnCropEvent="OnCropChanged" />
</div>

<style>
    .cropper-container cropper-canvas {
        display: block;
        height: 400px;
        width: 100%;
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

## 9. Two Composition Models, Multi-Selection CRUD & Live Previews (`<CropperViewer>`)

Cropper.Blazor v2 supports **two primary composition models** — choose the one that fits your scenario:

### Model 1: `<CropperComponent>` + Strongly-Typed `Options` / Presets (or Raw `Options.Template`)

Use `<CropperComponent>` when you want managed initialization, v1-compatible commands (`RotateAsync`, `ZoomAsync`, `GetCroppedCanvasObjectUrlAsync`), presets (`Options.CircularAvatar()`, `Options.MultiSelection(...)`), strongly-typed element configuration (`CanvasOptions`, `ImageOptions`, `ShadeOptions`, `HandleOptions`, `SelectionOptions`, `SelectionsOptions`, `GridOptions`, `CrosshairOptions`, `MoveHandleOptions`, `ResizeHandleOptions`), or a raw `Options.Template` HTML string:

```razor
<div class="cropper-container">
    <CropperComponent @ref="cropperComponent" Src="images/sample.jpg" Options="options" CropperState="cropperState" />
</div>

<style>
    .cropper-container cropper-canvas {
        display: block;
        height: 400px;
        width: 100%;
    }
</style>

@code {
    private CropperComponent? cropperComponent;
    private readonly CropperState cropperState = new();

    private readonly Options options = new()
    {
        CanvasOptions = new CanvasElementOptions { Background = true, ScaleStep = 0.1m },
        ImageOptions = new ImageElementOptions { Rotatable = true, Scalable = true, Translatable = true, InitialFit = CropperImageFit.Contain },
        ShadeOptions = new ShadeElementOptions { ThemeColor = "rgba(0, 0, 0, 0.55)" },
        SelectionOptions = new SelectionElementOptions { InitialCoverage = 0.6m, Movable = true, Resizable = true, Outlined = true },
        GridOptions = new GridElementOptions { Rows = 3, Columns = 3, Bordered = true, Covered = true },
        CrosshairOptions = new CrosshairElementOptions { Centered = true }
    };
}
```

> **Note on `Options.Template`:** Supplying a raw Cropper.js v2 HTML template string via `Options.Template` bypasses auto-template generation and element-level option application (`AspectRatio`, `DragMode`, `ImageOptions`, `SelectionOptions`, etc.) — configure those attributes directly inside your template string.

### Model 2: Standalone Custom Element Wrappers (`<CropperCanvas>`, `<CropperImage>`, `<CropperSelection>`, …)

Use the standalone custom element components (`<CropperCanvas>`, `<CropperImage>`, `<CropperShade>`, `<CropperSelection>`, `<CropperHandle>`, `<CropperGrid>`, `<CropperCrosshair>`, `<CropperViewer>`) when you want direct 1:1 control over the Cropper.js v2 custom-element DOM tree, `@ref` element methods (`RotateAsync`, `GetCanvasObjectUrlAsync`, `GetCanvasBytesAsync`, `GetCanvasDataInBackgroundAsync`), and element-level `EventCallback`s (`OnAction*`, `OnTransform`, `OnChange`).

> **Important:** A standalone `<CropperSelection>` requires either **`DefaultHandles="true"`** (renders move + all 8 directional resize handles automatically) or explicit child `<CropperHandle>` elements to be draggable and resizable.

```razor
<CropperCanvas @ref="canvasRef" Background="true" Responsive="true" OnAction="OnCanvasAction" style="display: block; height: 420px; width: 100%;">
    <CropperImage @ref="imageRef" Src="images/sample.jpg" Alt="Sample" Rotatable="true" Scalable="true" Translatable="true" OnTransform="OnImageTransform" OnChange="OnImageChange" />
    <CropperShade />
    <CropperHandle Action="CropperAction.Select" Plain="true" />
    <CropperSelection @ref="selectionRef" id="standalone-selection" DefaultHandles="true" InitialCoverage="0.5m" Movable="true" Resizable="true" Outlined="true" OnChange="OnSelectionChange">
        <CropperGrid Rows="3" Columns="3" Bordered="true" Covered="true" />
        <CropperCrosshair Centered="true" />
    </CropperSelection>
</CropperCanvas>

<CropperViewer Selection="#standalone-selection" Class="preview-box" />
```

### Multi-Selection CRUD

Enable multiple independent crop regions with **`Options.MultiSelection(...)`** (or `SelectionElementOptions.Multiple = true` + `Options.SelectionsOptions`) and optional `Options.SelectionMaximumCount`, then manage and export selections by zero-based index:

```csharp
Options options = Options.MultiSelection(
    new SelectionElementOptions { X = 20m, Y = 20m, Width = 180m, Height = 180m, Movable = true, Resizable = true },
    new SelectionElementOptions { X = 240m, Y = 40m, Width = 160m, Height = 160m, Movable = true, Resizable = true });
options.SelectionMaximumCount = 4;

await cropperComponent.CreateSelectionAsync(x: 60m, y: 220m, width: 140m, height: 140m);
await cropperComponent.ChangeSelectionByIndexAsync(selectionIndex: 1, x: 260m, y: 50m, width: 180m, height: 180m);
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
<!-- Model 1: Synchronized via CropperState (active selection & indexed multi-selection) -->
<div class="cropper-container">
    <CropperComponent @ref="cropperComponent" Src="images/sample.jpg" Options="options" CropperState="cropperState" />
</div>
<CropperViewer CropperState="cropperState" Class="preview-box" />
<CropperViewer CropperState="cropperState" SelectionIndex="0" Class="preview-box" />

<!-- Model 2: Standalone binding to any <CropperSelection id="..."> -->
<CropperViewer Selection="#standalone-selection" Class="preview-box" />

<style>
    .cropper-container cropper-canvas {
        display: block;
        height: 400px;
        width: 100%;
    }

    .preview-box {
        width: 240px;
        height: 135px;
        overflow: hidden;
    }
</style>
```

---

## 10. Module URL Resolution (`IsActiveBaseUri`)

By default (`IsActiveBaseUri = false`), Cropper.Blazor resolves `_content/Cropper.Blazor/cropperJsInterop.min.js` relative to the root origin (preserving v1 behavior). If your app is hosted under an IIS virtual directory or subpath (for example `https://example.com/apps/editor/`), enable `IsActiveBaseUri` in `Program.cs`:

```csharp
using Cropper.Blazor.Extensions;
using Cropper.Blazor.ModuleOptions;

builder.Services.AddCropper(new CropperJsInteropOptions
{
    IsActiveBaseUri = true
});
```

---

## 11. Target Frameworks, Platform Examples (`examples/`) & Interactive Docs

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
- [**Elements Composition (`/examples/elements`)**](https://cropperblazor.github.io/examples/elements) — Strongly-typed `Options` element configuration & multi-selection vs. standalone custom element wrappers.
- [**Multi-Selection (`/examples/multiselection`)**](https://cropperblazor.github.io/examples/multiselection) — Creating, styling, indexing, and exporting multiple crop selections.
- [**Dimensions & `SelectionLimits` (`/examples/dimensions`)**](https://cropperblazor.github.io/examples/dimensions) — Synchronous client-side hard-stop selection size & aspect-ratio clamping.
- [**Zooming (`/examples/zooming`)**](https://cropperblazor.github.io/examples/zooming) — Image zoom (`Scalable`) vs selection zoom (`Zoomable`), zoom ratio limits, and wheel scale steps.
- [**Transforms (`/examples/transforms`)**](https://cropperblazor.github.io/examples/transforms) — Pivot rotate/zoom, multiplicative flips, skew, translate, and 2D affine matrix controls.
- [**Events (`/examples/events`)**](https://cropperblazor.github.io/examples/events) — `<CropperComponent>` events, standalone element callbacks (`OnAction*`, `OnTransform`, `OnChange`), and multi-instance `CorrelationId`.
- [**ViewModes (`/examples/viewmodes`)**](https://cropperblazor.github.io/examples/viewmodes) — Zero-JS declarative fit/inset presets and exact v1 VM0–VM3 boundary constraint recipes in v2.
- [**Cropping (`/examples/cropping`)**](https://cropperblazor.github.io/examples/cropping) — 1-line Object URL/bytes exports, circular `Rounded = true`, `ImageReceiver`, `CroppedCanvasReceiver`, and transparency handling.
- [**Preview (`/examples/preview`)**](https://cropperblazor.github.io/examples/preview) — Real-time `<CropperViewer>` previews.
- [**Replacing (`/examples/replacing`)**](https://cropperblazor.github.io/examples/replacing) — `@bind-Src`, zero-copy `<InputFile>` replacement, and chunked streaming.

For deeper coverage of async receivers, automatic active-event gating, rAF coalescing, and deterministic teardown, see [`docs/async-canvas-receivers.md`](./async-canvas-receivers.md) and [`docs/architecture.md`](./architecture.md).
