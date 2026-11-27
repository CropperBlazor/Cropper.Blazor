# Cropper.Blazor Spec-Kit Specifications

This directory holds all **Spec-Kit** specifications for `Cropper.Blazor`, supporting both **Feature-per-Feature** and **Hybrid** workflows as governed by:
- [Project Constitution](../.specify/memory/constitution.md)
- [Code Style & Conventions](../.specify/memory/code-style.md)
- [System Architecture](../.specify/memory/architecture.md)
- [Testing & Verification Runbook](../.specify/memory/testing-and-verification.md)

## Workflow Modes

### 1. Feature-per-Feature (`specs/<NNN>-<feature-slug>/`)
Use for major capabilities, public JS/C# interop contracts, or UI/UX redesigns:
```text
specs/<NNN>-<feature-slug>/
├── spec.md       # User stories, requirements, acceptance scenarios, edge cases
├── plan.md       # Layered technical architecture (TS, C#, Client, Tests)
├── tasks.md      # Granular, ordered, parallelizable [P] implementation tasks
└── checklist.md  # Mandatory quality & verification gate sign-off
```
Scaffold with:
```powershell
.\.specify\scripts\powershell\create-new-feature.ps1 -Slug "my-feature" -Mode feature-per-feature
```

### 2. Hybrid (`specs/hybrid/<NNN>-<slug>.md`)
Use for targeted bug fixes, cross-cutting refactors, tooling/skills improvements, or batched multi-feature iterations where a single delta spec provides full traceability without overhead.
- If a hybrid delta grows to introduce new public interop contracts or multi-page UI changes, promote it into a `specs/<NNN>-<feature-slug>/` folder.
- Both modes share the **exact same mandatory verification gate** (`.specify/scripts/powershell/verify-feature.ps1`, excluding E2E, SuperLinter, and Codecov) and **clean-before-push** script (`.specify/scripts/powershell/clean-generated.ps1`).

Scaffold with:
```powershell
.\.specify\scripts\powershell\create-new-feature.ps1 -Slug "my-delta" -Mode hybrid
```

## Feature Specifications Catalog

| ID | Mode | Status | Scope | Spec |
| :--- | :--- | :--- | :--- | :--- |
| `001-async-cropped-canvas-receiver` | Feature-per-Feature | Done | Non-blocking `CroppedCanvasReceiver` & `ImageReceiver` streaming, zero `toDataURL`, obsolete removal | [spec.md](./001-async-cropped-canvas-receiver/spec.md) |
| `002-demo-v2-ui-ux-rework` | Feature-per-Feature | Done | Structured MudBlazor v2 demo UX, responsive inspector, clean v2 CSS | [spec.md](./002-demo-v2-ui-ux-rework/spec.md) |
| `003-cropperjs-v2-core-elements` | Feature-per-Feature | Done | Cropper.js v2 custom element wrappers, element-specific options, enum APIs, core commands | [spec.md](./003-cropperjs-v2-core-elements/spec.md) |
| `004-multi-selection-and-shapes` | Feature-per-Feature | Done | Multi-selection CRUD by index, custom v2 `cropper-selection` shapes, zero-selection handle default | [spec.md](./004-multi-selection-and-shapes/spec.md) |
| `005-cropper-viewer-and-state` | Feature-per-Feature | Done | `<CropperViewer>`, `CropperState`, live active & indexed previews without snapshots | [spec.md](./005-cropper-viewer-and-state/spec.md) |
| `006-events-and-correlation-ids` | Feature-per-Feature | Done | Strongly-typed JS events, `correlationId` isolation, native ViewMode boundary examples | [spec.md](./006-events-and-correlation-ids/spec.md) |
| `007-url-image-streaming-and-blob-interop` | Feature-per-Feature | Done | `IUrlImageInterop`, `DataUrlDecoder`, `blob-helper`, custom module path DI options | [spec.md](./007-url-image-streaming-and-blob-interop/spec.md) |
| `008-docs-site-and-v1-to-v2-migration` | Feature-per-Feature | Done | Single local library Client docs, v1-to-v2 Migration Guide, GitHub MCP & clean-before-push | [spec.md](./008-docs-site-and-v1-to-v2-migration/spec.md) |
| `hybrid-001-spec-kit-and-verification-gates` | Hybrid | Done | Spec-Kit setup, skills/rules, verification gates (excl. E2E/SuperLinter/Codecov) | [001-spec-kit-and-verification-gates.md](./hybrid/001-spec-kit-and-verification-gates.md) |
