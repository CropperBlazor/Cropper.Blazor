# Feature Specification: 004 — Multi-Selection Management & Custom Shapes

**Feature ID**: `004-multi-selection-and-shapes`  
**Mode**: Feature-per-Feature  
**Status**: Implemented & Verified  
**Governing Docs**: [Constitution](../../.specify/memory/constitution.md), [Architecture](../../.specify/memory/architecture.md)

---

## 1. Summary & Goals

Support Cropper.js v2's multi-selection capabilities (`multiple` selections on a single canvas), programmatic creation/modification/inspection by index, custom selection shapes (`default`, `circle`, `pentagon`, `arrow`, `close`), and non-blocking async export of any active or indexed selection via `CroppedCanvasReceiver`.

## 2. User Stories & Acceptance Scenarios

### US-1: Multiple Selections & Zero-Selection Flexibility
- **As a** user, **I want** to create, resize, move, and clear multiple selections simultaneously, and allow zero active selections when default handle action is `select`.
- **Acceptance**:
  1. `CreateSelection(x, y, width, height)` creates a new `cropper-selection` element.
  2. `ChangeSelectionByIndex(index, x, y, width, height, aspectRatio)` updates a specific selection safely (no-op when out of bounds).
  3. `GetSelectionCountAsync()` and `GetSelectionsDataAsync()` return accurate counts and `CropperSelectionData` records (including `Index`, `Active`, `X`, `Y`, `Width`, `Height`, `AspectRatio`, `Shape`).

### US-2: Custom Selection Shapes (v2 Shadow DOM & `data-cropper-face`)
- **As a** developer, **I want** per-selection visual shapes (`default`, `circle`, `pentagon`, `arrow`, `close`) applied cleanly to `cropper-selection` via `data-cropper-face` attributes without legacy v1 `.cropper-crop-box .cropper-face` CSS selectors.
- **Acceptance**:
  1. `SetSelectionShape(shape)` and `SetSelectionShapeByIndex(index, shape)` set or clear `data-cropper-face`.
  2. Setting `"default"` removes `data-cropper-face`.
  3. Client CSS targets `.img-container.cropper-face-* cropper-selection` and `cropper-selection[data-cropper-face="..."]`.

### US-3: Async Export of Active & Indexed Selections
- **As a** developer, **I want** to export the active selection or any indexed selection asynchronously without blocking the UI thread.
- **Acceptance**:
  1. `GetSelectionCanvasInBackgroundAsync` and `GetSelectionCanvasByIndexInBackgroundAsync` deliver `CroppedCanvas` via `CroppedCanvasReceiver`.
  2. Out-of-range selection index returns cleanly without throwing uncaught JS errors or hanging Blazor.
  3. Synchronous blocking `GetSelectionCanvasReferenceByIndexAsync` and `selectionToCanvasDataURL` are removed.

## 3. Edge Cases
- Out-of-bounds index on `ChangeSelectionByIndex`, `SetSelectionShapeByIndex`, or `GetSelectionCanvasByIndexInBackgroundAsync`: safely ignored without exceptions.
- Zero selections (`count == 0`): demo controls and `CropperViewer` handle empty selection state cleanly.

