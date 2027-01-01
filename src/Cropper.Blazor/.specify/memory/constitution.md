# Cropper.Blazor Project Constitution

> Governing architectural, quality, and workflow principles for **Cropper.Blazor** (Cropper.js v2 architecture & ongoing development).
> Every feature specification (`specs/<NNN>-<feature>/spec.md`), hybrid delta (`specs/hybrid/<NNN>-<change>.md`), technical plan, and implementation MUST comply with this constitution.

---

## 1. Core Architectural Principles

1. **Cropper.js v2 Native Custom-Element Architecture**
   - Wrap Cropper.js v2 (`cropper-canvas`, `cropper-image`, `cropper-shade`, `cropper-handle`, `cropper-selection`, `cropper-grid`, `cropper-crosshair`, `cropper-viewer`) using the modular `Cropper.Blazor` interop architecture (`CropperFacade` + command classes + Blazor element wrappers).
   - Keep core JS interop modular across focused command classes (`cropperCanvasInteropCommands.ts`, `cropperImageInteropCommands.ts`, `cropperSelectionInteropCommands.ts`, `cropperDataInteropCommands.ts`, `cropperViewerInteropCommands.ts`, `cropperElementInteropCommands.ts`, `cropperElementEventCommands.ts`).
   - Implement ViewMode / boundary-limiting behaviors using native Cropper.js v2 fit/inset options (`ImageInitialFit`, `ImageMinFit`, `ImageMaxInset`, `SelectionMinInset`, `SelectionDynamic`) combined with the minimal `Options.RestrictSelectionToImage` flag (zero custom JS / no bloated core interop hacks).
   - Always propagate and verify event `correlationId` values so multiple `CropperComponent` instances never cross-talk.

2. **Non-Blocking Asynchronous Canvas & Image Interop (Mandatory)**
   - **Never** use synchronous blocking `HTMLCanvasElement.toDataURL(...)` in library TypeScript interop (`Cropper.Blazor/Cropper/**/*.ts`).
   - Receive cropped `HTMLCanvasElement` references asynchronously in the background via the **`CroppedCanvasReceiver`** pattern (`getCroppedCanvasInBackground`, `getSelectionCanvasInBackground`, `getSelectionCanvasByIndexInBackground`) using deferred scheduling (`setTimeout(..., 0)`), `DotNet.createJSObjectReference(canvas)`, and `ReceiveCanvasReference`.
   - Stream encoded image bytes asynchronously in the background via **`ImageReceiver`** + `canvas.toBlob(...)` + `readBlobInChunks(...)` (`sendImageInChunks` / `sendCanvasInChunks`), respecting optional `maximumReceiveChunkSize` for Blazor Server / SignalR safety.
   - Remove deprecated/blocking `[Obsolete]` endpoints cleanly instead of carrying dead legacy shims; keep URL blob streaming cleanly separated on `IUrlImageInterop`.
   - Dispose `DotNetObjectReference` and `IJSObjectReference` / `CroppedCanvas` resources responsibly.

3. **Clean Strongly-Typed Configuration API**
   - Split large option objects into element-specific option classes (`CanvasElementOptions`, `ImageElementOptions`, `SelectionElementOptions`, `GridElementOptions`, `CrosshairElementOptions`, `ShadeElementOptions`, `HandleElementOptions`, `ResizeHandleElementOptions`, `ViewerElementOptions`).
   - Prefer enum-backed APIs (`CropperAction`, `CropperImageFit`, `CropperViewerResize`, `DragMode`, `ImageSmoothingQuality`) over raw magic strings.
   - **XML Documentation & Signature Parity**: Enforce zero missing and zero mixed/stale XML docs across `Cropper.Blazor` (`CS1591`, `CS1571`–`CS1574`, `CS1580`–`CS1590` are build errors across `net6.0`–`net11.0`). Update `<summary>`, `<typeparam>`, `<param>`, `<paramref>`, `<returns>`/`<value>`, `<remarks>`, and `<exception cref="...">` immediately on any signature/default/validation/exception change (never mix copy-pasted overload or v1 text), keep interface (`ICropperJsInterop*`, `IUrlImageInterop`, `IBaseJsInterop`, `ICropperComponentBase`) and implementation signatures/nullability identical (no redundant `[NotNull]` on value types like `Guid`), and use `/// <inheritdoc />` on 1-to-1 interface implementations.
   - Follow `.specify/memory/code-style.md` and `.specify/memory/architecture.md` across all layers.

