# Cropper.Blazor Testing & Verification Runbook

This memory document defines the required verification gates, test suites, and explicit exclusions for `Cropper.Blazor`.

---

## 1. Mandatory Default Verification Gates (100% Pass Required)

Run all 6 checks via `.\.specify\scripts\powershell\verify-feature.ps1` (or individually):

| # | Gate | Command | Pass Criteria |
| :-: | :--- | :--- | :--- |
| 1 | TypeScript ESLint (Local Fail-Fast) | `npm.cmd run lint` (in `Cropper.Blazor/`) | 0 errors, 0 warnings — **always run locally right after any `.ts` edit** |
| 2 | TypeScript Typecheck & Webpack Bundle | `npx.cmd tsc --noEmit` & `npm.cmd run build:debug` | Exit 0, bundle & `.d.ts` declarations emitted |
| 3 | Vitest Coverage Suite | `npm.cmd run coverage` (in `Cropper.Blazor/`) | 100% Stmts/Branch/Funcs/Lines across all runtime TS files |
| 4 | Vitest Unit Tests | `npm.cmd test` (in `Cropper.Blazor/`) | 100% tests passing (`Cropper.Blazor.Tests`) |
| 5 | C# Unit Tests | `dotnet test Cropper.Blazor.UnitTests/Cropper.Blazor.UnitTests.csproj` | 100% tests passing across `net6.0`–`net11.0` |
| 6 | Client & Docs Build | `dotnet build Client/Cropper.Blazor.Client.csproj` | `Docs.Compiler`, `webcompiler`, and Blazor build with 0 errors |

### Parallel & Fail-Fast Execution Rules
- **Local ESLint First**: Run `npm.cmd run lint` immediately after any TypeScript edit before invoking slower suites.
- **Parallelize Independent Work**: Run independent read-only audits, file edits, and non-conflicting fast checks in parallel (e.g., ESLint + `tsc --noEmit`, or Vitest coverage + unit tests alongside non-colliding .NET tasks) and stop immediately if any fast gate fails.
- **Avoid Shared MSBuild `obj/` Collisions**: Do not run concurrent `dotnet build`/`dotnet test` commands that compile `Cropper.Blazor.csproj` into the same `obj/` directory at the same time.
- **Fail-Fast Long Suites**: When running optional long suites (`Cropper.Blazor.IntegrationTests` E2E shards or `Cropper.Blazor.LintTests` native parallel classes), parallelize independent shards/classes and fail fast rather than waiting for all slow tests when an earlier shard fails.

---

## 2. Explicitly Excluded Projects (Do NOT Run by Default)

Unless the user explicitly asks to run them, **do NOT execute**:
- `Cropper.Blazor.IntegrationTests` (Playwright/Selenium E2E tests)
- `Cropper.Blazor.LintTests` (8 native parallel xUnit linter classes — never Docker Super-Linter)
- `Cropper.Blazor.Codecov` (Codecov coverage validation tests; requires generated `.NET` + TypeScript Cobertura files first)

---

## 3. Clean-Before-Push Requirement

After all verification gates pass (100% TS unit/coverage tests, 100% C# unit tests, 0 lint errors, clean Client build), clean auto-generated artifacts before staging or pushing commits:

```powershell
.\.specify\scripts\powershell\clean-generated.ps1
```

