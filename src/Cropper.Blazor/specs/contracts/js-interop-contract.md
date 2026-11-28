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
| `replaceImageInBackground` | `(id: string, streamRef: DotNetStreamReference, onlyColorChanged: boolean, receiverRef: DotNetRef<ImageReceiver>)` | `void` | `ICropperJsInterop.ReplaceImageInBackgroundAsync` |
| `replaceImageFromInputElementInBackground` | `(id: string, inputElement: HTMLInputElement, onlyColorChanged: boolean, receiverRef: DotNetRef<ImageReceiver>, fileIndex?: number)` | `void` | `ICropperJsInterop.ReplaceImageFromInputElementInBackgroundAsync` |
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
| `getCroppedCanvasInBackground` | `(id, options, canvasReceiverRef)` | Deferred `setTimeout(..., 0)` → `ReceiveCanvasReference(JsObjectReference)` / `HandleCanvasProcessingError(message)` |
| `getSelectionCanvasInBackground` | `(id, options, canvasReceiverRef)` | Deferred `setTimeout(..., 0)` → `ReceiveCanvasReference(JsObjectReference)` / `HandleCanvasProcessingError(message)` |
| `getSelectionCanvasByIndexInBackground` | `(id, index, options, canvasReceiverRef)` | Deferred `setTimeout(..., 0)` → `ReceiveCanvasReference(JsObjectReference)` / `HandleCanvasProcessingError(message)` (including out-of-bounds index) |
| `sendImageInChunks` | `(id, options, imageReceiverRef, type, quality, maxChunkSize?)` | `canvas.toBlob` → `readBlobInChunks` → `ReceiveImageChunk` + `CompleteImageTransfer` / `HandleImageProcessingError` |
| `sendCanvasInChunks` | `(canvas, imageReceiverRef, type, quality, maxChunkSize?)` | `canvas.toBlob` → `readBlobInChunks` → `ReceiveImageChunk` + `CompleteImageTransfer` / `HandleImageProcessingError` |
| `sendCroppedCanvasObjectUrlInBackground` | `(id, options, imageReceiverRef, type, quality, maxChunkSize?)` | Zero-copy `canvas.toBlob` → `URL.createObjectURL(blob)` → `sendTextToImageReceiver` (~70-byte `blob:` URL) |
| `sendCanvasObjectUrlInBackground` | `(canvas, imageReceiverRef, type, quality, maxChunkSize?)` | Zero-copy `canvas.toBlob` → `URL.createObjectURL(blob)` → `sendTextToImageReceiver` (~70-byte `blob:` URL) |
| `readBlobInChunks` | `(blob, imageReceiverRef, maxChunkSize?)` | Streams zero-copy `Uint8Array.subarray()` slices sized with `calculateSmartChunkSize` via `ReceiveImageChunk` → `CompleteImageTransfer` / `HandleImageProcessingError` |

### Viewer Synchronization (`CropperViewerInteropCommands`)
| JS Method | Parameters | Behavior |
| :--- | :--- | :--- |
| `attachViewer` / `updateViewer` / `detachViewer` | `(id, viewerElement, selectionIndex?, viewerElementId?)` | Binds `<cropper-viewer>` `selection` attribute to active or indexed `<cropper-selection>` |

---

## 2. .NET → JavaScript URL Helper (`window.cropperUrlImageHelper`)

| JS Method | Parameters | Returns | C# Caller |
| :--- | :--- | :--- | :--- |
| `getImageUsingStreaming` | `(streamRef: DotNetStreamReference)` | `Promise<string>` (`blob:...` Object URL via `ReadableStream`) | Internal helper used by background streaming methods |
| `getImageUsingStreamingInBackground` | `(streamRef: DotNetStreamReference, receiverRef: DotNetRef<ImageReceiver>, maxChunkSize?)` | `void` (invokes `ReceiveImageChunk` + `CompleteImageTransfer` / `HandleImageProcessingError`) | `UrlImageInterop.GetImageUsingStreamingInBackgroundAsync` |
| `getImageFromInputElementInBackground` | `(inputElement: HTMLInputElement, receiverRef: DotNetRef<ImageReceiver>, fileIndex?: number, maxChunkSize?)` | `void` (zero-copy `URL.createObjectURL(input.files[fileIndex])` → `ImageReceiver`) | `UrlImageInterop.GetImageFromInputElementInBackgroundAsync` |
| `sendTextToImageReceiver` | `(text: string, receiverRef: DotNetRef<ImageReceiver>, maxChunkSize?)` | `Promise<void>` (uses `sendUint8ArrayChunks` + `calculateSmartChunkSize`) | Shared UTF-8 delivery helper |
| `revokeObjectUrl` | `(url: string \| null \| undefined)` | `void` (`blob:`-guarded, deferred `setTimeout(..., 0)`) | `UrlImageInterop.RevokeObjectUrlAsync` |
| `revokeObjectUrlFromElement` | `(element: Element \| null \| undefined)` | `void` (reads `src` directly in JS, zero string transfer) | `UrlImageInterop.RevokeObjectUrlFromElementAsync` |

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
- `ReceiveCanvasReference(IJSObjectReference jsRuntimeObjectRef)` → wraps in `CroppedCanvas`, resolves `GetCroppedCanvasAsync`, invokes optional async callback, and releases internal interop ref.
- `HandleCanvasProcessingError(string errorMessage)` → stores `ImageProcessingException`, faults `GetCroppedCanvasAsync`, and releases internal interop ref.

### `ImageReceiver`
- `ReceiveImageChunk(byte[] chunk)` → writes chunk into unbounded `Channel<byte[]>`.
- `CompleteImageTransfer()` → completes channel (`TryComplete`) and disposes any internal interop references.
- `HandleImageProcessingError(string errorMessage)` → stores `ImageProcessingException` and completes transfer.

