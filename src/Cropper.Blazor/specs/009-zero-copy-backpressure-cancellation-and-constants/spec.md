# Feature 009: Zero-Copy Background Hardening, End-to-End Cancellation & Interop Constants

## Summary

Harden Cropper.Blazor's non-blocking background and zero-copy pipelines with true bounded backpressure, end-to-end cancellation propagation across the JS/.NET boundary, leak-free disposal, single-RTT Object URL delivery, `RevokeObjectUrlFromElementAsync` parity, opt-in `revokePreviousBlobUrl` on in-place replace, single-hop multi-selection Object URL exports, and centralized C#/TypeScript interop constant modules.

## Functional Requirements

1. **Centralized Constants (C# & TypeScript)**:
   - Eliminate scattered magic strings and numbers across C# interop/receiver classes (`Cropper.Blazor/Constants/`) and TypeScript runtime modules (`Cropper.Blazor/Cropper/cropperInteropConstants.ts`).
2. **`RevokeObjectUrlFromElementAsync` & `RevokeObjectUrlAsync` Parity**:
   - Guard uninitialized `default(ElementReference)` in C# (`string.IsNullOrEmpty(element.Id)`) with zero JS interop.
   - Use shared case-insensitive `blob:` prefix checks in both C# (`CropperInteropDefaults.BlobUrlPrefix`) and TS (`isBlobUrl`).
   - Catch `JSDisconnectedException`, `TaskCanceledException`, and `ObjectDisposedException` cleanly during circuit disposal.
3. **Bounded Backpressure, End-to-End Cancellation & Zero Leaks**:
   - `ImageReceiver` uses a bounded channel (`DefaultImageReceiverChannelCapacity = 32`), implements `IDisposable`, and registers the caller's `CancellationToken` (disposing the registration on completion).
   - `[JSInvokable("ReceiveImageChunk")]` and `[JSInvokable("CompleteImageTransferWithChunk")]` return `ValueTask<bool>` (`false` when canceled/disposed); JS immediately cancels `ReadableStreamDefaultReader` and revokes any newly created orphaned `blob:` URL.
   - `CroppedCanvasReceiver` implements `IDisposable`, registers the caller's `CancellationToken`, immediately disposes any late-arriving `IJSObjectReference` after cancel/dispose, and supports optional `onError` without causing `UnobservedTaskException`.
   - JS background callbacks guard all `HandleImageProcessingError` / `HandleCanvasProcessingError` invokes against disposed receivers.
4. **Zero-Copy Throughput & Ergonomics**:
   - `ImageReceiver.GetObjectUrlAsync(CancellationToken)` / `GetStringAsync(CancellationToken)` decodes single-chunk UTF-8 payloads without intermediate `MemoryStream` / `.ToArray()` allocations.
   - `sendTextToImageReceiver` delivers single-chunk payloads in 1 RTT via `CompleteImageTransferWithChunk`.
   - `getImageUsingStreaming` uses native `new Response(readableStream).blob()` when available, with reader fallback.
   - `ReplaceFromInputElementInBackgroundAsync` and `ReplaceInBackgroundAsync` accept `bool revokePreviousBlobUrl = false` (opt-in, preserving v1 default behavior).
   - Add single-hop `GetSelectionCanvasObjectUrlInBackgroundAsync` and `GetSelectionCanvasObjectUrlByIndexInBackgroundAsync`.

## Acceptance Criteria

- 100% Stmts/Branch/Funcs/Lines Vitest coverage across all 11 runtime TypeScript files.
- 0 ESLint errors/warnings and 0 `tsc --noEmit` errors.
- 100% C# unit tests passing across `net6.0`–`net11.0`, `Codecov` 5/5 passing, `Client` & `Demo` builds passing.
- Docs (`README.md`, `NuGet_README.md`, `docs/async-canvas-receivers.md`, `docs/migration-v1-to-v2.md`, `Client` examples & `MigrationGuidePage.razor`) updated.

