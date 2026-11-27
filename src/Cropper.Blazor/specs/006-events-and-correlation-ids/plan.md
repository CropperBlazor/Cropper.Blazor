# Implementation Plan: 006 — Cropper Events, Correlation IDs & ViewMode Examples

## 1. Architecture Alignment
- Enforces Constitution §1.1: `correlationId` verification across multi-instance setups and ViewMode boundary logic kept in client examples via native Cropper.js custom element events.

## 2. Affected Files
- **TypeScript**:
  - `Cropper.Blazor/Cropper/cropperJsInterop.ts` (event listeners & serialization)
  - `Cropper.Blazor/Cropper/types/data/crop-event-data.ts`, `cropper-event-data.ts`, `zoom-event-data.ts`
  - `Cropper.Blazor/Cropper/types/components/cropper-component-base.custom.d.ts`
- **C# Library**:
  - `Cropper.Blazor/Base/ICropperComponentBase.cs`
  - `Cropper.Blazor/Components/CropperComponent.razor.Events.cs`
  - `Cropper.Blazor/Events/JSEventData.cs`, `ActionEvent.cs`, `ActionEventJsonConverter.cs`, `OriginalEvent.cs`
  - `Cropper.Blazor/Events/{CropReadyEvent,CropStartEvent,CropMoveEvent,CropEndEvent,CropEvent,ZoomEvent}/*.cs`
- **Client**:
  - `Client/Pages/ViewModes/ViewModesPage.razor` and examples
- **Tests**:
  - `Cropper.Blazor/Cropper/cropperJsInterop.coverage.test.ts`
  - `Cropper.Blazor.Tests/**/*.test.ts`
  - `Cropper.Blazor.UnitTests/Events/*`, `Components/CropperComponent_Should.cs`

