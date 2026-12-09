# Feature Specification: <Feature Title>

- **Feature ID**: `<NNN>-<feature-slug>`
- **Mode**: `feature-per-feature`
- **Status**: `Draft | In Progress | Verified | Done`
- **Constitution Alignment**: Verified against `.specify/memory/constitution.md`

---

## 1. Problem Statement & Motivation

Describe the user or developer problem and why this feature is needed in Cropper.Blazor.

## 2. User Stories & Scenarios

### US-1: <Primary User Story> (Priority: P1)
- **As a** Blazor developer / demo user,
- **I want** ...,
- **So that** ...

**Acceptance Scenarios:**
1. **Given** ..., **When** ..., **Then** ...
2. **Given** ..., **When** ..., **Then** ...

### US-2: <Secondary User Story> (Priority: P2)
...

## 3. Functional Requirements

- **FR-001**: ...
- **FR-002**: ...

## 4. Non-Functional Requirements & Guardrails

- **NFR-001 (Non-Blocking Interop)**: No synchronous `canvas.toDataURL` blocking calls on the UI thread; use `CroppedCanvasReceiver` / `ImageReceiver` async background patterns.
- **NFR-002 (Versioning)**: Maintain `/v1` and `/v2` route isolation within the single Client app.
- **NFR-003 (Testability)**: Cover all new TS branches in Vitest and C# contracts in xUnit/bUnit (AAA pattern).

## 5. Edge Cases

- Missing cropper instance / disposed component
- Invalid parameters (e.g., quality outside `[0, 1]`, non-positive chunk size, out-of-range selection index)
- Responsive mobile & desktop layouts (if UI-affecting)

## 6. Out of Scope

Explicitly list what is not included in this feature.

