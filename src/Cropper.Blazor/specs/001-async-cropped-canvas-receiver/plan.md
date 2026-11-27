# Implementation Plan: Async Background CroppedCanvasReceiver Interop

- **Feature ID**: `001-async-cropped-canvas-receiver`
- **Spec Reference**: `./spec.md`
- **Mode**: `feature-per-feature`

---

## 1. Constitution Compliance Check

- [x] Modular command classes (`CropperDataInteropCommands`, `CropperSelectionInteropCommands`, `CropperDecorator`)
- [x] Eliminates synchronous blocking `toDataURL` from all `.ts` library files
- [x] Uses `CroppedCanvasReceiver` + `ImageReceiver` (`canvas.toBlob` + `readBlobInChunks`)
- [x] Preserves XML docs, Arrange-Act-Assert unit tests, and Vitest test placement

## 2. Architecture & Affected Layers

### 2.1 TypeScript Interop (`Cropper.Blazor/Cropper/`)
- `cropperDataInteropCommands.ts`: Remove `getCroppedCanvasDataURL`. Keep `getCroppedCanvas` returning `Promise<HTMLCanvasElement>` via `selection.$toCanvas(...)`.
- `cropperSelectionInteropCommands.ts`: Remove `selectionToCanvasDataURL`. Add `selectionToCanvas(id, options)` returning `Promise<HTMLCanvasElement>`, alongside `selectionToCanvasByIndex(id, index, options)`.
- `cropperJsInterop.ts`:
  - Remove `getCroppedCanvasDataURL` and `selectionToCanvasDataURL`.
  - Add `getSelectionCanvasInBackground(id, options, dotNetCanvasReceiverRef)` using deferred `setTimeout` + `DotNet.createJSObjectReference(canvas)` + `ReceiveCanvasReference`.
  - Add `getSelectionCanvasByIndexInBackground(id, index, options, dotNetCanvasReceiverRef)` using deferred `setTimeout` + null-guard + `ReceiveCanvasReference`.
  - Add `sendCanvasInChunks(canvas, dotNetImageReceiverRef, type?, encoderOptions?, maximumReceiveChunkSize?)` using deferred `setTimeout` + `canvas.toBlob` + `readBlobInChunks`.
  - Update `sendImageInChunks` to reuse `sendCanvasInChunks` / `canvas.toBlob` + `readBlobInChunks`.
- `types/components/cropped-canvas-receiver.custom.d.ts`: Keep `ReceiveCanvasReference(canvasRef: HTMLCanvasElement): void | Promise<void>`.

### 2.2 C# Library (`Cropper.Blazor/`)
- `Components/CroppedCanvasReceiver.cs`: Make `CroppedCanvas` nullable (`CroppedCanvas?`), make `ReceiveCanvasReference` return `Task` and guard `_onReceive` against null.
- `Services/ICropperJsInterop.cs` & `Services/CropperJsInterop.Queries.cs`:
  - Remove `GetCroppedCanvasDataURLAsync` and `GetSelectionCanvasDataURLAsync`.
  - Add `GetSelectionCanvasInBackgroundAsync(...)`, `GetSelectionCanvasByIndexInBackgroundAsync(...)`, and `SendCanvasInChunksAsync(...)` (streams a `CroppedCanvas` into `ImageReceiver`).
- `Components/CropperComponent.razor.Queries.cs` & `Components/CropperComponent.razor.SelectionCommands.cs`:
  - Remove `GetCroppedCanvasDataURLAsync` and `GetSelectionCanvasDataURLAsync`.
  - Add `GetSelectionCanvasInBackgroundAsync(...)`, `GetSelectionCanvasByIndexInBackgroundAsync(...)`, and `GetCroppedCanvasDataInBackgroundAsync(CroppedCanvas, ...)`.
  - Mark `GetSelectionCanvasReferenceByIndexAsync` `[Obsolete]` recommending `GetSelectionCanvasByIndexInBackgroundAsync`.

### 2.3 Client & Docs (`Client/`)
- `Client/Pages/CropperDemo.razor.cs` & `CropperDemo.razor`: Switch `GetSelectionCanvasDataUrlAsync`, `GetCroppedCanvasDataURL`, `GetCroppedCanvasData`, `GetCroppedCanvasDataByPolygonFilter`, and `GetCroppedCanvasInBackgroundAsync` to use `CroppedCanvasReceiver` + `GetCroppedCanvasDataInBackgroundAsync` / `ImageReceiver` async background flows.
- `Client/Pages/Crop/Examples/*` & `Client/Pages/Crop/CropPage.razor`: Update examples (`BasicCropExample`, `AdvancedCropExample`, `PrepareImageBeforeUploadToServerExample`, `CropRoundImageExample`, `CropPolygonImageExample`, `CropPage`) so none call removed `GetCroppedCanvasDataURLAsync` and all showcase the async background receiver flow cleanly.
- `Client/Pages/CropperJsApi/Examples/CropperJsApiCanvasExportExample.razor` & `CropperJsApiExamplesPage.razor`: Update to `GetSelectionCanvasInBackgroundAsync` + `CroppedCanvasReceiver` + `ImageReceiver`.

### 2.4 Tests
- `Cropper.Blazor/Cropper/cropperJsInterop.coverage.test.ts`: Update tests for removed `toDataURL` methods, add coverage for `getSelectionCanvasInBackground`, `getSelectionCanvasByIndexInBackground`, `sendCanvasInChunks`, and fix the 2 stale assertions (`getLimitedSelection` and `pendingViewer`).
- `Cropper.Blazor.UnitTests/Services/CropperJsInterop_Should.cs` & `Components/CropperComponent_Should.cs` & `Components/CroppedCanvasReceiver_Should.cs`: Update tests for new async receiver methods and remove tests for deleted `toDataURL` methods.

