# Cropper.Blazor ↔ Original Cropper.js v2 SDK Bridge

This document explains **how `Cropper.Blazor` connects to the original `cropperjs` v2.3.1 SDK**, how every C# component, service, helper, and model maps to TypeScript and DOM custom elements, and how runtime state, events, and non-blocking async exports work end-to-end.

---

## 1. Dependency on Original `cropperjs` v2.3.1 SDK

`Cropper.Blazor/package.json` depends directly on the official `cropperjs` v2 package (`cropperjs` 2.3.1).
`Cropper.Blazor/webpack.config.js` bundles:
1. **`wwwroot/cropper.min.js`** — the vendor chunk containing `cropperjs/dist/cropper.esm.js` (registers the standard Custom Elements v1 web components).
2. **`wwwroot/cropperJsInterop.min.js`** — the `Cropper.Blazor` TypeScript interop module exporting `CropperFacade` on `window.cropper` and `CropperUrlImageHelper` on `window.cropperUrlImageHelper`, plus bundled `.d.ts` declarations (`cropperJsInterop.d.ts`, `blob-helper.d.ts`, `cropper-url-image-helper.d.ts`).

Because Cropper.js v2 encapsulates all core component styles inside **Shadow DOM**, `cropper.min.css` is no longer built or required.

### Direct SDK Imports Used (`Cropper.Blazor/Cropper/`)
- `cropperJsInterop.ts` imports `ACTION_SCALE` and TypeScript element/instance types (`Cropper`, `CropperCanvas`, `CropperElement`, `CropperImage`, `CropperSelection`, `CropperShade`, `CropperViewer`) from `"cropperjs"`.
- Runtime SDK helpers and constants (`createCropper`, `ACTION_MOVE`, `ACTION_NONE`, `ACTION_SELECT`, `CROPPER_SELECTION`, `DEFAULT_TEMPLATE`, `CropperOptions`) are imported directly inside the modular services, commands, and helpers (such as `services/cropperInstanceManager.ts`, `helpers/cropperTemplateBuilder.ts`, and `commands/cropperCanvasInteropCommands.ts`).

---

## 2. End-to-End Runtime Lifecycle

### Phase A: Lazy JS Module Boot (`BaseJsInterop` + `CropperJsInterop`)
1. `services.AddCropper(...)` (`Extensions/ServiceCollectionExtensions.cs`) registers:
   - `ICropperJsInterop` → `CropperJsInterop`
   - `IUrlImageInterop` → `UrlImageInterop`
   - `ICropperJsInteropOptions` → `CropperJsInteropOptions` (default `_content/Cropper.Blazor/cropperJsInterop.min.js`, overridable for IIS/sub-path hosting via `UriExtensions`).
2. When `<CropperComponent>` mounts (`OnAfterRenderAsync(firstRender)`), it calls `ICropperJsInterop.TryLoadModuleAsync()`, which lazily imports `cropperJsInterop.min.js` once via `IJSRuntime.InvokeAsync<IJSObjectReference>("import", path)`.

### Phase B: Instance Creation (`initCropper`)
1. When the rendered `<img>` fires `onload` (or manually for `CropperComponentType.Canvas`), `CropperComponent` calls `GetEffectiveOptions()` — cloning `Options` via `baseOptions.Clone()` (zero parameter mutation) and populating `[JsonIgnore] internal CropperActiveEvents? ActiveEvents` from non-null event delegates (`OnReadyEvent`, `OnCropStartEvent`, `OnCropMoveEvent`, `OnCropEndEvent`, `OnCropEvent`, `OnZoomEvent`) — and passes it to:
   `ICropperJsInterop.InitCropperAsync(CropperComponentId, ElementReference, effectiveOptions, DotNetObjectReference<ICropperComponentBase>)`
   - `CropperJsInterop.InitCropperAsync` forwards `options.ActiveEvents` as an optional 5th argument to JS `initCropper(...)` when non-null. `ActiveEvents` is `[JsonIgnore]` (never `[JsonInclude]`) because `.NET 6` / `.NET 7` `System.Text.Json` throws `InvalidOperationException` on `[JsonInclude]` `internal` properties inside `JSRuntime`.
