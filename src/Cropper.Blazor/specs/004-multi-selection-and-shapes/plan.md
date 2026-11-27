# Implementation Plan: 004 — Multi-Selection Management & Custom Shapes

## 1. Architecture Alignment
- Isolates all selection DOM operations in `CropperSelectionInteropCommands` (`cropperSelectionInteropCommands.ts`) and `CropperComponent.razor.SelectionCommands.cs`.
- Enforces Constitution §1.2 (all selection canvas extraction uses `CroppedCanvasReceiver` background delivery).

## 2. Affected Files
- **TypeScript**:
  - `Cropper.Blazor/Cropper/cropperSelectionInteropCommands.ts`
  - `Cropper.Blazor/Cropper/cropperJsInterop.ts` (`getSelectionCanvasInBackground`, `getSelectionCanvasByIndexInBackground`)
- **C# Library**:
  - `Cropper.Blazor/Components/CropperComponent.razor.SelectionCommands.cs`
  - `Cropper.Blazor/Components/CropperComponent.razor.Queries.cs`
  - `Cropper.Blazor/Services/ICropperJsInterop.cs`, `CropperJsInterop.Commands.cs`, `CropperJsInterop.Queries.cs`
  - `Cropper.Blazor/Models/CropperSelectionData.cs`
- **Client & Styles**:
  - `Client/Styles/Cropper.Blazor.Client.scss` (v2 `cropper-selection` shape selectors; legacy v1 `.cropper-face` removed)
  - `Client/Pages/CropperDemo.razor`, `Client/Components/CropperDemoLiveSelection.razor`
  - `Client/Pages/Crop/Examples/*RoundImageExample.razor`, `*PolygonImageExample.razor`
- **Tests**:
  - `Cropper.Blazor/Cropper/cropperJsInterop.coverage.test.ts`
  - `Cropper.Blazor.Tests/Cropper/cropperAsyncCanvasReceiver.test.ts`
  - `Cropper.Blazor.UnitTests/Components/CropperComponent_Should.cs`, `CropperJsInterop_Should.cs`

