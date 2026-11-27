# Contract: Data Models, Element Options, Enums & Events

**Namespace**: `Cropper.Blazor.Models`, `Cropper.Blazor.Events`

---

## 1. Element-Specific Option Classes (`Models/CropperElementOptions.cs`)

Each Cropper.js v2 custom element has its own strongly-typed option class attached to `Options`:

| Option Class | Target Element | Key Properties |
| :--- | :--- | :--- |
| `CanvasElementOptions` | `<cropper-canvas>` | `Hidden`, `Background`, `Disabled`, `ScaleStep`, `ThemeColor`, `Slottable` |
| `ImageElementOptions` | `<cropper-image>` | `Hidden`, `Rotatable`, `Scalable`, `Skewable`, `Translatable`, `InitialCenterSize` (`CropperImageInitialCenterSize`), `Alt`, `Slottable` |
| `ShadeElementOptions` | `<cropper-shade>` | `Hidden`, `ThemeColor`, `X`, `Y`, `Width`, `Height`, `Slottable` |
| `HandleElementOptions` | `<cropper-handle>` | `Hidden`, `Action` (`CropperAction`), `Plain`, `ThemeColor`, `Slottable` |
| `SelectionElementOptions` | `<cropper-selection>` | `Hidden`, `X`, `Y`, `Width`, `Height`, `AspectRatio`, `InitialAspectRatio`, `InitialCoverage`, `Dynamic`, `Movable`, `Resizable`, `Zoomable`, `Multiple`, `Keyboard`, `Outlined`, `Precise`, `Slottable` |
| `GridElementOptions` | `<cropper-grid>` | `Hidden`, `Rows`, `Columns`, `Bordered`, `Covered`, `ThemeColor`, `Slottable` |
| `CrosshairElementOptions` | `<cropper-crosshair>` | `Hidden`, `Centered`, `ThemeColor`, `Slottable` |
| `ResizeHandleElementOptions` | `<cropper-handle action="*-resize">` | `Hidden`, `ThemeColor`, `Slottable` |

`Options` (`Models/Options.cs`) composes all 9 element option properties (`CanvasOptions`, `ImageOptions`, `ShadeOptions`, `HandleOptions`, `SelectionOptions`, `GridOptions`, `CrosshairOptions`, `MoveHandleOptions`, `ResizeHandleOptions`) plus `CorrelationId`, `SelectionMaximumCount`, `DragMode`, and convenience defaults (`HandleAction = CropperAction.Select`, `MoveHandleAction = CropperAction.Move`).

---

## 2. Enums & JSON Converters

| Enum | Converter / Attribute | Values |
| :--- | :--- | :--- |
| `CropperAction` | `EnumMemberJsonConverter<CropperAction>` | `Select`, `Move`, `Scale`, `None`, `NResize`, `EResize`, `SResize`, `WResize`, `NEResize`, `NWResize`, `SEResize`, `SWResize` |
| `CropperImageInitialCenterSize` | `EnumMemberJsonConverter<...>` | `Contain`, `Cover` |
| `DragMode` | `EnumMemberJsonConverter<DragMode>` | `Crop`, `Move`, `None` |
| `ImageSmoothingQuality` | `[EnumMember]` + `ToEnumString()` | `Low`, `Medium`, `High` |
| `CropperComponentType` | Blazor parameter enum | `Image`, `Canvas` |
| `ActionEvent` | `ActionEventJsonConverter` | Maps Cropper.js pointer/drag action strings safely to strongly-typed enum values |

---

## 3. Geometry, Export & Selection DTOs

- **Export Options**: `GetCroppedCanvasOptions` (`Width`, `Height`, `MinWidth`, `MaxWidth`, `MinHeight`, `MaxHeight`, `FillColor`, `ImageSmoothingEnabled`, `ImageSmoothingQuality`, `Rounded`).
- **Mutation Options**: `SetDataOptions`, `SetCanvasDataOptions`, `SetCropBoxDataOptions`.
- **Readback DTOs**:
  - `CropperData`: `X`, `Y`, `Width`, `Height`, `Rotate`, `ScaleX`, `ScaleY`
  - `ImageData`: `Left`, `Top`, `Width`, `Height`, `Rotate`, `ScaleX`, `ScaleY`, `NaturalWidth`, `NaturalHeight`, `AspectRatio`
  - `CanvasData`: `Left`, `Top`, `Width`, `Height`, `NaturalWidth`, `NaturalHeight`
  - `ContainerData`: `Width`, `Height`
  - `CropBoxData`: `Left`, `Top`, `Width`, `Height`
  - `CropperSelectionData`: `Index`, `Active`, `X`, `Y`, `Width`, `Height`, `AspectRatio`, `Shape`
  - `CroppedCanvas`: wraps `IJSObjectReference JSRuntimeObjectRef` with `IDisposable`/`IAsyncDisposable` cleanup.

---

## 4. Event Models (`Cropper.Blazor.Events`)

All JS callbacks deliver `JSEventData<TDetail>` carrying `CorrelationId`, `Type`, `TimeStamp`, `IsTrusted`, and typed `Detail`:
- `CropReadyEvent` (`OnReadyEvent`)
- `CropStartEvent` (`OnCropStartEvent`) — includes `ActionEvent` & `OriginalEvent`
- `CropMoveEvent` (`OnCropMoveEvent`) — includes `ActionEvent` & `OriginalEvent`
- `CropEndEvent` (`OnCropEndEvent`) — includes `ActionEvent` & `OriginalEvent`
- `CropEvent` (`OnCropEvent`) — `X`, `Y`, `Width`, `Height`, `Rotate`, `ScaleX`, `ScaleY`
- `ZoomEvent` (`OnZoomEvent`) — `Ratio`, `OldRatio`, `OriginalEvent`

