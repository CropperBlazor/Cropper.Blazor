# Asynchronous Canvas & Image Receivers in Cropper.Blazor

Cropper.Blazor v2 replaces synchronous, UI-blocking `HTMLCanvasElement.toDataURL(...)` calls and blocking file-replacement roundtrips with two complementary non-blocking background receivers:

1. **`CroppedCanvasReceiver`** — receives an `HTMLCanvasElement` JS reference asynchronously (`CroppedCanvas`) for custom JS post-processing or deferred encoding.
2. **`ImageReceiver`** — a unified pull-based `Channel<byte[]>` receiver for all non-blocking JS→.NET transfers:
   - Encoded image bytes (`canvas.toBlob(...)` → `readBlobInChunks`) so neither the browser main thread nor Blazor Server's SignalR hub is blocked.
   - Browser Object URLs (`blob:...`) created off the UI thread via zero-copy `<InputFile>` `ElementReference` (`GetImageFromInputElementInBackgroundAsync` / `ReplaceFromInputElementInBackgroundAsync`) or chunked `ReadableStream` streaming (`GetImageUsingStreamingInBackgroundAsync` / `ReplaceInBackgroundAsync`).

---

## 1. Choosing the Right Method

| Method | Underlying JS Interop | Receiver | Best For |
| :--- | :--- | :--- | :--- |
| `CropperComponent.GetCroppedCanvasObjectUrlInBackgroundAsync(...)` | `cropper.sendCroppedCanvasObjectUrlInBackground` | `ImageReceiver` | **Zero-copy 1-RTT** cropped image export (`blob:` URL via `GetObjectUrlAsync()`) for `<img src>` previews & downloads |
| `CropperComponent.GetSelectionCanvasObjectUrlInBackgroundAsync(...)` | `cropper.sendSelectionCanvasObjectUrlInBackground` | `ImageReceiver` | **Single-hop zero-copy** active selection `blob:` URL without an intermediate `CroppedCanvas` reference |
| `CropperComponent.GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(...)` | `cropper.sendSelectionCanvasObjectUrlByIndexInBackground` | `ImageReceiver` | **Single-hop zero-copy** indexed selection `blob:` URL in multi-selection mode |
| `CropperComponent.GetCanvasObjectUrlInBackgroundAsync(CroppedCanvas, ...)` | `cropper.sendCanvasObjectUrlInBackground` | `ImageReceiver` | **Zero-copy 1-RTT** `blob:` URL export from any received `CroppedCanvas` without transferring image bytes |
| `CropperComponent.GetCroppedCanvasDataInBackgroundAsync(...)` | `cropper.sendImageInChunks` | `ImageReceiver` | Bounded-backpressure chunked export to `CopyToAsync(Stream)` / `MemoryStream`; auto-chunked for Blazor Server |
| `CropperComponent.GetCanvasInBackgroundAsync(...)` | `cropper.getCanvasInBackground` | `CroppedCanvasReceiver` | Exporting the full `<cropper-canvas>` element asynchronously for custom JS post-processing (pull or callback with optional `onError`) |
| `CropperComponent.GetCroppedCanvasInBackgroundAsync(...)` | `cropper.getCroppedCanvasInBackground` | `CroppedCanvasReceiver` | Custom canvas post-processing (ellipse, polygon, watermark) via pull (`GetCroppedCanvasAsync`) or callback (`onReceive`, optional `onError`) |
| `CropperComponent.GetSelectionCanvasInBackgroundAsync(...)` | `cropper.getSelectionCanvasInBackground` | `CroppedCanvasReceiver` | Exporting the active `cropper-selection` element asynchronously (with optional `onError`) |
| `CropperComponent.GetSelectionCanvasByIndexInBackgroundAsync(...)` | `cropper.getSelectionCanvasByIndexInBackground` | `CroppedCanvasReceiver` | Exporting a specific selection by index in multi-selection mode (with optional `onError`) |
| `CropperComponent.GetCanvasDataInBackgroundAsync(CroppedCanvas, ...)` | `cropper.sendCanvasInChunks` | `ImageReceiver` | Streaming raw bytes from any received `CroppedCanvas` without calling `toDataURL` |
| `IUrlImageInterop.GetImageFromInputElementInBackgroundAsync(...)` | `cropperUrlImageHelper.getImageFromInputElementInBackground` | `ImageReceiver` | **Zero-copy 1-RTT** Object URL from `<InputFile>` (`ElementReference`) — 0 bytes transferred on WASM & Server |
| `IUrlImageInterop.GetImageUsingStreamingInBackgroundAsync(...)` | `cropperUrlImageHelper.getImageUsingStreamingInBackground` | `ImageReceiver` | Non-blocking synchronous-claim `imageStream.stream()` (`ReadableStream.getReader()`) streaming import to Object URL |
| `IUrlImageInterop.ReadInputFileInChunksInBackgroundAsync(...)` | `cropperUrlImageHelper.readInputFileInChunksInBackground` | `ImageReceiver` | Bounded-backpressure chunked raw byte reading directly from `<InputFile>` (`ElementReference`) with automatic 30 KB Blazor Server smart chunking |
| `CropperCanvas` / `CropperSelection.GetCanvasInBackgroundAsync(...)` | `cropper.canvasElementToCanvasInBackground` / `selectionElementToCanvasInBackground` | `CroppedCanvasReceiver` | Receiving a `CroppedCanvas` JS reference asynchronously from standalone `<CropperCanvas>` or `<CropperSelection>` for custom post-processing |
| `CropperCanvas` / `CropperSelection.GetCanvasDataInBackgroundAsync(...)` | `cropper.canvasElementToDataInBackground` / `selectionElementToDataInBackground` | `ImageReceiver` | Bounded-backpressure chunked byte export directly from standalone `<CropperCanvas>` or `<CropperSelection>` |
| `IUrlImageInterop.RevokeObjectUrlAsync(...)` / `RevokeObjectUrlFromElementAsync(...)` | `cropperUrlImageHelper.revokeObjectUrl` / `revokeObjectUrlFromElement` | `ValueTask` | Non-blocking, case-insensitive `blob:` cleanup with zero-interop fast-path (`default(ElementReference)` / non-`blob:`) and teardown exception safety |
| `CropperComponent.ReplaceFromInputElementInBackgroundAsync(...)` | `cropper.replaceImageFromInputElementInBackground` | `ImageReceiver` | **Zero-copy** in-place cropper image replacement via `ImageReceiver` (opt-in `revokePreviousBlobUrl = false`) |
| `CropperComponent.ReplaceInBackgroundAsync(...)` | `cropper.replaceImageInBackground` | `ImageReceiver` | Non-blocking chunked `IBrowserFile` / `Stream` replacement via `ImageReceiver` (opt-in `revokePreviousBlobUrl = false`) |

