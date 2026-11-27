# Implementation Plan: 007 — URL Image Streaming, Blob Interop & DI Configuration

## 1. Architecture Alignment
- Separates URL/Blob lifecycle (`IUrlImageInterop`) cleanly from cropper canvas operations (`ICropperJsInterop`).
- Removes all deprecated `[Obsolete]` forwarding wrappers per Constitution §1.2.

## 2. Affected Files
- **TypeScript**:
  - `Cropper.Blazor/Cropper/helpers/cropper-url-image-helper.ts`
  - `Cropper.Blazor/Cropper/helpers/blob-helper.ts`
- **C# Library**:
  - `Cropper.Blazor/Services/IUrlImageInterop.cs`, `UrlImageInterop.cs`, `IBaseJsInterop.cs`, `BaseJsInterop.cs`
  - `Cropper.Blazor/ModuleOptions/ICropperJsInteropOptions.cs`, `CropperJsInteropOptions.cs`
  - `Cropper.Blazor/Extensions/ServiceCollectionExtensions.cs`, `DataUrlDecoder.cs`, `UriExtensions.cs`, `EnumExtensions.cs`
  - `Cropper.Blazor/Exceptions/ImageProcessingException.cs`
- **Client**:
  - `Client/Pages/Replace/*`, `Client/Pages/Rebuild/*` (injected `IUrlImageInterop`)
  - `Client/Pages/Crop/Examples/PrepareImageBeforeUploadToServerExample.razor`
- **Tests**:
  - `Cropper.Blazor/Cropper/helpers/blob-helper.coverage.test.ts`
  - `Cropper.Blazor/Cropper/helpers/cropper-url-image-helper.coverage.test.ts`
  - `Cropper.Blazor.UnitTests/Services/UrlImageInterop_Should.cs`, `LoadCropperModule_Should.cs`, `Extensions/*`

