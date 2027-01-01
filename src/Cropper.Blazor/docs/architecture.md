# Cropper.Blazor Architecture & Design Patterns

This document explains the high-level architecture, dual composition model, non-blocking data flows, runtime performance/lifecycle guardrails (active-event gating, `requestAnimationFrame` coalescing, cancellation, and deterministic teardown), and core design patterns of **Cropper.Blazor v2** (wrapping **Cropper.js v2.3.1** Web Components across `.NET 6`–`.NET 11`).

---

## 1. High-Level Layer Architecture

```mermaid
flowchart TD
    App["Blazor App / Client Docs (WASM, Server, Web App, MVC Hybrid, MAUI, WPF)"]

    subgraph CSharp["Cropper.Blazor C# Library (Cropper.Blazor/)"]
        Core["Components/Core: CropperComponent (partial: Commands, Canvas, Image, Selection, Data, Exports.{Canvas,ObjectUrl,Bytes}, Queries, Events) · CropperState"]
        Standalone["Components/Elements: CropperElementBase · CropperCanvas, CropperImage, CropperSelection, CropperShade, CropperViewer, CropperHandle, CropperGrid, CropperCrosshair"]
        Receivers["Components/Receivers: CropperReceiverBase · ImageReceiver (bounded Channel, Task<bool>) · CroppedCanvasReceiver"]
        Services["Services: BaseJsInterop · ICropperJsInterop (9 partials) · UrlImageInterop"]
        Models["Models · Converters · Constants: Options (partial: Core, ElementOptions, ElementShortcuts, Presets; 9 Element Options; SelectionLimits; CropperShapePresets; CropperActiveEvents) · Data · Enums · CropperConstants · CropperInteropDefaults · CropperValidation"]
    end

    subgraph TS["TypeScript Interop Layer (Cropper.Blazor/Cropper/)"]
        Facade["CropperFacade (cropperJsInterop.ts) · window.cropper"]
        Commands["commands/ (7 modules): Canvas · Image · Selection · Data · Viewer · Element · ElementEvent"]
        TsServices["services/ (6 modules): InstanceManager · BackgroundExports · EventDispatcher · DomEventBridge · OptionsApplier · SelectionLimitsManager"]
        Helpers["helpers/ (13 modules) & constants/ (5 modules): blob-helper · cropper-url-image-helper · cropperTemplateBuilder · cropperOptionResolvers · cropperEventHelpers · cropperCanvasExportHelpers · cropperMathHelpers · cropperCanvasEventGuards · cropperResizeObserver · cropperZoomBounds · cropperSelectionLimits · cropperSelectionLimitMath · dotNetInteropHelpers · cropper{Dom,Event,Math,Protocol}Constants · index (CROPPER_CONSTANTS + upstream cropperjs constants)"]
    end

    subgraph Browser["Cropper.js v2.3.1 Custom Elements (Shadow DOM)"]
        Elements["cropper-canvas · cropper-image · cropper-shade · cropper-selection · cropper-grid · cropper-crosshair · cropper-handle · cropper-viewer"]
    end

    App --> Core
    App --> Standalone
    Core --> Services
    Standalone --> Services
    Core --> Receivers
    Services -->|"IJSObjectReference / DotNetObjectReference"| Facade
    Facade --> Commands
    Facade --> TsServices
    Commands --> Helpers
    TsServices --> Helpers
    Commands --> Elements
    TsServices --> Elements
```

---

## 2. Dual Composition Model

Cropper.Blazor supports **two full-parity ways** to compose Cropper.js v2 custom elements:

