# Tasks: 004 — Multi-Selection Management & Custom Shapes

- [x] Implement `CropperSelectionInteropCommands` (`createSelection`, `changeSelectionByIndex`, `setSelectionShape`, `setSelectionShapeByIndex`, `getSelectionCount`, `getSelectionsData`, `selectionToCanvas`, `selectionToCanvasByIndex`).
- [x] Expose async background selection extraction (`getSelectionCanvasInBackground`, `getSelectionCanvasByIndexInBackground`) and remove blocking `selectionToCanvasDataURL` / obsolete `GetSelectionCanvasReferenceByIndexAsync`.
- [x] Add `CropperSelectionData` model and C# selection commands/queries.
- [x] Replace all legacy v1 `.cropper-crop-box .cropper-face` CSS selectors in `Client` with v2 `cropper-selection` selectors.
- [x] Add Vitest and C# unit tests covering multi-selection CRUD, shapes, out-of-bounds indices, and async receivers.

