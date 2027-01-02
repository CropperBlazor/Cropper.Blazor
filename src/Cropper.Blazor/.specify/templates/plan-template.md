# Implementation Plan: <Feature Title>

- **Feature ID**: `<NNN>-<feature-slug>`
- **Spec Reference**: `./spec.md`
- **Mode**: `feature-per-feature`

---

## 1. Constitution Compliance Check

- [ ] Uses Cropper.js v2 custom-element architecture and focused interop command classes
- [ ] Uses non-blocking async `CroppedCanvasReceiver` / `ImageReceiver` patterns (no blocking `toDataURL` in `.ts`)
- [ ] Preserves strongly-typed options, enums, XML docs, and event correlation IDs
- [ ] Preserves single-app `/v1` & `/v2` docs routing and existing `data-testid` attributes

## 2. Architecture & Affected Layers

### 2.1 TypeScript Interop (`Cropper.Blazor/Cropper/`)
- Files to modify/add:
- Method contracts & types:

### 2.2 C# Library (`Cropper.Blazor/`)
- Interfaces (`ICropperJsInterop`), services (`CropperJsInterop.*`), components (`CropperComponent.*`, receivers), models:

### 2.3 Client & Demo Pages (`Client/`)
- Pages, shared components, examples, CSS/SCSS:

### 2.4 Tests (`Cropper.Blazor.UnitTests/`, `Cropper.Blazor.Tests/`, `Cropper.Blazor/Cropper/*.coverage.test.ts`)
- Unit tests & coverage additions (non-E2E):

## 3. Risks & Mitigations

| Risk | Impact | Mitigation |
| :--- | :--- | :--- |
| | | |

## 4. Verification Plan

Run `.specify/scripts/powershell/verify-feature.ps1` (ESLint, Webpack, Vitest unit + coverage, C# UnitTests, Client build).

