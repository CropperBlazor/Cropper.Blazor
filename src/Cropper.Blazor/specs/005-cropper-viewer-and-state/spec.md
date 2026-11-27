# Feature Specification: 005 — Live CropperViewer & CropperState Synchronization

**Feature ID**: `005-cropper-viewer-and-state`  
**Mode**: Feature-per-Feature  
**Status**: Implemented & Verified  
**Governing Docs**: [Constitution](../../.specify/memory/constitution.md), [Architecture](../../.specify/memory/architecture.md)

---

## 1. Summary & Goals

Provide `<CropperViewer>` and `CropperState` so Blazor applications can render real-time, synchronized multi-size previews and multi-selection cards backed directly by Cropper.js v2's `<cropper-viewer>` custom element—completely eliminating redundant canvas snapshot polling and data URLs.

## 2. User Stories & Acceptance Scenarios

### US-1: Live Synchronized Preview via `<CropperViewer>`
- **As a** developer, **I want** to bind one or more `<CropperViewer>` components to a `CropperComponent` (via `CropperState` or selection selector) so previews update automatically as the user pans, zooms, rotates, or resizes.
- **Acceptance**:
  1. `<CropperViewer>` renders `<cropper-viewer>` and attaches to the target selection via `CropperViewerInteropCommands`.
  2. Supports resize modes (`both`, `horizontal`, `vertical`, `none`) and responsive CSS sizing.
  3. Detaches and cleans up JS state on disposal.

### US-2: Indexed Multi-Selection Live Preview Cards
- **As a** demo user, **I want** each selection card in multi-selection mode to display a live `<CropperViewer>` bound to its selection index instead of saved snapshot data URLs.
- **Acceptance**:
  1. `CropperDemoLiveSelection.razor` binds `<CropperViewer>` to each active/indexed selection.
  2. Zero redundant `toDataURL` snapshot generation occurs during selection movement.

## 3. Edge Cases
- Viewer mounted before `CropperComponent` finishes initialization: attaches cleanly once `CropperState` notifies readiness.
- Selection removed while viewer is bound: viewer gracefully clears without throwing JS errors.

