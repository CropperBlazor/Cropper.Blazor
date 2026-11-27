# Implementation Plan: Rework Demo UI/UX for Cropper.js v2

- **Feature ID**: `002-demo-v2-ui-ux-rework`
- **Spec Reference**: `./spec.md`
- **Mode**: `feature-per-feature`

---

## 1. Design Strategy

- **Studio Header**: Polished hero header with Cropper.js v2 badge, concise description, live status summary chips (drag mode, active selections count, aspect ratio, face shape), and Reset Demo action.
- **Primary Workspace Grid**:
  - Left (`xxl=8 xl=8 lg=8 md=8`): Elevated Crop Workspace card with compact quick-toolbar bar (Drag Mode, Zoom, Rotate, Flip, Reset, Upload/Replace) right beside the canvas, plus clean canvas frame.
  - Right (`xxl=4 xl=4 lg=4 md=4`): Structured `CropperDemoLiveSelection` panel with labeled `<CropperViewer>` preview gallery, live geometry telemetry, and visual image switcher thumbnails.
- **Structured Controls Deck**:
  - Organized into distinct visual control groups inside the Actions panel:
    1. **Canvas & Image Transforms** (drag mode, zoom, pan, rotate, flip, center contain/cover, crop/clear/enable/disable/destroy/upload)
    2. **Selection Geometry & Quick Presets** (size presets, center/reset/clear/origin, multi-figure quick presets)
    3. **Async Background Export (`CroppedCanvasReceiver` / `ImageReceiver`)** (non-blocking background canvas, chunked stream, selection canvas export, preset export dimensions)
    4. **Advanced Multi-Selection Figures** (`CropperDemoAdvancedSelections`)
    5. **Output Quality & Constraints** (`CropperDemoCroppedImageQuality`)
  - Side column (`CropperDemoPresets`): Labeled groups for Polygon Export, Tri-state Options, Aspect Ratio, View Mode, and Selection Shape.
- **Cropper.js v2 Custom Elements Studio (`v2-custom-elements-panel`)**:
  - Four structured cards with custom-element tags (`<cropper-canvas>`, `<cropper-image>`, `<cropper-selection>`, `<cropper-grid>` / `<cropper-crosshair>` / `<cropper-handle>`) and visual sub-sections inside the Guides & Handles card.
- **Data & Constraints Panel (`GetSetCropperData.razor`)**:
  - Consistent header iconography, equal-height card alignment, and clean spacing.
- **Home Page (`Index.razor`)**:
  - Add a clean 4-card Cropper.js v2 Architecture Highlights grid (Custom Elements, Non-Blocking Background Receivers, Synchronized Viewers, Multi-Selection & Shapes) while preserving all installation sections and v1/v2 switcher.

## 2. Preservation Checklist
- All `data-testid` attributes remain intact.
- All MudBlazor components use theme CSS variables (`--mud-palette-*`) so light and dark modes both look sharp.
- No regressions in `Client` build (`CompileDocs` + `WebCompiler` + Blazor compilation).

