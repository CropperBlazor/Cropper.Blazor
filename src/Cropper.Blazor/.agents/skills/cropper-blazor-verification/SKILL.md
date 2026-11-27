---
name: cropper-blazor-verification
description: Mandatory verification runbook for Cropper.Blazor development (excluding E2E, SuperLinter, and Codecov). Activate before completing any code, interop, demo UI, or test change to ensure ESLint, Webpack, Vitest unit & coverage tests (100%), C# unit tests (100%), Client build, docs updates, and pre-push cleanup all pass.
---

# Cropper.Blazor Verification Runbook

Every code, TypeScript interop, C# API, Razor/Client UI, or test change in `Cropper.Blazor` **MUST** pass 100% of the checks below before completion.

> **Explicit Exclusions**: Do **NOT** run `Cropper.Blazor.IntegrationTests` (E2E), `Cropper.Blazor.SuperLinter`, or `Cropper.Blazor.Codecov` in this default verification gate unless the user explicitly asks to run them.

---

## 1. Documentation & Migration Guide Check

When adding new functionality or changing public APIs:
- Update Markdown docs under `docs/` (`docs/migration-v1-to-v2.md`, `docs/async-canvas-receivers.md`).
- Update `Client` examples and `Client/Pages/Migration/MigrationGuidePage.razor`.
- Update the matching Spec-Kit spec (`specs/<NNN>-<slug>/` or `specs/hybrid/<NNN>-<slug>.md`).

---

## 2. Automated Verification Gate (Steps 1–6)

Run the unified verification script from `src/Cropper.Blazor/`:

```powershell
.\.specify\scripts\powershell\verify-feature.ps1
```

Or run each required step individually:

1. **TypeScript ESLint (0 errors, 0 warnings)**:
   ```powershell
   Push-Location Cropper.Blazor; npm.cmd run lint; Pop-Location
   ```
2. **Webpack Bundle & `.d.ts` Generation**:
   ```powershell
   Push-Location Cropper.Blazor; npm.cmd run build:debug; Pop-Location
   ```
3. **Vitest Coverage Tests (100% passing)**:
   ```powershell
   Push-Location Cropper.Blazor; npm.cmd run coverage; Pop-Location
   ```
4. **Vitest Unit Tests (100% passing — `Cropper.Blazor.Tests`)**:
   ```powershell
   Push-Location Cropper.Blazor; npm.cmd test; Pop-Location
   ```
5. **C# Unit Tests (100% passing across `net6.0`–`net10.0`, excluding E2E/SuperLinter/Codecov)**:
   ```powershell
   dotnet test Cropper.Blazor.UnitTests/Cropper.Blazor.UnitTests.csproj
   ```
6. **Client & Docs Build (`CompileDocs` + `WebCompiler` + Blazor WebAssembly)**:
   ```powershell
   dotnet build Client/Cropper.Blazor.Client.csproj
   ```

---

## 3. Architectural Safety Audits

Confirm zero regressions:
- **Zero `canvas.toDataURL(`** in `Cropper.Blazor/Cropper/**/*.ts`.
- **Zero `[Obsolete]` endpoints** left in `Cropper.Blazor/`.
- **Zero legacy v1 `.cropper-crop-box .cropper-face` styles** or `cropper.min.css` references in `Client/`.
- **Single local project library**: `Client/Cropper.Blazor.Client.csproj` references only `../Cropper.Blazor/Cropper.Blazor.csproj`.
- **XML Docs**: Zero `CS1591`, `CS1572`, `CS1573` errors on `Cropper.Blazor.csproj`.

---

## 4. Clean Auto-Generated Artifacts Before Push

After all verification gates pass 100%, clean auto-generated artifacts before staging or pushing commits:

```powershell
.\.specify\scripts\powershell\clean-generated.ps1
```
