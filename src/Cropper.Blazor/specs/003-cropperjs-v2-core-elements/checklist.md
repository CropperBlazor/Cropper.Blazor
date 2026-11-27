# Verification Checklist: 003 — Cropper.js v2 Core Custom Elements & Typed Options

- [x] No `canvas.toDataURL(...)` in `Cropper.Blazor/Cropper/**/*.ts`.
- [x] Full XML documentation on all public C# types/members (`CS1591`, `CS1572`, `CS1573`).
- [x] TypeScript ESLint passes with 0 errors, 0 warnings.
- [x] Webpack bundle & `.d.ts` generation succeed.
- [x] Vitest coverage & unit tests pass 100%.
- [x] C# unit tests (`Cropper.Blazor.UnitTests`) pass 100% across `net6.0`–`net10.0` (E2E, SuperLinter, Codecov excluded).
- [x] `Client` docs & demo build passes cleanly.

