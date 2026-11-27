# Tasks: 007 — URL Image Streaming, Blob Interop & DI Configuration

- [x] Maintain `cropper-url-image-helper.ts` and `blob-helper.ts` with Vitest coverage tests.
- [x] Remove obsolete `CropperJsInterop.UrlImageInterop.cs` and obsolete `CropperComponent` forwarding methods; decouple `ICropperJsInterop` from `IUrlImageInterop`.
- [x] Migrate all `Client` Rebuild/Replace examples to `@inject IUrlImageInterop`.
- [x] Verify `DataUrlDecoder`, `ServiceCollectionExtensions.AddCropper`, `CropperJsInteropOptions`, and `UrlImageInterop` unit tests pass 100%.

