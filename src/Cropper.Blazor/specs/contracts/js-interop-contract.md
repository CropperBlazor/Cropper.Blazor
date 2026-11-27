# Contract: JavaScript ↔ .NET Interop (`window.cropper` & `window.cropperUrlImageHelper`)

**Governing Docs**: [Constitution](../../.specify/memory/constitution.md), [SDK Bridge](../../.specify/memory/sdk-bridge.md)

---

## 1. .NET → JavaScript Entry Points (`window.cropper` — `CropperDecorator`)

### Lifecycle & Instance Control
| JS Method | Parameters | Returns | C# Caller |
| :--- | :--- | :--- | :--- |
| `initCropper` | `(id: string, element: HTMLElement, options: Options, dotNetRef: DotNetRef)` | `void` | `ICropperJsInterop.InitCropperAsync` |
| `destroy` | `(id: string)` | `void` | `ICropperJsInterop.DestroyAsync` |
| `clear` | `(id: string)` | `void` | `ICropperJsInterop.ClearAsync` |
| `crop` | `(id: string)` | `void` | `ICropperJsInterop.CropAsync` |
| `reset` | `(id: string)` | `void` | `ICropperJsInterop.ResetAsync` |
| `enable` | `(id: string)` | `void` | `ICropperJsInterop.EnableAsync` |
| `disable` | `(id: string)` | `void` | `ICropperJsInterop.DisableAsync` |
| `replace` | `(id: string, url: string, onlyColorChanged: boolean)` | `void` | `ICropperJsInterop.ReplaceAsync` |
| `replaceImageInBackground` | `(id: string, streamRef: DotNetStreamReference, onlyColorChanged: boolean, receiverRef: DotNetRef<ImageUrlReceiver>)` | `void` | `ICropperJsInterop.ReplaceImageInBackgroundAsync` |
| `noConflict` | `()` | `void` | `ICropperJsInterop.NoConflictAsync` |

### Image & Canvas Transforms
| JS Method | Parameters | Returns | Delegate Module |
| :--- | :--- | :--- | :--- |
| `setDragMode` | `(id, dragMode)` | `void` | `CropperCanvasInteropCommands` |
| `move` / `moveTo` | `(id, offsetX, offsetY?)` / `(id, x, y?)` | `void` | `CropperImageInteropCommands` |
| `rotate` / `rotateTo` | `(id, degree)` | `void` | `CropperImageInteropCommands` |
| `scale` / `scaleX` / `scaleY` | `(id, scaleX, scaleY?)` | `void` | `CropperImageInteropCommands` |
| `zoom` / `zoomTo` | `(id, ratio)` / `(id, ratio, pivotX, pivotY)` | `void` | `CropperImageInteropCommands` |
| `setZoomLimits` | `(id, minRatio?, maxRatio?)` | `void` | `CropperImageInteropCommands` |
| `center` | `(id, size?: "contain" \| "cover")` | `void` | `CropperImageInteropCommands` |

### Selection Commands (Single & Multi-Selection)
| JS Method | Parameters | Returns | Delegate Module |
| :--- | :--- | :--- | :--- |
| `setAspectRatio` | `(id, aspectRatio)` | `void` | `CropperSelectionInteropCommands` |
| `changeSelection` | `(id, x, y, width, height, aspectRatio?)` | `void` | `CropperSelectionInteropCommands` |
| `changeSelectionByIndex` | `(id, index, x, y, width, height, aspectRatio?)` | `void` | `CropperSelectionInteropCommands` |
| `centerSelection` / `resetSelection` / `clearSelection` | `(id)` | `void` | `CropperSelectionInteropCommands` |
| `moveSelectionTo` | `(id, x, y)` | `void` | `CropperSelectionInteropCommands` |
| `createSelection` | `(id, x, y, width, height)` | `void` | `CropperSelectionInteropCommands` |
| `removeSelectionByIndex` | `(id, index)` | `void` | `CropperSelectionInteropCommands` |
| `setSelectionShape` / `setSelectionShapeByIndex` | `(id, shape)` / `(id, index, shape)` | `void` | `CropperSelectionInteropCommands` |
| `getSelectionCount` | `(id)` | `number` | `CropperSelectionInteropCommands` |
| `getSelectionsData` | `(id)` | `LegacySelectionData[]` | `CropperSelectionInteropCommands` |

