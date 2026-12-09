# Cropper.Blazor.Codecov

Verifies that all `.NET` and `TypeScript` Cobertura coverage reports required by the CI/Codecov pipeline exist, are valid, and meet coverage requirements.

## Prerequisites: Generate Coverage Files

`Cropper.Blazor.Codecov` validates coverage files on disk; it does **not** run `Cropper.Blazor.UnitTests` or Vitest itself.

### 1. Generate .NET Coverage (`net6.0`–`net11.0`)

From `src/Cropper.Blazor/Cropper.Blazor.UnitTests`:

```powershell
dotnet test --no-restore /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura /p:ExcludeByAttribute='ExcludeFromCodeCoverage' /p:SkipAutoProps=true '/p:Exclude="[*]Cropper.Blazor.Testing.*"'
```

This generates `coverage.net6.0.cobertura.xml` through `coverage.net11.0.cobertura.xml` inside `Cropper.Blazor.UnitTests/`.

### 2. Generate TypeScript Coverage (100% Stmts/Branch/Funcs/Lines)

From `src/Cropper.Blazor/Cropper.Blazor`:

```powershell
npm run coverage
```

This generates `Cropper.Blazor/coverage/cobertura-coverage.xml`.

## Running Codecov Verification

From `src/Cropper.Blazor`:

```powershell
# Verify .NET coverage only
dotnet test Cropper.Blazor.Codecov/Cropper.Blazor.Codecov.csproj

# Verify both .NET and TypeScript coverage
$env:CODECOV_RUN_JS_TESTS = 'true'
dotnet test Cropper.Blazor.Codecov/Cropper.Blazor.Codecov.csproj

# Optionally validate local Codecov CLI upload (requires CODECOV_TOKEN)
$env:CODECOV_VERIFY_UPLOAD = 'true'
$env:CODECOV_TOKEN = '<your-token>'
dotnet test Cropper.Blazor.Codecov/Cropper.Blazor.Codecov.csproj
```

Or run the automated parallel pipeline (generates coverage + runs `Cropper.Blazor.Codecov`):

```powershell
powershell -ExecutionPolicy Bypass -File .\.specify\scripts\powershell\verify-parallel-all.ps1 -IncludeCodecov
```

## Cleanup Before Commit/Push

Remove generated coverage files before committing or pushing:

```powershell
powershell -ExecutionPolicy Bypass -File .\.specify\scripts\powershell\clean-generated.ps1
```
