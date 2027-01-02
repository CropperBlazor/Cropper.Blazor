# MCP Toolchain & Open-Source UI/UX Design Setup

`Cropper.Blazor` ships pre-configured MCP manifests for both Antigravity ([`.agents/mcp_config.json`](../.agents/mcp_config.json)) and VS Code / Copilot ([`.vscode/mcp.json`](../.vscode/mcp.json)) combining version control, live library documentation, UI/UX design systems, browser automation, and structured reasoning.

## Configured MCP Servers

| Server | Source / Package | Purpose in `Cropper.Blazor` | Credentials |
| :--- | :--- | :--- | :--- |
| **`github`** | `https://api.githubcopilot.com/mcp` (or `ghcr.io/github/github-mcp-server`) | Create branches, push commits, open PRs, review issues & CI checks | `GITHUB_PERSONAL_ACCESS_TOKEN` (`contents: write`, `pull_requests: write`) |
| **`context7`** | `@upstash/context7-mcp` (MIT, open source) | Live up-to-date docs for Cropper.js v2, MudBlazor, .NET 10 Blazor, CSS/animations, Selenium/Playwright | None required |
| **`magic-ui-21st`** | `@21st-dev/magic` (open-source UI/UX & animation registry) | Design-system layout patterns, micro-animations, accessible UI tokens & component inspiration | Optional `TWENTYFIRST_API_KEY` |
| **`playwright`** | `@playwright/mcp` (Microsoft open source) | Headless browser layout/responsive verification, accessibility & console/network inspection | None required |
| **`chrome-devtools`** | `chrome-devtools-mcp` (Chrome DevTools team open source) | Live DOM/Shadow DOM inspection, animation frame profiling, SRI/network debugging | None required |
| **`sequential-thinking`** | `@modelcontextprotocol/server-sequential-thinking` (Anthropic open source) | Structured Spec-Driven Development (SDD) reasoning for architecture & multi-layer refactors | None required |
| **`figma`** | `https://mcp.figma.com/mcp` | Optional design-token & layout inspection when working from Figma specs | Optional `FIGMA_ACCESS_TOKEN` |
| **`mobbin`** | `https://mcp.mobbin.com/mcp` | Optional real-app UI pattern benchmarking & targeted single-screen redesigns | Mobbin OAuth sign-in |
| **`microsoft-learn`** | `https://learn.microsoft.com/api/mcp` | Official .NET, Blazor, WASM, MSBuild & Roslyn analyzer documentation | None required |
| **`nuget`** | `NuGet.Mcp.Server` | NuGet package version & dependency inspection | None required |
| **`eslint`** | `@eslint/mcp` | Structured TypeScript/ESLint diagnostics on modified files | None required |

## Git Tracking Policy

- **Committed**: `src/Cropper.Blazor/.agents/mcp_config.json`, `src/Cropper.Blazor/.vscode/mcp.json` (sanitized, secret-free), and `src/Cropper.Blazor/docs/mcp-setup.md`.
- **Ignored**: `.playwright-mcp/` and all other `.vscode/*` personal IDE settings.

## Security Policy

- Never hardcode API keys or personal access tokens into `.agents/mcp_config.json` or `.vscode/mcp.json`.
- Always pass secrets via environment variables (`${GITHUB_PERSONAL_ACCESS_TOKEN}`, `${TWENTYFIRST_API_KEY}`, `${FIGMA_ACCESS_TOKEN}`) or VS Code secret prompt inputs.

