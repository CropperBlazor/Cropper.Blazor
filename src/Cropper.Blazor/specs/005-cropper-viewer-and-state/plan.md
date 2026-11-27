# Implementation Plan: 005 — Live CropperViewer & CropperState Synchronization

## 1. Architecture Alignment
- Enforces Constitution §1.4: live previews MUST use `<CropperViewer>` / `cropper-viewer` rather than snapshot data URLs.
- Dedicated JS command module (`cropperViewerInteropCommands.ts`) and C# partial interop (`CropperJsInterop.ViewerCommands.cs`).

## 2. Affected Files
- **TypeScript**:
  - `Cropper.Blazor/Cropper/cropperViewerInteropCommands.ts`
  - `Cropper.Blazor/Cropper/cropperJsInterop.ts`
- **C# Library**:
  - `Cropper.Blazor/Components/CropperViewer.razor`, `CropperViewer.razor.cs`
  - `Cropper.Blazor/Components/CropperState.cs`
  - `Cropper.Blazor/Services/CropperJsInterop.ViewerCommands.cs`, `ICropperJsInterop.cs`
- **Client**:
  - `Client/Components/CropperDemoLiveSelection.razor`, `CropperDemoLiveSelection.razor.css`
  - `Client/Pages/Preview/CropperPreviewPage.razor` and examples
- **Tests**:
  - `Cropper.Blazor/Cropper/cropperJsInterop.coverage.test.ts`
  - `Cropper.Blazor.UnitTests/Components/` & `Services/`