```mermaid
flowchart LR
    subgraph A1["Approach 1: Managed CropperComponent + Typed Options"]
        CC["CropperComponent (Src, Options, CropperState)"]
        OP["Typed Options (Options.*Options, SelectionsOptions, SelectionLimits, Template)"]
        TB["cropperTemplateBuilder.ts (Builds v2 Shadow DOM template)"]
        CV1["CropperViewer (CropperState, SelectionIndex)"]
        CC --> OP
        OP --> TB
        CC -.->|"CropperState (Observer)"| CV1
    end

    subgraph A2["Approach 2: Standalone Custom Elements"]
        EC["CropperCanvas (@ref, Responsive)"]
        EI["CropperImage (@ref, OnTransform)"]
        ES["CropperSelection (@ref, id='sel-1', OnChange)"]
        EV["CropperViewer (Selection='#sel-1')"]
        EB["CropperElementBase (Lazy HasDelegate-gated DOM events + direct *Async commands)"]
        EC --> EI
        EC --> ES
        ES -.->|"CSS Selector"| EV
        ES --> EB
        EI --> EB
    end
```

---

## 3. Non-Blocking Export & Blazor Server Smart-Chunking Flow

Cropper.Blazor never calls synchronous `canvas.toDataURL(...)`. Every export runs asynchronously in the browser and delivers either a **zero-copy `blob:` Object URL** (1 RTT, 0 image bytes over interop) or **smart-chunked binary bytes** (`<= 30 KB` per chunk on Blazor Server by default):

```mermaid
sequenceDiagram
    participant Blazor as Blazor Component (C#)
    participant Recv as ImageReceiver (bounded Channel)
    participant JS as CropperBackgroundExports (TS)
    participant DOM as Cropper.js Canvas / Blob API

    alt Zero-Copy Object URL (Recommended for UI Previews)
        Blazor->>JS: sendCroppedCanvasObjectUrlInBackground(id, options, receiver)
        JS->>DOM: selection.$toCanvas() -> canvas.toBlob() -> URL.createObjectURL()
        JS->>Recv: CompleteImageTransferWithChunk(utf8Bytes) [1 RTT]
        Recv-->>Blazor: GetObjectUrlAsync() -> "blob:..."
    else Binary Streaming (Server Upload / Processing)
        Blazor->>JS: sendImageInChunks(id, options, receiver, maxChunkSize)
        JS->>DOM: selection.$toCanvas() -> canvas.toBlob() -> blob.stream()
        loop For each smart-sized chunk (30 KB default on Blazor Server)
            JS->>Recv: ReceiveImageChunk(chunk)
            Recv-->>JS: true (continue) / false (canceled -> reader.cancel())
        end
        JS->>Recv: CompleteImageTransfer()
        Recv-->>Blazor: CopyToAsync(destStream) / GetImageStreamAsync()
    end
```

---

## 4. Active-Event Subscription Gating (`CropperActiveEvents` & `CROPPER_ACTIVE_EVENT_KEYS`)

### How It Works

1. **Non-mutating options snapshot (`CropperComponent.GetEffectiveOptions`)**:
   - Before calling `InitCropperAsync`, `CropperComponent` clones the caller-supplied `Options` via `baseOptions.Clone()` (zero mutation of user `[Parameter]` objects) and populates `[JsonIgnore] internal CropperActiveEvents? ActiveEvents` based on which of the 6 Blazor event delegates are non-null:
     - `Ready` (`OnReadyEvent is not null`) → `CROPPER_ACTIVE_EVENT_KEYS.READY` (`"ready"`)
     - `CropStart` (`OnCropStartEvent is not null`) → `CROPPER_ACTIVE_EVENT_KEYS.CROP_START` (`"cropStart"`)
     - `CropMove` (`OnCropMoveEvent is not null`) → `CROPPER_ACTIVE_EVENT_KEYS.CROP_MOVE` (`"cropMove"`)
     - `CropEnd` (`OnCropEndEvent is not null`) → `CROPPER_ACTIVE_EVENT_KEYS.CROP_END` (`"cropEnd"`)
     - `Crop` (`OnCropEvent is not null`) → `CROPPER_ACTIVE_EVENT_KEYS.CROP` (`"crop"`)
     - `Zoom` (`OnZoomEvent is not null`) → `CROPPER_ACTIVE_EVENT_KEYS.ZOOM` (`"zoom"`)
