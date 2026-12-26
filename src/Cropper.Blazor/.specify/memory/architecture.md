# Cropper.Blazor System Architecture

This document describes the layered architecture of `Cropper.Blazor` (wrapping Cropper.js v2.3.1) across TypeScript interop, C# Blazor components/services, and the documentation/demo client.

---

## 1. High-Level Layer Diagram

```mermaid
flowchart TD
    Client["Client Blazor WebAssembly Docs & Demo (Client/): Pages/Index.razor · CropperDemo.razor · MigrationGuidePage.razor · Examples/* · API Docs"]
    Lib["Cropper.Blazor C# Library (Cropper.Blazor/): Components/{Core,Declarative,Elements,Receivers}/ · Services/ (ICropperJsInterop 7 partials) · Models/{Data,Enums,Options/Elements}/ · Converters/ · Constants/"]
    TS["TypeScript Interop Layer (Cropper.Blazor/Cropper/): CropperFacade (cropperJsInterop.ts) · commands/ (7 modules) · services/ (5 modules) · helpers/ (6 modules) · constants/"]
    Web["Cropper.js v2.3.1 Custom Elements (Shadow DOM): cropper-canvas · cropper-image · cropper-selection · cropper-grid · cropper-shade · cropper-handle · cropper-crosshair · cropper-viewer"]

    Client --> Lib
    Lib -->|"IJSObjectReference / DotNetObjectReference"| TS
    TS --> Web
```

> Public contributor-facing diagrams (including Dual Composition and Non-Blocking Streaming sequence diagrams) live in [`docs/architecture.md`](../../docs/architecture.md).

---

## 2. TypeScript Interop Layer (`Cropper.Blazor/Cropper/`)

- **`cropperJsInterop.ts` (`CropperFacade`)**:
  - Manages active cropper instances in a map keyed by `CropperId` (`Guid` string).
  - Initializes Cropper.js v2 custom elements (`cropper-canvas`, `cropper-image`, `cropper-shade`, `cropper-handle`, `cropper-selection`, `cropper-grid`, `cropper-crosshair`) from `Options` and wires DOM events back to `DotNetObjectReference<ICropperComponentBase>` with `correlationId`.
  - Exposes non-blocking background canvas, zero-copy Object URL, replacement, and smart-chunk-streaming methods:
    - `getCroppedCanvasInBackground(id, options, receiver)`
    - `getSelectionCanvasInBackground(id, options, receiver)`
    - `getSelectionCanvasByIndexInBackground(id, index, options, receiver)`
    - `sendCroppedCanvasObjectUrlInBackground(id, options, imageReceiver, type, quality, maxChunkSize)`
    - `sendSelectionCanvasObjectUrlInBackground(id, options, imageReceiver, type, quality, maxChunkSize)`
    - `sendSelectionCanvasObjectUrlByIndexInBackground(id, index, options, imageReceiver, type, quality, maxChunkSize)`
    - `sendCanvasObjectUrlInBackground(canvas, imageReceiver, type, quality, maxChunkSize)`
    - `sendImageInChunks(id, options, imageReceiver, type, quality, maxChunkSize)`
    - `sendCanvasInChunks(canvas, imageReceiver, type, quality, maxChunkSize)`
    - `replaceImageFromInputElementInBackground(id, inputElement, imageReceiver, fileIndex, maxChunkSize, revokePreviousBlobUrl = false)`
    - `replaceImageInBackground(id, imageStream, imageReceiver, maxChunkSize, revokePreviousBlobUrl = false)`
    - `readBlobInChunks(blob, imageReceiver, maxChunkSize)`
