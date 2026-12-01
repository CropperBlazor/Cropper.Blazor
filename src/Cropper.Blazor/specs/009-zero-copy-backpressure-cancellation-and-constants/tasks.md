# Tasks: Feature 009

- [x] Scaffold `specs/009-zero-copy-backpressure-cancellation-and-constants/` (`spec.md`, `plan.md`, `tasks.md`)
- [x] Create `Cropper/cropperInteropConstants.ts` (including DOM tags, selectors, attributes, events, matrix indices, defaults, and error formatters) and `Cropper.Blazor/Constants/*.cs`
- [x] Upgrade TypeScript helpers, command classes, `CropperBackgroundExports`, and `CropperDecorator`
- [x] Upgrade `ImageReceiver`, `CroppedCanvasReceiver`, `BaseJsInterop`, `UrlImageInterop`, `CropperJsInterop`, `CropperComponent`
- [x] Add 100% coverage TS tests (11/11 files, 100% Stmts/Branch/Funcs/Lines) + zero-copy stress tests + C# unit/allocation/backpressure/cancellation/20 MiB stress tests + `CodecovVerificationTests`
- [x] Fix `Cropper.Blazor.Client.Compiler` (`DocStrings.cs`, `ApiLink.cs`, `DocsApi.razor.cs`, `MethodInfoExtensions.cs`) so internal `Constants` don't leak and `<paramref>`/`<see langword>`/method `cref` HTML renders cleanly
- [x] Update code-style & architecture docs (`.specify/memory/code-style.md`, `.specify/memory/architecture.md`), `README.md`, `NuGet_README.md`, `docs/async-canvas-receivers.md`, `docs/migration-v1-to-v2.md`, `Client` demo/examples/migration pages, and `examples/Cropper.Blazor.Demo.Shared`
- [x] Verify ESLint (0/0), `tsc --noEmit` (0 errors), Webpack bundle + `.d.ts`, Vitest coverage (100%), Vitest unit & stress tests (32/32), C# multi-TFM build (`net6.0`–`net11.0`), `Docs.Compiler`, `Client` compilation, and pre-push cleanup (`clean-generated.ps1`)
