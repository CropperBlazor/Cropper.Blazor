# Cropper.Blazor Agent Instructions

These instructions apply to all AI coding agents working in `Cropper.Blazor`.

## 1. Spec-Kit Development Workflow (Feature-per-Feature & Hybrid)

Always read `.specify/memory/constitution.md`, `.specify/memory/code-style.md`, and `.specify/memory/architecture.md` before designing or modifying features.

- **Feature-per-Feature mode (`specs/<NNN>-<feature-slug>/`)**: Required for new public JS/C# APIs, breaking interop changes, new Cropper.js v2 capabilities, or multi-component UI/UX reworks. Follow `constitution -> spec.md -> plan.md -> tasks.md -> implement -> verify`.
- **Hybrid mode (`specs/hybrid/<NNN>-<slug>.md`)**: Use for focused bug fixes, targeted refactors, tooling/docs updates, or batched multi-feature iterations using a single lightweight delta spec. Promote to Feature-per-Feature if scope expands to new public contracts.
- Scaffold new items with `.specify/scripts/powershell/create-new-feature.ps1` and check workspace health with `.specify/scripts/powershell/check-prerequisites.ps1`.
- Load the workspace skills `.agents/skills/speckit-workflow/SKILL.md`, `.agents/skills/cropper-blazor-verification/SKILL.md`, and `.agents/skills/github-pr-workflow/SKILL.md` whenever starting a feature, verifying changes, or preparing a push/PR.

## 2. Architecture & Coding Rules

1. **Cropper.js v2 Interop, Folder Structure & Non-Blocking Receivers**:
   - Follow the modular TypeScript folder structure under `Cropper.Blazor/Cropper/`:
     - `cropperJsInterop.ts` (thin `CropperDecorator` facade & window globals) and `cropperJsInterop.types.ts` (shared internal types)
     - `constants/` (`cropperInteropConstants.ts` — all DOM tags, selectors, attributes, event names, `[JSInvokable]` method names, matrix indices, default numeric values, and error formatters; **no magic strings/numbers**)
     - `commands/` (`cropperCanvasInteropCommands.ts`, `cropperDataInteropCommands.ts`, `cropperImageInteropCommands.ts`, `cropperSelectionInteropCommands.ts`, `cropperViewerInteropCommands.ts`)
     - `services/` (`cropperBackgroundExports.ts`, `cropperEventDispatcher.ts`, `cropperOptionsApplier.ts`)
     - `helpers/` (`blob-helper.ts`, `cropper-url-image-helper.ts`, `cropperEventHelpers.ts`, `cropperTemplateBuilder.ts`)
     - `types/` (public & interop `.d.ts` / type contracts)
   - Register every new runtime `.ts` file in both `Cropper.Blazor/vitest.coverage.config.ts` and `Cropper.Blazor.Codecov/CodecovVerificationTests.cs` (must hit **100% Stmts/Branch/Funcs/Lines**).
   - **Never** use explicit `any` in runtime TypeScript files or type declarations (`@typescript-eslint/no-explicit-any: "error"`), **never** use synchronous blocking `canvas.toDataURL(...)`, and prefer `console.error` over `console.log` for errors.
   - Always deliver cropped/selection canvases asynchronously in the background via **`CroppedCanvasReceiver`** (`getCroppedCanvasInBackground`, `getSelectionCanvasInBackground`, `getSelectionCanvasByIndexInBackground`) and stream image bytes or 1-RTT Object URLs asynchronously via **`ImageReceiver`** (`sendImageInChunks`, `sendCanvasInChunks`, `sendSelectionCanvasObjectUrl*InBackground`, `CompleteImageTransferWithChunk`, `canvas.toBlob`, `readBlobInChunks` with `reader.cancel()` on cancellation).
   - Always verify event `correlationId` propagation across multi-instance cropper setups.
2. **C# Public API, Constants & Options**:
   - Keep C# interop identifiers, defaults, and error messages centralized in `Cropper.Blazor/Constants/*.cs` (no scattered magic strings/numbers).
   - Keep option classes element-specific and prefer enum-backed properties over raw strings.
   - Maintain full XML doc comments (`CS1591`, `CS1572`, `CS1573` are errors on library builds). Ensure `Cropper.Blazor.Client.Compiler` (`DocStrings.cs`) and `ApiLink.cs` inspect `GetExportedTypes()` only so `internal` constants/helpers never leak into API docs.
   - Remove obsolete endpoints cleanly rather than retaining dead `[Obsolete]` shims; keep URL blob streaming on `IUrlImageInterop`, opt-in `revokePreviousBlobUrl = false` on background replacements (v1 parity), and safe teardown exception catches (`JSDisconnectedException`, `TaskCanceledException`, `ObjectDisposedException`).
   - Use Arrange-Act-Assert structure and naming conventions in xUnit/bUnit tests.
3. **Client Docs & Demo Site (Single Local Library)**:
   - Reference **only the single local `Cropper.Blazor` project library** from `Client` (do not support dual v1/v2 NuGet aliases simultaneously).
   - Use `<CropperViewer>` / `cropper-viewer` for live previews and selection cards instead of snapshot data URLs.
   - Always dispose receivers (`using ImageReceiver` / `using CroppedCanvasReceiver`), use `await receiver.GetObjectUrlAsync()` for Object URLs, pass `onError` on callback-based `CroppedCanvasReceiver` calls, avoid `async void` in Blazor components, and keep `Snippets.cs` in sync with all `*_ScriptCode.html` tabs.
   - Style custom shapes with Cropper.js v2 `cropper-selection` / Shadow DOM (never legacy v1 `.cropper-crop-box .cropper-face` selectors or `cropper.min.css`).
   - Implement ViewMode / boundary-limiting behaviors in client-side examples using native Cropper.js custom element events.
   - Preserve `data-testid` attributes on demo controls.
4. **TypeScript Tests**:
   - Place unit/stress tests in `Cropper.Blazor.Tests` and 100% coverage suites in `Cropper.Blazor/Cropper/**/*.coverage.test.ts` (keep `isolate: true` in `vitest.coverage.config.ts` so `customElements` registrations never leak across suites).
   - Default canvas/move handle behavior should preserve selection flexibility (allowing selection count of zero).

## 3. Mandatory Verification, Documentation & Clean-Before-Push Gate

Before concluding any development task, you **MUST** update docs when adding/changing functionality and pass 100% of core verification checks.

**Always inquire/ask the user before running** E2E tests (`Cropper.Blazor.IntegrationTests`), SuperLinter (`Cropper.Blazor.SuperLinter`), or Codecov (`Cropper.Blazor.Codecov`). Do NOT run them during the default verification step without explicit user confirmation; once confirmed, execute SuperLinter and E2E shards in parallel with **fail-fast**.

1. **Documentation & Migration Guide**: After adding new functionality or changing public APIs, update relevant docs (`docs/`, `Client` examples) and the v1-to-v2 migration guide (`docs/migration-v1-to-v2.md` and `Client/Pages/Migration/MigrationGuidePage.razor`).
2. **Mandatory Local ESLint & Typecheck First (Fail-Fast)**: Always run `npm.cmd run lint` and `npx.cmd tsc --noEmit` in `Cropper.Blazor/` (plus `npx.cmd tsc --noEmit` in `Cropper.Blazor.Tests/`) locally immediately after any TypeScript edit (0 errors, 0 warnings) before running slower test suites or pushing.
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
