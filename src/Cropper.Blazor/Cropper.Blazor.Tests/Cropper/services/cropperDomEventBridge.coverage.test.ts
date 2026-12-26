import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import type Cropper from "cropperjs";
import type { CropperCanvas, CropperImage, CropperSelection } from "cropperjs";
import { patchCanvas, patchImage, patchSelection } from "../../test-utils/mockCropperJs";
import { createMockCropperComponentReceiver } from "../../test-utils/mockDotNet";
import type {
  CropperEventHandlerRegistration,
  CropperId,
  LegacyCropperInstanceOptions,
} from "../../../Cropper.Blazor/Cropper/cropperJsInterop.types";

vi.mock("cropperjs", () => ({
  ACTION_MOVE: "move",
  ACTION_NONE: "none",
  ACTION_SCALE: "scale",
  ACTION_SELECT: "select",
  ACTION_TRANSFORM: "transform",
}));

import {
  CropperDomEventBridge,
  ensureMouseEventTarget,
  getSyntheticMouseEvent,
} from "../../../Cropper.Blazor/Cropper/services/cropperDomEventBridge";

describe("CropperDomEventBridge coverage", () => {
  beforeEach(() => {
    document.body.innerHTML = "";
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  function createBridgeHarness(overrides?: {
    imageZoomRatio?: number;
    clampZoomRatio?: (id: CropperId, ratio: number) => number;
    instanceOptions?: LegacyCropperInstanceOptions;
    isCurrent?: boolean;
    tryGetPartsReturnsUndefined?: boolean;
  }) {
    const canvas = patchCanvas(document.createElement("cropper-canvas"));
    const image = patchImage(document.createElement("cropper-image"));
    const selection = patchSelection(document.createElement("cropper-selection"));
    const plainHandle = document.createElement("cropper-handle");
    plainHandle.setAttribute("plain", "");
    plainHandle.setAttribute("action", "select");
    canvas.appendChild(plainHandle);
    canvas.appendChild(image);
    canvas.appendChild(selection);
    document.body.appendChild(canvas);

    const instance = {
      getCropperCanvas: () => canvas,
      getCropperImage: () => image,
      getCropperSelection: () => selection,
      getCropperSelections: () =>
        Array.from(
          canvas.querySelectorAll("cropper-selection"),
        ) as unknown as NodeListOf<CropperSelection>,
    } as unknown as Cropper;

    const eventHandlers = new Map<CropperId, CropperEventHandlerRegistration[]>();
    const eventDispatcher = {
      onReady: vi.fn(),
      onCropStart: vi.fn(),
      onCropMove: vi.fn(),
      onCropEnd: vi.fn(),
      onCrop: vi.fn(),
      onZoom: vi.fn(),
      dispatchCropNow: vi.fn(),
      cancelPendingDispatches: vi.fn(),
    };

    const parts = {
      instance,
      canvas: canvas as unknown as CropperCanvas,
      image: image as unknown as CropperImage,
      selection: selection as unknown as CropperSelection,
    };

    const ensureVisibleSelection = vi.fn();
    const state = {
      isCurrent: overrides?.isCurrent ?? true,
      tryGetPartsReturnsUndefined: overrides?.tryGetPartsReturnsUndefined ?? false,
      imageZoomRatio: overrides?.imageZoomRatio ?? 1,
      instanceOptions: overrides?.instanceOptions,
    };

    const bridge = new CropperDomEventBridge({
      eventHandlers,
      isCurrentInstance: () => state.isCurrent,
      getCropperParts: () => parts,
      tryGetCropperParts: () => (state.tryGetPartsReturnsUndefined ? undefined : parts),
      getInstanceOptions: () => state.instanceOptions,
      getLimitedSelection: (_id, sel) => ({
        x: sel.x ?? sel.left ?? 0,
        y: sel.y ?? sel.top ?? 0,
        width: sel.width ?? 0,
        height: sel.height ?? 0,
      }),
      ensureVisibleSelection,
      getImageZoomRatio: () => state.imageZoomRatio,
      clampZoomRatio: overrides?.clampZoomRatio ?? ((_id, ratio) => ratio),
      eventDispatcher,
    });

    return {
      bridge,
      canvas,
      image,
      selection,
      eventHandlers,
      eventDispatcher,
      ensureVisibleSelection,
      state,
    };
  }

  it("ensures mouse event target on synthetic and pre-targeted events", () => {
    const target = document.createElement("div");
    const synthetic = getSyntheticMouseEvent("pointermove", target, { bubbles: true });
    expect(synthetic.target).toBe(target);

    expect(ensureMouseEventTarget(synthetic, document.body)).toBe(synthetic);
    expect(synthetic.target).toBe(target);
  });

  it("handles zero imageRatio and clamped native zoom in preventLimitedNativeZoom", () => {
    const { bridge, canvas, image, eventDispatcher, state } = createBridgeHarness({
      imageZoomRatio: 0,
      clampZoomRatio: (_id, ratio) => Math.min(ratio, 1.5),
    });
    const dotNet = createMockCropperComponentReceiver();

    // Unregistering an unknown id is a safe no-op
    bridge.unregisterEvents("unknown-id");
    expect(eventDispatcher.cancelPendingDispatches).toHaveBeenCalledWith("unknown-id");

    bridge.registerEvents("id", dotNet, "corr-id");

    // imageRatio === 0 -> early return
    const zeroRatioEvent = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "scale", scale: 0.5 },
    });
    canvas.dispatchEvent(zeroRatioEvent);
    expect(zeroRatioEvent.defaultPrevented).toBe(false);
    expect(image.$zoom).not.toHaveBeenCalled();

    // Out-of-range zoom -> clamped, prevented, $zoom called with cursor pivot, and onZoom dispatched
    state.imageZoomRatio = 1;
    const clampedEvent = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "scale", scale: 1.5 },
    });
    canvas.dispatchEvent(clampedEvent);
    expect(clampedEvent.defaultPrevented).toBe(true);
    expect(image.$zoom).toHaveBeenCalledWith(0.5, expect.any(Number), expect.any(Number));
    expect(eventDispatcher.onZoom).toHaveBeenCalledWith(dotNet, clampedEvent, "id", "corr-id");

    // Out-of-range zoom with zoomAroundCenter = true calls $zoom without pivot coordinates
    image.$zoom.mockClear();
    (image as unknown as { zoomAroundCenter: boolean }).zoomAroundCenter = true;
    const centerZoomEvent = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "scale", scale: 1.5 },
    });
    canvas.dispatchEvent(centerZoomEvent);
    expect(image.$zoom).toHaveBeenCalledWith(0.5);
    (image as unknown as { zoomAroundCenter: boolean }).zoomAroundCenter = false;

    // Scale action without explicit ratio or scale falls back to imageRatio
    const fallbackScaleEvent = new CustomEvent<{ action: string; ratio?: number }>("action", {
      cancelable: true,
      detail: { action: "scale" },
    });
    canvas.dispatchEvent(fallbackScaleEvent);
    expect(fallbackScaleEvent.detail.ratio).toBe(1);

    // Zoom-out clamped below minRatio uses toCropperZoomScale / fromCropperZoomScale
    // and reports actual resulting image zoom ratio after zoomImageAtEventPivot
    image.$zoom.mockClear();
    state.imageZoomRatio = 1;
    const zoomOutHarness = createBridgeHarness({
      imageZoomRatio: 1,
      clampZoomRatio: (_id, ratio) => Math.max(ratio, 0.5),
    });
    zoomOutHarness.image.$zoom.mockImplementation((scale: number) => {
      const factor = scale < 0 ? 1 / (1 - scale) : 1 + scale;
      zoomOutHarness.state.imageZoomRatio *= factor;
      return zoomOutHarness.image;
    });
    zoomOutHarness.bridge.registerEvents("zoom-out", dotNet, "corr-out");
    const zoomOutEvent = new CustomEvent<{ action: string; scale?: number; ratio?: number }>(
      "action",
      {
        cancelable: true,
        detail: { action: "scale", scale: -3 },
      },
    );
    zoomOutHarness.canvas.dispatchEvent(zoomOutEvent);
    expect(zoomOutEvent.defaultPrevented).toBe(true);
    expect(zoomOutEvent.detail.ratio).toBe(0.5);
    expect(zoomOutEvent.detail.scale).toBe(-1);
    expect(zoomOutHarness.image.$zoom).toHaveBeenCalledWith(
      -1,
      expect.any(Number),
      expect.any(Number),
    );

    // When native $zoom rejects the transform (e.g., minFit/minInset), detail.ratio reflects actual unchanged ratio
    zoomOutHarness.state.imageZoomRatio = 1;
    zoomOutHarness.image.$zoom.mockImplementationOnce(() => zoomOutHarness.image);
    const rejectedZoomEvent = new CustomEvent<{ action: string; scale?: number; ratio?: number }>(
      "action",
      {
        cancelable: true,
        detail: { action: "scale", scale: -3 },
      },
    );
    zoomOutHarness.canvas.dispatchEvent(rejectedZoomEvent);
    expect(rejectedZoomEvent.defaultPrevented).toBe(true);
    expect(rejectedZoomEvent.detail.ratio).toBe(1);
    zoomOutHarness.bridge.unregisterEvents("zoom-out");

    bridge.unregisterEvents("id");
  });

  it("converts canvas move actions to select when plain handle has action='select' and handles selection coordinates", () => {
    const { bridge, canvas, selection } = createBridgeHarness();
    const dotNet = createMockCropperComponentReceiver();

    bridge.registerEvents("id", dotNet, "corr-id");

    // CustomEvent with null detail exercises ensureActionRelatedEvent early return
    canvas.dispatchEvent(new CustomEvent("action"));

    // Undispatched CustomEvent (target === null) falls back to document.body in ensureActionRelatedEvent
    const detachedEvent = new CustomEvent<{ relatedEvent?: Event }>("action", { detail: {} });
    (CropperDomEventBridge as any).ensureActionRelatedEvent(detachedEvent);
    expect(detachedEvent.detail.relatedEvent?.target).toBe(document.body);

    // Move action originating inside <cropper-selection> is NOT converted to select even if pointer leaves selection mid-drag
    const moveHandle = document.createElement("cropper-handle");
    moveHandle.setAttribute("action", "move");
    selection.appendChild(moveHandle);
    canvas.dispatchEvent(
      new CustomEvent("actionstart", {
        cancelable: true,
        detail: {
          action: "move",
          relatedEvent: getSyntheticMouseEvent("pointerdown", moveHandle, { bubbles: true }),
        },
      }),
    );
    const fastSelectionMoveEvent = new CustomEvent("action", {
      cancelable: true,
      detail: {
        action: "move",
        relatedEvent: getSyntheticMouseEvent("pointermove", canvas, { bubbles: true }),
      },
    });
    canvas.dispatchEvent(fastSelectionMoveEvent);
    expect(fastSelectionMoveEvent.detail.action).toBe("move");
    canvas.dispatchEvent(new CustomEvent("actionend", { detail: { action: "move" } }));

    const selectionMoveEvent = new CustomEvent("action", {
      cancelable: true,
      detail: {
        action: "move",
        relatedEvent: getSyntheticMouseEvent("pointerdown", moveHandle, { bubbles: true }),
      },
    });
    canvas.dispatchEvent(selectionMoveEvent);
    expect(selectionMoveEvent.detail.action).toBe("move");

    // Move action converted to select by ensureCanvasSelectAction when outside <cropper-selection>
    const moveToSelectEvent = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "move", startX: 20, startY: 30, endX: 80, endY: 90 },
    });
    canvas.dispatchEvent(moveToSelectEvent);
    expect(moveToSelectEvent.detail.action).toBe("select");
    expect(selection.$change).toHaveBeenCalled();

    // Select action with missing coordinates and non-MouseEvent relatedEvent
    selection.$change.mockClear();
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "select", relatedEvent: new Event("custom") },
      }),
    );

    // Select action with MouseEvent providing pageX/pageY -> zero movement early return
    const mouseEvent = new MouseEvent("pointermove", { bubbles: true });
    Object.defineProperty(mouseEvent, "pageX", { value: 50 });
    Object.defineProperty(mouseEvent, "pageY", { value: 60 });
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "select", relatedEvent: mouseEvent },
      }),
    );

    // Select action with startX/startY present and endX/endY filled from MouseEvent
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "select", startX: 20, startY: 20, relatedEvent: mouseEvent },
      }),
    );
    expect(selection.$change).toHaveBeenCalled();

    // Select action with explicit null coordinates -> early return
    selection.$change.mockClear();
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "select", startX: null, startY: 10, endX: 20, endY: 30 },
      }),
    );
    expect(selection.$change).not.toHaveBeenCalled();

    // Reversed drag (endX < startX, endY < startY) computes top-left via Math.min
    selection.$change.mockClear();
    vi.spyOn(canvas, "getBoundingClientRect").mockReturnValue({
      left: 10,
      top: 5,
      right: 310,
      bottom: 205,
      width: 300,
      height: 200,
      x: 10,
      y: 5,
      toJSON: () => ({}),
    });
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "select", startX: 90, startY: 80, endX: 30, endY: 20 },
      }),
    );
    expect(selection.$change).toHaveBeenCalledWith(20, 15, 60, 60, selection.aspectRatio, true);

    bridge.unregisterEvents("id");
  });

  it("keeps multiple selections visible on canvas select microtask and guards destroyed instances", async () => {
    const { bridge, canvas, ensureVisibleSelection, state } = createBridgeHarness();
    const secondSelection = patchSelection(document.createElement("cropper-selection"));
    canvas.appendChild(secondSelection);
    const dotNet = createMockCropperComponentReceiver();

    bridge.registerEvents("id", dotNet, "corr-id");

    // Live instance: microtask ensures all selections stay visible
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "select", startX: 10, startY: 10, endX: 40, endY: 40 },
      }),
    );
    await Promise.resolve();
    expect(ensureVisibleSelection).toHaveBeenCalledTimes(2);

    // Destroyed instance before microtask runs: microtask returns early
    ensureVisibleSelection.mockClear();
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "select", startX: 10, startY: 10, endX: 40, endY: 40 },
      }),
    );
    state.tryGetPartsReturnsUndefined = true;
    await Promise.resolve();
    expect(ensureVisibleSelection).not.toHaveBeenCalled();

    // Events dispatched after parts are missing return early without throwing
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "select", startX: 10, startY: 10, endX: 40, endY: 40 },
      }),
    );
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "scale", scale: 0.5 },
      }),
    );

    bridge.unregisterEvents("id");
  });

  it("handles $ready rejection, missing parts on ready, and re-registration deduplication", async () => {
    const { bridge, canvas, image, eventDispatcher, state } = createBridgeHarness();
    const dotNet = createMockCropperComponentReceiver();

    // $ready rejection is swallowed cleanly
    image.$ready = vi.fn(() => Promise.reject(new Error("load failed")));
    bridge.registerEvents("id", dotNet, "corr-id");
    await Promise.resolve();
    await Promise.resolve();
    expect(eventDispatcher.onReady).not.toHaveBeenCalled();

    // Re-registering unregisters previous listeners first (no duplicate calls)
    image.$ready = vi.fn(() => Promise.resolve(image as unknown as HTMLImageElement));
    state.tryGetPartsReturnsUndefined = true;
    bridge.registerEvents("id", dotNet, "corr-id");
    await Promise.resolve();
    expect(eventDispatcher.onReady).not.toHaveBeenCalled();

    state.tryGetPartsReturnsUndefined = false;
    bridge.registerEvents("id", dotNet, "corr-id");
    await Promise.resolve();
    expect(eventDispatcher.onReady).toHaveBeenCalledTimes(1);

    eventDispatcher.onCropStart.mockClear();
    canvas.dispatchEvent(new Event("actionstart"));
    expect(eventDispatcher.onCropStart).toHaveBeenCalledTimes(1);

    bridge.unregisterEvents("id");
  });

  it("blocks wheel and touch zoom actions when zoomOnWheel or zoomOnTouch is disabled", () => {
    const { bridge, canvas, eventDispatcher, state } = createBridgeHarness({
      instanceOptions: { zoomOnWheel: false, zoomOnTouch: false },
    });
    const dotNet = createMockCropperComponentReceiver();

    bridge.registerEvents("id", dotNet, "corr-id");

    // Wheel zoom blocked when zoomOnWheel is false
    const wheelEvent = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "scale", scale: 0.2, relatedEvent: new Event("wheel") },
    });
    canvas.dispatchEvent(wheelEvent);
    expect(wheelEvent.defaultPrevented).toBe(true);
    expect(eventDispatcher.onZoom).not.toHaveBeenCalled();

    // Touch zoom (touchmove) blocked on ACTION_TRANSFORM when zoomOnTouch is false
    const touchEvent = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "transform", scale: 0.2, relatedEvent: new Event("touchmove") },
    });
    canvas.dispatchEvent(touchEvent);
    expect(touchEvent.defaultPrevented).toBe(true);

    // PointerEvent with pointerType === "touch" blocked when zoomOnTouch is false
    const touchPointer = new Event("pointermove");
    Object.defineProperty(touchPointer, "pointerType", { value: "touch" });
    const touchPointerAction = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "scale", scale: 0.2, relatedEvent: touchPointer },
    });
    canvas.dispatchEvent(touchPointerAction);
    expect(touchPointerAction.defaultPrevented).toBe(true);

    // Mouse pointer event is NOT blocked even when both flags are false
    const mousePointer = new Event("pointermove");
    Object.defineProperty(mousePointer, "pointerType", { value: "mouse" });
    const mousePointerAction = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "scale", scale: 0.2, relatedEvent: mousePointer },
    });
    canvas.dispatchEvent(mousePointerAction);
    expect(mousePointerAction.defaultPrevented).toBe(false);
    expect(eventDispatcher.onZoom).toHaveBeenCalledTimes(1);

    // Missing relatedEvent is not blocked
    const noRelatedAction = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "scale", scale: 0.2 },
    });
    canvas.dispatchEvent(noRelatedAction);
    expect(noRelatedAction.defaultPrevented).toBe(false);

    // Re-enabling both flags allows wheel and touch actions
    state.instanceOptions = { zoomOnWheel: true, zoomOnTouch: true };
    const allowedWheel = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "scale", scale: 0.2, relatedEvent: new Event("wheel") },
    });
    canvas.dispatchEvent(allowedWheel);
    expect(allowedWheel.defaultPrevented).toBe(false);

    const allowedTouch = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "transform", scale: 0.2, relatedEvent: new Event("touchmove") },
    });
    canvas.dispatchEvent(allowedTouch);
    expect(allowedTouch.defaultPrevented).toBe(false);

    bridge.unregisterEvents("id");
  });

  it("does not clamp or redirect zoom when targeting a zoomable static cropper-selection", () => {
    const { bridge, canvas, image, selection } = createBridgeHarness({
      imageZoomRatio: 1,
      clampZoomRatio: (_id, ratio) => Math.min(ratio, 1.2),
    });
    const dotNet = createMockCropperComponentReceiver();

    (selection as unknown as { zoomable: boolean }).zoomable = true;
    selection.dynamic = false;

    bridge.registerEvents("id", dotNet, "corr-id");

    const relatedEvent = new Event("wheel");
    Object.defineProperty(relatedEvent, "target", { value: selection });
    const selectionZoomEvent = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "scale", scale: 1.5, relatedEvent },
    });
    canvas.dispatchEvent(selectionZoomEvent);

    expect(selectionZoomEvent.defaultPrevented).toBe(false);
    expect(image.$zoom).not.toHaveBeenCalled();

    bridge.unregisterEvents("id");
  });

  it("gates .NET event dispatches via activeEvents while keeping behavior listeners active", async () => {
    const { bridge, canvas, image, selection, eventDispatcher } = createBridgeHarness({
      imageZoomRatio: 1,
      clampZoomRatio: (_id, ratio) => Math.min(ratio, 1.5),
      instanceOptions: {
        zoomOnWheel: true,
        zoomOnTouch: true,
        activeEvents: {
          ready: false,
          cropStart: false,
          cropMove: false,
          cropEnd: false,
          crop: false,
          zoom: false,
        },
      },
    });
    const dotNet = createMockCropperComponentReceiver();

    bridge.registerEvents("id", dotNet, "corr-id");
    await Promise.resolve();

    // All .NET dispatches are gated off
    canvas.dispatchEvent(new CustomEvent("actionstart", { detail: { action: "move" } }));
    canvas.dispatchEvent(new CustomEvent("actionmove", { detail: { action: "move" } }));
    canvas.dispatchEvent(new CustomEvent("actionend", { detail: { action: "move" } }));
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "move", startX: 10, startY: 10, endX: 60, endY: 70 },
      }),
    );
    canvas.dispatchEvent(new CustomEvent("change", { detail: { x: 1, y: 2, width: 3, height: 4 } }));
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "scale", scale: 0.2 },
      }),
    );

    // Clamped zoom still enforces behavior (preventDefault + image.$zoom) without calling onZoom
    const clampedZoom = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "scale", scale: 1.5 },
    });
    canvas.dispatchEvent(clampedZoom);

    expect(clampedZoom.defaultPrevented).toBe(true);
    expect(image.$zoom).toHaveBeenCalledWith(0.5, expect.any(Number), expect.any(Number));
    expect(selection.$change).toHaveBeenCalled();

    expect(eventDispatcher.onReady).not.toHaveBeenCalled();
    expect(eventDispatcher.dispatchCropNow).not.toHaveBeenCalled();
    expect(eventDispatcher.onCropStart).not.toHaveBeenCalled();
    expect(eventDispatcher.onCropMove).not.toHaveBeenCalled();
    expect(eventDispatcher.onCropEnd).not.toHaveBeenCalled();
    expect(eventDispatcher.onCrop).not.toHaveBeenCalled();
    expect(eventDispatcher.onZoom).not.toHaveBeenCalled();

    bridge.unregisterEvents("id");
  });
});
