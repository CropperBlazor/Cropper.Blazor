# Implementation Plan: 008 — Single-Library Docs Site, Migration Guide & GitHub MCP Workflow

## 1. Architecture Alignment
- Enforces Constitution §1.4 (Single Local Library), §3.1 (Docs & Migration Guide Updates), and §3.7 (Clean-Before-Push).

## 2. Affected Files
- **Client App**:
  - `Client/Cropper.Blazor.Client.csproj` (remove `CropperBlazorV1` package reference)
  - `Client/Program.cs`, `Client/Enums/BasePage.cs`, `Client/Services/LayoutService.cs`, `Client/Services/MenuService.cs`, `Client/Extensions/NavigationManagerExtensions.cs`
  - `Client/Shared/{Appbar,DocsLayout,LandingLayout,NavMenu}.razor*`
  - `Client/Pages/Index.razor`, `Client/Pages/Migration/MigrationGuidePage.razor`, and all single-route pages
- **Documentation**:
  - `docs/migration-v1-to-v2.md`
  - `docs/async-canvas-receivers.md`
- **Tooling & MCP**:
  - `.agents/mcp_config.json`, `.vscode/mcp.json`
  - `.agents/skills/github-pr-workflow/SKILL.md`
  - `.specify/scripts/powershell/clean-generated.ps1`

