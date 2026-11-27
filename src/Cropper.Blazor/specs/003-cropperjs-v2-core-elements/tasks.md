# Tasks: 003 — Cropper.js v2 Core Custom Elements & Typed Options

- [x] Implement modular TS command classes (`cropperCanvasInteropCommands.ts`, `cropperImageInteropCommands.ts`, `cropperDataInteropCommands.ts`).
- [x] Wire `CropperDecorator` initialization, transforms, zoom limits, and data queries/setters.
- [x] Define element-specific C# option classes (`Models/CropperElementOptions.cs`) and enum-backed types (`CropperAction`, `CropperImageInitialCenterSize`, `DragMode`, `ImageSmoothingQuality`).
- [x] Implement declarative Blazor custom element wrappers (`CropperCanvas*`, `CropperImage*`, `CropperSelection*`, `CropperGrid*`, `CropperCrosshair*`, `CropperShade*`, `CropperHandle*`).
- [x] Split `CropperComponent` into focused partial classes with complete XML docs (`CS1591`, `CS1572`, `CS1573`).
- [x] Remove dead `cropper.min.css` copy from `webpack.config.js` (Cropper.js v2 Shadow DOM styles).
- [x] Verify 100% pass across Vitest unit/coverage tests, C# unit tests (`net6.0`–`net10.0`), ESLint, Webpack, and Client build.

