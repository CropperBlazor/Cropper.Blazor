---
name: github-pr-workflow
description: Clean auto-generated artifacts, verify 100% of required unit tests/builds/lint, and push branches or open Pull Requests for Cropper.Blazor using GitHub MCP.
---

# GitHub MCP Push & Pull Request Workflow

Use this skill whenever preparing to commit, push a branch, or open a Pull Request in `CropperBlazor/Cropper.Blazor`.

---

## 1. Prerequisites

Ensure the GitHub MCP server is configured with a token that has `contents: write` and `pull_requests: write` scopes for `CropperBlazor/Cropper.Blazor`:
- **Antigravity**: `.agents/mcp_config.json` (uses `${GITHUB_PERSONAL_ACCESS_TOKEN}`)
- **VS Code / Copilot**: `.vscode/mcp.json` (prompts securely via `${input:github_token}`)

Never hardcode tokens or credentials in any committed file.

---

## 2. Pre-Push Verification Gate (Mandatory — 100% Pass Required)

Before committing, pushing, or opening a PR, run all mandatory checks via `.specify/scripts/powershell/verify-feature.ps1` (see `.agents/skills/cropper-blazor-verification/SKILL.md`):
1. TypeScript ESLint (`npm.cmd run lint` in `Cropper.Blazor/`) — 0 errors, 0 warnings.
2. Webpack bundle & `.d.ts` build (`npm.cmd run build:debug` in `Cropper.Blazor/`).
3. Vitest coverage tests (`npm.cmd run coverage` in `Cropper.Blazor/`) — 100% passing.
4. Vitest unit tests (`npm.cmd test` in `Cropper.Blazor/` -> `Cropper.Blazor.Tests`) — 100% passing.
5. C# unit tests (`dotnet test Cropper.Blazor.UnitTests/Cropper.Blazor.UnitTests.csproj`) — 100% passing across all TFMs (`net6.0`–`net11.0`).
6. Client Blazor WebAssembly & Docs build (`dotnet build Client/Cropper.Blazor.Client.csproj`) — 0 errors.
7. **Mandatory Pre-Ship Review Gate**: run the 6-point check (local `cropperjs` SDK parity, TS/C# lifecycle/leak/concurrency safety, multi-platform host safety, outside-in Demo/Examples trace, security/packaging/CI/E2E integrity, and the separate DRY/architecture & `.md` audits).
8. **Separate Mandatory Step — Post-Change DRY, Shared Constants/Helpers & Structural Architecture Audit**: audit touched and surrounding files to reuse existing shared helpers/constants/test bases (`Constants/*`, `Cropper/constants/*`, `Cropper/helpers/*`, `Cropper.Blazor.Testing`), eliminate magic strings/numbers/symbols and duplicated logic, verify clean modular/pattern structure (Facade, Adapter, Remote Proxy, Template Method, Command Partitioning, Registry — avoiding over-engineering), and loop with fresh-context checks until 0 verified issues remain.
9. **Separate Mandatory Step — Markdown (`.md`) Auto-Update, Add, Remove & Misunderstanding Audit**: audit `README.md` ↔ `NuGet_README.md`, `docs/*.md`, `AGENTS.md`, `.agents/skills/**/*.md`, and `.specify/memory/*.md` to update changed APIs/defaults/versions, add missing docs/rules, remove retired content, and fix any ambiguous/uncompilable snippets or broken links before pushing.

**Do NOT run** `Cropper.Blazor.IntegrationTests` (E2E), `Cropper.Blazor.LintTests`, or `Cropper.Blazor.Codecov` unless explicitly requested.

---

## 3. Clean Auto-Generated Files Before Push (Mandatory)

After all verification checks pass 100%, remove auto-generated build/docs/webcompiler/webpack/coverage artifacts so they are **never committed**:

```powershell
.\.specify\scripts\powershell\clean-generated.ps1
```

Preview first with `-DryRun` if desired:

```powershell
.\.specify\scripts\powershell\clean-generated.ps1 -DryRun
```

Verify `git status` contains only intended source, spec, doc, and test files (no `*.generated.cs`, `*ExampleCode.html`, `NewFilesToBuild.txt`, `*.min.js`, `*.min.css`, `*.d.ts` in `wwwroot/`, or `coverage/`).

---

## 4. Push & Create Pull Request via GitHub MCP

1. Create or switch to a descriptive feature branch (e.g., `feat/async-canvas-receiver-and-v2-cleanup`).
2. Push commits to `origin` (`CropperBlazor/Cropper.Blazor`).
3. Use GitHub MCP (`create_pull_request`) targeting the repository's default integration branch (`dev` or `main` as appropriate) with:
   - Concise summary of changes and linked Spec-Kit specs (`specs/<NNN>-<slug>/spec.md`)
   - Verification results table (ESLint, Webpack, Vitest coverage & unit 100%, C# unit tests 100% across `net6.0`–`net11.0`, Client build)
   - Confirmation that `clean-generated.ps1` was run and no auto-generated artifacts are committed.

