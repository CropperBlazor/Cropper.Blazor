## Target

<!--
  Why are you making this change?
 -->

#### Open Questions

<!-- OPTIONAL
  - [ ] Use the GitHub checklists to spark discussion on issues that may arise from your approach. Please tick the box and explain your answer.
-->

## Checklist

<!--
  It serves as a gentle reminder for common tasks. Confirm it's done and check everything that applies.
-->

- [ ] Tests cover new or modified code
- [ ] I have performed a self-review of my own code
- [ ] I have commented my code, particularly in hard-to-understand areas
- [ ] I have made corresponding changes to the site documentation
- [ ] I have made corresponding changes to the README, NuGet README file
- [ ] My changes generate no new warnings
- [ ] New dependencies added or updated
- [ ] Includes breaking changes
- [ ] Version bumped

## CI Options

<!--
  Check a main group box to run all suites in that group, OR check individual sub-checks to run only filtered suites.
  If a main group box and specific sub-checks are both checked, only the checked sub-checks run (unchecking a sub-check cancels the in-progress run and re-runs only the remaining checked suites).
  Unchecking all boxes in a group cancels any in-progress run and skips that workflow.
-->

- [ ] Run Selenium E2E tests (`Cropper.Blazor.IntegrationTests`) in CI
  - [ ] `DocsPageTests` (Examples)
  - [ ] `DocsPageTests` (API)
  - [ ] `CropperDemoTests`
  - [ ] `BlazorServerSmartChunkingTests` (.NET 6–7)
  - [ ] `BlazorServerSmartChunkingTests` (.NET 8–9)
  - [ ] `BlazorServerSmartChunkingTests` (.NET 10–11)
- [ ] Run Examples E2E tests (`ExamplesDemoE2ETests`) in CI
  - [ ] `ExamplesDemoE2ETests` (.NET 6–8 + MVC .NET 7)
  - [ ] `ExamplesDemoE2ETests` (.NET 9–11)
  - [ ] `BlazorServerSmartChunkingTests` (.NET 6–7)
  - [ ] `BlazorServerSmartChunkingTests` (.NET 8–9)
  - [ ] `BlazorServerSmartChunkingTests` (.NET 10–11)

## Visuals

<!-- OPTIONAL
  Show results both before and after this change. When the output changes, it can be a screenshot of a trace, metric, or log illustrating the change.
-->
