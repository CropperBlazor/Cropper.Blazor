# Feature Specification: 003 — Cropper.js v2 Core Custom Elements & Typed Options

**Feature ID**: `003-cropperjs-v2-core-elements`  
**Mode**: Feature-per-Feature  
**Status**: Implemented & Verified  
**Governing Docs**: [Constitution](../../.specify/memory/constitution.md), [Architecture](../../.specify/memory/architecture.md), [Code Style](../../.specify/memory/code-style.md)

---

## 1. Summary & Goals

Wrap Cropper.js v2 (`2.1.1`) Web Components (`cropper-canvas`, `cropper-image`, `cropper-selection`, `cropper-shade`, `cropper-handle`, `cropper-grid`, `cropper-crosshair`) in modular Blazor components and strongly-typed, element-specific C# option models backed by enums instead of raw magic strings.

## 2. User Stories & Acceptance Scenarios

### US-1: Core CropperComponent Initialization (Image & Canvas)
- **As a** Blazor developer, **I want** `<CropperComponent>` to support both `<img>` and `<canvas>` (`CropperComponentType`) sources and lazily load `cropperJsInterop.min.js`.
- **Acceptance**:
  1. Rendering `<CropperComponent Src="..." Options="..." />` initializes Cropper.js v2 custom elements inside the host container on image load.
  2. `CropperComponentType.Canvas` renders `<canvas>` and supports manual initialization without triggering image `onload`/`onerror` handlers.
  3. Disposing the component invokes `destroy` and disposes JS/DotNet references cleanly.

### US-2: Declarative Custom Element Wrappers
- **As a** Blazor developer, **I want** first-class Razor wrappers (`CropperCanvas`, `CropperImage`, `CropperSelection`, `CropperGrid`, `CropperCrosshair`, `CropperShade`, `CropperHandle` and `*Element` variants) matching Cropper.js v2 DOM semantics.
- **Acceptance**:
  1. Each element wrapper inherits from `CropperElementBase` and renders the corresponding custom element tag with strongly-typed parameters.
  2. `CropperResizeHandleElement` and `CropperHandleElementTarget` expose typed resize/move handles cleanly.

### US-3: Element-Specific Typed Options & Enums
- **As a** Blazor developer, **I want** element-specific option classes (`CanvasElementOptions`, `ImageElementOptions`, `SelectionElementOptions`, `GridElementOptions`, `CrosshairElementOptions`, `ShadeElementOptions`, `HandleElementOptions`, `ResizeHandleElementOptions`) and enums (`CropperAction`, `CropperImageInitialCenterSize`, `DragMode`, `ImageSmoothingQuality`) so configuration is discoverable and type-safe.
- **Acceptance**:
  1. All enum properties serialize using `EnumMemberJsonConverter<T>` to exact Cropper.js v2 string literals.
  2. Default move handle action preserves selection flexibility (`select`, allowing selection count of zero).
  3. All public types and members pass XML documentation enforcement (`CS1591`, `CS1572`, `CS1573`).

### US-4: Image, Canvas & Data Commands
- **As a** Blazor developer, **I want** modular command methods for transform, rotate, scale, zoom, zoom limits, move, reset, clear, crop, replace, enable, disable, and data queries (`GetDataAsync`, `GetImageDataAsync`, `GetCanvasDataAsync`, `GetContainerDataAsync`, `GetCropBoxDataAsync`, and corresponding setters).
- **Acceptance**:
  1. Commands delegate cleanly across `CropperCanvasInteropCommands`, `CropperImageInteropCommands`, and `CropperDataInteropCommands`.
  2. All commands work across `net6.0`–`net10.0`.

## 3. Edge Cases
- Zero-sized image or uninitialized instance: data commands fail gracefully without crashing JS interop.
- Zero transform matrix (`[0,0,0,0,0,0]`): `rotateTo`, `scaleX`, `scaleY` handle degenerate matrices safely.
- `cropper.min.css` is not required because Cropper.js v2 custom elements encapsulate styles in Shadow DOM.

