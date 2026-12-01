---
name: cropper-blazor-verification
description: Mandatory verification runbook for Cropper.Blazor development (excluding E2E, SuperLinter, and Codecov). Activate before completing any code, interop, demo UI, or test change to ensure ESLint, Webpack, Vitest unit & coverage tests (100%), C# unit tests (100%), Client build, docs updates, and pre-push cleanup all pass.
---

# Cropper.Blazor Verification Runbook

Every code, TypeScript interop, C# API, Razor/Client UI, or test change in `Cropper.Blazor` **MUST** pass 100% of the checks below before completion.

> **Always Enquire Before Long Suites**: Always **ask/inquire the user** before running `Cropper.Blazor.IntegrationTests` (Selenium E2E), `Cropper.Blazor.SuperLinter` (Docker), or `Cropper.Blazor.Codecov`. When the user confirms, run SuperLinter and E2E shards **in parallel** with **fail-fast**!

---

## 1. Documentation & Migration Guide Check

When adding new functionality or changing public APIs:
- Update Markdown docs under `docs/` (`docs/migration-v1-to-v2.md`, `docs/async-canvas-receivers.md`).
- Update `Client` examples and `Client/Pages/Migration/MigrationGuidePage.razor`.
- Update the matching Spec-Kit spec (`specs/<NNN>-<slug>/` or `specs/hybrid/<NNN>-<slug>.md`).

---

## 2. Parallel & Fail-Fast Execution Rules

- **Mandatory Local ESLint First**: Run `npm.cmd run lint` in `Cropper.Blazor/` immediately after any `.ts` edit (0 errors, 0 warnings) before running slower suites or pushing.
- **Parallelize Independent Work**: Run independent fast checks in parallel (for example, `npm.cmd run lint` + `npx.cmd tsc --noEmit`, or `npm.cmd run coverage` + `npm.cmd test` alongside non-conflicting tasks) and stop immediately when a fast gate fails.
- **Avoid MSBuild `obj/` Collisions**: Do not run two `dotnet build`/`dotnet test` commands concurrently that both compile `Cropper.Blazor.csproj` into the same `obj/` directory.
- **Fail Fast on Long Suites**: When explicitly running long suites (`Cropper.Blazor.IntegrationTests` Selenium E2E shards or `Cropper.Blazor.SuperLinter` Docker classes), execute independent shards/classes in parallel with fail-fast so a failure aborts remaining slow suites immediately.

---

## 3. Automated Verification Gate (Steps 1–6)

Run the unified verification script from `src/Cropper.Blazor/`:

```powershell
.\.specify\scripts\powershell\verify-feature.ps1
```

Or run each required step individually (parallelizing independent fast checks):

1. **TypeScript ESLint & Typecheck (0 errors, 0 warnings — run locally right after TS edits)**:
   ```powershell
   Push-Location Cropper.Blazor; npm.cmd run lint; npx.cmd tsc --noEmit; Pop-Location
   Push-Location Cropper.Blazor.Tests; npx.cmd tsc --noEmit; Pop-Location
   ```
2. **Webpack Bundle & `.d.ts` Generation**:
   ```powershell
   Push-Location Cropper.Blazor; npm.cmd run build:debug; Pop-Location
   ```
3. **Vitest Coverage Tests (100% Stmts/Branch/Funcs/Lines across all runtime TS files)**:
   ```powershell
   Push-Location Cropper.Blazor; npm.cmd run coverage; Pop-Location
   ```
4. **Vitest Unit Tests (100% passing — `Cropper.Blazor.Tests`)**:
   ```powershell
   Push-Location Cropper.Blazor; npm.cmd test; Pop-Location
   ```
5. **C# Unit Tests (100% passing across `net6.0`–`net11.0`, excluding E2E/SuperLinter/Codecov)**:
   ```powershell
   dotnet test Cropper.Blazor.UnitTests/Cropper.Blazor.UnitTests.csproj
   ```
6. **Client & Docs Build (`CompileDocs` + `WebCompiler` + Blazor WebAssembly)**:
   ```powershell
   dotnet build Client/Cropper.Blazor.Client.csproj
   ```

---

## 4. Architectural Safety Audits

Confirm zero regressions:
- **Zero `canvas.toDataURL(`** in `Cropper.Blazor/Cropper/**/*.ts`.
- **Zero `[Obsolete]` endpoints** left in `Cropper.Blazor/`.
- **Zero legacy v1 `.cropper-crop-box .cropper-face` styles** or `cropper.min.css` references in `Client/`.
- **Single local project library**: `Client/Cropper.Blazor.Client.csproj` references only `../Cropper.Blazor/Cropper.Blazor.csproj`.
- **XML Docs**: Zero `CS1591`, `CS1572`, `CS1573` errors on `Cropper.Blazor.csproj`.

---

## 5. Clean Auto-Generated Artifacts Before Push

After all verification gates pass 100%, clean auto-generated artifacts before staging or pushing commits:

```powershell
.\.specify\scripts\powershell\clean-generated.ps1
```