2. **Optional 5th `initCropper` argument (`.NET 6` / `.NET 7` `System.Text.Json` compatibility)**:
   - `CropperJsInterop.InitCropperAsync` passes `options.ActiveEvents` as an optional 5th argument to `initCropper(id, image, optionsImage, imageObject?, activeEvents?)`, where `CropperInstanceManager` attaches it to `optionsImage.activeEvents`.
   - **Why `[JsonIgnore]` + 5th argument instead of `[JsonInclude]`?** On `.NET 6` and `.NET 7`, `System.Text.Json` inside `JSRuntime` throws `InvalidOperationException` when encountering `[JsonInclude]` on an `internal` property. Keeping `ActiveEvents` `[JsonIgnore]` on `Options` and passing it as a dedicated 5th argument works identically across `.NET 6`–`.NET 11` and keeps `initCropper` 100% backward-compatible when callers omit the 5th argument.
3. **DOM behavior vs. `.NET` callback separation (`CropperDomEventBridge.isEventActive`)**:
   - `CropperDomEventBridge.registerEvents` **always** attaches all DOM behavior listeners (zoom limits, `zoomOnWheel` / `zoomOnTouch`, `selectionMaximumCount`, canvas `select` handle preservation, multi-selection visibility, and single-selection replacement) so browser UX never changes.
   - Before invoking `CropperEventDispatcher` (`onReady`, `onCropStart`, `onCropMove`, `onCropEnd`, `onCrop` / `dispatchCropNow`, `onZoom`), `isEventActive(id, key)` checks `activeEvents?.[eventName] !== false`. Unsubscribed events short-circuit in JavaScript with zero interop calls; omitting `activeEvents` defaults every key to active (`true`).

```mermaid
flowchart LR
    Comp["CropperComponent.GetEffectiveOptions()"] -->|"baseOptions.Clone() + non-null delegates"| AE["Options.ActiveEvents (JsonIgnore internal)"]
    AE -->|"Optional 5th arg to initCropper(...)"| IM["CropperInstanceManager (attaches optionsImage.activeEvents)"]
    IM --> Bridge["CropperDomEventBridge"]
    Bridge -->|"Always active"| DomRules["DOM Behavior Listeners (zoom limits, RestrictSelectionToImage, selection caps, handle preservation)"]
    Bridge -->|"isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.*)"| Gate{"Subscribed in .NET?"}
    Gate -->|"true (or activeEvents omitted)"| Disp["CropperEventDispatcher -> DotNet invokeMethodAsync"]
    Gate -->|"false"| Skip["Skip JS-to-.NET bridge (0 interop calls)"]
```

### Why It Is Needed

- During pointer drags and resizes, browsers fire `actionmove`, `action`, and `change` at **60–240 Hz**. Without gating, a `<CropperComponent>` that does not listen to `OnCropMoveEvent` or `OnCropEvent` (`CropperIsCropped`) would still serialize payloads and send up to **120+ wasted JS→.NET round-trips/sec** over Blazor Server SignalR or WASM interop.
- Gating keeps idle callbacks at **zero interop cost** while guaranteeing 100% identical DOM behavior and full backward compatibility for direct JS callers.

---

## 5. `requestAnimationFrame` Coalescing, Deduplication & Throttling

### How It Works

Cropper.Blazor uses `requestAnimationFrame` (rAF) in **three** high-frequency runtime paths so continuous browser events collapse cleanly into display-refresh updates:

1. **Managed `<CropperComponent>` drag/crop throttling (`CropperEventDispatcher.dispatchThrottled`)**:
   - Applies leading-edge + trailing-edge rAF coalescing per `CropperId` for `onCropMove` (`moveDispatchState`) and `onCrop` (`cropDispatchState`).
   - The first event in a frame dispatches immediately; subsequent events before the next animation frame overwrite `pendingArgs` (latest-wins); when the frame fires, if `deps.hasInstance(id)` is still true, the latest pending payload dispatches once.
   - `onCrop` (`CropperIsCropped`) also tracks a `lastSignature` (`x|y|width|height|rotate|scaleX|scaleY`) inside `dispatchCropNow` to drop identical consecutive payloads even across overlapping `action` and `change` DOM events.