> **1-Line DX Helpers**: For common single-shot exports and `<InputFile>` / `Stream` imports where you don't need manual `ImageReceiver` lifecycle control or streaming backpressure, prefer the built-in 1-line wrappers that create and dispose the receiver automatically:
> - **Cropped / selection Object URLs (`blob:`)**: `GetCroppedCanvasObjectUrlAsync`, `GetSelectionCanvasObjectUrlAsync`, `GetSelectionCanvasObjectUrlByIndexAsync`, `GetCanvasObjectUrlAsync` (plus standalone `CropperCanvas` / `CropperSelection.GetCanvasObjectUrlAsync`)
> - **Cropped image bytes (`byte[]`)**: `GetCroppedCanvasBytesAsync`, `CropperCanvas.GetCanvasBytesAsync`, `CropperSelection.GetCanvasBytesAsync`, `ImageReceiver.GetBytesAsync`
> - **Zero-copy `<InputFile>` & `.NET Stream` replace / import (`blob:`)**: `ReplaceFromInputElementAsync`, `ReplaceFromFileAsync`, `ReplaceFromStreamAsync`, `GetImageObjectUrlFromInputElementAsync`, `GetImageObjectUrlUsingStreamingAsync`

---

## 2. How Non-Blocking Delivery Works

```text
Blazor C#                                    JavaScript (CropperFacade / UrlImageHelper)
---------                                    ----------------------------------------------
GetCroppedCanvasInBackgroundAsync ---------> setTimeout(..., 0)
  (creates DotNetObjectReference             -> await dataCommands.getCroppedCanvas(...)
   for CroppedCanvasReceiver)                -> DotNet.createJSObjectReference(canvas)
                                             -> invokeMethodAsync('ReceiveCanvasReference', ref)
ReceiveCanvasReference(ref) <---------------
  -> wraps ref in CroppedCanvas
  -> awaits user callback(canvas, ct)
     -> GetCanvasDataInBackgroundAsync ----> setTimeout(..., 0)
                                             -> canvas.toBlob(blob => readBlobInChunks(...))
ReceiveImageChunk(chunk) <------------------ -> chunks <= maximumReceiveChunkSize
CompleteImageTransfer() <-------------------
  -> MemoryStream ready!
  -> finally { await croppedCanvas.DisposeAsync(); }

ReplaceFromInputElementInBackgroundAsync --> setTimeout(..., 0)
  (ElementReference of <InputFile>)          -> URL.createObjectURL(input.files[fileIndex]) // 0-copy!
                                             -> this.replace(id, objectUrl, revokePreviousBlobUrl)
CompleteImageTransferWithChunk(utf8Url) <--- -> 1-RTT delivery (returns false if canceled -> auto-revokes)
  -> await receiver.GetObjectUrlAsync()      -> zero MemoryStream / ToArray() allocation!
```

---

## 3. Blazor Server, WASM & Smart SignalR Chunk Sizing

Blazor Server enforces a default SignalR incoming message limit of **32 KB** (`HubOptions.MaximumReceiveMessageSize`).

