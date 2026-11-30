# Cropper.Blazor System Architecture

This document describes the layered architecture of `Cropper.Blazor` (wrapping Cropper.js v2.3.1) across TypeScript interop, C# Blazor components/services, and the documentation/demo client.

---

## 1. High-Level Layer Diagram

```text
+-------------------------------------------------------------------+
| Client Blazor WebAssembly Docs & Demo (Client/)                   |
| - Pages/Index.razor, CropperDemo.razor, MigrationGuidePage.razor  |
| - Examples/*, API Docs (Docs.Compiler), MudBlazor UI              |
+-------------------------------------------------------------------+
                                 |
                                 v
+-------------------------------------------------------------------+
| Cropper.Blazor C# Library (Cropper.Blazor/)                       |
| - Components: CropperComponent (partial), CropperViewer,          |
|   CropperState, Element Wrappers (Canvas/Image/Selection/...)     |
| - Receivers: CroppedCanvasReceiver, ImageReceiver, CroppedCanvas  |
| - Services: ICropperJsInterop / CropperJsInterop, IUrlImageInterop|
| - Models & Events: Element Options, Enums, JSEventData<T>         |
+-------------------------------------------------------------------+
                                 | IJSObjectReference / DotNetObjectReference
                                 v
+-------------------------------------------------------------------+
| TypeScript Interop Layer (Cropper.Blazor/Cropper/)                |
| - CropperDecorator (cropperJsInterop.ts)                          |
| - Command Classes:                                                |
|   * CropperCanvasInteropCommands                                  |
|   * CropperImageInteropCommands                                   |
|   * CropperSelectionInteropCommands                               |
|   * CropperDataInteropCommands                                    |
|   * CropperViewerInteropCommands                                  |
| - Helpers: blob-helper.ts, cropper-url-image-helper.ts            |
+-------------------------------------------------------------------+
                                 |
                                 v
+-------------------------------------------------------------------+
| Cropper.js v2 Custom Elements (Shadow DOM)                        |
| cropper-canvas | cropper-image | cropper-selection | cropper-grid |
| cropper-shade | cropper-handle | cropper-crosshair |cropper-viewer|
+-------------------------------------------------------------------+
```

---

## 2. TypeScript Interop Layer (`Cropper.Blazor/Cropper/`)

- **`cropperJsInterop.ts` (`CropperDecorator`)**:
  - Manages active cropper instances in a map keyed by `CropperId` (`Guid` string).
  - Initializes Cropper.js v2 custom elements (`cropper-canvas`, `cropper-image`, `cropper-shade`, `cropper-handle`, `cropper-selection`, `cropper-grid`, `cropper-crosshair`) from `Options` and wires DOM events back to `DotNetObjectReference<ICropperComponentBase>` with `correlationId`.
  - Exposes non-blocking background canvas, zero-copy Object URL, replacement, and smart-chunk-streaming methods:
    - `getCroppedCanvasInBackground(id, options, receiver)`
    - `getSelectionCanvasInBackground(id, options, receiver)`
    - `getSelectionCanvasByIndexInBackground(id, index, options, receiver)`
    - `sendCroppedCanvasObjectUrlInBackground(id, options, imageReceiver, type, quality, maxChunkSize)`
    - `sendCanvasObjectUrlInBackground(canvas, imageReceiver, type, quality, maxChunkSize)`
    - `sendImageInChunks(id, options, imageReceiver, type, quality, maxChunkSize)`
    - `sendCanvasInChunks(canvas, imageReceiver, type, quality, maxChunkSize)`
    - `replaceImageFromInputElementInBackground(id, inputElement, imageReceiver, fileIndex, maxChunkSize)`
    - `replaceImageInBackground(id, imageStream, imageReceiver, maxChunkSize)`
    - `readBlobInChunks(blob, imageReceiver, maxChunkSize)`
- **Command & Support Modules**:
  - `cropperBackgroundExports.ts`: non-blocking background canvas reference delivery, Object URL exports, chunked canvas streaming, and background image replacement (`CropperBackgroundExports`).
  - `cropperTemplateBuilder.ts`: pure HTML template and attribute builders for Cropper.js v2 custom elements (`buildCropperTemplate`, `getCanvasAction`, `getSelectionMoveAction`, `getResizeHandles`).
  - `cropperEventHelpers.ts`: pure DOM event normalization, `getJSEventData`, sanitized original event extraction, rotation/clamp math, and canvas draw options.
  - `cropperCanvasInteropCommands.ts`: canvas action/drag mode, disable/enable, move handle behavior (default `select`, allowing selection count of zero).
  - `cropperImageInteropCommands.ts`: image transform matrix, rotate, rotateTo, scale, scaleX, scaleY, move, moveTo, zoom, zoomTo, center, fit/contain/cover.
  - `cropperSelectionInteropCommands.ts`: active & indexed selection CRUD (`createSelection`, `changeSelectionByIndex`, `setSelectionShape`, `setSelectionShapeByIndex`, `getSelectionCount`, `getSelectionsData`, `selectionToCanvas`, `selectionToCanvasByIndex`), selection limits.
  - `cropperDataInteropCommands.ts`: `getData`, `setData`, `getContainerData`, `getImageData`, `getCanvasData`, `setCanvasData`, `getCropBoxData`, `setCropBoxData`, `getCroppedCanvas` (internal helper consumed by async receivers).
  - `cropperViewerInteropCommands.ts`: binds/updates/detaches `<cropper-viewer>` elements against active or indexed selections.