2. **Standalone element event coalescing (`CropperElementEventCommands`)**:
   - `COALESCED_ELEMENT_EVENTS` coalesces high-frequency `actionmove`, `action`, `change`, and `transform` events per `(element, eventType)` subscription: each event updates `subscription.pendingPayload` and schedules a single rAF flush delivering the latest serialized payload.
   - Lifecycle boundary events (`actionstart`, `actionend`) bypass coalescing and dispatch immediately so start/end ordering is always deterministic.
3. **Responsive canvas resize coalescing (`observeCanvasElementResize` in `cropperResizeObserver.ts`)**:
   - Shared by both `<CropperComponent>` (`Options.Responsive`, default `true`) and standalone `<CropperCanvas Responsive="true">`.
   - Every `ResizeObserver` notification cancels any queued frame (`cancelAnimationFrame(rafId)`) and schedules a fresh `requestAnimationFrame(handleResize)`, skips sub-pixel jitter below `RESIZE_EPSILON_PX` (`0.5px`), and rescales image + selections via `rescaleCropperElementsToCanvas` using telescoping invertible ratios.

```mermaid
flowchart TD
    subgraph P1["1. Managed CropperComponent (CropperEventDispatcher)"]
        E1["actionmove / action / change (60-240 Hz)"] --> DT["dispatchThrottled (moveDispatchState / cropDispatchState)"]
        DT -->|"Leading edge + trailing rAF (hasInstance check)"| Dedup["onCrop: signature dedup (x|y|w|h|rot|sx|sy)"]
        Dedup --> DN1["safeInvokeDotNetAsync -> CropperIsMoved / CropperIsCropped"]
    end

    subgraph P2["2. Standalone Elements (CropperElementEventCommands)"]
        E2A["actionstart / actionend"] -->|"Immediate (preserves boundaries)"| DN2["safeInvokeDotNetAsync -> Handle*Async"]
        E2B["actionmove / action / change / transform"] -->|"Latest payload per (element, eventType) via rAF"| DN2
    end

    subgraph P3["3. Responsive Resize (cropperResizeObserver.ts)"]
        E3["ResizeObserver callback"] -->|"cancelAnimationFrame + requestAnimationFrame"| Eps["Filter delta below 0.5px (RESIZE_EPSILON_PX)"]
        Eps --> Rescale["rescaleCropperElementsToCanvas (image + selections)"]
    end
```

### Why It Is Needed

- High-refresh displays (120–240 Hz), trackpads, and continuous CSS container resizes can emit multiple events within a single 16.6 ms paint frame.
- Coalescing to rAF prevents **Blazor `StateHasChanged()` render storms**, eliminates **SignalR queue congestion** on Blazor Server, avoids duplicate `OnCropEvent` notifications from paired `action`/`change` events, and guarantees the latest geometry is always delivered smoothly at the browser's display refresh rate.

---

## 6. Cancellation & Race-Condition Safety

### How It Works

1. **`cancelAnimationFrame` on unsubscribe, re-subscribe, and teardown**:
   - `CropperDomEventBridge.unregisterEvents(id)` calls `eventDispatcher.cancelPendingDispatches(id)`, canceling any queued rAF IDs in both `cropDispatchState` and `moveDispatchState` and deleting their map entries.
   - `CropperElementEventCommands` calls `cancelPendingFrame(subscription)` on `unsubscribeEvent(element, eventType?)` **and** before replacing an existing listener on re-subscribe.
   - `observeCanvasElementResize` returns a cleanup closure that calls `observer.disconnect()` and `cancelAnimationFrame(rafId)`.
