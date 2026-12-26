# Cropper.Blazor Code Style & Conventions

This document defines mandatory code style, naming, formatting, documentation, and hygiene standards for `Cropper.Blazor`.

---

## 1. C# / .NET Standards (`Cropper.Blazor`, `Client`, `Server`, Tests & Tooling)

- **Solution-Wide Build-Time Style Enforcement (`Directory.Build.props`)**: `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>` is enabled in `Directory.Build.props` for every project in `Cropper.Blazor.sln` (`Cropper.Blazor`, `Client`, `Server`, `Cropper.Blazor.Client.Compiler`, `Cropper.Blazor.Shared`, `Cropper.Blazor.Sitemap.Generator`, `Cropper.Blazor.Testing`, `Cropper.Blazor.UnitTests`, `Cropper.Blazor.IntegrationTests`, `Cropper.Blazor.LintTests`, `Cropper.Blazor.Codecov`). Every project must build with **0 warnings** (`IDE1006`, `IDE0044`, `IDE0051`, `IDE0052`, `IDE0059`, `IDE0005`, `CA1816`, `CA1852`, `CA1860`, `CA2012`, `SYSLIB1045`).
- **Naming Conventions (C#, enforced via `.editorconfig`)**:
  - `private readonly` instance fields: `_camelCase` (leading underscore + lowerCamelCase, e.g., `_navigationManager`, `_channel`).
  - `private` mutable (non-`readonly`) fields: `PascalCase` without leading underscore (e.g., `CanvasReference`, `ImageReference`, `IsRendered`, `LoadModuleTask`).
  - `const` and `static readonly` fields: `PascalCase`.
  - `public`, `protected`, and `internal` types, properties, methods, events: `PascalCase` (`I`-prefixed for interfaces, `T`-prefixed for generic type parameters).
  - Local variables and method parameters: `camelCase`.
  - Async methods: `*Async` suffix.
- **Target Frameworks**: `Cropper.Blazor` multi-targets `net11.0;net10.0;net9.0;net8.0;net7.0;net6.0` with `<Nullable>enable</Nullable>` and `<ImplicitUsings>disable</ImplicitUsings>`. Keep library code compatible with all 6 TFMs (avoid C# syntax/APIs unavailable on `net6.0` without `#if` guards).
- **XML Documentation & Signature Parity Rule**: Zero missing and zero mixed/stale XML documentation across `Cropper.Blazor` (`CS1591`, `CS1571`–`CS1574`, and `CS1580`–`CS1590` are build errors across `net6.0`–`net11.0`). Every `public` and `protected` type, member, type parameter, and parameter must have accurate XML documentation; whenever changing a method signature, parameter name/default, validation check, or thrown exception, immediately update `<summary>`, `<typeparam>`, `<param>`, `<paramref>`, `<returns>`/`<value>`, `<remarks>`, and `<exception cref="...">` so docs never drift or mix copy-pasted text from other overloads or v1 APIs. Keep interface (`ICropperJsInterop*`, `IUrlImageInterop`, `IBaseJsInterop`, `ICropperComponentBase`) and implementation signatures and nullability attributes 100% identical (no redundant `[NotNull]` on value types like `Guid`), and use `/// <inheritdoc />` on 1-to-1 interface implementations so XML docs cannot diverge.
- **Centralized Constants (Zero Magic Strings/Numbers)**:
  - Keep all C# JS interop identifiers, DOM event names (`CropperDomEvents`), `[JSInvokable]` method names (`CropperComponentInvokableMethods`, `CropperReceiverInvokableMethods`), default numeric budgets/capacities, and error messages centralized in `Cropper.Blazor/Constants/` (`CropperInteropDefaults`, `CropperJsInteropMethods`, `CropperDomEvents`, `CropperComponentInvokableMethods`, `CropperReceiverInvokableMethods`, `CropperErrorMessages`). Use `public static readonly decimal` (never `public const decimal`) in `CropperInteropDefaults.cs` because C# `const decimal` emits an unexecuted compiler-generated `.cctor` that causes Coverlet 0% coverage on those lines. Use `BaseJsInterop.InvokeModuleVoidAsync` / `InvokeModuleAsync<T>` instead of repeating `TryLoadModuleAsync` + `_jsRuntime.Invoke*Async`, and never invoke raw `window.cropper*` JS strings from `Client/` or `examples/` when a typed interop service exists.
- **Non-Blocking Receiver Lifecycle, Shared `CropperReceiverBase`, Backpressure & Cancellation**:
  - `ImageReceiver` and `CroppedCanvasReceiver` inherit from shared `CropperReceiverBase : IDisposable` (`Components/Receivers/CropperReceiverBase.cs`, `namespace Cropper.Blazor.Components;`), centralizing `ImageProcessingException`, `IsCanceled`, idempotent `Cancel()`/`Dispose()`, and mandatory `CancellationTokenRegistration` disposal on completion/cancellation/disposal (preventing long-lived `CancellationTokenSource` memory leaks).
  - `ImageReceiver` uses a bounded `Channel<byte[]>` (default capacity `32`) and caches `_disposeCts.Token` at construction to avoid `ObjectDisposedException` races. Always dispose receivers (`using ImageReceiver receiver = ...` / `using CroppedCanvasReceiver receiver = ...`) and prefer `await receiver.GetObjectUrlAsync(ct)` / `GetStringAsync(ct)` over `GetImageChunkStreamAsync() + ToArray()` for Object URLs.
  - **No Unreachable Fallback Branches / Dead Defensive Catches**: Never keep unreachable fallback branches (such as `MemoryStream.TryGetBuffer` fallbacks on publicly-exposable `new MemoryStream(int)` or impossible `ObjectDisposedException` catches) that degrade 100% C# line/branch coverage.
  - Always check `isBlobUrl` / `StartsWith("blob:", StringComparison.OrdinalIgnoreCase)` and guard `default(ElementReference)` before invoking JS revocation; safely swallow `JSDisconnectedException`, `TaskCanceledException`, `ObjectDisposedException`, and `InvalidOperationException` (SSR prerender) during teardown.
  - Keep opt-in breaking-change-free defaults such as `bool revokePreviousBlobUrl = false` on background replacement APIs for v1 behavioral consistency.
  - Pass `onError` callbacks when using callback-driven `GetCroppedCanvasInBackgroundAsync` / `GetSelectionCanvas*InBackgroundAsync` so UI loading indicators never hang on JS errors.
- **Partial Class Organization**:
  - Split `CropperComponent` by responsibility: `.razor.cs` (lifecycle & parameters), `.razor.Commands.cs`, `.razor.CanvasCommands.cs`, `.razor.ImageCommands.cs`, `.razor.SelectionCommands.cs`, `.razor.DataCommands.cs`, `.razor.Exports.cs`, `.razor.Queries.cs`, `.razor.Events.cs`.
  - Split `CropperJsInterop` by responsibility: `.cs` (module loading & disposal), `.Commands.cs`, `.ElementCommands.cs`, `.ImageCommands.cs`, `.SelectionCommands.cs`, `.Queries.cs`, `.ViewerCommands.cs`.
- **Library Folder Organization (`Cropper.Blazor/`)**:
  - `Converters/` — internal JSON converters (`ActionEventJsonConverter`, `EnumMemberJsonConverter<TEnum>`).
  - `Models/Enums/`, `Models/Data/`, `Models/Options/` — organized by concern on disk while retaining `namespace Cropper.Blazor.Models;` (zero breaking changes).
  - `Components/Receivers/` — async receivers (`ImageReceiver`, `CroppedCanvasReceiver`) retaining `namespace Cropper.Blazor.Components;`.
- **Complexity, Security & Reliability Discipline**:
  - Keep methods focused (target cognitive complexity <= 15); split `.razor.cs` files exceeding ~300 lines by concern; centralize safe JS interop calls in `Client/Extensions/SafeJsRuntimeExtensions.cs` (`TryInvokeVoidAsync`) instead of duplicating `try/catch` blocks.
  - Prefer `[GeneratedRegex]` over ad-hoc `Regex.Replace`; dispose `CancellationTokenSource`, `DotNetObjectReference<T>`, and receivers promptly; wrap top-level routes in `<ErrorBoundary>`.
  - Always `WebUtility.HtmlEncode` external/untrusted text before `MarkupString`, validate `https?://` schemes on links, enforce `rel="noopener noreferrer"` on external `target="_blank"` anchors, and keep `<NuGetAudit>true</NuGetAudit>` in `Directory.Build.props`.
  - **Decimal Overflow & Cropper.js v2 Attribute / Zoom Guardrails**: When checking `decimal` multiplication overflow (`a > decimal.MaxValue / b`), always guard `b > 1m` because dividing `decimal.MaxValue` by `0 < b < 1m` throws `OverflowException`. On standalone Cropper.js v2 custom-element wrappers (`CropperCanvas`, `CropperGrid`, etc.), use `FormatResettableDecimalAttribute` when clearing a previously set nullable numeric parameter so `cropperjs`'s `attributeChangedCallback` never coerces `Number(null)` to `0`. Note that `cropper-selection.$zoom()` silently no-ops unless `selection.zoomable === true` (default `false`).
  - Pre-flight rule: when scope, breaking public APIs, UX trade-offs, or optional CI/MCP runs are ambiguous, ask concise pre-flight questions before editing.
- **Typed Options & Enums**:
  - Avoid god-object configuration classes; use element-specific option classes in `Models/Options/Elements/*.cs`.
  - Prefer enums annotated with `[EnumMember(Value = "...")]` + `EnumMemberJsonConverter<T>` over raw string parameters.
- **Async Suffix & CancellationToken**:
  - Async JS interop methods end with `Async` and accept `CancellationToken cancellationToken = default` as the final parameter.
  - Dispose `DotNetObjectReference<T>` instances promptly once callbacks complete or on component disposal.
- **Public API Naming, Upstream Deprecation Hygiene & Zero Obsolete Shims**:
  - Use descriptive parameter names (`float quality`, never `float number`), avoid typos (`CropperIsCropped`), and remove deprecated upstream APIs cleanly (`InitialFit` instead of `InitialCenterSize`).
  - Do not leave dead `[Obsolete]` wrapper methods in `CropperComponent`, `ICropperJsInterop`, or `CropperJsInterop`; direct consumers to the canonical v2 service (`IUrlImageInterop`, `CroppedCanvasReceiver`, `ImageReceiver`) and document breaking changes in `docs/migration-v1-to-v2.md`.
- **Declarative vs. Standalone Component Naming & Composition Convention**:
  - `Cropper<Name>` (e.g., `CropperCanvas`, `CropperImage`, `CropperSelection`, `CropperShade`, `CropperHandle`, `CropperGrid`, `CropperCrosshair`, `CropperViewer`) = standalone Cropper.js v2 custom-element wrapper inheriting `CropperElementBase` (with `@ref`, typed attributes, `ChildContent`, and element-scoped `*Async` commands / `EventCallback`s; attach JS listeners only when `EventCallback.HasDelegate`).
  - `Cropper<Name>Element` (e.g., `CropperCanvasElement`, `CropperSelectionElement`, `CropperGridElement`) = declarative child configuration component inside `<CropperComponent>` inheriting `CropperDeclarativeElementBase` (`ShouldRender() => false` unless rendering `ChildContent`, implementing `IDisposable` to unregister stale slots on removal).
  - **Managed ↔ Standalone Feature Parity**: Evaluate new v2 capabilities and events across managed `<CropperComponent>`, declarative `<Cropper*Element>`, and standalone `<Cropper*>` elements.
- **Proactive Questions, Best-Practice Suggestions & MCP-First Verification**:
  - Surface discovered edge cases, architecture/TypeScript/C# best-practice suggestions, and clarifying questions in chat before major refactors rather than silently assuming.
  - Use connected MCP servers proactively: `microsoft-learn` for official .NET/Blazor/MSBuild/analyzer guidance, `eslint` (`lint-files`) on modified `.ts` files, `chrome-devtools` (`list_console_messages`, `take_screenshot`, `lighthouse_audit`) & `playwright` for live visual/interactive/zero-console-error checks, and `figma_figma`/`mobbin_mobbin` for design work.
- **100% C# + TypeScript Line & Branch Coverage**:
  - `Cropper.Blazor` MUST maintain **100.00% C# line and branch coverage** across `net6.0`–`net11.0` AND **100.00% TypeScript Stmts/Branch/Funcs/Lines** across all runtime `.ts` modules, enforced symmetrically in `Cropper.Blazor.Tests/vitest.config.ts`, `Cropper.Blazor.Codecov/CodecovVerificationTests.cs`, and `.github/codecov.yml`.
- **xUnit / bUnit Tests (`Cropper.Blazor.UnitTests`)**:
  - Test classes follow `<TargetType>_Should` naming (e.g., `CropperComponent_Should`, `CropperJsInterop_Should`).
  - Structure every test with explicit `// arrange`, `// act`, and `// assert` comments (Arrange-Act-Assert).
  - Use `FluentAssertions`, `Moq`, `Bogus` (`Faker`), and `Bunit` consistently; reuse `Cropper.Blazor.Testing` shared helpers (`BunitTestBase`, `BunitContextScope`, `ReRender`) and `Cropper.Blazor.Constants` (`CropperDomEvents`, `CropperJsInteropMethods`, `CropperInteropDefaults`) instead of duplicating `#if NET8_0_OR_GREATER` wrappers or raw event string literals.

---

## 2. TypeScript Standards (`Cropper.Blazor/Cropper/`, `Cropper.Blazor.Tests/`)

- **ESLint, Prettier & Type Safety Enforcement**:
  - Config: `Cropper.Blazor/eslint.config.cjs` + `Cropper.Blazor/.prettierrc`.
  - `npm.cmd run lint` MUST pass with **0 errors and 0 warnings** **after the very last TypeScript edit** (never rely on a prior lint run after editing any `.ts` file; run `npx.cmd eslint --fix` if Prettier formatting drifts), enforcing `@typescript-eslint/no-explicit-any: "error"`, `@typescript-eslint/no-deprecated: "error"` (so deprecated upstream `cropper.d.ts` APIs fail lint immediately), `@typescript-eslint/naming-convention: "error"` (`camelCase` for locals/parameters/methods/fields, `UPPER_CASE` or `camelCase` for module constants, `PascalCase` for types/classes/interfaces/enums/namespaces), `complexity: ["error", 15]`, `max-depth: ["error", 4]`, `eqeqeq: ["error", "smart"]`, `no-var: "error"`, `prefer-const: "error"`, and `no-console: ["error", { allow: ["error", "warn"] }]` across all runtime files and type declarations (relaxed only in `*.test.ts` / `*.spec.ts`, and `no-console` relaxed in `webpack.config.js`).
  - `npx.cmd tsc --noEmit` MUST pass with **0 errors** in both `Cropper.Blazor/` and `Cropper.Blazor.Tests/`.
  - `globalIgnores` excludes `**/coverage/**` and `**/wwwroot/**`.
- **Mandatory TypeScript Folder Structure (`Cropper.Blazor/Cropper/`)**:
  - `Cropper/cropperJsInterop.ts` — thin `CropperFacade` facade and `window` globals.
  - `Cropper/cropperJsInterop.types.ts` — shared internal TypeScript interfaces.
  - `Cropper/constants/` — centralized constants (`cropperInteropConstants.ts`) for all DOM tags, selectors, attributes, event names, `[JSInvokable]` method names, `JS_TYPES`, matrix indices, default numeric values, and error formatters (**no magic strings, numbers, or symbols**).
  - `Cropper/commands/` — focused element command classes (`cropperCanvasInteropCommands.ts`, `cropperDataInteropCommands.ts`, `cropperElementEventCommands.ts`, `cropperElementInteropCommands.ts`, `cropperImageInteropCommands.ts`, `cropperSelectionInteropCommands.ts`, `cropperViewerInteropCommands.ts`).
  - `Cropper/services/` — stateful/async runtime services (`cropperBackgroundExports.ts`, `cropperDomEventBridge.ts`, `cropperEventDispatcher.ts`, `cropperInstanceManager.ts`, `cropperOptionsApplier.ts` — reuse `pickOption` / `pickOptionOrDefault` for option fallback resolution).
  - `Cropper/helpers/` — pure helpers & entry-point helpers (`blob-helper.ts`, `cropper-url-image-helper.ts`, `cropperEventHelpers.ts`, `cropperResizeObserver.ts`, `cropperTemplateBuilder.ts` — exports `pickOption` / `pickOptionOrDefault`, `dotNetInteropHelpers.ts`).
  - `Cropper/types/` — public & interop `.d.ts` type declarations.
  - Every new runtime `.ts` file MUST be registered in `Cropper.Blazor.Tests/vitest.config.ts` and `Cropper.Blazor.Codecov/CodecovVerificationTests.cs` at 100% coverage.
  - Prefer `console.error` over `console.log` when logging unexpected runtime errors.
- **Non-Blocking Canvas, Micro/Macrotask Safety, Zero-Copy & Cancellation Rules**:
  - **Forbidden**: `canvas.toDataURL(...)` anywhere in `Cropper.Blazor/Cropper/**/*.ts`, and raw `setTimeout(async () => ...)` callbacks (violates `@typescript-eslint/no-misused-promises` and can leak unhandled rejections).
  - **Microtask / Macrotask / rAF Safety**: Always guard `queueMicrotask(...)`, `image.$ready(...)`, and `requestAnimationFrame(...)` callbacks with instance-identity/liveness checks (`this.state.instances.get(id) === instance`), wrap background macrotasks in stateless `scheduleMacrotask(...)` sync wrappers with `try/catch`, and wrap all `DotNetObjectReference.invokeMethodAsync(...)` event dispatches in `safeInvokeDotNetAsync` (`.catch(...)`) so mid-event Blazor disposal never throws unhandled promise rejections.
  - **TS/C# Lifecycle & v2 Math Guardrails**: Sanitize DOM `Event` payloads with `getSanitizedOriginalEvent(...)` before Blazor interop; use `fromCropperZoomScale`/`toCropperZoomScale` for v2 negative `$zoom`, multiplicative `$scale(x, 1)`/`$scale(1, y)` (`-1m` for flip toggles in Blazor UI), `extractTransformScales` for reflection-preserving rotation, `Math.min(start, end)` for reversed drags, and `isZoomableStaticSelectionTarget` to preserve `zoomable && !dynamic` selections; never treat `matricesEqual(prev, actual)` as a constraint rejection without first checking `!matricesEqual(prev, nextTransform)` (prevents no-op resize calling `$center()`); remount `<cropper-viewer>` when `$selection` DOM instance identity changes so `connectedCallback()` rebinds its `change` listener; catch `image.$ready()` rejections, call `unregisterEvents(id)` before re-registering, clean all 6 `CropperRuntimeState` maps in `destroy(id)` (including `resizeCleanups`) even without an instance, and roll back `initCropper` on error. On the C# side, destroy the JS cropper on `IsErrorLoadImage` transition and in `DisposeAsync()` without gating on element ref, check `if (IsDisposed || !FeatureEnabled)` after async JS observer registration (`CropperCanvas` / `CropperViewer`) to prevent disposal/toggle races leaking `ResizeObserver`, clear `CropperState.CropperComponent` on dispose with per-viewer exception isolation, guard `[JSInvokable]` handlers against `IsDisposed`, validate chunk-size/`float.NaN` quality before opening streams/receivers, and enforce `ValidateSelectionIndex` on all `*ByIndex` commands.
  - **Required**: Deliver `HTMLCanvasElement` references via `DotNet.createJSObjectReference(canvas)` to `CroppedCanvasReceiver`, encode/stream bytes via `canvas.toBlob(...)` + `readBlobInChunks(...)` (checking receiver `false` return to call `reader.cancel()`), deliver single-chunk Object URLs in 1 RTT via `CompleteImageTransferWithChunk`, auto-revoke orphaned `blob:` URLs on cancel/error, and wrap all JS→.NET error notifications in safe `try/catch` helpers (`safeInvokeError` / `safeNotifyImageError`).
  - **Revocation Parity**: Both `revokeObjectUrl` and `revokeObjectUrlFromElement` MUST validate `isBlobUrl(...)` (case-insensitive) before calling `URL.revokeObjectURL`.
- **Event Isolation**:
  - Always include and forward `correlationId` in custom element event serialization so multiple croppers on the same page remain isolated.
- **Vitest Testing & Visual Studio Test Explorer Visibility**:
  - Place all TypeScript unit, stress, and 100% coverage tests (`*.test.ts`, `*.coverage.test.ts`) under `Cropper.Blazor.Tests/Cropper/`, configured by the single `Cropper.Blazor.Tests/vitest.config.ts`, using flat top-level `describe(...)` blocks only (never nested `describe(...)`).
  - Never add Jest or Karma configs; Vitest is the single TypeScript test runner.
  - All C# and TypeScript tests MUST remain visible and runnable in Visual Studio Test Explorer when `Cropper.Blazor.sln` is opened (`Cropper.Blazor.Tests.esproj` via `Microsoft.VisualStudio.JavaScript.Sdk` + `<JavaScriptTestFramework>Vitest</JavaScriptTestFramework>`). Do not upgrade `vitest`, `@vitest/*`, `jsdom`, or `typescript` major versions without verifying VS Test Explorer discovery, and keep `./vitest.config.ts` included in `Cropper.Blazor.Tests/tsconfig.json` so VS resolves `vitest/config` without `TS2792`.

---

## 3. Blazor UI, Razor & SCSS Standards (`Client/`)

- **Single Local Library**: `Client` references only the local `Cropper.Blazor` project. Do not add dual version NuGet aliases.
- **Cropper.js v2 Styling**:
  - Cropper.js v2 custom elements render core styles in Shadow DOM; do not reference `cropper.min.css`.
  - Target `cropper-selection` (and `data-cropper-face` attributes or `::part(...)`) for custom selection shapes — never Cropper.js v1 `.cropper-crop-box .cropper-face` selectors.
- **Live Previews**: Use `<CropperViewer>` bound to `CropperState` / selection indexes instead of polling canvas snapshots.
- **Demo & Example Receiver Hygiene**:
  - Always use `using ImageReceiver receiver = ...` and `await receiver.GetObjectUrlAsync()` for zero-copy Object URL imports/exports/replacements (never `GetImageChunkStreamAsync() + Encoding.UTF8.GetString(stream.ToArray())`).
  - Prefer single-hop `GetSelectionCanvasObjectUrlInBackgroundAsync` / `GetSelectionCanvasObjectUrlByIndexInBackgroundAsync` over 2-hop `GetSelectionCanvas*` → `GetCanvasObjectUrl*` when no custom JS canvas post-processing is needed.
  - Never use `async void` methods in Blazor demo code-behinds; use `async Task` and pass `onError` callbacks when invoking callback-based `CroppedCanvasReceiver` APIs.
  - **No Avoidable Fire-and-Forget Discards (`_ = <AsyncMethod>(...)`)**: Do not use `_ = InvokeAsync(...)` or any other `_ = SomeAsyncMethod(...)` fire-and-forget discard when an `async Task`/`ValueTask` handler (`Value` + `ValueChanged`, `@onclick`, `EventCallback`, lifecycle methods) can `await` the call directly (never use `@bind-Value` paired with `_ = InvokeAsync(...)` in property setters). Reserve `_ = ...` strictly for synchronous contracts that cannot return `Task` (e.g., `Action<JSEventData<...>>` callbacks, `IDisposable.Dispose()`, or reading `Task.Exception` to prevent `UnobservedTaskException`).
  - **Zero Mid-Drag Blinking & Script Snippet Parity**: Defer async C# constraint clamping (`SetCropBoxDataAsync` / `SetDataAsync`) while `IsUserInteracting` is `true` (`OnCropStartEvent` → `OnCropEndEvent`) so async JS interop never fights live pointer drags and causes selection blinking/jumping. Whenever editing `Client/wwwroot/helper.js`, audit and sync all corresponding `Client/Models/Snippets.cs` entries and `*_ScriptCode.html` embedded resources.
  - Do not add redundant `url.StartsWith("blob:")` checks around `IUrlImageInterop.RevokeObjectUrlAsync(url)` — it already performs a zero-interop fast-path check.
  - Keep `ResetMainCropperOptionsState()` in sync with every property exposed in `BooleanOptionProperties`.
- **GitHub Pages Download Performance, Skeletons, SEO & AI Discovery**:
  - Keep `<InvariantGlobalization>true</InvariantGlobalization>`, `<BlazorEnableTimeZoneSupport>false</BlazorEnableTimeZoneSupport>`, and `<InvariantTimezone Condition="'$(Configuration)' == 'Release'">true</InvariantTimezone>` in `Client/Cropper.Blazor.Client.csproj` (Release-only so local Debug builds never require `wasm-tools`; avoid `<WasmEnableSIMD>` on local builds and removed `<BlazorCacheBootResources>` in .NET 11; gate custom `CompileDocs` / `WebCompiler` targets with `Condition="'$(DesignTimeBuild)' != 'true'"` to prevent Visual Studio `MSB5021` warnings).
  - Never use `cache: 'no-cache'` in `Client/wwwroot/index.html` `loadBootResource`; `defer` non-critical scripts; precache only core shell/runtime assets in `service-worker.published.js` and cache demo media at runtime (`cache-first`).
  - Use `MudSkeleton` loading states for `QueuedContent.razor` and async data pages (`Releases.razor`); never add a `<Navigating>` template in `Client/App.razor` without `OnNavigateAsync` because it unmounts `DocsLayout` and resets sidebar scroll position.
  - Every routable `@page` in `Client/Pages` MUST declare `<SeoHeader>` (dynamic canonical + `og:url`, `twitter:card="summary_large_image"`) and `@attribute [SitemapUrl(...)]`; maintain `robots.txt`, `llms.txt`, and JSON-LD in `index.html`.
  - Verify with `.specify/scripts/powershell/verify-seo-and-quality.ps1` and `chrome-devtools` MCP `lighthouse_audit` (Performance, LCP, Accessibility, Best Practices, SEO).
- **SCSS-Only Client Styles (Zero `.razor.css`)**: In `Client/`, put all component and page styles in SCSS files under `Client/Styles/components/` or `Client/Styles/layout/` (imported by `Client/Styles/Cropper.Blazor.Client.scss`, compiled into `Cropper.Blazor.Client.min.css`); never add `.razor.css` files or `::deep` combinators in `Client/`, and scope page-specific rules (such as `.studio-page-root .img-container`) cleanly to avoid leaking into example pages.
- **Test Hooks, Clean CSS, Namespace Hygiene & E2E Stability**:
  - Remove redundant/unused `using` directives (`IDE0005`) and keep `using` directives sorted (`System.*` first, alphabetical, matching `.editorconfig`).
  - Preserve all existing `data-testid` attributes on demo and example controls.
  - Move static inline `style="..."` rules into SCSS under `Client/Styles/` for `Client/` (scoped `.razor.css` is only for standalone `examples/`), reserving inline `style=` strictly for runtime-computed values.
  - Design mobile toolbars (`<= 600px`) to wrap cleanly (`flex-flow: row wrap`) rather than clipping off-screen so headless Linux E2E tests at true `375×812` match desktop behavior reliably.
  - Keep Blazor Server consolidated in `examples/Cropper.Blazor.Server` (multi-TFM `net6.0`–`net11.0`) and MAUI in `examples/Cropper.Blazor.MAUI` (`net11.0`), unified on `Cropper.Blazor.Demo.Shared` with zero template boilerplate (`WeatherForecast`, `Counter`, `FetchData`, `Weather`, `SurveyPrompt`, `Privacy`), `crossorigin="anonymous"` on cross-origin images, `#if NET8_0_OR_GREATER` around `<MudPopoverProvider />`, and `UseHttpsRedirection()` gated to `!env.IsDevelopment()`.
- **Async-Only JS Interop, Disposal & Render-Path Discipline**:
  - Every public library method invoking `IJSRuntime` / `IJSObjectReference` MUST be asynchronous (`ValueTask` / `ValueTask<T>` with `*Async` suffix, `CancellationToken cancellationToken = default`); never expose `public void` fire-and-forget JS interop wrappers or redundant `_ = SomeAsync(...)` discards.
  - Return `ValueTask` directly on pass-through wrappers (no redundant `async`/`await` state machines).
  - Blazor components performing JS interop on teardown MUST implement `IAsyncDisposable` only (idempotent via `Interlocked.Exchange`, calling `GC.SuppressFinalize(this)` when unsealed, no sync `IDisposable` fire-and-forget).
  - Seal non-inherited leaf/internal services, receivers, and models; enforce `IDE0044` (`readonly` fields), `IDE0036` (modifier order), `CA1816`, and `CA2012` via `.editorconfig`; override `ShouldRender() => false` on zero-markup declarative config components; and cache render-path reflection (`EnumExtensions.ToEnumString<T>`).
- **Anti-Vibecode Design & MudBlazor Token Discipline**:
  - Avoid AI-generated visual clichés: no sparkle pill balloons (`AutoAwesome`, multi-line `border-radius: 999px` badges), no pink/purple radial-gradient blob hero containers, no pastel icon square wrappers, and no gratuitous `transform: translateY(...)` card jump animations. Stick to crisp, authentic MudBlazor surfaces (`MudPaper Outlined="true"`, `MudCard Outlined="true"`).
  - **Text Colors (Light & Dark Mode)**: Never apply `Color="Color.Secondary"` to body `<MudText>` elements — `PaletteDark.Secondary` is bright cyan (`#38beff`) and `PaletteLight.Secondary` is pink (`#E73C7E`). Always use `Class="mud-text-secondary"` for muted body text and captions.
- **Responsive Layouts (Mobile / Tablet / Laptop / PC)**:
  - Every page (`Index`, `Demo`, `About`, `Releases`, `Examples`, `API`, `Migration`, `Footer`) MUST render cleanly with zero horizontal overflow across Mobile (`360–430px`), Tablet (`768px`), Laptop (`1280px`), and Desktop/4K (`1920px+`).
  - Use responsive `clamp(...)` typography with `overflow-wrap: break-word` on large page headings (`.responsive-page-title`, `.responsive-section-title`, `.mud-typography-h3/h4/h5` on `<= 600px`), disable sticky columns (`.docs-sticky-info`) below `960px`, and keep code/command strips constrained with `max-width: 100%; overflow-x: auto`.
  - **API Tables, TOC Specificity & `<cropper-canvas>` Flex Safety**: Never apply `white-space: nowrap` to `.mud-table-cell .docs-code` — use `min-width: 180px` + `overflow-wrap: break-word` on auto-layout API tables (reserving `overflow-wrap: anywhere` for fixed-layout `.docs-api-methods-table` and `<= 960px` mobile stacked cards so property names never break mid-word). Always set `width: 100%` on `<cropper-canvas>` wrapper containers inside flex parents (such as `.docs-section-content-inner`) to prevent Flexbox shrink-wrap collapse to the 200px intrinsic minimum. Override MudBlazor 9 `(0,5,0)` right-side TOC nav-link specificity explicitly so active/hover/focus items stay transparent with a clean primary left accent border instead of flat gray boxes.
  - **Zero-Copy Object URL First**: Always present 1-line `*ObjectUrlAsync` helpers (`GetCroppedCanvasObjectUrlAsync` / `GetSelectionCanvasObjectUrlByIndexAsync` / `GetCanvasObjectUrlAsync`) or `GetCroppedCanvasObjectUrlInBackgroundAsync` + `using ImageReceiver` as the #1 recommended UI preview pattern before binary streaming (`CopyToAsync` / `GetImageStreamAsync`).
  - **External Helper Script Code Tab Rule**: Whenever a docs example (`Client/Pages/**/Examples/*Example.razor`) invokes an internal JavaScript helper outside `Cropper.Blazor` (such as `Client/wwwroot/helper.js`), its parent `*Page.razor` MUST expose a second `script.js` tab via `Codes="@(new[] { new CodeFile("Cropper.razor", typeof(...Example)), new CodeFile("script.js", typeof(..._Script)) })"` backed by a `*_Script.razor` marker, `*_ScriptCode.html` embedded resource, and matching `Snippets.cs` constant.
  - **Shared & Examples Code Quality**: Enforce the same `.editorconfig` naming (`_camelCase` for `private readonly`, `PascalCase` for mutable `private` fields — including Razor `@code` blocks), 300-line `.razor.cs` split, `IAsyncDisposable` idempotency, `[GeneratedRegex]`, and zero unused `<PackageReference>` discipline across `Client/`, `Cropper.Blazor.Shared/`, and `examples/Cropper.Blazor.Demo.Shared/`.
  - Organize complex demo pages into clear visual sections (toolbar, interactive canvas, inspector/live preview sidebar, collapsible configuration/preset panels) with consistent spacing and dark/light theme compatibility.
  - **Design & Visual Verification Gate (SEO / Accessibility / UI Changes)**: Whenever modifying SEO markup, accessibility landmarks/contrast, performance loading/skeletons, or UI layouts across `Client` app pages, visually verify the live app using the local browser connectors (`chrome-devtools` MCP, `playwright` MCP, or the `browser` subagent) across Mobile (`375×812`), Tablet (`768×1024`), Laptop (`1280×800`), and Desktop (`1920×1080`) in both Light and Dark modes (zero horizontal overflow, no Light/Dark startup blink, readable contrast, intact visual hierarchy). Use `figma_figma` MCP for Figma design-to-code/token verification and `mobbin_mobbin` MCP (reading the Mobbin `best-practices` skill first and targeting one specific screen/section/flow at a time) for real-app UI pattern benchmarking or targeted redesigns.

---

## 4. Clean-Before-Push Policy (Auto-Generated Files)

Never commit auto-generated build, docs-compiler, webcompiler, webpack, or coverage artifacts (they are listed in `.gitignore` and will fail native `Stylelint` and `editorconfig-checker` if left on disk or tracked in git). Never use `super-linter/super-linter` — use native original checkers (`verify-lint.ps1` / `Cropper.Blazor.LintTests`). Before running native linters and before staging/pushing changes, always run:

```powershell
.\.specify\scripts\powershell\clean-generated.ps1
```

Auto-generated files that MUST stay out of commits:
- `Client/Models/ApiDocs.generated.cs`, `Client/Models/DataContract.Sitemap.generated.cs`, `Client/Models/Snippets.generated.cs`, `Client/NewFilesToBuild.txt`
- `Client/Pages/**/*ExampleCode.html`
- `Client/Styles/Cropper.Blazor.Client.css`, `Client/Styles/Cropper.Blazor.Client.min.css`
- `Client/wwwroot/Cropper.Blazor.Client.css`, `Client/wwwroot/Cropper.Blazor.Client.min.css`, `Client/wwwroot/sitemap.xml`
- `Client/wwwroot/*.min.js` compiled by `excubo.webcompiler` (`helper.min.js`, `service-worker.min.js`, `service-worker.published.min.js`, `sw-registrator.min.js`)
- `Cropper.Blazor/wwwroot/cropperJsInterop.min.js`, `*.js.map`, `*.d.ts`, `cropper.min.js`
- `Cropper.Blazor/coverage/`, `Cropper.Blazor/Cropper/**/*.js`, `Cropper.Blazor/Cropper/**/*.js.map`
- `bin/`, `obj/`, `node_modules/`

