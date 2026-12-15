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

    // Out-of-range zoom -> clamped, prevented, $zoom called, and onZoom dispatched
    state.imageZoomRatio = 1;
    const clampedEvent = new CustomEvent("action", {
      cancelable: true,
      detail: { action: "scale", scale: 1.5 },
    });
    canvas.dispatchEvent(clampedEvent);
    expect(clampedEvent.defaultPrevented).toBe(true);
    expect(image.$zoom).toHaveBeenCalledWith(0.5);
    expect(eventDispatcher.onZoom).toHaveBeenCalledWith(dotNet, clampedEvent, "id", "corr-id");

    // Scale action without explicit ratio or scale falls back to imageRatio
    const fallbackScaleEvent = new CustomEvent<{ action: string; ratio?: number }>("action", {
      cancelable: true,
      detail: { action: "scale" },
    });
    canvas.dispatchEvent(fallbackScaleEvent);
    expect(fallbackScaleEvent.detail.ratio).toBe(1);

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

    // Move action converted to select by ensureCanvasSelectAction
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
    state.tryGetPartsReturnsUndefined = true;
    canvas.dispatchEvent(
      new CustomEvent("action", {
        cancelable: true,
        detail: { action: "select", startX: 10, startY: 10, endX: 40, endY: 40 },
      }),
    );
    await Promise.resolve();
    expect(ensureVisibleSelection).not.toHaveBeenCalled();

    bridge.unregisterEvents("id");
  });
});
