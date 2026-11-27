# Hybrid Delta Spec: Spec-Kit Restoration & Mandatory Non-E2E Agent Verification Gates

- **Delta ID**: `hybrid-001-spec-kit-and-verification-gates`
- **Mode**: `hybrid`
- **Status**: `Done`
- **Constitution Alignment**: `.specify/memory/constitution.md`

---

## 1. Goal & Scope
Restore full Spec-Kit development infrastructure (`.specify/`, `specs/`, PowerShell scaffolding & verification scripts) supporting both **Feature-per-Feature** and **Hybrid** modes, and codify mandatory non-E2E test/lint/build verification steps in workspace agent instructions (`AGENTS.md`, `.github/copilot-instructions.md`) and reusable skills (`.agents/skills/`).

## 2. Affected Layers
- [x] Tooling / Spec-Kit (`.specify/`, `specs/`)
- [x] Agent Rules & Skills (`AGENTS.md`, `.github/copilot-instructions.md`, `.agents/skills/`)
- [x] Vitest configuration (`Cropper.Blazor.Tests/vitest.config.ts`) so `npm.cmd test` works reliably without duplicate `node_modules`

## 3. Acceptance Criteria
1. `.specify/` contains constitution, config, active feature tracker, templates (feature + hybrid), and executable PowerShell scripts.
2. `specs/` contains `README.md`, feature-per-feature folders (`001-*`, `002-*`), and hybrid delta specs.
3. Workspace `AGENTS.md`, `.github/copilot-instructions.md`, and `.agents/skills/` explicitly enforce the Spec-Kit workflow and require running all non-E2E verification gates (ESLint, Webpack build, Vitest unit + coverage, C# xUnit/bUnit tests, Client build) before completion.
4. `check-prerequisites.ps1` and `verify-feature.ps1` execute cleanly with zero errors.

## 4. Tasks
- [x] H001 Create `.specify/memory/constitution.md`, `config.json`, `feature.json`, and templates
- [x] H002 Create PowerShell scripts (`create-new-feature.ps1`, `check-prerequisites.ps1`, `verify-feature.ps1`)
- [x] H003 Author feature specs (`001-async-cropped-canvas-receiver`, `002-demo-v2-ui-ux-rework`) and `specs/README.md`
- [x] H004 Create workspace `AGENTS.md`, update `.github/copilot-instructions.md`, and add `.agents/skills/` skills (`speckit-workflow`, `cropper-blazor-verification`)
- [x] H005 Run `.specify/scripts/powershell/verify-feature.ps1` and verify all non-E2E checks pass

