# Cropper.Blazor Agent Instructions

These instructions apply to all AI coding agents working in `Cropper.Blazor`.

## 1. Spec-Kit Development Workflow & Pre-Flight Inquiry Rule

Always read `.specify/memory/constitution.md`, `.specify/memory/code-style.md`, and `.specify/memory/architecture.md` before designing or modifying features.

- **Pre-Flight Clarification Rule**: Whenever requirements, public API contracts, breaking namespace changes, major UX trade-offs, or optional verification/tooling scopes are ambiguous, **collect and present concise pre-flight questions to the user BEFORE modifying files** rather than guessing.
- **AI Parallelization, Subagents & Summarization Rule**:
  - Split multi-part work into focused, separate tasks tracked with a live checklist (`update_steps` / `update_focus`), and report concise progress summaries as each milestone finishes (what changed, what passed, what's next).
  - Run independent read-only audits (e.g., docs/API/example sync checks, workflow audits, codebase searches) in parallel using `research` subagents while background builds or test suites execute; never edit files that an active build/E2E task is currently compiling or serving.
  - Whenever library structure or public APIs change, run a parallel docs/API/examples consistency audit across `README.md`, `docs/`, `.specify/memory/architecture.md`, `ApiLink.cs`, `Cropper.Blazor.Client.Compiler`, `MigrationGuidePage.razor`, and `examples/`.
- **CI/CD Pipeline Performance, Caching & Security Rule**:
  - Every GitHub Actions workflow MUST enforce least-privilege `permissions:` (`contents: read` by default), `persist-credentials: false`, `concurrency:` with `cancel-in-progress: true`, and `dependabot[bot]` guards on privileged/optional jobs; keep Gitleaks, Checkov, and Zizmor passing in SuperLinter.
  - Cache NuGet (`~/.nuget/packages`) and npm (`~/.npm`) keyed on `*.csproj` / `package.json`, install `wasm-tools` only in jobs that publish WASM (`cd.yml`), shard E2E tests in parallel with `fail-fast: true` and `CROPPER_BLAZOR_TEST_SKIP_BUILD: "true"`, and verify `BlazorWasmPreRendering.Build` static HTML + `verify-seo-and-quality.ps1` for GitHub Pages deploys.
- **MCP-First Guidance & Verification**: Use connected MCP servers proactively — `microsoft-learn` for official .NET/Blazor/WASM/security guidance, `chrome-devtools` (`lighthouse_audit`, layout checks) & `playwright` / local `browser` connector for live LCP/Performance/Accessibility/SEO & responsive visual verification, `eslint` for TypeScript linting, `sonarqube` for complexity/security hotspots, `figma_figma` for Figma design-to-code/tokens/specs, and `mobbin_mobbin` for real-app UI pattern benchmarking and single-screen redesigns (read the Mobbin `best-practices` skill first).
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
2. **C# Public API, Folder Architecture, Complexity, Security & Reliability**:
   - Follow the modular library folder structure under `Cropper.Blazor/`:
     - `Converters/` (`ActionEventJsonConverter`, `EnumMemberJsonConverter<TEnum>` — internal JSON converters)
     - `Constants/` (centralized JS interop identifiers, defaults, and error messages; no scattered magic strings/numbers)
     - `Models/Enums/`, `Models/Data/`, `Models/Options/` (grouped cleanly on disk while preserving `namespace Cropper.Blazor.Models;` for zero breaking changes)
     - `Components/Receivers/` (`ImageReceiver`, `CroppedCanvasReceiver` — preserving `namespace Cropper.Blazor.Components;`)
   - **Zero-Warning & Complexity Discipline**: Every non-`examples/` project in `Cropper.Blazor.sln` MUST build with **0 warnings, 0 errors** across `net6.0`–`net11.0`, and TypeScript MUST have **0 `TS6385`/`TS2792` warnings**. Keep methods concise (target cognitive complexity <= 15), split `.razor.cs` files exceeding ~300 lines by responsibility, extract shared helpers (`SafeJsRuntimeExtensions.TryInvokeVoidAsync`), use `[GeneratedRegex]` over ad-hoc `Regex.Replace`, and never use `async void` in Blazor components.
   - **Security & Reliability**: Always `WebUtility.HtmlEncode` external/untrusted content before rendering `MarkupString`, validate `https?://` schemes on rendered URLs, enforce `rel="noopener noreferrer"` on external `target="_blank"` links, wrap routes in `<ErrorBoundary>`, dispose `CancellationTokenSource` / receivers / `DotNetObjectReference<T>` promptly, and keep `<NuGetAudit>true</NuGetAudit>` enabled in `Directory.Build.props`.
   - Maintain full XML doc comments (`CS1591`, `CS1572`, `CS1573` are errors on library builds). Ensure `Cropper.Blazor.Client.Compiler` (`DocStrings.cs`) and `ApiLink.cs` inspect `GetExportedTypes()` only so `internal` constants/helpers never leak into API docs.
   - Remove obsolete endpoints cleanly rather than retaining dead `[Obsolete]` shims; keep URL blob streaming on `IUrlImageInterop`, opt-in `revokePreviousBlobUrl = false` on background replacements (v1 parity), and safe teardown exception catches (`JSDisconnectedException`, `TaskCanceledException`, `ObjectDisposedException`).
   - Use Arrange-Act-Assert structure and naming conventions in xUnit/bUnit tests.
3. **Client Docs, GitHub Pages Performance, Skeletons, SEO & AI Discovery**:
   - Reference **only the single local `Cropper.Blazor` project library** from `Client` (do not support dual v1/v2 NuGet aliases simultaneously).
   - **GitHub Pages WASM Performance & Skeleton Loading**:
     - Keep `<InvariantGlobalization>true</InvariantGlobalization>` and `<BlazorEnableTimeZoneSupport>false</BlazorEnableTimeZoneSupport>` in `Client/Cropper.Blazor.Client.csproj` (avoid `<InvariantTimezone>` / `<WasmEnableSIMD>` which force `wasm-tools` workload on local builds, and avoid removed `<BlazorCacheBootResources>` in .NET 11).
     - Never use `cache: 'no-cache'` in `index.html` `loadBootResource`; `defer` non-critical scripts; precache only core shell/runtime assets in `service-worker.published.js` and keep demo images on runtime cache-first so initial WASM boot is never throttled.
     - Provide `MudSkeleton` placeholders in `<Router><Navigating>`, `QueuedContent.razor`, and async data pages (`Releases.razor`).
   - **SEO, AI Discovery & Lighthouse Gate**:
     - Every routable `@page` in `Client/Pages` MUST declare `<SeoHeader>` (dynamic canonical + `og:url`, `twitter:card="summary_large_image"`) and `@attribute [SitemapUrl(...)]`.
     - Maintain `Client/wwwroot/robots.txt`, `Client/wwwroot/llms.txt`, JSON-LD `SoftwareApplication` in `index.html`, and invariant-culture `sitemap.xml` generation (`Cropper.Blazor.Sitemap.Generator`).
     - Validate SEO, AI files, performance config, and `sitemap.xml` via `.specify/scripts/powershell/verify-seo-and-quality.ps1` and audit LCP/Performance/Accessibility/SEO with `chrome-devtools` MCP `lighthouse_audit`.
   - Use `<CropperViewer>` / `cropper-viewer` for live previews and selection cards instead of snapshot data URLs.
   - Always dispose receivers (`using ImageReceiver` / `using CroppedCanvasReceiver`), use `await receiver.GetObjectUrlAsync()` for Object URLs, pass `onError` on callback-based `CroppedCanvasReceiver` calls, avoid `async void` in Blazor components, and keep `Snippets.cs` in sync with all `*_ScriptCode.html` tabs.
   - Style custom shapes with Cropper.js v2 `cropper-selection` / Shadow DOM (never legacy v1 `.cropper-crop-box .cropper-face` selectors or `cropper.min.css`).
   - Implement ViewMode / boundary-limiting behaviors in client-side examples using native Cropper.js custom element events.
   - Preserve `data-testid` attributes on demo controls.
   - **No AI / Vibecode Design Smells & Strict MudBlazor Theme Hygiene**:
     - Never add sparkle/announcement pill balloons (`AutoAwesome`, multi-line `border-radius: 999px` badges), radial-gradient hero blob cards, pastel tinted icon square wrappers, gratuitous card hover-jump (`translateY`) animations, or generic marketing buzzword banners. Use clean flat MudBlazor surfaces (`MudPaper Outlined="true"`, `MudCard Outlined="true"`).
     - **Never use `Color="Color.Secondary"` on body `<MudText>`** (in `Theme.cs`, `PaletteDark.Secondary` is `#38beff` neon cyan and `PaletteLight.Secondary` is `#E73C7E` pink). Always use `Class="mud-text-secondary"` (`var(--mud-palette-text-secondary)`) for muted body copy and captions.
     - **Responsive Across Mobile, Tablet, Laptop & PC**: Ensure zero horizontal overflow and readable typography across Mobile (`360–430px`), Tablet (`768px`), Laptop (`1280px`), and Desktop/4K (`1920px+`) using responsive `clamp(...)` headings, `overflow-wrap: break-word`, non-sticky mobile headers (`<= 960px`), and `overflow-x: auto` on code/install bars.
     - **Visual & Design MCP Verification (Mandatory for SEO, Accessibility & UI Changes)**: Whenever making SEO, accessibility, performance, or UI changes across `Client` app pages, MUST visually verify the live rendered pages via the connected local browser connectors (`chrome-devtools` MCP, `playwright` MCP, or the `browser` subagent) across Mobile (`375×812`), Tablet (`768×1024`), Laptop (`1280×800`), and Desktop (`1920×1080`) in both Light and Dark modes (confirming zero horizontal overflow, WCAG AA contrast, anti-flicker Light/Dark startup, clean `<main>`/`<h1>` semantics, and intact visual hierarchy). Use `figma_figma` MCP for Figma design/token alignment and `mobbin_mobbin` MCP (reading the Mobbin `best-practices` skill first, scoped to one specific screen/section/flow at a time) when benchmarking or redesigning UI patterns.
4. **TypeScript Tests & Visual Studio Test Explorer Visibility**:
   - Place unit/stress tests in `Cropper.Blazor.Tests` and 100% coverage suites in `Cropper.Blazor/Cropper/**/*.coverage.test.ts` (keep `isolate: true` or non-leaking registrations in `vitest.coverage.config.ts` so `customElements` registrations never leak across suites).
   - **Visual Studio Test Explorer Compatibility**: All C# and TypeScript tests MUST remain discoverable and runnable directly inside Visual Studio Test Explorer when opening `Cropper.Blazor.sln` (`Cropper.Blazor.Tests.esproj` uses `Microsoft.VisualStudio.JavaScript.Sdk` with `<JavaScriptTestRoot>Cropper\</JavaScriptTestRoot>` and `<JavaScriptTestFramework>Vitest</JavaScriptTestFramework>`).
   - Never upgrade major versions of `vitest`, `@vitest/*`, `jsdom`, `typescript`, or `dts-bundle-generator` without verifying Visual Studio Test Explorer Vitest discovery still works.
   - Always include root Vitest config files (`./vitest.coverage.config.ts`, `./vitest.config.ts`) in their respective `tsconfig.json` `"include"` arrays so Visual Studio's TypeScript Language Service resolves `vitest/config` (`moduleResolution: "bundler"`) with zero `TS2792` errors.
   - Default canvas/move handle behavior should preserve selection flexibility (allowing selection count of zero).

## 3. Mandatory Verification, Documentation & Clean-Before-Push Gate

Before concluding any development task, you **MUST** update docs when adding/changing functionality and pass 100% of core verification checks.

**Always inquire/ask the user before running** E2E tests (`Cropper.Blazor.IntegrationTests`), SuperLinter (`Cropper.Blazor.SuperLinter`), Codecov (`Cropper.Blazor.Codecov`), or SonarLint/SonarQube analysis. Do NOT run them during the default verification step without explicit user confirmation; once confirmed, execute them via the **2-phase parallel fail-fast pipeline** (`.specify/scripts/powershell/verify-parallel-all.ps1`).

1. **Documentation & Migration Guide**: After adding new functionality or changing public APIs, update relevant docs (`docs/`, `Client` examples) and the v1-to-v2 migration guide (`docs/migration-v1-to-v2.md` and `Client/Pages/Migration/MigrationGuidePage.razor`).
2. **Mandatory Local ESLint, Prettier & Typecheck After Final Edit (Fail-Fast)**: Always run `npm.cmd run lint` (ESLint + Prettier — use `npx.cmd eslint --fix` if formatting drifts) and `npx.cmd tsc --noEmit` in `Cropper.Blazor/` (plus `npx.cmd tsc --noEmit` in `Cropper.Blazor.Tests/`) locally **after the very last TypeScript edit** (0 errors, 0 warnings) before running slower test suites or pushing; never rely on an earlier lint pass after modifying any `.ts`/`.cjs` file.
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
8. **Client & Docs Build + SEO/Sitemap Check**: `dotnet build Client/Cropper.Blazor.Client.csproj` and `powershell -ExecutionPolicy Bypass -File .\.specify\scripts\powershell\verify-seo-and-quality.ps1` (verifies `CompileDocs`, `WebCompiler`, Blazor compilation, `robots.txt`, `llms.txt`, `<SeoHeader>`, `[SitemapUrl]`, and invariant `sitemap.xml`).
9. **Clean Before SuperLinter & Before Push**: Always run `.specify/scripts/powershell/clean-generated.ps1` **before** running `Cropper.Blazor.SuperLinter` (`EditorConfig` / `CSS`) and **before** committing/pushing so auto-generated build artifacts (`DocStrings.generated.cs`, `Snippets.generated.cs`, `Client/Styles/Cropper.Blazor.Client.css`, `*ExampleCode.html`, `*.min.js`, `*.d.ts`) never cause SuperLinter `CSS`/`EDITORCONFIG` failures or get committed. Keep them ignored in `.gitignore`.

You can run steps 2–7 via `.specify/scripts/powershell/verify-feature.ps1`. Never mark a task complete while any required test, lint check, or build fails.

## 4. GitHub MCP Push & Pull Request Workflow

Use the project's GitHub MCP configuration (`.agents/mcp_config.json` / `.vscode/mcp.json`) to create branches, push commits, and open Pull Requests against `CropperBlazor/Cropper.Blazor`. Ensure all verification gates above pass 100% and run `.specify/scripts/powershell/clean-generated.ps1` before pushing or opening a PR.
