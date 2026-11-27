# Feature Specification: 008 — Single-Library Docs Site, Migration Guide & GitHub MCP Workflow

**Feature ID**: `008-docs-site-and-v1-to-v2-migration`  
**Mode**: Feature-per-Feature  
**Status**: Implemented & Verified  
**Governing Docs**: [Constitution](../../.specify/memory/constitution.md), [Architecture](../../.specify/memory/architecture.md), [Code Style](../../.specify/memory/code-style.md)

---

## 1. Summary & Goals

Ensure the `Client` Blazor WebAssembly documentation & demo site references **only the single local `Cropper.Blazor` project library** (no dual simultaneous v1/v2 NuGet aliases), provide comprehensive documentation including a **v1-to-v2 Migration Guide** (both Markdown in `docs/` and an interactive Blazor page at `/migration`), configure **GitHub MCP** for branch push and Pull Request workflows, and enforce clean-before-push hygiene so auto-generated files are never committed.

## 2. User Stories & Acceptance Scenarios

### US-1: Single Local Library Client App
- **As a** maintainer, **I want** `Client/Cropper.Blazor.Client.csproj` to reference only `../Cropper.Blazor/Cropper.Blazor.csproj` with clean unprefixed routes (`/`, `/demo`, `/examples/*`, `/api/*`, `/migration`, `/about`, `/releases`).
- **Acceptance**:
  1. Zero `CropperBlazorV1` NuGet alias or `DocsVersionService` dual-version routing exists in `Client`.
  2. `Client` builds cleanly with `Cropper.Blazor.Client.Compiler` (`net10.0`) and `excubo.webcompiler`.

### US-2: Comprehensive v1-to-v2 Migration Guide & Async Receivers Documentation
- **As a** user upgrading from Cropper.Blazor v1 (Cropper.js v1.6.x) to v2 (Cropper.js v2.1.1), **I want** a clear side-by-side migration guide covering breaking changes, removed `[Obsolete]` APIs, non-blocking `CroppedCanvasReceiver`/`ImageReceiver` patterns, `IUrlImageInterop`, Shadow DOM CSS changes (`cropper-selection` instead of `.cropper-face` & no `cropper.min.css`), and `<CropperViewer>`.
- **Acceptance**:
  1. `docs/migration-v1-to-v2.md` and `docs/async-canvas-receivers.md` exist and stay synced with the codebase.
  2. Live Blazor page `Client/Pages/Migration/MigrationGuidePage.razor` is reachable at `/migration` and linked from `Appbar`, `NavMenu`, `DocsLayout`, `LandingLayout`, and `Index.razor`.

### US-3: GitHub MCP Configuration & Clean-Before-Push Hygiene
- **As a** developer or AI agent, **I want** ready-to-use GitHub MCP config files (`.agents/mcp_config.json`, `.vscode/mcp.json`), a `github-pr-workflow` skill, and a `clean-generated.ps1` cleanup script so branches and PRs are always pushed cleanly without auto-generated artifacts.
- **Acceptance**:
  1. `.agents/mcp_config.json` and `.vscode/mcp.json` configure the official GitHub MCP server with secure token env/input placeholders (zero hardcoded secrets).
  2. `.specify/scripts/powershell/clean-generated.ps1` removes auto-generated docs, webcompiler, webpack, and coverage artifacts cleanly.

