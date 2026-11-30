# Cropper.Blazor Agent Instructions

These instructions apply to all AI coding agents working in `Cropper.Blazor`.

## 1. Spec-Kit Development Workflow (Feature-per-Feature & Hybrid)

Always read `.specify/memory/constitution.md`, `.specify/memory/code-style.md`, and `.specify/memory/architecture.md` before designing or modifying features.

- **Feature-per-Feature mode (`specs/<NNN>-<feature-slug>/`)**: Required for new public JS/C# APIs, breaking interop changes, new Cropper.js v2 capabilities, or multi-component UI/UX reworks. Follow `constitution -> spec.md -> plan.md -> tasks.md -> implement -> verify`.
- **Hybrid mode (`specs/hybrid/<NNN>-<slug>.md`)**: Use for focused bug fixes, targeted refactors, tooling/docs updates, or batched multi-feature iterations using a single lightweight delta spec. Promote to Feature-per-Feature if scope expands to new public contracts.
- Scaffold new items with `.specify/scripts/powershell/create-new-feature.ps1` and check workspace health with `.specify/scripts/powershell/check-prerequisites.ps1`.
- Load the workspace skills `.agents/skills/speckit-workflow/SKILL.md`, `.agents/skills/cropper-blazor-verification/SKILL.md`, and `.agents/skills/github-pr-workflow/SKILL.md` whenever starting a feature, verifying changes, or preparing a push/PR.

## 2. Architecture & Coding Rules

1. **Cropper.js v2 Interop & Non-Blocking Receivers**:
   - Keep `Cropper.Blazor/Cropper/` modular across `CropperDecorator` and command classes (`cropperCanvasInteropCommands.ts`, `cropperImageInteropCommands.ts`, `cropperSelectionInteropCommands.ts`, `cropperDataInteropCommands.ts`, `cropperViewerInteropCommands.ts`).
   - **Never** use synchronous blocking `canvas.toDataURL(...)` in `Cropper.Blazor/Cropper/**/*.ts`.
   - Always deliver cropped/selection canvases asynchronously in the background via the **`CroppedCanvasReceiver`** pattern (`getCroppedCanvasInBackground`, `getSelectionCanvasInBackground`, `getSelectionCanvasByIndexInBackground`) and stream image bytes asynchronously via **`ImageReceiver`** (`sendImageInChunks`, `sendCanvasInChunks`, `canvas.toBlob`, `readBlobInChunks`).
   - Always verify event `correlationId` propagation across multi-instance cropper setups.
2. **C# Public API & Options**:
   - Keep option classes element-specific and prefer enum-backed properties over raw strings.
   - Maintain full XML doc comments (`CS1591`, `CS1572`, `CS1573` are errors on library builds).
   - Remove obsolete endpoints cleanly rather than retaining dead `[Obsolete]` shims; keep URL blob streaming on `IUrlImageInterop`.
   - Use Arrange-Act-Assert structure and naming conventions in xUnit/bUnit tests.
3. **Client Docs & Demo Site (Single Local Library)**:
   - Reference **only the single local `Cropper.Blazor` project library** from `Client` (do not support dual v1/v2 NuGet aliases simultaneously).
   - Use `<CropperViewer>` / `cropper-viewer` for live previews and selection cards instead of snapshot data URLs.
   - Style custom shapes with Cropper.js v2 `cropper-selection` / Shadow DOM (never legacy v1 `.cropper-crop-box .cropper-face` selectors or `cropper.min.css`).
   - Implement ViewMode / boundary-limiting behaviors in client-side examples using native Cropper.js custom element events.
   - Preserve `data-testid` attributes on demo controls.
4. **TypeScript Tests**:
   - Place all TypeScript tests in Vitest (`Cropper.Blazor.Tests` and `Cropper.Blazor/Cropper/**/*.coverage.test.ts`).
   - Default canvas/move handle behavior should preserve selection flexibility (allowing selection count of zero).

## 3. Mandatory Verification, Documentation & Clean-Before-Push Gate

Before concluding any development task, you **MUST** update docs when adding/changing functionality and pass 100% of core verification checks.

**Do NOT run** E2E tests (`Cropper.Blazor.IntegrationTests`), SuperLinter (`Cropper.Blazor.SuperLinter`), or Codecov (`Cropper.Blazor.Codecov`) during the default verification step unless explicitly requested.

1. **Documentation & Migration Guide**: After adding new functionality or changing public APIs, update relevant docs (`docs/`, `Client` examples) and the v1-to-v2 migration guide (`docs/migration-v1-to-v2.md` and `Client/Pages/Migration/MigrationGuidePage.razor`).
2. **Mandatory Local ESLint First (Fail-Fast)**: Always run `npm.cmd run lint` in `Cropper.Blazor/` locally immediately after any TypeScript edit (0 errors, 0 warnings) before running slower test suites or pushing.
3. **Parallelize Independent Work & Fail Fast**:
   - Parallelize independent read-only research, file edits, and non-conflicting checks (for example, TypeScript `npm.cmd run lint` + `npx.cmd tsc --noEmit` + Vitest coverage/unit tests alongside non-colliding .NET tasks, or delegating broad audits to subagents while builds/tests run).
   - Avoid running two `dotnet build`/`dotnet test` commands concurrently against projects that compile the same shared `Cropper.Blazor.csproj` `obj/` output; run `Cropper.Blazor.UnitTests` and `Client` sequentially or with `--no-dependencies` after a shared build.
   - When running long suites (Selenium E2E shards in `Cropper.Blazor.IntegrationTests` or Docker SuperLinter classes in `Cropper.Blazor.SuperLinter`), run independent shards/classes in parallel with **fail-fast** (`fail-fast: true` in CI matrices; cancel remaining long runs locally as soon as an earlier shard fails) rather than waiting for all slow suites to finish.
4. **Webpack Bundle & `.d.ts` Build**: `npm.cmd run build:debug` in `Cropper.Blazor/`.
5. **Vitest Coverage Suite**: `npm.cmd run coverage` in `Cropper.Blazor/` (100% passing).
6. **Vitest Unit Tests**: `npm.cmd test` in `Cropper.Blazor/` (executes `Cropper.Blazor.Tests`, 100% passing).
7. **C# Unit Tests (unit tests only)**: `dotnet test Cropper.Blazor.UnitTests/Cropper.Blazor.UnitTests.csproj` (100% passing across all TFMs `net6.0`–`net11.0`).
8. **Client & Docs Build**: `dotnet build Client/Cropper.Blazor.Client.csproj` (verifies `CompileDocs`, `WebCompiler`, and Blazor compilation).
9. **Clean Before Push**: Run `.specify/scripts/powershell/clean-generated.ps1` before committing/pushing so auto-generated files are never committed.

You can run steps 2–7 via `.specify/scripts/powershell/verify-feature.ps1`. Never mark a task complete while any required test, lint check, or build fails.

## 4. GitHub MCP Push & Pull Request Workflow

Use the project's GitHub MCP configuration (`.agents/mcp_config.json` / `.vscode/mcp.json`) to create branches, push commits, and open Pull Requests against `CropperBlazor/Cropper.Blazor`. Ensure all verification gates above pass 100% and run `.specify/scripts/powershell/clean-generated.ps1` before pushing or opening a PR.
