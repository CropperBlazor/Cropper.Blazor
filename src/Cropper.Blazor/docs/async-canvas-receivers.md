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
| `CropperComponent.GetCroppedCanvasObjectUrlInBackgroundAsync(...)` | `cropper.sendCroppedCanvasObjectUrlInBackground` | `ImageReceiver` | **Zero-copy** cropped image export (`blob:` URL) for `<img src>` previews and browser downloads |
| `CropperComponent.GetCanvasObjectUrlInBackgroundAsync(CroppedCanvas, ...)` | `cropper.sendCanvasObjectUrlInBackground` | `ImageReceiver` | **Zero-copy** `blob:` URL export from any received `CroppedCanvas` without transferring image bytes |
| `CropperComponent.GetCroppedCanvasDataInBackgroundAsync(...)` | `cropper.sendImageInChunks` | `ImageReceiver` | Standard rectangular image export to raw `MemoryStream` / `byte[]` (e.g. server upload / DB save); auto-chunked for Blazor Server |
| `CropperComponent.GetCroppedCanvasInBackgroundAsync(...)` | `cropper.getCroppedCanvasInBackground` | `CroppedCanvasReceiver` | Custom canvas post-processing (ellipse, polygon, watermark) via pull (`GetCroppedCanvasAsync`) or callback |
| `CropperComponent.GetSelectionCanvasInBackgroundAsync(...)` | `cropper.getSelectionCanvasInBackground` | `CroppedCanvasReceiver` | Exporting the active `cropper-selection` element asynchronously |
| `CropperComponent.GetSelectionCanvasByIndexInBackgroundAsync(...)` | `cropper.getSelectionCanvasByIndexInBackground` | `CroppedCanvasReceiver` | Exporting a specific selection by index in multi-selection mode |
| `CropperComponent.GetCanvasDataInBackgroundAsync(CroppedCanvas, ...)` | `cropper.sendCanvasInChunks` | `ImageReceiver` | Streaming raw bytes from any received `CroppedCanvas` without calling `toDataURL` |
| `IUrlImageInterop.GetImageFromInputElementInBackgroundAsync(...)` | `cropperUrlImageHelper.getImageFromInputElementInBackground` | `ImageReceiver` | **Zero-copy** Object URL from `<InputFile>` (`ElementReference`) — 0 bytes transferred on WASM & Server |
| `IUrlImageInterop.GetImageUsingStreamingInBackgroundAsync(...)` | `cropperUrlImageHelper.getImageUsingStreamingInBackground` | `ImageReceiver` | Non-blocking chunked `ReadableStream` file/stream import to Object URL |
| `IUrlImageInterop.RevokeObjectUrlAsync(...)` / `RevokeObjectUrlFromElementAsync(...)` | `cropperUrlImageHelper.revokeObjectUrl` / `revokeObjectUrlFromElement` | `ValueTask` | Non-blocking, zero-copy `blob:` URL cleanup with C# `blob:` fast-path and `JSDisconnectedException` safety |
| `CropperComponent.ReplaceFromInputElementInBackgroundAsync(...)` | `cropper.replaceImageFromInputElementInBackground` | `ImageReceiver` | **Zero-copy** in-place cropper image replacement via `ImageReceiver` |
| `CropperComponent.ReplaceInBackgroundAsync(...)` | `cropper.replaceImageInBackground` | `ImageReceiver` | Non-blocking chunked `IBrowserFile` / `Stream` replacement via `ImageReceiver` |

---

## 2. How Non-Blocking Delivery Works

```text
Blazor C#                                    JavaScript (CropperDecorator / UrlImageHelper)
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
ReceiveImageChunkAsync(chunk) <------------- -> chunks <= maximumReceiveChunkSize
CompleteImageTransfer() <-------------------
  -> MemoryStream ready!
  -> finally { croppedCanvas.Dispose(); }

ReplaceFromInputElementInBackgroundAsync --> setTimeout(..., 0)
  (ElementReference of <InputFile>)          -> URL.createObjectURL(input.files[fileIndex]) // 0-copy!
                                             -> this.replace(id, objectUrl)
ReceiveImageChunkAsync(utf8UrlBytes) <------ -> new TextEncoder().encode(objectUrl) (~70 bytes)
CompleteImageTransfer() <------------------- -> auto-disposes DotNetObjectReference<ImageReceiver>
  -> Encoding.UTF8.GetString(stream.ToArray())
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
ImageReceiver receiver = await cropperComponent.GetCroppedCanvasDataInBackgroundAsync(
    new GetCroppedCanvasOptions { MaxWidth = 4096, MaxHeight = 4096 },
    type: "image/jpeg",
    number: 0.92f,
    maximumReceiveChunkSize: null, // Auto 30 KB Base64 smart chunking on Blazor Server
    cancellationToken: cancellationToken);

// Zero-LOH streaming directly to a FileStream, HTTP stream, or IncrementalHash:
await using FileStream outputFile = File.Create(targetPath);
long totalBytes = await receiver.CopyToAsync(outputFile, cancellationToken);
```

> **Tip**: For JPEG exports (`image/jpeg`), set `FillColor = "#ffffff"` in `GetCroppedCanvasOptions` so transparent areas do not render black.

---

## 4. Error Handling & Resource Disposal

- Wrap `GetImageChunkStreamAsync` in `try { ... } catch (ImageProcessingException ex)` to handle browser canvas/blob/file failures uniformly across exports, imports, and replacements.
- Always dispose `CroppedCanvas` (`await croppedCanvas.DisposeAsync()` or `Dispose()`) inside a `finally` block once you finish streaming or custom JS processing so the browser `IJSObjectReference` is released.
- Always call `IUrlImageInterop.RevokeObjectUrlAsync(oldUrl)` when replacing or disposing a previous `blob:` Object URL so browser blob memory is released cleanly.