2. `CropperFacade.initCropper(id, image, optionsImage, imageObject?, activeEvents?)` in `cropperJsInterop.ts` delegates to `CropperInstanceManager.initCropper(...)`:
   - Assigns `optionsImage.activeEvents = activeEvents` when `activeEvents !== undefined` (maintaining 100% backward compatibility when omitted).
   - Instantiates `createCropper(image, cropperOptions)` from the official SDK, generating the Shadow-DOM-backed Web Components tree:
     ```html
     <cropper-canvas>
       <cropper-image>
       <cropper-shade>
       <cropper-handle action="select" plain>
       <cropper-selection movable resizable ...>
         <cropper-grid>
         <cropper-crosshair>
         <cropper-handle action="move">
         <cropper-handle action="n-resize" ...> <!-- 8 resize handles -->
       </cropper-selection>
     </cropper-canvas>
     ```
   - Applies all element-specific option objects (`canvasOptions`, `imageOptions`, `shadeOptions`, `handleOptions`, `selectionOptions`, `gridOptions`, `crosshairOptions`, `moveHandleOptions`, `resizeHandleOptions`) and flat convenience properties from `Options`.
   - Stores instance state in `CropperRuntimeState` (`Map<CropperId, ...>` keyed by `id` `Guid`):
     - `instances` (`Map<CropperId, Cropper>`)
     - `instanceOptions` (`Map<CropperId, CropperExtendedOptions>` — normalized options including `selectionMaximumCount`, `correlationId`)
     - `eventHandlers` (`Map<CropperId, CropperEventHandlers>` — bound DOM listeners for clean teardown)
     - `resizeCleanups` (`Map<CropperId, () => void>` — `helpers/cropperResizeObserver.ts` `observeCanvasElementResize` cleanup callbacks supporting telescoping invertible resize scaling, `RestrictSelectionToImage` guard suspension/re-enforcement, aspect-ratio clamping, and `requestAnimationFrame` coalescing)
     - `viewers`: `WeakMap<HTMLElement, CropperViewer>`
     - `zoomLimits` (`Map<CropperId, CropperZoomLimits>`) & `zoomEventRatios` (`Map<CropperId, ZoomEventRatio>`)
     - `selectionLimits` (`Map<CropperId, SelectionLimits>`) & `selectionIndexLimits` (`Map<CropperId, Map<number, SelectionLimits>>` — re-indexed on `removeSelectionByIndex` and cleared on `destroy`)
   - Registers DOM event listeners on `<cropper-canvas>`, `<cropper-image>`, and `<cropper-selection>` and notifies `CropperState.NotifyCropperInitializedAsync(...)` so attached `<CropperViewer>` components bind immediately.