### Geometry Data Queries & Setters
| JS Method | Parameters | Returns | Delegate Module |
| :--- | :--- | :--- | :--- |
| `getData` / `setData` | `(id, rounded?)` / `(id, data)` | `LegacyCropperData` / `void` | `CropperDataInteropCommands` |
| `getContainerData` | `(id)` | `ContainerData` | `CropperDataInteropCommands` |
| `getImageData` | `(id)` | `ImageData` | `CropperDataInteropCommands` |
| `getCanvasData` / `setCanvasData` | `(id)` / `(id, data)` | `LegacyCanvasData` / `void` | `CropperDataInteropCommands` |
| `getCropBoxData` / `setCropBoxData` | `(id)` / `(id, data)` | `LegacyCropBoxData` / `void` | `CropperDataInteropCommands` |

### Non-Blocking Async Canvas & Image Streaming (Zero `toDataURL`)
| JS Method | Parameters | Delivery Mechanism |
| :--- | :--- | :--- |
| `getCroppedCanvasInBackground` | `(id, options, canvasReceiverRef)` | Deferred `setTimeout(..., 0)` → `ReceiveCanvasReference(JsObjectReference)` |
| `getSelectionCanvasInBackground` | `(id, options, canvasReceiverRef)` | Deferred `setTimeout(..., 0)` → `ReceiveCanvasReference(JsObjectReference)` |
| `getSelectionCanvasByIndexInBackground` | `(id, index, options, canvasReceiverRef)` | Deferred `setTimeout(..., 0)` → `ReceiveCanvasReference(JsObjectReference)` (no-op if index out of bounds) |
| `sendImageInChunks` | `(id, options, imageReceiverRef, type, quality, maxChunkSize?)` | `canvas.toBlob` → `readBlobInChunks` → `ReceiveImageChunkAsync` + `CompleteImageTransfer` |
| `sendCanvasInChunks` | `(canvas, imageReceiverRef, type, quality, maxChunkSize?)` | `canvas.toBlob` → `readBlobInChunks` → `ReceiveImageChunkAsync` + `CompleteImageTransfer` |
| `readBlobInChunks` | `(blob, imageReceiverRef, maxChunkSize?)` | Streams `Uint8Array` slices via `ReceiveImageChunkAsync` → `CompleteImageTransfer` / `ReceiveImageError` |

### Viewer Synchronization (`CropperViewerInteropCommands`)
| JS Method | Parameters | Behavior |
| :--- | :--- | :--- |
| `attachViewer` / `updateViewer` / `detachViewer` | `(id, viewerElement, selectionIndex?, viewerElementId?)` | Binds `<cropper-viewer>` `selection` attribute to active or indexed `<cropper-selection>` |

---

## 2. .NET → JavaScript URL Helper (`window.cropperUrlImageHelper`)

| JS Method | Parameters | Returns | C# Caller |
| :--- | :--- | :--- | :--- |
| `getImageUsingStreaming` | `(streamRef: DotNetStreamReference)` | `Promise<string>` (`blob:...` Object URL) | `UrlImageInterop.GetImageUsingStreamingAsync` |
| `getImageUsingStreamingInBackground` | `(streamRef: DotNetStreamReference, receiverRef: DotNetRef<ImageUrlReceiver>)` | `void` (invokes `ReceiveImageUrl` / `ReceiveImageUrlError`) | `UrlImageInterop.GetImageUsingStreamingInBackgroundAsync` |
| `revokeObjectUrl` | `(url: string)` | `void` | `UrlImageInterop.RevokeObjectUrlAsync` |

---

## 3. JavaScript → .NET `[JSInvokable]` Callbacks

### `ICropperComponentBase` (Events)
- `IsReady(JSEventData<CropReadyEvent>)`
- `CropperIsStarted(JSEventData<CropStartEvent>)`
- `CropperIsMoved(JSEventData<CropMoveEvent>)`
- `CropperIsEnded(JSEventData<CropEndEvent>)`
- `CropperIsCroped(JSEventData<CropEvent>)`
- `CropperIsZoomed(JSEventData<ZoomEvent>)`

### `CroppedCanvasReceiver`
- `ReceiveCanvasReference(IJSObjectReference jsRuntimeObjectRef)` → wraps in `CroppedCanvas`, invokes async user callback `Func<CroppedCanvas, CancellationToken, Task>`.

### `ImageReceiver`
- `ReceiveImageChunkAsync(byte[] chunk)` → appends chunk to internal `MemoryStream`.
- `CompleteImageTransfer()` → completes `TaskCompletionSource<MemoryStream>`.
- `ReceiveImageError(string errorMessage)` → faults `TaskCompletionSource` with `ImageProcessingException`.

### `ImageUrlReceiver`
- `ReceiveImageUrl(string objectUrl)` → stores `ObjectUrl`, runs async callback `Func<ImageUrlReceiver, CancellationToken, Task>`, and disposes its `DotNetObjectReference`.
- `ReceiveImageUrlError(string errorMessage)` → stores `ErrorMessage`, runs async callback so caller can display error cleanly, and disposes its `DotNetObjectReference`.

