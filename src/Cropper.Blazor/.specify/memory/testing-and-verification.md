# Cropper.Blazor Testing & Verification Runbook

This memory document defines the required verification gates, test suites, and explicit exclusions for `Cropper.Blazor`.

---

## 1. Mandatory Default Verification Gates (100% Pass Required)

Run all 6 checks via `.\.specify\scripts\powershell\verify-feature.ps1` (or individually):

| # | Gate | Command | Pass Criteria |
| :-: | :--- | :--- | :--- |
| 1 | TypeScript ESLint | `npm.cmd run lint` (in `Cropper.Blazor/`) | 0 errors, 0 warnings |
| 2 | Webpack Bundle & `.d.ts` | `npm.cmd run build:debug` (in `Cropper.Blazor/`) | Exit 0, bundle & declarations emitted |
| 3 | Vitest Coverage Suite | `npm.cmd run coverage` (in `Cropper.Blazor/`) | 100% tests passing (`*.coverage.test.ts`) |
| 4 | Vitest Unit Tests | `npm.cmd test` (in `Cropper.Blazor/`) | 100% tests passing (`Cropper.Blazor.Tests`) |
| 5 | C# Unit Tests | `dotnet test Cropper.Blazor.UnitTests/Cropper.Blazor.UnitTests.csproj` | 100% tests passing across `net6.0`–`net10.0` |
| 6 | Client & Docs Build | `dotnet build Client/Cropper.Blazor.Client.csproj` | `Docs.Compiler`, `webcompiler`, and Blazor build with 0 errors |

---

## 2. Explicitly Excluded Projects (Do NOT Run by Default)

Unless the user explicitly asks to run them, **do NOT execute**:
- `Cropper.Blazor.IntegrationTests` (Playwright/Selenium E2E tests)
- `Cropper.Blazor.SuperLinter` (Docker Super-Linter suite)
- `Cropper.Blazor.Codecov` (Codecov coverage upload/report tests)

---

## 3. Clean-Before-Push Requirement

After all verification gates pass (100% TS unit/coverage tests, 100% C# unit tests, 0 lint errors, clean Client build), clean auto-generated artifacts before staging or pushing commits:

```powershell
.\.specify\scripts\powershell\clean-generated.ps1
```

