# Cropper.Blazor Code Style & Conventions

This document defines mandatory code style, naming, formatting, documentation, and hygiene standards for `Cropper.Blazor`.

---

## 1. C# / .NET Standards (`Cropper.Blazor`, `Cropper.Blazor.UnitTests`, `Client`)

- **Target Frameworks**: `Cropper.Blazor` multi-targets `net10.0;net9.0;net8.0;net7.0;net6.0` with `<Nullable>enable</Nullable>` and `<ImplicitUsings>disable</ImplicitUsings>`. Keep library code compatible with all 5 TFMs (avoid C# syntax/APIs unavailable on `net6.0` without `#if` guards).
- **Mandatory XML Documentation**: `CS1591`, `CS1572`, and `CS1573` are errors on `Cropper.Blazor`. Every `public` and `protected` type, method, property, enum member, and parameter must have valid XML `<summary>`, `<param>`, and `<returns>` documentation.
- **Partial Class Organization**:
  - Split `CropperComponent` by responsibility: `.razor.cs` (lifecycle & parameters), `.razor.Commands.cs`, `.razor.CanvasCommands.cs`, `.razor.ImageCommands.cs`, `.razor.SelectionCommands.cs`, `.razor.DataCommands.cs`, `.razor.Queries.cs`, `.razor.Events.cs`.
  - Split `CropperJsInterop` by responsibility: `.cs` (module loading & disposal), `.Commands.cs`, `.Queries.cs`, `.ViewerCommands.cs`.
- **Typed Options & Enums**:
  - Avoid god-object configuration classes; use element-specific option classes in `Models/CropperElementOptions.cs`.
  - Prefer enums annotated with `[EnumMember(Value = "...")]` + `EnumMemberJsonConverter<T>` over raw string parameters.
- **Async Suffix & CancellationToken**:
  - Async JS interop methods end with `Async` and accept `CancellationToken cancellationToken = default` as the final parameter.
  - Dispose `DotNetObjectReference<T>` instances promptly once callbacks complete or on component disposal.
- **Zero Obsolete Shims in v2**:
  - Do not leave dead `[Obsolete]` wrapper methods in `CropperComponent`, `ICropperJsInterop`, or `CropperJsInterop`; direct consumers to the canonical v2 service (`IUrlImageInterop`, `CroppedCanvasReceiver`, `ImageReceiver`) and document breaking changes in `docs/migration-v1-to-v2.md`.
- **xUnit / bUnit Tests (`Cropper.Blazor.UnitTests`)**:
  - Test classes follow `<TargetType>_Should` naming (e.g., `CropperComponent_Should`, `CropperJsInterop_Should`).
  - Structure every test with explicit `// arrange`, `// act`, and `// assert` comments (Arrange-Act-Assert).
  - Use `FluentAssertions`, `Moq`, `Bogus` (`Faker`), and `Bunit` consistently.

---

## 2. TypeScript Standards (`Cropper.Blazor/Cropper/`, `Cropper.Blazor.Tests/`)

- **ESLint & Prettier Enforcement**:
  - Config: `Cropper.Blazor/eslint.config.cjs` + `Cropper.Blazor/.prettierrc`.
  - `npm.cmd run lint` MUST pass with **0 errors and 0 warnings**.
  - `globalIgnores` excludes `**/coverage/**` and `**/wwwroot/**`.
- **Modular Command Architecture**:
  - `CropperDecorator` (`cropperJsInterop.ts`) delegates element operations to focused command classes (`CropperCanvasInteropCommands`, `CropperImageInteropCommands`, `CropperSelectionInteropCommands`, `CropperDataInteropCommands`, `CropperViewerInteropCommands`).
- **Non-Blocking Canvas & Blob Rules**:
  - **Forbidden**: `canvas.toDataURL(...)` anywhere in `Cropper.Blazor/Cropper/**/*.ts`.
  - **Required**: Schedule canvas generation asynchronously with `setTimeout(async () => { ... }, 0)`, deliver `HTMLCanvasElement` references via `DotNet.createJSObjectReference(canvas)` to `CroppedCanvasReceiver.ReceiveCanvasReference`, and encode/stream bytes via `canvas.toBlob(...)` + `readBlobInChunks(...)` to `ImageReceiver`.
- **Event Isolation**:
  - Always include and forward `correlationId` in custom element event serialization so multiple croppers on the same page remain isolated.
- **Vitest Testing**:
  - Place unit tests in `Cropper.Blazor.Tests/**/*.test.ts` and high-coverage unit tests in `Cropper.Blazor/Cropper/**/*.coverage.test.ts`.
  - Never add Jest or Karma configs; Vitest is the single TypeScript test runner.

---

## 3. Blazor UI, Razor & SCSS Standards (`Client/`)

- **Single Local Library**: `Client` references only the local `Cropper.Blazor` project. Do not add dual version NuGet aliases.
- **Cropper.js v2 Styling**:
  - Cropper.js v2 custom elements render core styles in Shadow DOM; do not reference `cropper.min.css`.
  - Target `cropper-selection` (and `data-cropper-face` attributes or `::part(...)`) for custom selection shapes — never Cropper.js v1 `.cropper-crop-box .cropper-face` selectors.
- **Live Previews**: Use `<CropperViewer>` bound to `CropperState` / selection indexes instead of polling canvas snapshots.
- **Test Hooks**: Preserve all existing `data-testid` attributes on demo and example controls.
- **MudBlazor Responsive Layouts**: Organize complex demo pages into clear visual sections (toolbar, interactive canvas, inspector/live preview sidebar, collapsible configuration/preset panels) with consistent spacing and dark/light theme compatibility.

---

## 4. Clean-Before-Push Policy (Auto-Generated Files)

Never commit auto-generated build, docs-compiler, webcompiler, webpack, or coverage artifacts. Before staging or pushing changes, run:

```powershell
.\.specify\scripts\powershell\clean-generated.ps1
```

Auto-generated files that MUST stay out of commits:
- `Client/Models/DocStrings.generated.cs`, `Client/Models/Snippets.generated.cs`, `Client/NewFilesToBuild.txt`
- `Client/Pages/**/*ExampleCode.html`
- `Client/Styles/Cropper.Blazor.Client.css`, `Client/Styles/Cropper.Blazor.Client.min.css`
- `Client/wwwroot/Cropper.Blazor.Client.css`, `Client/wwwroot/Cropper.Blazor.Client.min.css`, `Client/wwwroot/sitemap.xml`
- `Client/wwwroot/*.min.js` compiled by `excubo.webcompiler` (`helper.min.js`, `jsObjectModule.min.js`, `resizeWindowEventListener.min.js`, `service-worker.min.js`, `service-worker.published.min.js`, `sw-registrator.min.js`)
- `Cropper.Blazor/wwwroot/cropperJsInterop.min.js`, `*.js.map`, `*.d.ts`, `cropper.min.js`
- `Cropper.Blazor/coverage/`, `Cropper.Blazor/Cropper/**/*.js`, `Cropper.Blazor/Cropper/**/*.js.map`
- `bin/`, `obj/`, `node_modules/`