### Phase C: Modular Command Dispatch (7 TS Command Classes)
`CropperFacade` delegates all runtime operations to single-responsibility command and service modules:
1. **`CropperCanvasInteropCommands`** (`cropperCanvasInteropCommands.ts`): `setDragMode`, `enable`, `disable`, canvas action handle (`ACTION_SELECT` default allows zero selections).
2. **`CropperDataInteropCommands`** (`cropperDataInteropCommands.ts`): `getData`, `setData`, `getContainerData`, `getImageData`, `getCanvasData`, `setCanvasData`, `getCropBoxData`, `setCropBoxData`, internal `getCroppedCanvas` (invoked only by async background receivers).
3. **`CropperElementEventCommands`** (`cropperElementEventCommands.ts`): lazy `WeakMap`-tracked DOM event attachment/detachment for standalone custom elements (`subscribeEvent`, `unsubscribeEvent`). Coalesces high-frequency `actionmove`, `action`, `change`, and `transform` events per `(element, eventType)` via `requestAnimationFrame` (keeping `actionstart`/`actionend` immediate) and cancels pending frames (`cancelAnimationFrame`) on `unsubscribeEvent` or re-subscribe.
4. **`CropperElementInteropCommands`** (`cropperElementInteropCommands.ts`): direct element command invocation (`$rotate`, `$zoom`, `$transform`, `$move`, `$resize`, `$center`, `$reset`, `$clear`, `$render`, `$toCanvas`, plus `canvasObserveResize` / `canvasUnobserveResize` powering standalone `<CropperCanvas Responsive="true">`) for standalone custom elements.
5. **`CropperImageInteropCommands`** (`cropperImageInteropCommands.ts`): `move`, `moveTo`, `rotate`, `rotateTo`, `scale`, `scaleX`, `scaleY`, `zoom`, `zoomTo`, `center(id, size?: string | null)` (omitted/`null` centers without resizing; `"contain"` / `"cover"` fits), `setZoomLimits`.
6. **`CropperSelectionInteropCommands`** (`cropperSelectionInteropCommands.ts`): `changeSelection`, `changeSelectionByIndex`, `zoomSelection`, `zoomSelectionByIndex`, `setSelectionAspectRatioByIndex`, `setSelectionZoomableByIndex`, `setSelectionLimits`, `setSelectionLimitsByIndex`, `centerSelection`, `resetSelection`, `clearSelection`, `moveSelectionTo`, `createSelection`, `removeSelectionByIndex` (also re-indexing `selectionIndexLimits`), `setSelectionShape`, `setSelectionShapeByIndex`, `getSelectionCount`, `getSelectionsData`, `selectionToCanvas`, `selectionToCanvasByIndex`.
7. **`CropperViewerInteropCommands`** (`cropperViewerInteropCommands.ts`): attaches, updates, and detaches `<cropper-viewer>` elements bound to either the active selection or an indexed selection (`selection="#<id>"`) and manages deterministic viewer `ResizeObserver` cleanup via `unobserveViewerResize` (invoked from `CropperViewer.DisposeAsync()`), avoiding snapshot data URLs completely.

### Phase D: Event Bridge, Active-Event Gating, rAF Coalescing & `correlationId` Isolation
- Cropper.js v2 emits DOM `CustomEvent`s (`actionstart`, `actionmove`, `actionend`, `action`, `change`, `transform`), and `CropperFacade.clear(id)` / `crop(id)` dispatch synthetic `change` events via `getSyntheticSelectionChangeEvent(selection)` (`helpers/cropperEventHelpers.ts`).
- `CropperDomEventBridge` keeps all DOM behavior listeners (zoom limits, synchronous capture-phase `change` selection limits & `RestrictSelectionToImage` image-bound guards via `helpers/cropperSelectionLimits.ts` with resize anchor tracking, anti-inversion clamping, and `runWithImageRestrictSuspended` during `reset()` / responsive resize, `zoomOnWheel`/`zoomOnTouch`, `selectionMaximumCount`, canvas `select` handle preservation) active at all times, while gating `.NET` callback dispatches through `isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.*)` (`ready`, `cropStart`, `cropMove`, `cropEnd`, `crop`, `zoom`) so unsubscribed events incur zero JS→.NET round-trips.
- `CropperEventDispatcher` serializes sanitized event details (avoiding circular DOM references) together with `correlationId`, coalesces high-frequency `onCropMove` and `onCrop` callbacks via `requestAnimationFrame` (`dispatchThrottled` + `onCrop` signature deduplication), and invokes `[JSInvokable]` callbacks on `ICropperComponentBase` via `safeInvokeDotNetAsync` (centralized in `Constants/CropperComponentInvokableMethods.cs`: `IsReady`, `CropperIsStarted`, `CropperIsMoved`, `CropperIsEnded`, `CropperIsCropped`, `CropperIsZoomed`).
- Because every instance holds its own `Guid` key and `correlationId`, multiple `<CropperComponent>` instances on one page never cross-talk.

