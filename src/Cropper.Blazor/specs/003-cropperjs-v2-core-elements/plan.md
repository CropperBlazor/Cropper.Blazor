# Implementation Plan: 003 — Cropper.js v2 Core Custom Elements & Typed Options

## 1. Architecture Alignment
- Complies with Constitution §1.1 (Native Custom-Element Architecture) and §1.3 (Strongly-Typed Configuration API).
- Modularizes JS interop into `CropperDecorator` + `CropperCanvasInteropCommands`, `CropperImageInteropCommands`, `CropperDataInteropCommands`.

## 2. Affected Files
- **TypeScript (`Cropper.Blazor/Cropper/`)**:
  - `cropperJsInterop.ts`, `cropperJsInterop.types.ts`
  - `cropperCanvasInteropCommands.ts`, `cropperImageInteropCommands.ts`, `cropperDataInteropCommands.ts`
  - `types/data/cropper-extended-options.ts`
- **C# Components (`Cropper.Blazor/Components/`)**:
  - `CropperComponent.razor`, `CropperComponent.razor.cs`, `.Commands.cs`, `.CanvasCommands.cs`, `.ImageCommands.cs`, `.DataCommands.cs`, `.Queries.cs`
  - `CropperElementBase.cs`, `CropperCanvas*.razor`, `CropperImage*.razor`, `CropperSelection*.razor`, `CropperGrid*.razor`, `CropperCrosshair*.razor`, `CropperShade*.razor`, `CropperHandle*.razor`, `CropperResizeHandleElement.razor`, `CropperHandleElementTarget.cs`
- **C# Models (`Cropper.Blazor/Models/`)**:
  - `Options.cs`, `CropperElementOptions.cs`, `CropperAction.cs`, `CropperImageInitialCenterSize.cs`, `DragMode.cs`, `ImageSmoothingQuality.cs`, `CropperComponentType.cs`, `EnumMemberJsonConverter.cs`
  - `CanvasData.cs`, `ContainerData.cs`, `CropBoxData.cs`, `CropperData.cs`, `ImageData.cs`, `SetCanvasDataOptions.cs`, `SetCropBoxDataOptions.cs`, `SetDataOptions.cs`
- **Tests**:
  - `Cropper.Blazor/Cropper/cropperJsInterop.coverage.test.ts`
  - `Cropper.Blazor.Tests/**/*.test.ts`
  - `Cropper.Blazor.UnitTests/Components/CropperComponent_Should.cs`, `Cropper.Blazor.UnitTests/Services/CropperJsInterop_Should.cs`