4. **Single Local Library Client Docs & Structured Demo UX**
   - `Client` references **only the single local `Cropper.Blazor` project library** (never simultaneous dual v1/v2 package references).
   - Use `<CropperViewer>` / `cropper-viewer` elements for live previews and selection cards rather than redundant canvas snapshot data URLs.
   - Style custom selections using Cropper.js v2 custom elements (`cropper-selection`, `data-cropper-face`) and Shadow DOM — never dead Cropper.js v1 `.cropper-crop-box .cropper-face` selectors or `cropper.min.css`.
   - Keep interactive demo components under `Client/Components/Demo/` (`Cropper.Blazor.Client.Components.Demo`), extract complex settings panels into dedicated `.razor` components instead of inline `@code` `RenderFragment` blocks, keep static `Client/` styles in SCSS under `Client/Styles/` only (scoped `.razor.css` is only for standalone `examples/`), avoid `Task.Run` UI debouncing or `async void` in Blazor WASM, and keep `Client/wwwroot/images/` optimized (store multi-MB test fixtures in `Cropper.Blazor.IntegrationTests/TestAssets/`).
   - Preserve `data-testid` hooks on interactive demo controls and maintain structured, responsive, accessible MudBlazor layouts across desktop and mobile viewports.

---

## 2. Spec-Kit Development Modes

Cropper.Blazor supports **both** Spec-Kit workflows so teams and AI agents can balance rigor with velocity:

### Mode A: Feature-per-Feature (`specs/<NNN>-<feature-slug>/`)
Use for any new public API, breaking interop change, new Cropper.js v2 capability, or major UI/UX rework.
- Required lifecycle:
  1. **Constitution check** (`.specify/memory/constitution.md`, `code-style.md`, `architecture.md`)
  2. **Specify** (`spec.md` — user stories, functional & non-functional requirements, edge cases, acceptance criteria)
  3. **Plan** (`plan.md` — TS interop, C# library, Client/Demo, test strategy, compatibility notes)
  4. **Tasks** (`tasks.md` — ordered, parallelizable `[P]` implementation checklist)
  5. **Implement** (execute tasks incrementally, updating task checkboxes)
  6. **Verify** (`checklist.md` + mandatory unit test, lint, and build verification gates)

### Mode B: Hybrid (`specs/hybrid/<NNN>-<slug>.md`)
Use for small bug fixes, cross-cutting refactors, documentation/agent tooling updates, or multi-feature integration sprints where full 4-file ceremony per micro-change would slow iteration.
- Required lifecycle:
  1. Create a single concise **Hybrid Delta Spec** (`specs/hybrid/<NNN>-<slug>.md`) capturing Goal, Scope, Affected Layers, Acceptance Criteria, and Task Checklist.
  2. Graduate to a full Feature-per-Feature folder (`specs/<NNN>-<slug>/`) automatically if scope expands to new public C#/JS contracts or multi-page UI redesigns.
  3. Run the **exact same mandatory verification gates** before completion.

---

## 3. Mandatory Verification, Documentation & Clean-Before-Push Gates

Every feature or hybrid change MUST satisfy the following gates locally (**do NOT run** `Cropper.Blazor.IntegrationTests` (E2E), `Cropper.Blazor.LintTests`, or `Cropper.Blazor.Codecov` during the default development verification step unless explicitly requested by the user):

1. **Documentation & Migration Guide Update**: Whenever adding or modifying public features, APIs, options, or breaking changes, update the docs (`docs/`, `Client` examples) and the v1-to-v2 migration guide (`docs/migration-v1-to-v2.md` and `Client/Pages/Migration/MigrationGuidePage.razor`).
2. **TypeScript Lint & Formatting**: `npm.cmd run lint` in `Cropper.Blazor/` (0 errors, 0 warnings).
3. **TypeScript Bundle & Declarations Build**: `npm.cmd run build:debug` (or `build:production`) in `Cropper.Blazor/` producing `wwwroot/cropperJsInterop.min.js` and `.d.ts` files cleanly.
4. **Vitest Coverage & Unit Suites (100% passing, parallelized)**:
   - Keep `fileParallelism: true, isolate: true, pool: "forks"` in `Cropper.Blazor.Tests/vitest.config.ts`, using fake timers instead of real `setTimeout` sleeps.
   - `npm.cmd run coverage` in `Cropper.Blazor/` (all `*.coverage.test.ts` pass at 100% Stmts/Branch/Funcs/Lines).
   - `npm.cmd test` in `Cropper.Blazor/` (runs `Cropper.Blazor.Tests`; all `*.test.ts` pass; all TypeScript tests belong in Vitest).
5. **C# Unit Tests (100% passing, parallelized; excluding E2E, LintTests, and Codecov)**:
   - `dotnet test Cropper.Blazor.UnitTests/Cropper.Blazor.UnitTests.csproj` (Arrange-Act-Assert convention; `CollectionPerClass` parallelism with balanced focused classes and zero mutable `static` test state; all tests pass across `net6.0`–`net11.0`).
6. **Library & Client Compilation**:
   - `dotnet build Cropper.Blazor/Cropper.Blazor.csproj` (XML docs clean, 0 errors).
   - `dotnet build Client/Cropper.Blazor.Client.csproj` (docs compiler snippets/docstrings + webcompiler assets + Blazor compilation pass).
7. **Rule Lifecycle Policy (Add / Update / Remove)**:
   - Whenever auditing, refactoring, or shipping architectural/tooling changes, inspect `.editorconfig`, `eslint.config.cjs`, `.specify/memory/code-style.md`, and `AGENTS.md`: **Add** guardrails for real bugs, regressions, coverage misses, packaging leaks, or contract drift; **Update** rules immediately when architecture/APIs/workflows change; **Remove** retired legacy constraints cleanly.
8. **Mandatory Separate Step — Post-Change DRY, Shared Constants/Helpers & Structural Architecture Audit**:
   - Before completing any feature or refactor, audit touched and surrounding files to reuse existing shared helpers/constants/test bases (`Constants/*`, `Cropper/constants/*`, `Cropper/helpers/*`, `Cropper.Blazor.Testing`), eliminate magic strings/numbers/symbols and duplicated logic, verify clean modular/pattern structure (Facade, Adapter, Remote Proxy, Template Method, Command Partitioning, Registry — avoiding over-engineering), and loop with fresh-context checks until 0 verified issues remain.
9. **Mandatory Separate Step — Markdown (`.md`) Auto-Update, Add, Remove & Misunderstanding Audit**:
   - Run a dedicated pass across all user-facing (`README.md` ↔ `NuGet_README.md`, `docs/*.md`, `MigrationGuidePage.razor`, `Client/wwwroot/llms.txt`, `examples/**/*.md`) and internal (`.specify/memory/*.md`, `AGENTS.md`, `.agents/skills/**/*.md`, `specs/`) `.md` files to **update** changed APIs/defaults/versions, **add** missing docs/guardrails, **remove** retired references, and **resolve misunderstandings** (uncompilable snippets, v1-vs-v2 drift, contradictory wording, or broken links/anchors/Mermaid diagrams).
10. **Clean Generated Files Before Push**:
   - Never commit auto-generated build, docs-compiler, webcompiler, webpack, or coverage artifacts. Run `.specify/scripts/powershell/clean-generated.ps1` before staging/pushing commits.

---

## 4. AI-Assisted Development: Parallelization, Subagents, Background Tasks & Token Efficiency

1. **Parallelization & Build-Once-Test-Many**
   - Batch independent read, edit, and non-conflicting command tool calls in a single turn.
   - Build `Cropper.Blazor.sln` once, then fan out independent test suites and E2E shards in parallel with `--no-build` (`CropperDemoTests`, `DocsPageTests`, `BlazorServerSmartChunkingTests`, `ExamplesDemoE2ETests`, `Cropper.Blazor.LintTests`) to prevent MSBuild `obj/` collisions.
   - Run JS/TS checks (`npm run lint`, `tsc --noEmit`, `npm run build:debug`, `npm run coverage`, `npm test`) in parallel with `.NET` builds/tests when file scopes do not overlap.

2. **Subagent Orchestration with Disjoint Ownership**
   - Offload broad read-only investigations (docs/API/example sync audits, CI workflow reviews, multi-file pattern searches) to `research` subagents so only distilled findings enter the parent context.
   - Offload independent implementation tasks on **disjoint files** to `self` subagents with clear boundaries (explicit file ownership, constraints, and no concurrent solution builds).
   - Offload live rendered UI/responsive/a11y checks to the `browser` subagent.

3. **Background Execution & Zero Polling**
   - Launch slow builds, test suites, and linters in the background and rely on reactive completion notifications — never poll in a loop and never use shell `sleep`.
   - Never edit or rebuild files currently locked or served by an active background build or E2E run (in particular, never run `verify-seo-and-quality.ps1` concurrently with active Selenium E2E because `Sitemap.Generator` rebuilds `Client` and invalidates fingerprinted `.wasm`/`.pdb` SRI hashes).

4. **Streamlining, Summarization & Token Budget Optimization**
   - Read targeted line ranges (`StartLine`/`EndLine`) rather than whole large files; use `--nologo --verbosity minimal` on routine builds/tests and reserve verbose output for failure diagnosis.
   - Fail fast: run cheap local gates (`npm run lint`, `tsc --noEmit`, targeted `--filter` tests) before heavy suites, and skip E2E on docs/lint-only changes.
   - Maintain a live checklist (`update_steps` / `update_focus`), emit concise 1–2 sentence milestone summaries instead of repeating raw logs, and recommend `/compact` when long multi-phase sessions grow large.