2. **End-to-end streaming cancellation (`CancellationToken` + bounded `Channel` + `reader.cancel()`)**:
   - `ImageReceiver` buffers chunks in a bounded `SingleReader` `Channel<byte[]>` (`capacity: 32`, `BoundedChannelFullMode.Wait`) and links caller `CancellationToken`s via `CropperReceiverBase`.
   - When canceled or disposed, `ReceiveImageChunk` returns `false` to JavaScript; `blob-helper.ts` (`readBlobInChunks` / `sendUint8ArrayChunks`) immediately invokes `await reader.cancel()` on the browser `ReadableStreamDefaultReader` and aborts further reads.
   - `CroppedCanvasReceiver` uses atomic `TrySetResult` winner semantics so any late-arriving `IJSObjectReference` after cancellation or disposal is disposed immediately.
3. **Post-`await` disposal & feature-toggle rollback in Blazor components**:
   - **`CropperCanvas.OnAfterRenderAsync`**: after awaiting `CanvasElementObserveResizeAsync`, re-checks `if (observed && (IsDisposed || !Responsive))` and immediately invokes `CanvasElementUnobserveResizeAsync`.
   - **`CropperElementBase.SyncEventSubscriptionsAsync`**: after awaiting `SubscribeElementEventAsync`, re-checks `if (IsDisposed)` and immediately invokes `UnsubscribeElementEventsAsync`.
   - **`CropperViewer`**: after awaiting `SyncStandaloneViewerAsync` or `InitializeViewerAsync`, calls `TryUnobserveIfDisposedAsync(cropperJsInterop)`. In `CropperViewer.DisposeAsync()`, `await base.DisposeAsync()` runs **first** (atomically flipping `DisposedState` via `Interlocked.Exchange`) *before* awaiting `UnobserveViewerResizeAsync` so any concurrent continuation sees `IsDisposed == true`.
4. **`[JSInvokable]` `IsDisposed` guards & `safeInvokeDotNetAsync`**:
   - Every C# `[JSInvokable]` handler checks `IsDisposed` (`Volatile.Read(ref DisposedState)`) before invoking user delegates.
   - On the JS side, `safeInvokeDotNetAsync` catches rejected promises from `invokeMethodAsync` so mid-event Blazor disposal never triggers unhandled promise rejections.

### Why It Is Needed

- In Blazor, component disposal or parameter toggles (`Responsive = false`) can interleave across `await` boundaries while JS interop calls or browser animation frames are still in flight.
- Explicit cancellation and post-`await` rollback guarantee **zero callbacks against disposed `DotNetObjectReference` instances**, **zero orphaned `ResizeObserver`s**, and **bounded memory** when aborting large multi-megabyte exports.

---

## 7. Delete, Unsubscribe & Deterministic Teardown Lifecycle

### How It Works

Every managed instance, standalone element wrapper, viewer, and `blob:` Object URL follows a deterministic, idempotent cleanup path:

```mermaid
flowchart TD
    subgraph CS["C# Component Teardown (IAsyncDisposable)"]
        D1["DisposeAsync()"] --> CAS["Interlocked.Exchange(DisposedState, Active) (idempotent one-shot)"]
        CAS --> State["CropperState.ClearCropperComponent(this)"]
        CAS --> Safe["SafeJsInterop.TryIgnoreDisconnectAsync (swallows JSDisconnectedException / TaskCanceledException)"]
        Safe --> Ref["DotNetObjectReference.Dispose()"]
    end

    subgraph JSManaged["JS Managed Teardown: CropperInstanceManager.destroy(id)"]
        Safe -->|"destroy(id)"| R1["1. resizeCleanups.get(id)() -> ResizeObserver.disconnect() + cancelAnimationFrame -> delete"]
        R1 --> R2["2. unregisterEvents(id) -> removeEventListener(type, listener, capture) + cancelPendingDispatches(id) -> delete eventHandlers"]
        R2 --> R3["3. instance?.destroy() -> delete instances"]
        R3 --> R4["4. delete instanceOptions, zoomLimits, zoomEventRatios, selectionLimits, selectionIndexLimits (all 8 Maps cleared even if instance absent)"]
    end

    subgraph JSStandalone["JS Standalone & Viewer WeakMap Teardown + Blob Revocation"]
        Safe -->|"unsubscribeElementEvent"| W1["elementListeners WeakMap: cancelPendingFrame + removeEventListener + delete"]
        Safe -->|"canvasElementUnobserveResize"| W2["canvasResizeCleanups WeakMap: disconnect ResizeObserver + cancelAnimationFrame + delete"]
        Safe -->|"unobserveViewerResize"| W3["viewers & viewerResizeObservers WeakMaps: disconnect ResizeObserver + delete"]
        AppRevoke["UrlImageInterop.RevokeObjectUrlAsync / RevokeObjectUrlFromElementAsync"] --> Blob["isBlobUrl guard + deferred scheduleMacrotask -> URL.revokeObjectURL"]
    end
```