- **Helpers**:
  - `helpers/blob-helper.ts`: `calculateSmartChunkSize` (Base64-aware SignalR sizing with 256 B envelope reserve), `sendUint8ArrayChunks` (zero-copy `Uint8Array.subarray()` slicing), and `readBlobInChunks` (direct single-reader `blob.stream()` chunking to `ImageReceiver`).
  - `helpers/cropper-url-image-helper.ts`: non-blocking chunked `ReadableStream` (`getImageUsingStreaming` / `getImageUsingStreamingInBackground`), zero-copy HTML input Object URL (`getObjectUrlFromInputElement` / `getImageFromInputElementInBackground`), unified `ImageReceiver` delivery (`sendTextToImageReceiver`), and `revokeObjectUrl` / `revokeObjectUrlFromElement`.
- **Bundling (`webpack.config.js`)**:
  - Bundles `cropperJsInterop.ts` into `wwwroot/cropperJsInterop.min.js` + `.d.ts` declarations and `cropperjs` into `wwwroot/cropper.min.js`. No `cropper.min.css` is needed in v2 because Cropper.js v2 uses Shadow DOM.

---

## 3. C# Library Layer (`Cropper.Blazor/`)

- **`CropperComponent`** (`Components/CropperComponent.razor*`):
  - Renders `<img>` or `<canvas>` (`CropperComponentType`), loads module lazily via `ICropperJsInterop`, initializes instance on image load, and registers `CropperState`.
  - Partial files cleanly separate commands, canvas/image/selection/data operations, async queries, and `[JSInvokable]` event callbacks.
- **Declarative Element Wrappers**:
  - `CropperCanvas` / `CropperCanvasElement`, `CropperImage` / `CropperImageElement`, `CropperSelection` / `CropperSelectionElement`, `CropperGrid` / `CropperGridElement`, `CropperCrosshair` / `CropperCrosshairElement`, `CropperShade` / `CropperShadeElement`, `CropperHandle` / `CropperHandleElement`, `CropperResizeHandleElement`.
- **Live Preview & State**:
  - `CropperState`: shared state bridge connecting `CropperComponent` to one or more `CropperViewer` instances.
  - `CropperViewer`: renders `<cropper-viewer>` synced to active or indexed selection without taking snapshot data URLs.
- **Async Background Receivers**:
  - `CroppedCanvasReceiver`: `[JSInvokable] ReceiveCanvasReference(IJSObjectReference)` wraps canvas in `CroppedCanvas` and delivers it via callback or pull-based `GetCroppedCanvasAsync()` without blocking the browser UI thread.
  - `ImageReceiver`: receives `byte[]` chunks asynchronously via `ReceiveImageChunkAsync` into a `SingleReader` `Channel<byte[]>`, signals completion (`CompleteImageTransfer`) or errors (`HandleImageProcessingError` -> `ImageProcessingException`), and exposes `GetImageStreamAsync()` (incremental async enumerable), `CopyToAsync(Stream)` (zero-LOH streaming directly to disk/network/hasher), and `GetImageChunkStreamAsync()`.
- **Services & DI (`ServiceCollectionExtensions.AddCropper`)**:
  - Registers `ICropperJsInterop` (modular partials: `CropperJsInterop.cs`, `CropperJsInterop.Commands.cs`, `CropperJsInterop.ImageCommands.cs`, `CropperJsInterop.SelectionCommands.cs`, `CropperJsInterop.ViewerCommands.cs`), `IUrlImageInterop` (`UrlImageInterop`), and `ICropperJsInteropOptions` (`CropperJsInteropOptions` for custom/IIS module path overrides).
  - `BaseJsInterop.IsBlazorServer` detects Blazor Server circuits and automatically applies a 30 KB (`30720` B) smart-chunking budget when `maximumReceiveChunkSize` is omitted.

---

## 4. Client & Documentation Architecture (`Client/`, `Cropper.Blazor.Client.Compiler/`)

- **Single Local Library**: `Client` directly references `../Cropper.Blazor/Cropper.Blazor.csproj`.
- **Routes**: `/` (Landing/Install), `/demo` (Interactive v2 Demo), `/examples/*` (Feature Examples), `/api/{name?}` (API Reference), `/migration` (v1-to-v2 Migration Guide), `/about`, `/releases`.
- **Build Pipeline**:
  1. `Docs.Compiler` (`Cropper.Blazor.Client.Compiler`) scans examples & XML docs to generate `Snippets.generated.cs`, `DocStrings.generated.cs`, `*ExampleCode.html`, and `NewFilesToBuild.txt`.
  2. `excubo.webcompiler` compiles `Styles/Cropper.Blazor.Client.scss` and minifies `wwwroot/*.js`.
  3. Blazor WebAssembly + `BlazorWasmPreRendering.Build` compiles the final client app.

