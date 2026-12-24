---
name: speckit-workflow
description: Guides Spec-Kit development in Cropper.Blazor across Feature-per-Feature and Hybrid modes. Activate whenever creating a new feature, planning a refactor, updating interop contracts, reworking demo UI/UX, or checking Spec-Kit artifacts under .specify/ and specs/.
---

# Cropper.Blazor Spec-Kit Workflow

Always read the project memory files before designing or modifying features:
1. `.specify/memory/constitution.md` — architectural principles, workflow modes, verification gates
2. `.specify/memory/code-style.md` — C#, TypeScript, Blazor/SCSS conventions, clean-before-push policy
3. `.specify/memory/architecture.md` — Cropper.js v2 custom elements, `CropperFacade` + commands, async receivers, single-library Client architecture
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
- Run mandatory verification gates (excluding E2E, LintTests, Codecov):
  ```powershell
  .\.specify\scripts\powershell\verify-feature.ps1
  ```
- Clean auto-generated artifacts before pushing:
  ```powershell
  .\.specify\scripts\powershell\clean-generated.ps1
  ```

---

## Mandatory Post-Change & Governance Steps

1. **Rule Lifecycle Policy (Add / Update / Remove)**:
   - On any meaningful architectural, tooling, or bug-fix change, inspect `.editorconfig`, `eslint.config.cjs`, `.specify/memory/code-style.md`, and `AGENTS.md`: **Add** guardrails for newly discovered bugs/regressions/contract drift, **Update** rules immediately when patterns/layouts change, and **Remove** retired legacy constraints cleanly.
2. **Mandatory Separate Step — Post-Change DRY, Shared Constants/Helpers & Structural Architecture Audit**:
   - Before completing any feature or refactor, audit touched and surrounding files to reuse existing shared helpers/constants/test bases (`Constants/*`, `Cropper/constants/*`, `Cropper/helpers/*`, `Cropper.Blazor.Testing`), eliminate magic strings/numbers/symbols and duplicated logic, verify clean modular/pattern structure (Facade, Adapter, Remote Proxy, Template Method, Command Partitioning, Registry — avoiding over-engineering), and loop with fresh-context checks until 0 verified issues remain.
3. **Mandatory Separate Step — Markdown (`.md`) Auto-Update, Add, Remove & Misunderstanding Audit**:
   - Run a dedicated pass across all user-facing (`README.md` ↔ `NuGet_README.md`, `docs/*.md`, `MigrationGuidePage.razor`, `Client/wwwroot/llms.txt`, `examples/**/*.md`) and internal (`AGENTS.md`, `.agents/skills/**/*.md`, `.specify/memory/*.md`, `specs/`) `.md` files to update changed APIs/defaults/versions, add missing docs/guardrails, remove obsolete references, and resolve uncompilable snippets, v1-vs-v2 ambiguities, or broken links/anchors/Mermaid diagrams.
