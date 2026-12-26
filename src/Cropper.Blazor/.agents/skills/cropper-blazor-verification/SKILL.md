---
name: cropper-blazor-verification
description: Mandatory verification runbook for Cropper.Blazor development (excluding E2E, LintTests, and Codecov). Activate before completing any code, interop, demo UI, or test change to ensure ESLint, Webpack, Vitest unit & coverage tests (100%), C# unit tests (100%), Client build, docs updates, and pre-push cleanup all pass.
---

# Cropper.Blazor Verification Runbook

Every code, TypeScript interop, C# API, Razor/Client UI, or test change in `Cropper.Blazor` **MUST** pass 100% of the checks below before completion.

> **Always Enquire Before Long Suites**: Always **ask/inquire the user** before running `Cropper.Blazor.IntegrationTests` (Selenium E2E), `Cropper.Blazor.LintTests` (native parallel xUnit linters), or `Cropper.Blazor.Codecov`. When the user confirms, run them via the **2-phase parallel fail-fast pipeline** (`.\.specify\scripts\powershell\verify-parallel-all.ps1 -All`)!

---

## 1. Documentation & Migration Guide Check

When adding new functionality or changing public APIs:
- Update Markdown docs under `docs/` (`docs/migration-v1-to-v2.md`, `docs/async-canvas-receivers.md`).
- Update `Client` examples and `Client/Pages/Migration/MigrationGuidePage.razor`.
- Update the matching Spec-Kit spec (`specs/<NNN>-<slug>/` or `specs/hybrid/<NNN>-<slug>.md`).

---

## 2. 2-Phase Parallel & Fail-Fast Execution Rules

- **Mandatory Local ESLint First**: Run `npm.cmd run lint` and `npx.cmd tsc --noEmit` in `Cropper.Blazor/` (and `Cropper.Blazor.Tests/`) immediately after any `.ts` edit (0 errors, 0 warnings) before running slower suites or pushing.
- **Phase 1 — Parallel Producers (TS + .NET Build & Coverage)**:
  - Run the TypeScript lane (`lint` -> `tsc` -> `build:debug` -> `coverage` -> `test`) **in parallel** with the .NET lane (`dotnet build Cropper.Blazor.sln` -> `dotnet test Cropper.Blazor.UnitTests --no-build /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura ...`).
  - **Codecov Coverage Prerequisite**: `Cropper.Blazor.Codecov` MUST wait for Phase 1 to finish because `CodecovVerificationTests` verifies all 6 `Cropper.Blazor.UnitTests/coverage.net{6..11}.0.cobertura.xml` files plus `Cropper.Blazor/coverage/cobertura-coverage.xml` (`CODECOV_RUN_JS_TESTS=true`).
  - **Avoid MSBuild `obj/` Collisions**: Build `Cropper.Blazor.sln` once in Phase 1 so every Phase 2 `dotnet test` shard passes `--no-build`.
- **Phase 2 — Parallel Fail-Fast Fan-Out (After User Confirmation)**:
  - Once Phase 1 succeeds, run all confirmed suites **in parallel with fail-fast** (aborting remaining slow suites immediately when any job fails):
    - `Cropper.Blazor.Codecov` (`CODECOV_RUN_JS_TESTS=true`, `--no-build`)
    - `Cropper.Blazor.IntegrationTests` Selenium E2E shards (`DocsPageTests`, `CropperDemoTests`, `BlazorServerSmartChunkingTests`, `ExamplesDemoE2ETests`, `--no-build`)
    - `Cropper.Blazor.LintTests` 8 native parallel xUnit classes in `NativeLinterTests.cs` (`DotNetFormatLintTests`, `EditorConfigLintTests`, `EsLintAndTypeCheckTests`, `StylelintTests`, `HtmlHintTests`, `JscpdTests`, `JsonAndConflictsLintTests`, `GitHubWorkflowsLintTests`, `--no-build`)
  - Helper script: `.\.specify\scripts\powershell\verify-parallel-all.ps1 -All` (or selective flags `-IncludeCodecov`, `-IncludeE2E`, `-IncludeSuperLinter`).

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
5. **C# Unit Tests (100% passing across `net6.0`–`net11.0`, excluding E2E/LintTests/Codecov)**:
   ```powershell
   dotnet test Cropper.Blazor.UnitTests/Cropper.Blazor.UnitTests.csproj
   ```