- **All 8 `CropperRuntimeState` `Map`s cleaned deterministically**: `CropperInstanceManager.destroy(id)` always clears `resizeCleanups`, `eventHandlers`, `instances`, `instanceOptions`, `zoomLimits`, `zoomEventRatios`, `selectionLimits`, and `selectionIndexLimits` — even when `instances.get(id)` is undefined. `initCropper` wraps initialization in `try / catch` and calls `this.destroy(id)` on error so failed mounts never leave partial state behind.
- **Exact `capture` flag matching**: `CropperDomEventBridge` records `{ element, type, listener, capture }` for both capture-phase (`addCapture`) and bubble-phase (`add`) listeners so `removeEventListener(type, listener, capture)` detaches every single handler.
- **`WeakMap`-tracked standalone & viewer resources**: `CropperElementEventCommands.elementListeners`, `CropperElementInteropCommands.canvasResizeCleanups`, `CropperViewerInteropCommands.viewers`, and `CropperViewerInteropCommands.viewerResizeObservers` are all cleaned explicitly on `DisposeAsync()` and self-clean if their host element disconnects (`!element.isConnected`).
- **`blob:` Object URL lifecycle**: `UrlImageInterop.RevokeObjectUrlAsync(url)` and `RevokeObjectUrlFromElementAsync(element)` validate the `blob:` scheme (`isBlobUrl`, zero-interop no-op for null or non-blob URLs) and release browser memory off the render path via `scheduleMacrotask`.

### Why It Is Needed

- Single-page Blazor applications mount and unmount croppers repeatedly across navigation transitions. Any leaked DOM listener, `ResizeObserver`, `Map` entry, or `blob:` URL accumulates native browser memory and can fire stale callbacks on newly mounted views.
- Deterministic teardown is continuously verified in Selenium E2E tests via `BasePageObject.AssertNoLeakedInteropResources()` (asserting zero leaked instances, event handlers, observers, and options after navigation/disposal) and guarantees zero unhandled circuit-disconnect crashes on Blazor Server.

---

## 8. Design Patterns Used