### Phase E: Non-Blocking Async Export Pipeline
- **Zero `canvas.toDataURL(...)`** exists anywhere in `Cropper.Blazor/Cropper/**/*.ts`.
- **`CroppedCanvasReceiver`** path:
  `C# GetCroppedCanvasInBackgroundAsync / GetSelectionCanvasInBackgroundAsync / GetSelectionCanvasByIndexInBackgroundAsync` → JS stateless `scheduleMacrotask(...)` sync wrapper → SDK `selection.$toCanvas(...)` → `DotNet.createJSObjectReference(canvas)` → `[JSInvokable] ReceiveCanvasReference(IJSObjectReference)` → C# `CroppedCanvas` callback.
- **`ImageReceiver`** chunked streaming path:
  `C# GetCroppedCanvasDataInBackgroundAsync / GetCanvasDataInBackgroundAsync` → JS stateless `scheduleMacrotask(...)` sync wrapper → `canvas.toBlob(blob => readBlobInChunks(blob, receiver, maxChunkSize), type, quality)` (`helpers/blob-helper.ts`) → `[JSInvokable] ReceiveImageChunk(byte[])` → `CompleteImageTransfer()` (or `HandleImageProcessingError(msg)` → `ImageProcessingException`).

### Phase F: Zero-Copy & Chunked URL Blob Streaming (`IUrlImageInterop` & Unified `ImageReceiver`)
- Completely decoupled from `ICropperJsInterop` and `CropperComponent` for standalone file imports.
- `UrlImageInterop.GetImageFromInputElementInBackgroundAsync(ElementReference, fileIndex)` creates `URL.createObjectURL(input.files[fileIndex])` directly in JS with zero byte copying across WASM or SignalR and streams the UTF-8 URL via `ImageReceiver`.
- `UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(IBrowserFile / Stream, ...)` streams `DotNetStreamReference` via JS `ReadableStream` (`imageStream.stream()`) into `helpers/cropper-url-image-helper.ts` (`URL.createObjectURL(blob)`), delivering the resulting UTF-8 Object URL via `ImageReceiver` (`ReceiveImageChunk` → `CompleteImageTransfer` / `HandleImageProcessingError`).
- `CropperComponent.ReplaceFromInputElementInBackgroundAsync(...)` and `CropperComponent.ReplaceInBackgroundAsync(...)` update the cropper image off the UI thread and deliver the created UTF-8 Object URL via `ImageReceiver`.
- `UrlImageInterop.RevokeObjectUrlAsync(url)` releases browser blob memory (`URL.revokeObjectURL(url)`) when replacing or disposing a previous Object URL.

### Phase G: Disposal
- `CropperComponent.DisposeAsync()` uses atomic `Interlocked.Exchange` on `DisposedState`, clears `CropperState.CropperComponent`, invokes `cropper.destroy(id)` inside `SafeJsInterop.TryIgnoreDisconnectAsync` (unregisters DOM listeners with matching `capture` flags, cancels pending rAF dispatches via `cancelPendingDispatches(id)`, disconnects canvas `ResizeObserver` + cancels its rAF via `resizeCleanups`, calls SDK `instance.destroy()`, and deletes all 8 runtime state maps even if `instance` is absent), and disposes `DotNetObjectReference<ICropperComponentBase>`.
- Standalone `<CropperCanvas>` (`CanvasElementUnobserveResizeAsync` + post-`await` `IsDisposed || !Responsive` rollback), `<CropperElementBase>` (`UnsubscribeElementEventsAsync` canceling pending rAFs + post-`await` `IsDisposed` rollback), and `<CropperViewer>` (`DisposeAsync()` awaiting `base.DisposeAsync()` before `UnobserveViewerResizeAsync` + post-`await` `TryUnobserveIfDisposedAsync`) deterministically clean all `WeakMap`-tracked listeners and `ResizeObserver`s.

