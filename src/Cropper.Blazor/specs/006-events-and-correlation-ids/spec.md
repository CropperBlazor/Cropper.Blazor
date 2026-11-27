# Feature Specification: 006 — Cropper Events, Correlation IDs & ViewMode Examples

**Feature ID**: `006-events-and-correlation-ids`  
**Mode**: Feature-per-Feature  
**Status**: Implemented & Verified  
**Governing Docs**: [Constitution](../../.specify/memory/constitution.md), [Architecture](../../.specify/memory/architecture.md)

---

## 1. Summary & Goals

Deliver strongly-typed Blazor event callbacks (`OnReadyEvent`, `OnCropStartEvent`, `OnCropMoveEvent`, `OnCropEndEvent`, `OnCropEvent`, `OnZoomEvent`) wrapped in `JSEventData<T>` with strict `correlationId` isolation across multi-instance cropper pages, while implementing ViewMode / boundary-limiting behaviors cleanly in client examples via native Cropper.js v2 custom element events.

## 2. User Stories & Acceptance Scenarios

### US-1: Strongly-Typed JS-to-Blazor Events
- **As a** developer, **I want** `CropReadyEvent`, `CropStartEvent`, `CropMoveEvent`, `CropEndEvent`, `CropEvent`, and `ZoomEvent` deserialized via `JSEventData<T>` and `ActionEventJsonConverter` so event handlers receive exact geometry, scale, rotation, and action metadata.
- **Acceptance**:
  1. `CropperComponent.razor.Events.cs` exposes `[JSInvokable]` handlers (`IsReady`, `CropperIsStarted`, `CropperIsMoved`, `CropperIsEnded`, `CropperIsCroped`, `CropperIsZoomed`).
  2. `ActionEvent` deserializes safely via `ActionEventJsonConverter`.

### US-2: Multi-Instance Event `correlationId` Isolation
- **As a** developer rendering multiple `<CropperComponent>` instances on one page, **I want** every JS event payload to propagate the originating instance's `correlationId` so events never bleed across components.
- **Acceptance**:
  1. `Options.CorrelationId` is propagated from JS event serialization into `JSEventData<T>` payloads.
  2. Unit tests verify `correlationId` preservation across multiple active cropper instances.

### US-3: Native ViewMode / Boundary Limiting in Client Examples
- **As a** user exploring ViewModes, **I want** ViewMode 0/1/2/3 boundary constraints implemented via native `cropper-image` / `cropper-selection` custom element events in client examples rather than bloated core interop hacks.
- **Acceptance**:
  1. `Client/Pages/ViewModes/*` demonstrates boundary enforcement using Cropper.js v2 events.

## 3. Edge Cases
- Unsubscribed event handlers (`null` `Action<...>`): invoking `[JSInvokable]` callbacks is a safe no-op.
- Rapid zoom/drag gestures: event serialization remains non-blocking and lightweight.

