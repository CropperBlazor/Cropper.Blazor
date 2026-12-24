# Cropper.Blazor Architecture & Design Patterns

This document explains the high-level architecture, dual composition model, non-blocking data flows, and core design patterns of **Cropper.Blazor v2** (wrapping **Cropper.js v2.3.1** Web Components across `.NET 6`–`.NET 11`).

---

## 1. High-Level Layer Architecture

```mermaid
flowchart TD
    App["Blazor App / Client Docs<br/>(WASM, Server, Web App, MVC Hybrid, MAUI)"]

    subgraph CSharp["Cropper.Blazor C# Library (Cropper.Blazor/)"]
        Core["Components/Core/<br/>CropperComponent (partial) · CropperState"]
        Declarative["Components/Declarative/<br/>CropperDeclarativeElementBase<br/>Cropper*Element (ShouldRender = false)"]
        Standalone["Components/Elements/<br/>CropperElementBase<br/>CropperCanvas, CropperImage, CropperSelection, CropperShade, CropperViewer, CropperHandle, CropperGrid, CropperCrosshair"]
        Receivers["Components/Receivers/<br/>CropperReceiverBase<br/>ImageReceiver (Channel&lt;byte[]&gt;), CroppedCanvasReceiver"]
        Services["Services/<br/>BaseJsInterop, ICropperJsInterop (7 partials), UrlImageInterop"]
        Models["Models/ · Converters/ · Constants/<br/>Options/Elements, Data, Enums<br/>CropperInteropDefaults · CropperComponentInvokableMethods · ..."]
    end

    subgraph TS["TypeScript Interop Layer (Cropper.Blazor/Cropper/)"]
        Facade["CropperFacade (cropperJsInterop.ts)<br/>window.cropper"]
        Commands["commands/ (7 modules)<br/>Canvas · Image · Selection · Data · Viewer · Element · ElementEvent"]
        TsServices["services/ (5 modules)<br/>InstanceManager · BackgroundExports · EventDispatcher · DomEventBridge · OptionsApplier"]
        Helpers["helpers/ & constants/<br/>blob-helper · cropper-url-image-helper · cropperTemplateBuilder · cropperEventHelpers · cropperResizeObserver · dotNetInteropHelpers"]
    end

    subgraph Browser["Cropper.js v2.3.1 Custom Elements (Shadow DOM)"]
        Elements["&lt;cropper-canvas&gt; · &lt;cropper-image&gt; · &lt;cropper-shade&gt;<br/>&lt;cropper-selection&gt; · &lt;cropper-grid&gt; · &lt;cropper-crosshair&gt;<br/>&lt;cropper-handle&gt; · &lt;cropper-viewer&gt;"]
    end

    App --> Core
    App --> Standalone
    Core --> Declarative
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
    subgraph A1["Approach 1: Declarative (&lt;CropperComponent&gt;)"]
        CC["&lt;CropperComponent Src Options CropperState&gt;"]
        DE["Nested &lt;CropperSelectionElement&gt;<br/>&lt;CropperGridElement&gt; · &lt;CropperCrosshairElement&gt;<br/>&lt;CropperHandleElement&gt; · &lt;CropperResizeHandleElement&gt;"]
        TB["cropperTemplateBuilder.ts<br/>Builds v2 Shadow DOM template"]
        CV1["&lt;CropperViewer CropperState SelectionIndex /&gt;"]
        CC -->|"CascadingValue"| DE
        CC --> TB
        CC -.->|"CropperState (Observer)"| CV1
    end

    subgraph A2["Approach 2: Standalone Custom Elements"]
        EC["&lt;CropperCanvas @ref&gt;"]
        EI["&lt;CropperImage @ref OnTransform&gt;"]
        ES["&lt;CropperSelection @ref id='sel-1' OnChange&gt;"]
        EV["&lt;CropperViewer Selection='#sel-1' /&gt;"]
        EB["CropperElementBase<br/>Lazy HasDelegate-gated DOM events<br/>Direct *Async commands"]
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
    participant Recv as ImageReceiver (Channel&lt;byte[]&gt;)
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

## 4. Design Patterns Used

| Pattern | Where Implemented | What It Does & Why We Use It |
| --- | --- | --- |
| **Facade** | [cropperJsInterop.ts](../Cropper.Blazor/Cropper/cropperJsInterop.ts) (`CropperFacade`), [CropperJsInterop.cs](../Cropper.Blazor/Services/CropperJsInterop.cs), [CropperComponent.razor.cs](../Cropper.Blazor/Components/Core/CropperComponent.razor.cs) | Exposes one clean entry point over modular TypeScript command/service/helper/constant slices (`cropperInteropConstants.ts`, `CropperComponentInvokableMethods.cs`, `CropperInteropDefaults.cs`) and 7 C# interop slices so callers never deal with internal plumbing, while keeping every module small and 100% unit-testable. |
| **Adapter** | [BaseJsInterop.cs](../Cropper.Blazor/Services/BaseJsInterop.cs), [UrlImageInterop.cs](../Cropper.Blazor/Services/UrlImageInterop.cs), [cropperDomEventBridge.ts](../Cropper.Blazor/Cropper/services/cropperDomEventBridge.ts), [Converters/](../Cropper.Blazor/Converters/) | Translates between Blazor (`ValueTask`, `CancellationToken`, `EventCallback<T>`, strongly typed models) and Cropper.js v2 browser Web Components / `CustomEvent`s / 2D transform matrices. |
| **Template Method** | [CropperReceiverBase.cs](../Cropper.Blazor/Components/Receivers/CropperReceiverBase.cs), [CropperElementBase.cs](../Cropper.Blazor/Components/Elements/CropperElementBase.cs), [CropperDeclarativeElementBase.cs](../Cropper.Blazor/Components/Declarative/CropperDeclarativeElementBase.cs), [BaseJsInterop.cs](../Cropper.Blazor/Services/BaseJsInterop.cs) | Centralizes shared lifecycle, idempotent disposal (`Interlocked.Exchange`), cancellation registration, module loading, and disconnect-safe teardown (`JSDisconnectedException` / `TaskCanceledException`) in abstract base classes. |
| **Producer–Consumer (Async Receiver)** | [ImageReceiver.cs](../Cropper.Blazor/Components/Receivers/ImageReceiver.cs), [CroppedCanvasReceiver.cs](../Cropper.Blazor/Components/Receivers/CroppedCanvasReceiver.cs), [cropperBackgroundExports.ts](../Cropper.Blazor/Cropper/services/cropperBackgroundExports.ts) | Decouples browser canvas/blob generation from C# consumption via a bounded `Channel<byte[]>` / `TaskCompletionSource`, preventing UI freezes, LOH spikes, and SignalR 32 KB disconnects. |
| **Composite & Builder** | [Components/Declarative/](../Cropper.Blazor/Components/Declarative/), [Components/Elements/](../Cropper.Blazor/Components/Elements/), [cropperTemplateBuilder.ts](../Cropper.Blazor/Cropper/helpers/cropperTemplateBuilder.ts) | Composes nested Cropper.js v2 elements (including multiple `<CropperSelectionElement>` regions with grids/crosshairs/handles) either declaratively into a template or directly as standalone custom elements. |
| **Registry & Observer** | [cropperInstanceManager.ts](../Cropper.Blazor/Cropper/services/cropperInstanceManager.ts), [cropperResizeObserver.ts](../Cropper.Blazor/Cropper/helpers/cropperResizeObserver.ts), [cropperViewerInteropCommands.ts](../Cropper.Blazor/Cropper/commands/cropperViewerInteropCommands.ts), [CropperState.cs](../Cropper.Blazor/Components/Core/CropperState.cs), [CropperViewer.razor.cs](../Cropper.Blazor/Components/Elements/CropperViewer.razor.cs) | Isolates multiple croppers via `Map<CropperId, ...>` and `WeakMap<Element, ...>` (with per-instance timer cleanup), attaches leak-free `ResizeObserver`s to `<cropper-canvas>` (`Options.Responsive` and standalone `<CropperCanvas Responsive>`, default `true` — telescoping invertible resize scaling with ViewMode/aspect-ratio clamping and `requestAnimationFrame` coalescing; opt out with `Responsive = false`) and `<cropper-viewer>` (deterministically disconnected via `DestroyAsync()` / `UnobserveViewerResizeAsync` / `CanvasElementUnobserveResizeAsync` in `DisposeAsync()`), and synchronizes `<CropperViewer>` live previews when cropper state changes. |
| **Interface Segregation (`partial interface` / Command Modules)** | `Services/ICropperJsInterop*.cs` (7 partials), `Cropper/commands/*.ts` (7 modules) | Splits a rich API into domain-focused slices (Canvas, Image, Selection, Shade, Viewer, Data, Element Events) without forcing consumers to inject multiple DI services. |

---

## 5. Related Documentation

- [Async Canvas Receivers & Smart Chunking](async-canvas-receivers.md)
- [v1 → v2 Migration Guide](migration-v1-to-v2.md)
- [MCP Setup Guide](mcp-setup.md)
