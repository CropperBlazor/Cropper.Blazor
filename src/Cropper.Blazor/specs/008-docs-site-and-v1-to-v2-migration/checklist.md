# Verification Checklist: 008 — Single-Library Docs Site, Migration Guide & GitHub MCP Workflow

- [x] `Client/Cropper.Blazor.Client.csproj` references only the single local `Cropper.Blazor` project.
- [x] `/migration` page compiles cleanly and appears in navigation.
- [x] `docs/migration-v1-to-v2.md` and `docs/async-canvas-receivers.md` accurately match current public APIs.
- [x] `.agents/mcp_config.json` and `.vscode/mcp.json` contain valid JSON and zero hardcoded credentials.
- [x] `clean-generated.ps1` cleanly identifies and removes auto-generated artifacts.
- [x] 100% unit TS tests, 100% C# unit tests, ESLint, Webpack, and Client build pass (excluding E2E, SuperLinter, Codecov).

