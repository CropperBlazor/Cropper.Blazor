# Contract: C# Public API Surface (`Cropper.Blazor`)

**Target Frameworks**: `net10.0; net9.0; net8.0; net7.0; net6.0`  
**Compiler Rules**: `<Nullable>enable</Nullable>`, `<ImplicitUsings>disable</ImplicitUsings>`, `CS1591;CS1572;CS1573` enforced as errors.

---

## 1. Core Components (`Cropper.Blazor.Components`)

### `CropperComponent` (Partial Class Architecture)
| File | Responsibility |
| :--- | :--- |
| `CropperComponent.razor` & `.razor.cs` | Renders `<img>` or `<canvas>` (`CropperComponentType`), parameters (`Src`, `Options`, `Class`, `InputAttributes`, `ErrorLoadImageSrc`, `IsErrorLoadImage`, `IsAvailableInitCropper`, `CropperState`), lifecycle (`OnAfterRenderAsync`, `Dispose`, `DisposeAsync`). |
| `CropperComponent.razor.Commands.cs` | Core lifecycle commands: `Clear`, `Crop`, `Destroy`, `Disable`, `Enable`, `Reset`, `ReplaceAsync`, `ReplaceInBackgroundAsync`, `SetAspectRatio`, `SetDragMode`, `Rebuild`. |
| `CropperComponent.razor.CanvasCommands.cs` | Canvas commands (`SetCanvasData`, `GetCanvasDataAsync`). |
| `CropperComponent.razor.ImageCommands.cs` | Image transform commands: `Move`, `MoveTo`, `Rotate`, `RotateTo`, `Scale`, `ScaleX`, `ScaleY`, `Zoom`, `ZoomTo`, `SetZoomLimits`, `Center`. |
| `CropperComponent.razor.SelectionCommands.cs` | Selection & multi-selection commands: `ChangeSelection`, `ChangeSelectionByIndex`, `CenterSelection`, `ResetSelection`, `ClearSelection`, `MoveSelectionTo`, `CreateSelection`, `RemoveSelectionByIndex`, `SetSelectionShape`, `SetSelectionShapeByIndex`, `GetSelectionCountAsync`, `GetSelectionsDataAsync`. |
| `CropperComponent.razor.DataCommands.cs` | `SetData`, `SetCropBoxData`. |
| `CropperComponent.razor.Queries.cs` | Non-blocking queries & exports: `GetDataAsync`, `GetImageDataAsync`, `GetContainerDataAsync`, `GetCropBoxDataAsync`, `GetCroppedCanvasInBackgroundAsync`, `GetSelectionCanvasInBackgroundAsync`, `GetSelectionCanvasByIndexInBackgroundAsync`, `GetCanvasDataInBackgroundAsync`, `GetCroppedCanvasDataInBackgroundAsync`. |
| `CropperComponent.razor.Events.cs` | `[JSInvokable]` event handlers (`IsReady`, `CropperIsStarted`, `CropperIsMoved`, `CropperIsEnded`, `CropperIsCroped`, `CropperIsZoomed`) forwarding to `OnReadyEvent`, `OnCropStartEvent`, `OnCropMoveEvent`, `OnCropEndEvent`, `OnCropEvent`, `OnZoomEvent`. |

### Declarative Cropper.js v2 Custom Element Wrappers
All element components inherit from `CropperElementBase`:
- **Canvas**: `CropperCanvas`, `CropperCanvasElement`
- **Image**: `CropperImage`, `CropperImageElement`
- **Selection**: `CropperSelection`, `CropperSelectionElement`
- **Shade**: `CropperShade`, `CropperShadeElement`
- **Handles**: `CropperHandle`, `CropperHandleElement`, `CropperResizeHandleElement`, `CropperHandleElementTarget`
- **Guides**: `CropperGrid`, `CropperGridElement`, `CropperCrosshair`, `CropperCrosshairElement`

### Live Preview & Shared State
- **`CropperState`**: Event-driven state bridge tracking active `CropperComponent` initialization & selection changes.
- **`CropperViewer`**: Renders `<cropper-viewer>` synchronized to active selection or specific `SelectionIndex` with zero snapshot polling.

### Async Receivers
- **`CroppedCanvasReceiver`**: Receives `IJSObjectReference`, wraps in `CroppedCanvas`, runs async callback on background canvas completion.
- **`ImageReceiver`**: Accumulates streamed chunks into `MemoryStream` via `GetImageChunkStreamAsync(CancellationToken)`.
- **`ImageUrlReceiver`**: Receives streamed `blob:` Object URL or error message asynchronously for non-blocking `IBrowserFile` imports (`IUrlImageInterop.GetImageUsingStreamingInBackgroundAsync`) and replacements (`CropperComponent.ReplaceInBackgroundAsync`).

---

## 2. Services & DI (`Cropper.Blazor.Services`, `ModuleOptions`, `Extensions`)

| Interface / Type | Registration | Purpose |
| :--- | :--- | :--- |
| `ICropperJsInterop` / `CropperJsInterop` (`.cs`, `.Commands.cs`, `.Queries.cs`, `.ViewerCommands.cs`) | Scoped via `AddCropper()` | Core JS interop for cropper lifecycle, commands, queries, async receivers, and viewers. |
| `IUrlImageInterop` / `UrlImageInterop` | Scoped via `AddCropper()` | Dedicated `IBrowserFile` → Object URL streaming (`GetImageUsingStreamingAsync`) and `RevokeObjectUrlAsync`. |
| `IBaseJsInterop` / `BaseJsInterop` | Base class | Lazy ES module loader & disposal (`TryLoadModuleAsync`, `DisposeAsync`). |
| `ICropperJsInteropOptions` / `CropperJsInteropOptions` | Singleton via `AddCropper(options)` | Custom internal/global `cropperJsInterop.min.js` module path overrides (e.g., IIS sub-paths). |
| `ServiceCollectionExtensions.AddCropper` | DI extension | Single-call service registration for Blazor WASM, Server, and MAUI Hybrid. |

---

## 3. Helpers & Exceptions (`Cropper.Blazor.Extensions`, `Exceptions`)

- **`DataUrlDecoder.Decode(string dataUrl)`**: Parses `data:<mediaType>;base64,<data>` into `(string Base64ImageData, string MediaType)` or throws `ArgumentException`.
- **`EnumExtensions.ToEnumString<T>(this T value)`**: Resolves `[EnumMember(Value = "...")]` values for serialization.
- **`UriExtensions`**: Safely resolves relative/absolute JS module paths against `NavigationManager.BaseUri`.
- **`ImageProcessingException`**: Thrown by `ImageReceiver.GetImageChunkStreamAsync` when JS canvas/blob processing reports an error.

