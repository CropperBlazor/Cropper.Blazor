# Feature Specification: Rework Demo UI/UX for Cropper.js v2

- **Feature ID**: `002-demo-v2-ui-ux-rework`
- **Mode**: `feature-per-feature`
- **Status**: `In Progress`
- **Constitution Alignment**: Verified against `.specify/memory/constitution.md`

---

## 1. Problem Statement & Motivation

After migrating `Cropper.Blazor` to Cropper.js v2, `CropperDemo.razor` accumulated many v2 controls (element settings, multi-selection figures, zoom/transform controls, selection presets, export pipelines) in a single crowded flat button soup and long vertical panels. The demo page and landing experience need a clearer, structured, visually polished Cropper.js v2 design that makes every capability discoverable without breaking existing `data-testid` hooks or `/v1` vs `/v2` routing.

## 2. User Stories & Scenarios

### US-1: Structured Cropper.js v2 Studio Layout on Demo Page (Priority: P1)
- **As a** visitor testing Cropper.Blazor v2 on `/demo` or `/v2`,
- **I want** actions grouped logically (Transform & Canvas, Selection Operations, Export & Async Streaming, Presets & Options, Element Architecture Settings),
- **So that** I can immediately understand and try v2 features without hunting through an unstructured wall of buttons.

**Acceptance Scenarios:**
1. **Given** the demo page loads, **When** viewing the hero banner, **Then** it displays version context (Cropper.js v2 custom elements + async background streaming), quick status chips (active drag mode, selection count, aspect ratio, zoom/mode), and a clear Reset Demo CTA.
2. **Given** the Actions section is expanded, **When** looking at controls, **Then** controls are organized into clear, labeled subsections (Canvas & Drag Mode, Image Transforms, Selection Geometry & Presets, Async Background Export, Multi-Selection Figures, Output Quality) rather than one flat ungrouped row.
3. **Given** the v2 Element Settings section is expanded, **When** tuning custom elements (`cropper-canvas`, `cropper-image`, `cropper-selection`, `cropper-grid` / `cropper-crosshair` / `cropper-handle`), **Then** each element card displays its HTML custom-element tag badge, clear visual grouping, and clean responsive spacing.

### US-2: Clear Visual Hierarchy on Landing / Home & Demo Components (Priority: P2)
- **As a** Blazor developer evaluating Cropper.Blazor v2,
- **I want** the v2 Home page (`Index.razor`) and Live Selection sidebar (`CropperDemoLiveSelection.razor`) to present a crisp, structured overview of v2 capabilities (custom elements, multi-selection, live `<CropperViewer>`, non-blocking `CroppedCanvasReceiver` & `ImageReceiver`),
- **So that** the library's modern architecture is immediately obvious.

## 3. Functional Requirements

- **FR-001**: Reorganize `CropperDemo.razor` and `CropperDemo.razor.css` with structured studio sections, section headers, grouped control cards, status badges, and refined responsive styles (desktop & mobile).
- **FR-002**: Enhance `CropperDemoLiveSelection.razor`, `CropperDemoPresets.razor`, `CropperDemoAdvancedSelections.razor`, `CropperDemoCroppedImageQuality.razor`, and `GetSetCropperData.razor` with consistent card headers, section captions, and visual hierarchy.
- **FR-003**: Preserve every existing `data-testid` attribute, interactive handler, and `/v1` / `/v2` single-app routing contract.
- **FR-004**: Polish `Index.razor` v2 highlights card grid so visitors see the v2 highlights (Custom Elements, Async Background Receivers, Live Viewers, Multi-Selection) cleanly structured above installation steps.

