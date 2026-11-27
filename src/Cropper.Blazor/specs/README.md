# Cropper.Blazor Spec-Kit Specifications & SDD Contracts

This directory holds all **Spec-Driven Development (SDD)** contracts and **Spec-Kit** specifications for `Cropper.Blazor`, supporting both **Feature-per-Feature** and **Hybrid** workflows.

## 1. Governing Memory & SDD Contracts

| Artifact | Purpose |
| :--- | :--- |
| [Constitution](../.specify/memory/constitution.md) | Non-negotiable architecture, async receiver, single-library, and quality gates |
| [SDK Bridge](../.specify/memory/sdk-bridge.md) | How `Cropper.Blazor` connects to original `cropperjs` v2.1.1 SDK end-to-end |
| [System Architecture](../.specify/memory/architecture.md) | Layer diagram across Client, C# library, TS commands, and Shadow DOM |
| [Code Style](../.specify/memory/code-style.md) | C#, TypeScript, Razor/SCSS conventions and clean-before-push policy |
| [Testing & Verification](../.specify/memory/testing-and-verification.md) | Mandatory 100% unit/lint/build gates & explicit exclusions |
| [JS Interop Contract](./contracts/js-interop-contract.md) | Complete `window.cropper`, `window.cropperUrlImageHelper`, and `[JSInvokable]` contracts |
| [C# Public API Contract](./contracts/csharp-public-api-contract.md) | Complete inventory of C# components, wrappers, services, receivers, and helpers |
| [Data Model & Options](./contracts/data-model.md) | Element-specific option classes, enums, DTOs, converters, and event payloads |
| [Quickstart](./contracts/quickstart.md) | WASM/Server setup, async export recipes, and verification commands |

---

## 2. Workflow Modes

- **Feature-per-Feature (`specs/<NNN>-<feature-slug>/`)**: Required for new public C#/JS APIs, breaking interop changes, new Cropper.js v2 capabilities, or UI/UX redesigns (`spec.md`, `plan.md`, `tasks.md`, `checklist.md`).
- **Hybrid (`specs/hybrid/<NNN>-<slug>.md`)**: Lightweight delta spec for focused bug fixes, refactors, docs/skills updates, or batched cross-cutting work. Promote automatically if scope expands to new public contracts.

Scaffold commands:
```powershell
powershell -ExecutionPolicy Bypass -File .\.specify\scripts\powershell\create-new-feature.ps1 -Slug "my-feature" -Mode feature-per-feature
powershell -ExecutionPolicy Bypass -File .\.specify\scripts\powershell\create-new-feature.ps1 -Slug "my-fix" -Mode hybrid
```

---

## 3. Feature Specifications Catalog

| ID | Mode | Status | Scope | Spec |
| :--- | :--- | :--- | :--- | :--- |
| `001-async-cropped-canvas-receiver` | Feature-per-Feature | Done | Non-blocking `CroppedCanvasReceiver` & `ImageReceiver` streaming, zero `toDataURL`, obsolete removal | [spec.md](./001-async-cropped-canvas-receiver/spec.md) |
| `002-demo-v2-ui-ux-rework` | Feature-per-Feature | Done | Structured MudBlazor v2 demo UX, per-selection async BG export, clean v2 CSS | [spec.md](./002-demo-v2-ui-ux-rework/spec.md) |
| `003-cropperjs-v2-core-elements` | Feature-per-Feature | Done | Cropper.js v2 custom element wrappers, element-specific options, enum APIs, core commands | [spec.md](./003-cropperjs-v2-core-elements/spec.md) |
| `004-multi-selection-and-shapes` | Feature-per-Feature | Done | Multi-selection CRUD by index, custom v2 `cropper-selection` shapes, zero-selection handle default | [spec.md](./004-multi-selection-and-shapes/spec.md) |
| `005-cropper-viewer-and-state` | Feature-per-Feature | Done | `<CropperViewer>`, `CropperState`, live active & indexed previews without snapshots | [spec.md](./005-cropper-viewer-and-state/spec.md) |
| `006-events-and-correlation-ids` | Feature-per-Feature | Done | Strongly-typed JS events, `correlationId` isolation, native ViewMode boundary examples | [spec.md](./006-events-and-correlation-ids/spec.md) |
| `007-url-image-streaming-and-blob-interop` | Feature-per-Feature | Done | `IUrlImageInterop`, `DataUrlDecoder`, `blob-helper`, custom module path DI options | [spec.md](./007-url-image-streaming-and-blob-interop/spec.md) |
| `008-docs-site-and-v1-to-v2-migration` | Feature-per-Feature | Done | Single local library Client docs, v1-to-v2 Migration Guide, MCP toolchain & clean-before-push | [spec.md](./008-docs-site-and-v1-to-v2-migration/spec.md) |
| `hybrid-001-spec-kit-and-verification-gates` | Hybrid | Done | Spec-Kit setup, skills/rules, verification gates (excl. E2E/SuperLinter/Codecov) | [001-spec-kit-and-verification-gates.md](./hybrid/001-spec-kit-and-verification-gates.md) |
