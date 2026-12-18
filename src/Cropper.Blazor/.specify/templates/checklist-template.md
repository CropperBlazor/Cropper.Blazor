# Verification Checklist: <Feature Title>

- **Feature ID**: `<NNN>-<feature-slug>`

## Mandatory Verification & Docs Gates (Excludes E2E, Native Linters, and Codecov)
- [ ] No blocking `canvas.toDataURL(...)` introduced in `Cropper.Blazor/Cropper/**/*.ts`
- [ ] Additional docs (`docs/`, Client examples) and v1-to-v2 migration guide updated for any new/changed functionality
- [ ] TypeScript ESLint passes (`npm.cmd run lint` in `Cropper.Blazor`)
- [ ] Webpack debug/production bundle & `.d.ts` build succeeds
- [ ] Vitest coverage suite passes (`npm.cmd run coverage` in `Cropper.Blazor`)
- [ ] Vitest unit test suite passes (`npm.cmd test` in `Cropper.Blazor`)
- [ ] C# Unit Tests pass (`dotnet test Cropper.Blazor.UnitTests/Cropper.Blazor.UnitTests.csproj`)
- [ ] Client & Docs build succeeds (`dotnet build Client/Cropper.Blazor.Client.csproj`)
- [ ] XML doc comments complete (0 CS1591/CS1572/CS1573 errors)
- [ ] Confirmed E2E (`Cropper.Blazor.IntegrationTests`), Native Linters (`Cropper.Blazor.LintTests`), and Codecov (`Cropper.Blazor.Codecov`) were NOT run in the default verification step

