# Feature Specification: Async Background CroppedCanvasReceiver Interop

- **Feature ID**: `001-async-cropped-canvas-receiver`
- **Mode**: `feature-per-feature`
- **Status**: `In Progress`
- **Constitution Alignment**: Verified against `.specify/memory/constitution.md`

---

## 1. Problem Statement & Motivation

In `Cropper.Blazor/Cropper/cropperJsInterop.ts`, `cropperDataInteropCommands.ts`, and `cropperSelectionInteropCommands.ts`, legacy `toDataURL` methods (`getCroppedCanvasDataURL`, `selectionToCanvasDataURL`) synchronously encode canvas bitmaps on the main browser thread via `canvas.toDataURL(...)`. On large images or mobile devices, synchronous encoding freezes UI rendering and input handling.

Cropper.Blazor already establishes an asynchronous non-blocking background receiver architecture (`CroppedCanvasReceiver` + `ImageReceiver` with `canvas.toBlob` and `readBlobInChunks`). All TypeScript interop canvas/selection export flows and Client demo consumers must migrate to this non-blocking background pattern.

## 2. User Stories & Scenarios

### US-1: Receive Cropped & Selection Canvases Asynchronously Without Blocking UI (Priority: P1)
- **As a** Blazor developer using `CropperComponent`,
- **I want** cropped canvas and selection canvas retrieval to run asynchronously in the background via `CroppedCanvasReceiver`,
- **So that** the UI thread stays responsive while canvases are generated and transferred.

**Acceptance Scenarios:**
1. **Given** an initialized `CropperComponent`, **When** `GetCroppedCanvasInBackgroundAsync` or `GetSelectionCanvasInBackgroundAsync` is called, **Then** JavaScript schedules canvas generation asynchronously (`setTimeout(..., 0)`), creates a JS object reference, and invokes `ReceiveCanvasReference` on `CroppedCanvasReceiver`.
2. **Given** multiple selections exist, **When** `GetSelectionCanvasByIndexInBackgroundAsync` is called for a valid index, **Then** the indexed selection canvas is generated asynchronously and delivered to `CroppedCanvasReceiver.ReceiveCanvasReference`.
3. **Given** an out-of-range selection index, **When** `GetSelectionCanvasByIndexInBackgroundAsync` is called, **Then** no invalid canvas reference is passed and no unhandled exception crashes the app.

### US-2: Stream Received `CroppedCanvas` Data Without `toDataURL` (Priority: P1)
- **As a** Blazor developer holding a `CroppedCanvas` received from `CroppedCanvasReceiver`,
- **I want** a non-blocking method to stream that canvas as chunked `Blob` bytes via `ImageReceiver`,
- **So that** I can display, decode, or upload the cropped image without invoking blocking `canvas.toDataURL`.

**Acceptance Scenarios:**
1. **Given** a `CroppedCanvas` reference delivered to `CroppedCanvasReceiver`, **When** `GetCanvasDataInBackgroundAsync` / `sendCanvasInChunks` is called with MIME type, quality, and optional chunk size, **Then** JavaScript converts the canvas asynchronously via `canvas.toBlob` and streams chunks to `ImageReceiver`.
2. **Given** invalid quality (`< 0` or `> 1`) or non-positive `maximumReceiveChunkSize`, **Then** .NET throws `ArgumentException` / `ArgumentOutOfRangeException` before invoking JS interop.

### US-3: Client Demo & Docs Examples Support Async Receiver Flows (Priority: P2)
- **As a** user exploring the Cropper.Blazor demo and documentation site,
- **I want** all cropping actions in `CropperDemo` and docs examples to use the async background receiver pattern,
- **So that** every example reflects best practices and never freezes the browser.

## 3. Functional Requirements

- **FR-001**: Remove synchronous `canvas.toDataURL(...)` calls from `Cropper.Blazor/Cropper/**/*.ts` (`cropperDataInteropCommands.ts`, `cropperSelectionInteropCommands.ts`, `cropperJsInterop.ts`).
- **FR-002**: Provide non-blocking `CroppedCanvasReceiver` interop methods:
  - `getCroppedCanvasInBackground(id, options, dotNetCanvasReceiverRef)`
  - `getSelectionCanvasInBackground(id, options, dotNetCanvasReceiverRef)`
  - `getSelectionCanvasByIndexInBackground(id, index, options, dotNetCanvasReceiverRef)`
- **FR-003**: Provide `sendCanvasInChunks(canvas, dotNetImageReceiverRef, type?, encoderOptions?, maximumReceiveChunkSize?)` in `CropperDecorator` and corresponding `ICropperJsInterop` / `CropperComponent` methods.
- **FR-004**: Update `CroppedCanvasReceiver` so `ReceiveCanvasReference` handles async callbacks safely and exposes nullable `CroppedCanvas?` without CS8618 warnings.
- **FR-005**: Update `CropperDemo`, `CropPage` examples, and `CropperJsApiCanvasExportExample` to use `CroppedCanvasReceiver` / `ImageReceiver` async background flows.

## 4. Non-Functional Requirements

- **NFR-001**: Zero occurrences of `.toDataURL(` in `Cropper.Blazor/Cropper/**/*.ts` production source files.
- **NFR-002**: Full XML documentation on all new/updated public C# members (`CS1591`, `CS1572`, `CS1573` clean).
- **NFR-003**: Vitest coverage tests, Vitest unit tests, and C# xUnit/bUnit tests updated and passing.

