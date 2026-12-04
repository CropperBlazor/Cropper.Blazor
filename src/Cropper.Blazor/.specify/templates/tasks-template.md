# Tasks: <Feature Title>

- **Feature ID**: `<NNN>-<feature-slug>`
- **Plan Reference**: `./plan.md`

Legend: `[P]` = parallelizable with sibling `[P]` tasks in the same phase.

---

## Phase 1: Interop & Core Library
- [ ] T001 ...
- [ ] T002 [P] ...

## Phase 2: Client & Demo Integration
- [ ] T003 ...
- [ ] T004 [P] ...

## Phase 3: Tests & Quality Gates (Non-E2E)
- [ ] T005 Update/add Vitest tests & coverage assertions
- [ ] T006 Update/add C# xUnit/bUnit tests (Arrange-Act-Assert)
- [ ] T007 Run ESLint (`npm.cmd run lint`) and Webpack build (`npm.cmd run build:debug`)
- [ ] T008 Run Vitest suites + `dotnet test Cropper.Blazor.UnitTests` + `dotnet build Client`

