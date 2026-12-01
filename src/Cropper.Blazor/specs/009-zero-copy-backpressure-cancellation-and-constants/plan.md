# Plan: Feature 009 — Zero-Copy Background Hardening, Cancellation & Constants

## Architecture

1. **Constants Layer**
   - TypeScript: `Cropper.Blazor/Cropper/cropperInteropConstants.ts` holds `BLOB_URL_PREFIX`, `isBlobUrl`, SignalR Base64 chunking constants, receiver callback method names (`IMAGE_RECEIVER_METHODS`, `CANVAS_RECEIVER_METHODS`), cropper event names, and template defaults.
   - C#: `Cropper.Blazor/Constants/` (`CropperInteropDefaults`, `CropperJsInteropMethods`, `CropperReceiverInvokableMethods`, `CropperErrorMessages`) eliminates hardcoded strings/numbers across `BaseJsInterop`, `UrlImageInterop`, `CropperJsInterop.*`, `ImageReceiver`, `CroppedCanvasReceiver`, and `CropperComponent.*`.
2. **Revocation Parity**
   - `UrlImageInterop.RevokeObjectUrlFromElementAsync` fast-paths on `string.IsNullOrEmpty(element.Id)` and handles circuit teardown exceptions (`JSDisconnectedException`, `TaskCanceledException`, `ObjectDisposedException`).
   - `CropperUrlImageHelper.revokeObjectUrl` and `revokeObjectUrlFromElement` both validate case-insensitive `isBlobUrl(src)` before scheduling `URL.revokeObjectURL`.
3. **Bounded Backpressure, End-to-End Cancellation & Zero-Leak Disposal**
   - `ImageReceiver` implements `IDisposable`, uses a bounded `Channel<byte[]>` (`capacity: 32`), registers `CancellationToken`, returns `ValueTask<bool>` from `ReceiveImageChunkAsync` & `CompleteImageTransferWithChunkAsync`, and adds zero-allocation `GetObjectUrlAsync` / `GetStringAsync`.
   - `CroppedCanvasReceiver` implements `IDisposable`, registers `CancellationToken`, disposes late-arriving `IJSObjectReference` on cancel/dispose, avoids `UnobservedTaskException` in callback mode, and supports optional `onError`.
   - JS `readBlobInChunks` / `sendUint8ArrayChunks` / `sendTextToImageReceiver` / `CropperBackgroundExports` check `false` return to abort + `reader.cancel()`, revoke orphaned `blob:` URLs on cancel/error, and wrap error notifications in `safeNotifyReceiverError`.
4. **Zero-Copy Throughput & Single-Hop Multi-Selection**
   - `sendTextToImageReceiver` uses single-RTT `CompleteImageTransferWithChunk` when encoded text fits in 1 chunk.
   - `getImageUsingStreaming` uses `new Response(readableStream).blob()` when available with reader fallback.
   - `ReplaceInBackgroundAsync` & `ReplaceFromInputElementInBackgroundAsync` support opt-in `bool revokePreviousBlobUrl = false` (v1-compatible default).
   - Add `GetSelectionCanvasObjectUrlInBackgroundAsync` and `GetSelectionCanvasObjectUrlByIndexInBackgroundAsync` for 1-hop zero-copy multi-selection previews.