- **Modular Folder Structure (`Cropper.Blazor/Cropper/`)**:
  - `constants/cropperInteropConstants.ts`: centralized DOM tags, CSS selectors, attributes, event names, `[JSInvokable]` callback names, `CROPPER_ACTIVE_EVENT_KEYS` (`ready`, `cropStart`, `cropMove`, `cropEnd`, `crop`, `zoom`), 2D matrix indices, SignalR/default numeric constants, error message formatters, and case-insensitive `isBlobUrl`.
  - `commands/`:
    - `cropperCanvasInteropCommands.ts`: canvas action/drag mode, disable/enable, move handle behavior (default `select`, allowing selection count of zero).
    - `cropperDataInteropCommands.ts`: `getData`, `setData`, `getContainerData`, `getImageData`, `getCanvasData`, `setCanvasData`, `getCropBoxData`, `setCropBoxData`, `getCroppedCanvas`.
    - `cropperElementEventCommands.ts`: lazy `WeakMap`-tracked DOM event attachment/detachment for standalone custom elements (`subscribeEvent`, `unsubscribeEvent`) with per-`(element, eventType)` `requestAnimationFrame` coalescing for high-frequency `actionmove`, `action`, `change`, and `transform` events (keeping `actionstart`/`actionend` immediate) and `cancelAnimationFrame` on `unsubscribeEvent` or re-subscribe.
    - `cropperElementInteropCommands.ts`: direct element command invocation (`$rotate`, `$zoom`, `$transform`, `$move`, `$resize`, `$center`, `$reset`, `$clear`, `$render`, `$toCanvas`, plus `WeakMap`-tracked `canvasObserveResize` / `canvasUnobserveResize`) for standalone custom elements.
    - `cropperImageInteropCommands.ts`: image transform matrix, rotate, rotateTo, scale, scaleX, scaleY, move, moveTo, zoom, zoomTo, center, fit/contain/cover, opt-in `revokePreviousBlobUrl` replace.
    - `cropperSelectionInteropCommands.ts`: active & indexed selection CRUD (`createSelection`, `changeSelectionByIndex`, `zoomSelectionByIndex`, `setSelectionAspectRatioByIndex`, `setSelectionZoomableByIndex`, `setSelectionShape`, `setSelectionShapeByIndex`, `getSelectionCount`, `getSelectionsData`, `selectionToCanvas`, `selectionToCanvasByIndex`).
    - `cropperViewerInteropCommands.ts`: binds/updates/detaches `<cropper-viewer>` elements against active or indexed selections and manages per-viewer `ResizeObserver` cleanup (`unobserveViewerResize`).
  - `services/`:
    - `cropperBackgroundExports.ts`: non-blocking background canvas reference delivery, zero-copy Object URL exports (including single-hop selection Object URLs), chunked canvas streaming, orphan `blob:` auto-revocation, safe error callbacks, and background image replacement (`CropperBackgroundExports`).
    - `cropperDomEventBridge.ts`: DOM event wiring and cleanup across `<cropper-canvas>`, `<cropper-image>`, and `<cropper-selection>` elements; gates `.NET` event callbacks via `isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.*)` while keeping all DOM behavior listeners active, and calls `removeEventListener(..., capture)` + `cancelPendingDispatches(id)` on `unregisterEvents(id)`.
    - `cropperEventDispatcher.ts`: `requestAnimationFrame`-coalesced crop/move event dispatching (`dispatchThrottled`), `onCrop` payload signature deduplication, `cancelPendingDispatches(id)`, and zoom-limit enforcement (`CropperEventDispatcher`).
    - `cropperInstanceManager.ts`: `Map<CropperId, ...>` instance registry, `initCropper(id, image, optionsImage, imageObject?, activeEvents?)` accepting the optional 5th `activeEvents` argument, `ResizeObserver` wiring (`Options.Responsive`, tracked in `resizeCleanups`), rollback on failed init, and deterministic cleanup of all 6 runtime state maps on `destroy(id)` (background macrotasks use stateless `scheduleMacrotask(...)` sync wrappers with `try/catch`).
    - `cropperOptionsApplier.ts`: applies `CropperExtendedOptions` across all v2 custom elements and initializes preview viewers (`applyCropperOptions`, `getPreviewElements`).
  - `helpers/`:
    - `blob-helper.ts`: `calculateSmartChunkSize` (Base64-aware SignalR sizing with 256 B envelope reserve), `sendUint8ArrayChunks` (zero-copy `Uint8Array.subarray()` slicing), `sendSingleChunkAndComplete` (1-RTT), and `readBlobInChunks` (direct single-reader `blob.stream()` chunking with `reader.cancel()` on cancellation).
    - `cropper-url-image-helper.ts`: non-blocking `Response.blob()` streaming (`getImageUsingStreaming` / `getImageUsingStreamingInBackground`), zero-copy HTML input Object URL (`getObjectUrlFromInputElement` / `getImageFromInputElementInBackground`), unified `ImageReceiver` delivery (`sendTextToImageReceiver`), and `revokeObjectUrl` / `revokeObjectUrlFromElement`.
    - `cropperEventHelpers.ts`: pure DOM event normalization, `getJSEventData`, `getSyntheticSelectionChangeEvent` (dispatched by `CropperFacade.clear(id)` and `crop(id)`), sanitized original event extraction, rotation/clamp math, and canvas draw options.
    - `cropperResizeObserver.ts`: shared telescoping-ratio `ResizeObserver` engine (`observeCanvasElementResize`, `rescaleCropperElementsToCanvas`) used by both `<CropperComponent>` (`Options.Responsive`) and standalone `<CropperCanvas Responsive="true">`.
    - `cropperTemplateBuilder.ts`: pure HTML template and attribute builders for Cropper.js v2 custom elements (`buildCropperTemplate`, `getCanvasAction`, `getSelectionMoveAction`, `getResizeHandles`).
    - `dotNetInteropHelpers.ts`: safe `invokeMethodAsync` wrapper (`safeInvokeDotNetAsync`) preventing unhandled promise rejections when Blazor disposes mid-event.
