---
name: speckit-workflow
description: Guides Spec-Kit development in Cropper.Blazor across Feature-per-Feature and Hybrid modes. Activate whenever creating a new feature, planning a refactor, updating interop contracts, reworking demo UI/UX, or checking Spec-Kit artifacts under .specify/ and specs/.
---

# Cropper.Blazor Spec-Kit Workflow

Always read the project memory files before designing or modifying features:
1. `.specify/memory/constitution.md` — architectural principles, workflow modes, verification gates
2. `.specify/memory/code-style.md` — C#, TypeScript, Blazor/SCSS conventions, clean-before-push policy
3. `.specify/memory/architecture.md` — Cropper.js v2 custom elements, `CropperDecorator` + commands, async receivers, single-library Client architecture
4. `.specify/memory/testing-and-verification.md` — required test gates and explicit exclusions

---

## Choosing a Mode

| Mode | Location | When to Use |
| :--- | :--- | :--- |
| **Feature-per-Feature** | `specs/<NNN>-<feature-slug>/{spec,plan,tasks,checklist}.md` | New public C#/JS APIs, breaking interop changes, new Cropper.js v2 capabilities, multi-component UI/UX reworks |
| **Hybrid** | `specs/hybrid/<NNN>-<slug>.md` | Focused bug fixes, targeted refactors, tooling/docs/skills updates, or batched cross-cutting iterations |

Promote a Hybrid delta into Feature-per-Feature automatically if scope expands to new public contracts.

---

## Scaffolding & Health Checks

- Scaffold a new spec:
  ```powershell
  .\.specify\scripts\powershell\create-new-feature.ps1 -Slug "my-feature" -Mode feature-per-feature
  .\.specify\scripts\powershell\create-new-feature.ps1 -Slug "my-fix" -Mode hybrid
  ```
- Verify workspace Spec-Kit prerequisites:
  ```powershell
  .\.specify\scripts\powershell\check-prerequisites.ps1
  ```
- Run mandatory verification gates (excluding E2E, SuperLinter, Codecov):
  ```powershell
  .\.specify\scripts\powershell\verify-feature.ps1
  ```
- Clean auto-generated artifacts before pushing:
  ```powershell
  .\.specify\scripts\powershell\clean-generated.ps1
  ```
