# Tasks: 008 — Single-Library Docs Site, Migration Guide & GitHub MCP Workflow

- [x] Remove `CropperBlazorV1` package reference, `DocsVersionService`, and `/v1`/`/v2` duplicate routes from `Client`.
- [x] Remove obsolete `InstallationManualCssFontsExample.razor` (`cropper.min.css`) and update `Index.razor` for Cropper.js v2 Shadow DOM.
- [x] Create `docs/migration-v1-to-v2.md` and `docs/async-canvas-receivers.md`.
- [x] Create live `Client/Pages/Migration/MigrationGuidePage.razor` (`/migration`) and wire into navigation (`Appbar`, `NavMenu`, `DocsLayout`, `LandingLayout`, `Index`).
- [x] Add `.agents/mcp_config.json`, `.vscode/mcp.json`, and `.agents/skills/github-pr-workflow/SKILL.md`.
- [x] Add `.specify/scripts/powershell/clean-generated.ps1` and enforce clean-before-push across rules and skills.
- [x] Verify 100% pass across all unit TS tests, C# unit tests, ESLint, Webpack, and Client build (excluding E2E, SuperLinter, Codecov).

