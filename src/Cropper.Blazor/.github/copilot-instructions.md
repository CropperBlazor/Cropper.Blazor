# Copilot Instructions

## Project Guidelines
- Follow **Spec-Kit Development** (`.specify/memory/constitution.md`, `.specify/memory/code-style.md`, `.specify/memory/architecture.md`, `specs/`, and `AGENTS.md`) using **Feature-per-Feature** (`specs/<NNN>-<slug>/`) for new public APIs, breaking interop changes, or UI/UX reworks, and **Hybrid** (`specs/hybrid/<NNN>-<slug>.md`) for small fixes, refactors, or cross-cutting updates.
- **Single Local Library**: `Client` references only the local `Cropper.Blazor` project library (do NOT simultaneously reference dual v1/v2 library versions). Configure ViewMode / boundary-limiting behaviors using native Cropper.js v2 fit/inset options (`ImageInitialFit`, `ImageMinFit`, `ImageMaxInset`, `SelectionMinInset`, `SelectionMaxInset`, `SelectionDynamic`) plus `Options.RestrictSelectionToImage = true`, and enforce global/per-selection dimension and aspect-ratio bounds synchronously in JS via `SelectionLimits` (`SetSelectionLimitsAsync` / `SetSelectionLimitsByIndexAsync`) rather than async C# `OnCropEvent` clamping.
- **No blocking `toDataURL` in TypeScript interop**: Never use synchronous `canvas.toDataURL(...)` in `Cropper.Blazor/Cropper/**/*.ts`. Always use the non-blocking background **`CroppedCanvasReceiver`** pattern (`getCroppedCanvasInBackground`, `getSelectionCanvasInBackground`, `getSelectionCanvasByIndexInBackground`) and **`ImageReceiver`** chunked streaming (`sendImageInChunks`, `sendCanvasInChunks`, `canvas.toBlob`, `readBlobInChunks`) so UI remains responsive.
- **No legacy v1 styles or obsolete shims**: Do not keep `[Obsolete]` endpoints, legacy `.cropper-crop-box .cropper-face` selectors, or `cropper.min.css`. Use Cropper.js v2 custom elements (`cropper-selection`) and Shadow DOM.
- Split large option classes into understandable, element-specific option classes (`Models/Options/Elements/*.cs`). Prefer enum-backed option APIs instead of plain strings for related Cropper.js option values.
- Verify that event `correlationId` values are propagated correctly across multi-instance setups.
- For selection previews in the Cropper demo, use `<CropperViewer>` / `cropper-viewer` elements instead of saved canvas data URLs and avoid redundant snapshot save logic.

## Development Practices & Mandatory Verification Steps
- **Documentation & Migration Guide**: Whenever adding new functionality or modifying public APIs, update project documentation (`docs/`, Client examples) and the v1-to-v2 migration guide (`docs/migration-v1-to-v2.md` and `Client/Pages/Migration/MigrationGuidePage.razor`).
- **Mandatory verification gate before completion** (100% pass required; run via `.specify/scripts/powershell/verify-feature.ps1` or individually; see `.agents/skills/cropper-blazor-verification/SKILL.md`). **Do NOT run** E2E (`Cropper.Blazor.IntegrationTests`), LintTests (`Cropper.Blazor.LintTests`), or Codecov (`Cropper.Blazor.Codecov`) tests in this default step unless explicitly requested:
  1. **Mandatory Local ESLint First (Fail-Fast)**: Run `npm.cmd run lint` in `Cropper.Blazor/` immediately after any TypeScript edit — 0 errors, 0 warnings.
  2. **Parallelize Independent Checks & Fail Fast**: Run independent fast checks in parallel (e.g., ESLint + `tsc --noEmit` + Vitest coverage/unit tests alongside non-colliding .NET checks, and delegate independent research in parallel while builds/tests run). Avoid concurrent `dotnet build`/`dotnet test` runs writing to the same `Cropper.Blazor/obj/` directory. When running optional long suites (Selenium E2E shards or native `Cropper.Blazor.LintTests` classes), parallelize shards/classes with fail-fast so failures abort remaining slow runs immediately.
  3. Webpack bundle & declaration generation (`npm.cmd run build:debug` in `Cropper.Blazor/`).
  4. Vitest coverage tests (`npm.cmd run coverage` in `Cropper.Blazor/`) — 100% Stmts/Branch/Funcs/Lines across all runtime TS files.
  5. Vitest unit tests (`npm.cmd test` in `Cropper.Blazor/` / `Cropper.Blazor.Tests`) — 100% passing.
  6. C# unit tests (`dotnet test Cropper.Blazor.UnitTests/Cropper.Blazor.UnitTests.csproj`) — 100% passing across all TFMs (`net6.0`–`net11.0`).
  7. Client Blazor WebAssembly & Docs build (`dotnet build Client/Cropper.Blazor.Client.csproj`).
- **Clean Before Push**: Run `.specify/scripts/powershell/clean-generated.ps1` before staging/pushing commits so auto-generated build, docs, webcompiler, and coverage files are never committed.
- Use the configured GitHub MCP server (`.agents/mcp_config.json` / `.vscode/mcp.json`) when pushing branches and creating Pull Requests.
- Use conventional Arrange-Act-Assert naming/structure patterns for tests where applicable.
- Place all TypeScript tests in the Vitest project. The default move handle action should be select, allowing for a selection count of zero.
- Never finish a task without verifying all required unit tests, builds, and lint checks pass.