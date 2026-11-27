# Tasks: Async Background CroppedCanvasReceiver Interop

- **Feature ID**: `001-async-cropped-canvas-receiver`
- **Plan Reference**: `./plan.md`

---

## Phase 1: TypeScript Interop
- [x] T001 Remove `getCroppedCanvasDataURL` from `cropperDataInteropCommands.ts`
- [x] T002 [P] Replace `selectionToCanvasDataURL` with `selectionToCanvas` in `cropperSelectionInteropCommands.ts`
- [x] T003 Update `cropperJsInterop.ts` with `getSelectionCanvasInBackground`, `getSelectionCanvasByIndexInBackground`, and `sendCanvasInChunks`, removing `toDataURL` wrappers
- [x] T004 Update `cropperJsInterop.coverage.test.ts` and format TypeScript cleanly for ESLint

## Phase 2: C# Library
- [x] T005 Update `CroppedCanvasReceiver.cs` for nullable `CroppedCanvas?` and async callback handling
- [x] T006 Update `ICropperJsInterop.cs` and `CropperJsInterop.Queries.cs`
- [x] T007 Update `CropperComponent.razor.Queries.cs` and `CropperComponent.razor.SelectionCommands.cs`
- [x] T008 Update C# unit tests (`CroppedCanvasReceiver_Should.cs`, `CropperJsInterop_Should.cs`, `CropperComponent_Should.cs`)

## Phase 3: Client & Examples
- [x] T009 Update `CropperDemo.razor.cs` and `CropperDemo.razor` to use `CroppedCanvasReceiver` + `ImageReceiver` async background flows
- [x] T010 [P] Update `CropPage.razor`, `Client/Pages/Crop/Examples/*`, and `CropperJsApiCanvasExportExample.razor`
- [x] T011 Rebuild JS bundle + run all non-E2E verification gates

