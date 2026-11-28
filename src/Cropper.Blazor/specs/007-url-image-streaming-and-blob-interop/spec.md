# Feature Specification: 007 — URL Image Streaming, Blob Interop & DI Configuration

**Feature ID**: `007-url-image-streaming-and-blob-interop`  
**Mode**: Feature-per-Feature  
**Status**: Implemented & Verified  
**Governing Docs**: [Constitution](../../.specify/memory/constitution.md), [Architecture](../../.specify/memory/architecture.md)

---

## 1. Summary & Goals

Provide clean, dedicated services for streaming `IBrowserFile` images into browser Object URLs (`IUrlImageInterop`), revoking Object URLs to avoid memory leaks, decoding Data URLs on the server/client (`DataUrlDecoder`), handling streaming errors (`ImageProcessingException`), and overriding JS module paths for IIS/sub-path hosting (`CropperJsInteropOptions` + `AddCropper`).

## 2. User Stories & Acceptance Scenarios

### US-1: Dedicated `IUrlImageInterop` Service (Unified `ImageReceiver` & Zero-Copy Input)
- **As a** developer, **I want** to inject `IUrlImageInterop` directly to call zero-copy `GetImageFromInputElementInBackgroundAsync(ElementReference)` or chunked `GetImageUsingStreamingInBackgroundAsync(IBrowserFile / Stream)` (returning `ImageReceiver`) and `RevokeObjectUrlAsync(url)` without redundant obsolete shims on `CropperComponent` or `ICropperJsInterop`.
- **Acceptance**:
  1. `UrlImageInterop` supports zero-copy `<InputFile>` `ElementReference` (`URL.createObjectURL(input.files[fileIndex])`) and chunked `DotNetStreamReference` → `ReadableStream` (`cropper-url-image-helper.ts`), delivering the UTF-8 Object URL via `ImageReceiver`.
  2. `RevokeObjectUrlAsync` calls `URL.revokeObjectURL` cleanly.
  3. Removed obsolete `CropperComponent.GetImageUsingStreamingAsync`, `CropperComponent.RevokeObjectUrlAsync`, `IUrlImageInterop.GetImageUsingStreamingAsync`, `ImageUrlReceiver`, `ICropperJsInterop : IUrlImageInterop`, and `CropperJsInterop.UrlImageInterop.cs`.

### US-2: DataUrlDecoder & Chunked Blob Streaming Helpers
- **As a** developer, **I want** `DataUrlDecoder.Decode(dataUrl)` to parse media type and Base64 payload reliably, and `blob-helper.ts` (`readBlobInChunks`) to stream blobs safely with optional `maximumReceiveChunkSize`.
- **Acceptance**:
  1. Invalid Data URL strings throw `ArgumentException` with a clear diagnostic message.
  2. Invalid chunk sizes (`<= 0`) throw `ArgumentOutOfRangeException`.
  3. JS transfer errors propagate as `ImageProcessingException`.

### US-3: DI Registration & Custom Module Path Override
- **As a** developer deploying to IIS or custom sub-paths, **I want** `services.AddCropper(...)` to accept `CropperJsInteropOptions` to override internal or full global JS module paths.
- **Acceptance**:
  1. `ServiceCollectionExtensions.AddCropper` registers `ICropperJsInterop`, `IUrlImageInterop`, and `ICropperJsInteropOptions`.
  2. `BaseJsInterop` resolves custom module paths via `UriExtensions`.

## 3. Edge Cases
- Disposing `UrlImageInterop` or `CropperJsInterop` before module load completes: handles lazy `ValueTask` cleanup safely.
- Large image files exceeding SignalR default 32KB message size: chunking via `maximumReceiveChunkSize` avoids hub disconnects.