- **Bundling (`webpack.config.js`)**:
  - Bundles `cropperJsInterop.ts` into `wwwroot/cropperJsInterop.min.js` + `.d.ts` declarations and `cropperjs` into `wwwroot/cropper.min.js`. No `cropper.min.css` is needed in v2 because Cropper.js v2 uses Shadow DOM.

---

## 3. C# Library Layer (`Cropper.Blazor/`)

- **`CropperComponent`** (`Components/Core/CropperComponent.razor*`):
  - Renders `<img>` or `<canvas>` (`CropperComponentType`), loads module lazily via `ICropperJsInterop`, initializes instance on image load via `GetEffectiveOptions()` (cloning `Options` without mutating user parameters and populating `[JsonIgnore] internal CropperActiveEvents? ActiveEvents` — passed as an optional 5th argument to `initCropper` instead of `[JsonInclude]` because `.NET 6`/`.NET 7` `System.Text.Json` throws `InvalidOperationException` on `[JsonInclude]` internal properties), supports smart in-place `Src` / `@bind-Src` replacement, and registers `CropperState`.
  - Partial files cleanly separate commands, canvas/image/selection/data operations, async queries, and `[JSInvokable]` event callbacks (each guarded by `IsDisposed`).
- **Declarative & Standalone Element Wrappers**:
  - `Components/Declarative/`: `CropperDeclarativeElementBase` (`ShouldRender() => false`, `IDisposable` cleanup) + `CropperCanvasElement`, `CropperImageElement`, `CropperSelectionElement`, `CropperGridElement`, `CropperCrosshairElement`, `CropperShadeElement`, `CropperHandleElement`, `CropperResizeHandleElement`.
  - `Components/Elements/`: `CropperElementBase` (`IAsyncDisposable`, lazy `HasDelegate`-gated DOM events, post-`await` `IsDisposed` unsubscribe rollback) + `CropperCanvas` (post-`await` `IsDisposed || !Responsive` observer rollback), `CropperImage`, `CropperSelection`, `CropperShade`, `CropperHandle`, `CropperGrid`, `CropperCrosshair`, `CropperViewer` (`DisposeAsync()` awaits `base.DisposeAsync()` before `UnobserveViewerResizeAsync`).
- **Live Preview & State**:
  - `CropperState`: shared state bridge connecting `CropperComponent` to one or more `CropperViewer` instances.
  - `CropperViewer`: renders `<cropper-viewer>` synced to active or indexed selection without taking snapshot data URLs.
- **Constants (`Cropper.Blazor/Constants/`)**:
  - Internal static constant classes (`CropperDomEvents`, `CropperInteropDefaults`, `CropperJsInteropMethods`, `CropperComponentInvokableMethods`, `CropperReceiverInvokableMethods`, `CropperErrorMessages`) eliminate magic strings and numbers across C# interop services and receivers.
- **Converters (`Cropper.Blazor/Converters/`)**:
  - Internal JSON converters (`ActionEventJsonConverter`, `EnumMemberJsonConverter<TEnum>`) under `namespace Cropper.Blazor.Converters;`.
- **Models (`Cropper.Blazor/Models/`)**:
  - Organized on disk into `Models/Enums/`, `Models/Data/`, and `Models/Options/` (including `CropperActiveEvents` and all 9 element option classes under `Models/Options/Elements/`) while preserving `namespace Cropper.Blazor.Models;` for zero breaking consumer changes.