- **For local file uploads/replacements**: Use `GetImageFromInputElementInBackgroundAsync` or `ReplaceFromInputElementInBackgroundAsync` with `InputFile.Element` — **0 file bytes** ever cross SignalR or the WASM heap!
- **For cropped previews & browser downloads**: Use `GetCroppedCanvasObjectUrlInBackgroundAsync` / `GetCanvasObjectUrlInBackgroundAsync` — only the ~70-byte `blob:` URL crosses interop instead of megabytes of Base64 strings.
- **For `.NET Stream` / `IBrowserFile` uploads**: `DotNetStreamReference` streams ~32 KB chunks natively into JS `imageStream.stream()` (`ReadableStream`) without contiguous `ArrayBuffer` memory spikes.
- **Automatic Blazor Server Base64 smart chunking**: When running on Blazor Server (`BaseJsInterop.IsBlazorServer == true`) and `maximumReceiveChunkSize` is not specified, Cropper.Blazor automatically applies a **30 KB (`30720` bytes)** SignalR budget and uses Base64-aware `calculateSmartChunkSize` (`22,848` raw bytes per chunk + 256 B SignalR envelope reserve, zero-copy `Uint8Array.subarray()` slicing) across both `readBlobInChunks` and `sendTextToImageReceiver` so no JS→.NET message exceeds the default 32 KB hub limit.
- **Scaling with increased SignalR limits (`.NET 7+` vs `.NET 6`)**: Raise `HubOptions.MaximumReceiveMessageSize` (e.g. `2 MB` or `4 MB`) and pass a matching `maximumReceiveChunkSize` (e.g. `512 * 1024` → `393,024` B/chunk or `2 * 1024 * 1024` → `1,572,672` B/chunk) for higher multi-megabyte throughput. Note that ASP.NET Core `.NET 6` enforces a hardcoded 32,768-byte incoming `byte[]` cap in `RemoteJSRuntime.ReceiveByteArray` (lifted in `.NET 7+`), so on `.NET 6` keep `maximumReceiveChunkSize <= 42 * 1024` (`32,064` B/chunk).

### Zero-LOH Incremental Streaming for Large / 100 MB+ Payloads (`CopyToAsync` & `GetImageStreamAsync`)

For small-to-medium images, `GetImageChunkStreamAsync()` returns a positioned `MemoryStream`. For very large (multi-megabyte or 100 MB+) payloads, prefer **`CopyToAsync(Stream)`** or **`GetImageStreamAsync()`** to avoid intermediate `MemoryStream` Large Object Heap (LOH) resizing:

```csharp
using ImageReceiver receiver = await cropperComponent.GetCroppedCanvasDataInBackgroundAsync(
    new GetCroppedCanvasOptions { MaxWidth = 4096, MaxHeight = 4096 },
    type: "image/jpeg",
    quality: 0.92f,
    maximumReceiveChunkSize: null, // Auto 30 KB Base64 smart chunking on Blazor Server
    cancellationToken: cancellationToken);

// Zero-LOH streaming directly to a FileStream, HTTP stream, or IncrementalHash
// (bounded Channel<byte[]> capacity: 32 applies automatic backpressure to JS):
await using FileStream outputFile = File.Create(targetPath);
long totalBytes = await receiver.CopyToAsync(outputFile, cancellationToken);
```

> **Tip**: For JPEG exports (`image/jpeg`), set `FillColor = "#ffffff"` in `GetCroppedCanvasOptions` so transparent areas do not render black.

---

## 4. End-to-End Cancellation, Error Handling & Resource Disposal

- **Always dispose receivers (`using ImageReceiver` / `using CroppedCanvasReceiver`)**: Both receivers implement `IDisposable` and expose `Cancel()`. Canceling a `CancellationToken` or disposing early immediately returns `false` from `ReceiveImageChunkAsync` / `CompleteImageTransferWithChunkAsync` so JS calls `reader.cancel()` on active streams and revokes any orphaned `blob:` URLs. On `CroppedCanvasReceiver`, any late-arriving `IJSObjectReference` is disposed immediately.
- **Zero-allocation Object URL reads**: Prefer `await receiver.GetObjectUrlAsync(ct)` (or `GetStringAsync(ct)`) over `GetImageChunkStreamAsync() + ToArray()` for Object URLs to avoid `MemoryStream` and copy allocations.
- **Callback error handling (`onError`)**: When using callback-based `GetCroppedCanvasInBackgroundAsync` / `GetSelectionCanvas*InBackgroundAsync`, pass the optional `onError` callback so `ImageProcessingException` is handled cleanly without leaving UI loading states stuck.
- **Pull error handling**: Wrap `GetObjectUrlAsync`, `CopyToAsync`, `GetImageChunkStreamAsync`, or `GetCroppedCanvasAsync` in `try { ... } catch (ImageProcessingException ex)` to handle browser canvas/blob/file failures uniformly.
- **Canvas & Blob cleanup**: Always dispose `CroppedCanvas` (`await croppedCanvas.DisposeAsync()`) inside a `finally` block (or `await using`), and call `IUrlImageInterop.RevokeObjectUrlAsync(oldUrl)` / `RevokeObjectUrlFromElementAsync(element)` (or opt-in `revokePreviousBlobUrl: true` on `Replace*InBackgroundAsync`) when releasing `blob:` Object URLs.
