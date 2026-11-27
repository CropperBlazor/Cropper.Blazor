# Asynchronous Canvas & Image Receivers in Cropper.Blazor

Cropper.Blazor v2 replaces synchronous, UI-blocking `HTMLCanvasElement.toDataURL(...)` calls and blocking file-replacement roundtrips with three complementary non-blocking background receivers:

1. **`CroppedCanvasReceiver`** — receives an `HTMLCanvasElement` JS reference asynchronously (`CroppedCanvas`) for custom JS post-processing or deferred encoding.
2. **`ImageReceiver`** — receives encoded image bytes (`canvas.toBlob(...)`) asynchronously in chunks (`readBlobInChunks`) so neither the browser main thread nor Blazor Server's SignalR hub is blocked.
3. **`ImageUrlReceiver`** — receives a streamed browser Object URL (`blob:...`) or error asynchronously when importing (`IUrlImageInterop.GetImageUsingStreamingInBackgroundAsync`) or replacing (`CropperComponent.ReplaceInBackgroundAsync`) an `IBrowserFile` off the UI thread.

---

## 1. Choosing the Right Method

| Method | Underlying JS Interop | Receiver | Best For |
| :--- | :--- | :--- | :--- |
| `CropperComponent.GetCroppedCanvasDataInBackgroundAsync(...)` | `cropper.sendImageInChunks` | `ImageReceiver` | Standard rectangular image export to `MemoryStream` / `byte[]` / Base64 / upload |
| `CropperComponent.GetCroppedCanvasInBackgroundAsync(...)` | `cropper.getCroppedCanvasInBackground` | `CroppedCanvasReceiver` | Custom canvas post-processing (ellipse, polygon, watermark) before streaming |
| `CropperComponent.GetSelectionCanvasInBackgroundAsync(...)` | `cropper.getSelectionCanvasInBackground` | `CroppedCanvasReceiver` | Exporting the active `cropper-selection` element asynchronously |
| `CropperComponent.GetSelectionCanvasByIndexInBackgroundAsync(...)` | `cropper.getSelectionCanvasByIndexInBackground` | `CroppedCanvasReceiver` | Exporting a specific selection by index in multi-selection mode |
| `CropperComponent.GetCanvasDataInBackgroundAsync(CroppedCanvas, ...)` | `cropper.sendCanvasInChunks` | `ImageReceiver` | Streaming bytes from any received `CroppedCanvas` without calling `toDataURL` |
| `IUrlImageInterop.GetImageUsingStreamingInBackgroundAsync(...)` | `cropperUrlImageHelper.getImageUsingStreamingInBackground` | `ImageUrlReceiver` | Non-blocking file import to Object URL (e.g., rebuild cropper workflow) |
| `CropperComponent.ReplaceInBackgroundAsync(...)` | `cropper.replaceImageInBackground` | `ImageUrlReceiver` | Non-blocking file streaming + in-place cropper image replacement |

---

## 2. How Non-Blocking Delivery Works

```text
Blazor C#                              JavaScript (CropperDecorator)
---------                              -----------------------------
GetCroppedCanvasInBackgroundAsync ---> setTimeout(..., 0)
  (creates DotNetObjectReference       -> await dataCommands.getCroppedCanvas(...)
   for CroppedCanvasReceiver)          -> DotNet.createJSObjectReference(canvas)
                                       -> invokeMethodAsync('ReceiveCanvasReference', ref)
ReceiveCanvasReference(ref)       <---
  -> wraps ref in CroppedCanvas
  -> awaits user callback(canvas, ct)
     -> GetCanvasDataInBackgroundAsync -> setTimeout(..., 0)
                                       -> canvas.toBlob(blob => readBlobInChunks(...))
ReceiveImageChunkAsync(chunk)     <--- -> chunks <= maximumReceiveChunkSize
CompleteImageTransfer()           <---
  -> MemoryStream ready!
  -> finally { croppedCanvas.Dispose(); }
```

---

## 3. Blazor Server & SignalR Chunk Size Tuning

Blazor Server enforces a default SignalR incoming message limit of **32 KB** (`HubOptions.MaximumReceiveMessageSize`). Pass `maximumReceiveChunkSize` (for example `16384` or `65536` when SignalR's limit is increased) so `readBlobInChunks` splits outgoing binary frames cleanly:

```csharp
ImageReceiver receiver = await cropperComponent.GetCroppedCanvasDataInBackgroundAsync(
    new GetCroppedCanvasOptions { MaxWidth = 4096, MaxHeight = 4096 },
    type: "image/jpeg",
    number: 0.92f,
    maximumReceiveChunkSize: 32768,
    cancellationToken: cancellationToken);

using MemoryStream imageStream = await receiver.GetImageChunkStreamAsync(cancellationToken);
```

> **Tip**: For JPEG exports (`image/jpeg`), set `FillColor = "#ffffff"` in `GetCroppedCanvasOptions` so transparent areas do not render black.

---

## 4. Error Handling & Resource Disposal

- Wrap `GetImageChunkStreamAsync` in `try { ... } catch (ImageProcessingException ex)` to handle browser canvas/blob failures gracefully.
- Always dispose `CroppedCanvas` inside a `finally` block once you finish streaming or custom JS processing so the browser `IJSObjectReference` is released.
- Remember to invoke `await InvokeAsync(StateHasChanged)` when updating Blazor UI state from inside a `CroppedCanvasReceiver` async callback.