- **Async Background Receivers (`Cropper.Blazor/Components/Receivers/`)**:
  - `CropperReceiverBase` (`IDisposable`): shared `CancellationTokenRegistration`, idempotent `Cancel()`/`Dispose()`, and completion cleanup.
  - `CroppedCanvasReceiver` (`CropperReceiverBase`): `[JSInvokable] ReceiveCanvasReference(IJSObjectReference)` wraps canvas in `CroppedCanvas` and delivers it via callback (with optional `onError` callback) or pull-based `GetCroppedCanvasAsync(CancellationToken)`. Supports `Cancel()` / `Dispose()` with immediate disposal of late-arriving `IJSObjectReference` handles.
  - `ImageReceiver` (`CropperReceiverBase`): receives `byte[]` chunks asynchronously via `ReceiveImageChunkAsync` (returning `ValueTask<bool>` to signal cancellation back to JS `reader.cancel()`) or single-RTT `CompleteImageTransferWithChunkAsync` into a bounded `SingleReader` `Channel<byte[]>` (`capacity: 32`, `BoundedChannelFullMode.Wait`). Exposes zero-allocation `GetObjectUrlAsync()` / `GetStringAsync()`, incremental `GetImageStreamAsync()`, zero-LOH `CopyToAsync(Stream)`, `GetImageChunkStreamAsync()`, and `Cancel()`.
- **Services & DI (`ServiceCollectionExtensions.AddCropper`)**:
  - Registers `ICropperJsInterop` (7 `partial interface` files + modular `CropperJsInterop.*.cs` implementations), `IUrlImageInterop` (`UrlImageInterop`), and `ICropperJsInteropOptions` (`CropperJsInteropOptions` for custom/IIS module path overrides).
  - `BaseJsInterop.IsBlazorServer` detects Blazor Server circuits and automatically applies a 30 KB (`30720` B) smart-chunking budget when `maximumReceiveChunkSize` is omitted.

---

## 4. Client & Documentation Architecture (`Client/`, `Cropper.Blazor.Client.Compiler/`)

- **Single Local Library**: `Client` directly references `../Cropper.Blazor/Cropper.Blazor.csproj`.
- **Routes**: `/` (Landing/Install), `/demo` (Interactive v2 Demo), `/examples/*` (Feature Examples), `/api/{name?}` (API Reference), `/migration` (v1-to-v2 Migration Guide), `/about`, `/releases`.
- **Component & Service Organization**:
  - `Client/Components/Demo/`: interactive Studio (`CropperDemo.razor` + partials + extracted settings panels `CanvasShadeSettingsPanel`, `ImageElementSettingsPanel`, `SelectionElementSettingsPanel`, `GuidesHandlesSettingsPanel`, `CroppedDimensionsSettings`, `ZoomRatioSettings`, `GetSetCropperData`, dialogs, and `CropperDemoAdvancedSelections`).
  - `Client/Models/`: canonical shared models (including `DocsSectionLink`).
  - `Client/Services/`: zero-dependency `IJSRuntime` `UserPreferencesService`, scoped DI `HttpClient` `GitHubApiClient`, non-`async void` `RenderQueueService`.
  - `Client/wwwroot/`: critical splash CSS inlined + non-localhost lazy `decode.min.js` in `index.html`, visibility-throttled `sw-registrator.js`, and web-optimized demo images (`<= 1440px`; multi-MB test fixtures live in `Cropper.Blazor.IntegrationTests/TestAssets/`).
- **Build & Deploy Pipeline**:
  1. `Docs.Compiler` (`Cropper.Blazor.Client.Compiler`) scans examples & XML docs to generate `Snippets.generated.cs`, `ApiDocs.generated.cs`, `DataContract.Sitemap.generated.cs`, `*ExampleCode.html`, and `NewFilesToBuild.txt`.
  2. `excubo.webcompiler` compiles `Styles/Cropper.Blazor.Client.scss` and minifies `wwwroot/*.js`.
  3. Blazor WebAssembly + `BlazorWasmPreRendering.Build` compiles the final client app (`InvariantGlobalization=true`, `BlazorEnableTimeZoneSupport=false`, Release-only `InvariantTimezone=true`), and `cd.yml` updates service-worker hashes via `.github/linters/update-sw-hashes.cjs`.