| Pattern | Where Implemented | What It Does & Why We Use It |
| --- | --- | --- |
| **Facade** | [cropperJsInterop.ts](../Cropper.Blazor/Cropper/cropperJsInterop.ts) (`CropperFacade`), [CropperJsInterop.cs](../Cropper.Blazor/Services/CropperJsInterop.cs), [CropperComponent.razor.cs](../Cropper.Blazor/Components/Core/CropperComponent.razor.cs) | Exposes one clean entry point over 31 modular TypeScript command/service/helper/constant files (`constants/cropper*Constants.ts`, `CropperComponentInvokableMethods.cs`, `CropperInteropDefaults.cs`) and 9 C# interop slices so callers never deal with internal plumbing, while keeping every module small and 100% unit-testable. |
| **Adapter** | [BaseJsInterop.cs](../Cropper.Blazor/Services/BaseJsInterop.cs), [UrlImageInterop.cs](../Cropper.Blazor/Services/UrlImageInterop.cs), [cropperDomEventBridge.ts](../Cropper.Blazor/Cropper/services/cropperDomEventBridge.ts), [Converters/](../Cropper.Blazor/Converters/) | Translates between Blazor (`ValueTask`, `CancellationToken`, `EventCallback<T>`, strongly typed models) and Cropper.js v2 browser Web Components / `CustomEvent`s / 2D transform matrices. |
| **Template Method** | [CropperReceiverBase.cs](../Cropper.Blazor/Components/Receivers/CropperReceiverBase.cs), [CropperElementBase.cs](../Cropper.Blazor/Components/Elements/CropperElementBase.cs), [BaseJsInterop.cs](../Cropper.Blazor/Services/BaseJsInterop.cs) | Centralizes shared lifecycle, idempotent disposal (`Interlocked.Exchange`), cancellation registration, module loading, and disconnect-safe teardown (`JSDisconnectedException` / `TaskCanceledException`) in abstract base classes. |
| **Producer–Consumer (Async Receiver)** | [ImageReceiver.cs](../Cropper.Blazor/Components/Receivers/ImageReceiver.cs), [CroppedCanvasReceiver.cs](../Cropper.Blazor/Components/Receivers/CroppedCanvasReceiver.cs), [cropperBackgroundExports.ts](../Cropper.Blazor/Cropper/services/cropperBackgroundExports.ts) | Decouples browser canvas/blob generation from C# consumption via a bounded `Channel<byte[]>` / `TaskCompletionSource`, preventing UI freezes, LOH spikes, and SignalR 32 KB disconnects. |
| **Composite & Builder** | [Models/Options/](../Cropper.Blazor/Models/Options/), [Components/Elements/](../Cropper.Blazor/Components/Elements/), [cropperTemplateBuilder.ts](../Cropper.Blazor/Cropper/helpers/cropperTemplateBuilder.ts) | Composes nested Cropper.js v2 elements (including multiple `SelectionsOptions` regions with grids/crosshairs/handles) either via strongly-typed `Options` into a generated template or directly as standalone custom elements. |
| **Registry & Observer** | [cropperInstanceManager.ts](../Cropper.Blazor/Cropper/services/cropperInstanceManager.ts), [cropperResizeObserver.ts](../Cropper.Blazor/Cropper/helpers/cropperResizeObserver.ts), [cropperViewerInteropCommands.ts](../Cropper.Blazor/Cropper/commands/cropperViewerInteropCommands.ts), [CropperState.cs](../Cropper.Blazor/Components/Core/CropperState.cs), [CropperViewer.razor.cs](../Cropper.Blazor/Components/Elements/CropperViewer.razor.cs) | Isolates multiple croppers via `Map<CropperId, ...>` and `WeakMap<Element, ...>`, attaches leak-free `ResizeObserver`s to `<cropper-canvas>` (`Options.Responsive` and standalone `<CropperCanvas Responsive>`, default `true` — telescoping invertible resize scaling with `RestrictSelectionToImage` guard suspension/re-enforcement, aspect-ratio clamping, and `requestAnimationFrame` coalescing; opt out with `Responsive = false`) and `<cropper-viewer>` (deterministically disconnected via `DestroyAsync()` / `UnobserveViewerResizeAsync` / `CanvasElementUnobserveResizeAsync` in `DisposeAsync()`), and synchronizes `<CropperViewer>` live previews when cropper state changes. |
| **Interface Segregation (`partial interface` / Command Modules)** | `Services/ICropperJsInterop*.cs` (9 partials), `Cropper/commands/*.ts` (7 modules) | Splits a rich API into domain-focused slices (Canvas, Image, Selection, Shade, Viewer, Data, Element Events) without forcing consumers to inject multiple DI services. |

---

## 9. Related Documentation

- [Async Canvas Receivers & Smart Chunking](async-canvas-receivers.md)
- [v1 → v2 Migration Guide](migration-v1-to-v2.md)
- [MCP Setup Guide](mcp-setup.md)
