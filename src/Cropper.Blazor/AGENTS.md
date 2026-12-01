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
   - **No AI / Vibecode Design Smells & Strict MudBlazor Theme Hygiene**:
     - Never add sparkle/announcement pill balloons (`AutoAwesome`, multi-line `border-radius: 999px` badges), radial-gradient hero blob cards, pastel tinted icon square wrappers, gratuitous card hover-jump (`translateY`) animations, or generic marketing buzzword banners. Use clean flat MudBlazor surfaces (`MudPaper Outlined="true"`, `MudCard Outlined="true"`).
     - **Never use `Color="Color.Secondary"` on body `<MudText>`** (in `Theme.cs`, `PaletteDark.Secondary` is `#38beff` neon cyan and `PaletteLight.Secondary` is `#E73C7E` pink). Always use `Class="mud-text-secondary"` (`var(--mud-palette-text-secondary)`) for muted body copy and captions.
     - **Responsive Across Mobile, Tablet, Laptop & PC**: Ensure zero horizontal overflow and readable typography across Mobile (`360–430px`), Tablet (`768px`), Laptop (`1280px`), and Desktop/4K (`1920px+`) using responsive `clamp(...)` headings, `overflow-wrap: break-word`, non-sticky mobile headers (`<= 960px`), and `overflow-x: auto` on code/install bars.
     - **Visual & Design MCP Verification**: Use the configured `figma`, `chrome-devtools`, and `playwright` MCP servers (`.agents/mcp_config.json` / `.vscode/mcp.json`) to verify layouts across Mobile (`375×812`), Tablet (`768×1024`), Laptop (`1280×800`), and Desktop (`1920×1080`) in both Light and Dark modes after UI changes.
4. **TypeScript Tests**:
   - Place unit/stress tests in `Cropper.Blazor.Tests` and 100% coverage suites in `Cropper.Blazor/Cropper/**/*.coverage.test.ts` (keep `isolate: true` in `vitest.coverage.config.ts` so `customElements` registrations never leak across suites).
   - Default canvas/move handle behavior should preserve selection flexibility (allowing selection count of zero).

## 3. Mandatory Verification, Documentation & Clean-Before-Push Gate

Before concluding any development task, you **MUST** update docs when adding/changing functionality and pass 100% of core verification checks.

**Always inquire/ask the user before running** E2E tests (`Cropper.Blazor.IntegrationTests`), SuperLinter (`Cropper.Blazor.SuperLinter`), Codecov (`Cropper.Blazor.Codecov`), or SonarLint/SonarQube analysis. Do NOT run them during the default verification step without explicit user confirmation; once confirmed, execute them via the **2-phase parallel fail-fast pipeline** (`.specify/scripts/powershell/verify-parallel-all.ps1`).

1. **Documentation & Migration Guide**: After adding new functionality or changing public APIs, update relevant docs (`docs/`, `Client` examples) and the v1-to-v2 migration guide (`docs/migration-v1-to-v2.md` and `Client/Pages/Migration/MigrationGuidePage.razor`).
2. **Mandatory Local ESLint & Typecheck First (Fail-Fast)**: Always run `npm.cmd run lint` and `npx.cmd tsc --noEmit` in `Cropper.Blazor/` (plus `npx.cmd tsc --noEmit` in `Cropper.Blazor.Tests/`) locally immediately after any TypeScript edit (0 errors, 0 warnings) before running slower test suites or pushing.
3. **2-Phase Parallel Test Execution & Fail-Fast Rules (Codecov + E2E + SuperLinter + SonarLint)**:
   - **Phase 1 — Build & Coverage Artifact Producers (Parallel across JS/TS & .NET)**:
     - Run TypeScript gates (`npm.cmd run lint` -> `tsc --noEmit` on lib & tests -> `npm.cmd run build:debug` -> `npm.cmd run coverage` -> `npm.cmd test`) **in parallel** with the single shared .NET solution build + unit coverage collection (`dotnet build Cropper.Blazor.sln` -> `dotnet test Cropper.Blazor.UnitTests --no-build /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura ...`).
     - **Coverage Prerequisite for Codecov**: Never start `Cropper.Blazor.Codecov` in parallel with `Cropper.Blazor.UnitTests` or `npm.cmd run coverage` — `CodecovVerificationTests` requires all 6 `Cropper.Blazor.UnitTests/coverage.net{6..11}.0.cobertura.xml` files plus `Cropper.Blazor/coverage/cobertura-coverage.xml` (when `CODECOV_RUN_JS_TESTS=true`) to exist on disk first.
     - **Avoid MSBuild `obj/` Collisions**: Build `Cropper.Blazor.sln` once in Phase 1 so every Phase 2 `dotnet test` job passes `--no-build`.
   - **Phase 2 — Downstream Parallel Fan-Out with Fail-Fast (After User Confirmation & Phase 1)**:
     - Once Phase 1 succeeds and coverage files exist, fan out **all** confirmed downstream suites **in parallel with fail-fast** (cancelling remaining jobs immediately on the first failure):
       - `Cropper.Blazor.Codecov` (`CODECOV_RUN_JS_TESTS=true`, `--no-build`)
       - `Cropper.Blazor.IntegrationTests` Selenium E2E shards (`DocsPageTests`, `CropperDemoTests`, `BlazorServerSmartChunkingTests`, `--no-build`)
       - `Cropper.Blazor.SuperLinter` Docker classes (`SuperLinterSecurityTests`, `SuperLinterDotNetTests`, `SuperLinterWebAndConfigTests`, `SuperLinterPreCommitTests`, `--no-build`)
       - SonarLint / SonarQube analysis (via `dotnet-sonarscanner` / `sonarqube` MCP server)
   - Use `.specify/scripts/powershell/verify-parallel-all.ps1` (supports `-IncludeCodecov`, `-IncludeE2E`, `-IncludeSuperLinter`, `-IncludeSonarLint`, or `-All`) to execute this DAG automatically.
4. **Webpack Bundle & `.d.ts` Build**: `npm.cmd run build:debug` in `Cropper.Blazor/`.
5. **Vitest Coverage Suite**: `npm.cmd run coverage` in `Cropper.Blazor/` (100% passing).
6. **Vitest Unit Tests**: `npm.cmd test` in `Cropper.Blazor/` (executes `Cropper.Blazor.Tests`, 100% passing).
7. **C# Unit Tests (unit tests only)**: `dotnet test Cropper.Blazor.UnitTests/Cropper.Blazor.UnitTests.csproj` (100% passing across all TFMs `net6.0`–`net11.0`).
8. **Client & Docs Build**: `dotnet build Client/Cropper.Blazor.Client.csproj` (verifies `CompileDocs`, `WebCompiler`, and Blazor compilation).
9. **Clean Before Push**: Run `.specify/scripts/powershell/clean-generated.ps1` before committing/pushing so auto-generated files are never committed.

You can run steps 2–7 via `.specify/scripts/powershell/verify-feature.ps1`. Never mark a task complete while any required test, lint check, or build fails.

## 4. GitHub MCP Push & Pull Request Workflow

Use the project's GitHub MCP configuration (`.agents/mcp_config.json` / `.vscode/mcp.json`) to create branches, push commits, and open Pull Requests against `CropperBlazor/Cropper.Blazor`. Ensure all verification gates above pass 100% and run `.specify/scripts/powershell/clean-generated.ps1` before pushing or opening a PR.