6. **Client & Docs Build (`CompileDocs` + `WebCompiler` + Blazor WebAssembly)**:
   ```powershell
   dotnet build Client/Cropper.Blazor.Client.csproj
   ```
7. **Mandatory Pre-Ship Review Gate (6-Point Check)**:
   - Before final verification on any non-trivial change, verify: (1) local `cropperjs` SDK `cropper.d.ts`/`cropper.esm.js` defaults/attributes/methods/events parity, (2) TS/C# lifecycle disposal, memory leaks & concurrency (`Interlocked.Exchange`, `Volatile.Read`, atomic `TrySetResult`, `[JSInvokable]` `IsDisposed`), (3) multi-platform Blazor host safety (`WASM`/`Server`/`Auto`/`MAUI`/`WPF`), (4) outside-in Demo/Examples/Standalone consumer trace, (5) security, `verify-nupkg.cjs`, `check-workflows.cjs`, and E2E `AssertNoLeakedInteropResources()`/`WithViewport(...)`, and (6) the separate DRY/architecture and `.md` audits below.
8. **Separate Mandatory Step — Post-Change DRY, Shared Constants/Helpers & Structural Architecture Audit**:
   - Before finishing any feature or refactor, audit touched and surrounding files to reuse existing shared helpers/constants/test bases (`Constants/*`, `Cropper/constants/*`, `Cropper/helpers/*`, `Cropper.Blazor.Testing`), eliminate magic strings/numbers/symbols and duplicated logic, verify clean modular/pattern structure (Facade, Adapter, Remote Proxy, Template Method, Command Partitioning, Registry — avoiding over-engineering), and loop with fresh-context checks until 0 verified issues remain.
9. **Separate Mandatory Step — Markdown (`.md`) Auto-Update, Add, Remove & Misunderstanding Audit**:
   - Before finishing any task, run a dedicated pass across all user-facing and internal `.md` files (`README.md`, `NuGet_README.md`, `docs/*.md`, `AGENTS.md`, `.agents/skills/**/*.md`, `.specify/memory/*.md`, `specs/README.md`, `.github/*.md`) to **update** changed APIs/defaults/versions, **add** missing docs/rules, **remove** retired/stale references, and **find & resolve misunderstandings** (uncompilable snippets, v1-vs-v2 behavioral drift, contradictory rules, or broken links/anchors/Mermaid diagrams).

---

## 4. Architectural Safety Audits

Confirm zero regressions:
- **Zero `canvas.toDataURL(`** in `Cropper.Blazor/Cropper/**/*.ts`.
- **Zero `[Obsolete]` endpoints** left in `Cropper.Blazor/`.
- **Zero legacy v1 `.cropper-crop-box .cropper-face` styles** or `cropper.min.css` references in `Client/`.
- **Single local project library**: `Client/Cropper.Blazor.Client.csproj` references only `../Cropper.Blazor/Cropper.Blazor.csproj`.
- **XML Documentation & Signature Parity**: Zero missing or mixed/stale XML docs on `Cropper.Blazor.csproj` (`CS1591`, `CS1571`–`CS1574`, `CS1580`–`CS1590` enforced as errors across `net6.0`–`net11.0`); confirm `<summary>`, `<typeparam>`, `<param>`, `<paramref>`, `<returns>`/`<value>`, `<remarks>`, and `<exception cref="...">` match current signatures/defaults/validations/exceptions (no stale v1 or copy-pasted overload text), interface (`ICropperJsInterop*`, `IUrlImageInterop`, `IBaseJsInterop`, `ICropperComponentBase`) and implementation signatures/nullability match 100% (no redundant `[NotNull]` on value types like `Guid`), and 1-to-1 interface implementations use `/// <inheritdoc />`.

---

## 5. Clean Auto-Generated Artifacts Before Push

After all verification gates pass 100%, clean auto-generated artifacts before staging or pushing commits:

```powershell
.\.specify\scripts\powershell\clean-generated.ps1
```
