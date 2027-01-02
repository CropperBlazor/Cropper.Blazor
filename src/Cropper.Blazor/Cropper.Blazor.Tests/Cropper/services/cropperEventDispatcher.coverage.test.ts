import { afterEach, describe, expect, it, vi } from "vitest";
import { CropperEventDispatcher } from "../../../Cropper.Blazor/Cropper/services/cropperEventDispatcher";
import { stubAnimationFrame } from "../../test-utils/mockBrowserApis";
import { createMockCropperComponentReceiver } from "../../test-utils/mockDotNet";

describe("CropperEventDispatcher coverage", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  function createDispatcherHarness() {
    const zoomMock = vi.fn();
    const state = {
      activeInstance: true,
      hasParts: true,
      currentImageRatio: 1,
      clampedRatio: null as number | null,
      cachedZoom: undefined as { oldRatio: number; ratio: number } | undefined,
      data: { x: 1, y: 2, width: 3, height: 4, rotate: 0, scaleX: 1, scaleY: 1 },
    };

    const dispatcher = new CropperEventDispatcher({
      hasInstance: () => state.activeInstance,
      tryGetCropperParts: () => (state.hasParts ? ({ image: { $zoom: zoomMock } } as any) : undefined),
      getData: () => ({ ...state.data }),
      getZoomEventRatios: () => state.cachedZoom,
      getImageZoomRatio: () => state.currentImageRatio,
      clampZoomRatio: (_id, ratio) => state.clampedRatio ?? ratio,
    });

    return { dispatcher, zoomMock, state };
  }

  it("dispatches immediately when cropper id is undefined", () => {
    const { dispatcher } = createDispatcherHarness();
    const dotNet = createMockCropperComponentReceiver();

    dispatcher.onCropMove(dotNet, new Event("actionmove"), undefined);
    dispatcher.onCrop(dotNet, new Event("change"), undefined);

    expect(dotNet.invokeMethodAsync).toHaveBeenCalledWith("CropperIsMoved", expect.any(Object));
    expect(dotNet.invokeMethodAsync).toHaveBeenCalledWith("CropperIsCropped", expect.any(Object));
  });

  it("coalesces bursts per animation frame, deduplicates crop data, and cancels pending dispatches", () => {
    const { dispatcher, state } = createDispatcherHarness();
    const dotNet = createMockCropperComponentReceiver();
    const raf = stubAnimationFrame();

    try {
      dispatcher.onCropMove(dotNet, new Event("actionmove"), "c1");
      dispatcher.onCropMove(dotNet, new Event("actionmove"), "c1");
      dispatcher.onCrop(dotNet, new Event("change"), "c1");
      dispatcher.onCrop(dotNet, new Event("change"), "c1");

      raf.flushAll(0);
      expect(dotNet.invokeMethodAsync).toHaveBeenCalledWith("CropperIsMoved", expect.any(Object));
      expect(
        dotNet.invokeMethodAsync.mock.calls.filter(([method]) => method === "CropperIsCropped")
          .length,
      ).toBe(1);

      // Changing any numeric field triggers a second dispatch within the frame flush
      dispatcher.onCrop(dotNet, new Event("change"), "c1");
      state.data.width = 99;
      dispatcher.onCrop(dotNet, new Event("change"), "c1");
      raf.flushAll(0);
      expect(
        dotNet.invokeMethodAsync.mock.calls.filter(([method]) => method === "CropperIsCropped")
          .length,
      ).toBe(3);

      // Pending callback skipped when instance is already destroyed
      state.activeInstance = false;
      dispatcher.onCropMove(dotNet, new Event("actionmove"), "c1");
      dispatcher.onCropMove(dotNet, new Event("actionmove"), "c1");
      dispatcher.onCrop(dotNet, new Event("change"), "c1");
      dispatcher.onCrop(dotNet, new Event("change"), "c1");
      raf.flushAll(0);

      // Cancel active rAF dispatches cleanly
      state.activeInstance = true;
      dispatcher.onCropMove(dotNet, new Event("actionmove"), "c1");
      dispatcher.onCrop(dotNet, new Event("change"), "c1");
      dispatcher.cancelPendingDispatches("c1");
      expect(raf.cancelAnimationFrame).toHaveBeenCalled();
    } finally {
      raf.restore();
    }
  });

  it("clamps out-of-range zoom ratios, corrects ratio drift, and handles scale/zero fallbacks", () => {
    const { dispatcher, zoomMock, state } = createDispatcherHarness();
    const dotNet = createMockCropperComponentReceiver();

    // No id -> zero fallbacks
    dispatcher.onZoom(dotNet, new CustomEvent("action", { detail: {} }), undefined);

    // Clamped zoom cancels original event and re-zooms to clamped ratio
    state.cachedZoom = { oldRatio: 1, ratio: 1.5 };
    state.currentImageRatio = 1;
    state.clampedRatio = 1.2;
    const clampedEvent = new CustomEvent("action", {
      cancelable: true,
      detail: { ratio: 2.0, originalEvent: new Event("wheel") },
    });
    const stopSpy = vi.spyOn(clampedEvent, "stopImmediatePropagation");
    dispatcher.onZoom(dotNet, clampedEvent, "c1");

    expect(clampedEvent.defaultPrevented).toBe(true);
    expect(stopSpy).toHaveBeenCalled();
    expect(zoomMock).toHaveBeenCalled();

    // Clamped zoom when imageRatio is already at clampedRatio cancels event without redundant $zoom
    zoomMock.mockClear();
    state.currentImageRatio = 1.2;
    state.clampedRatio = 1.2;
    const alreadyClampedEvent = new CustomEvent("action", {
      cancelable: true,
      detail: { ratio: 2.0, originalEvent: new Event("wheel") },
    });
    dispatcher.onZoom(dotNet, alreadyClampedEvent, "c1");
    expect(alreadyClampedEvent.defaultPrevented).toBe(true);
    expect(zoomMock).not.toHaveBeenCalled();

    // imageRatio drift without clamping
    zoomMock.mockClear();
    state.clampedRatio = null;
    state.currentImageRatio = 1;
    dispatcher.onZoom(dotNet, new CustomEvent("action", { detail: { ratio: 1.5 } }), "c1");
    expect(zoomMock).toHaveBeenCalled();

    // Scale calculation fallback (zoom-in and zoom-out) and zero fallback when no cached ratios exist
    dispatcher.onZoom(dotNet, new CustomEvent("action", { detail: { scale: 0.5 } }), "c1");
    zoomMock.mockClear();
    state.currentImageRatio = 1;
    state.clampedRatio = 0.5;
    dispatcher.onZoom(dotNet, new CustomEvent("action", { detail: { scale: -3 } }), "c1");
    expect(zoomMock).toHaveBeenCalledWith(-1);

    state.clampedRatio = null;
    state.cachedZoom = undefined;
    state.currentImageRatio = 0;
    dotNet.invokeMethodAsync.mockClear();
    dispatcher.onZoom(dotNet, new CustomEvent("action", { detail: {} }), "c1");
    expect(dotNet.invokeMethodAsync).toHaveBeenLastCalledWith(
      "CropperIsZoomed",
      expect.objectContaining({
        detail: expect.objectContaining({ oldRatio: 1, ratio: 1 }),
      }),
    );

    // Non-finite ratios (NaN / Infinity) are sanitized to IDENTITY_SCALE (1)
    dispatcher.onZoom(
      dotNet,
      new CustomEvent("action", { detail: { oldRatio: Number.NaN, ratio: Number.POSITIVE_INFINITY } }),
      "c1",
    );
    expect(dotNet.invokeMethodAsync).toHaveBeenLastCalledWith(
      "CropperIsZoomed",
      expect.objectContaining({
        detail: expect.objectContaining({ oldRatio: 1, ratio: 1 }),
      }),
    );

    // Missing cropper parts for a non-empty id -> safe early return without invoking DotNet
    dotNet.invokeMethodAsync.mockClear();
    state.hasParts = false;
    dispatcher.onZoom(dotNet, new CustomEvent("action", { detail: { ratio: 1.5 } }), "c1");
    expect(dotNet.invokeMethodAsync).not.toHaveBeenCalled();
  });

  it("sanitizes originalEvent in onZoom payloads and passes null when absent", () => {
    const { dispatcher } = createDispatcherHarness();
    const dotNet = createMockCropperComponentReceiver();

    const wheelEvent = new WheelEvent("wheel", {
      deltaX: 12,
      deltaY: -120,
      clientX: 40,
      clientY: 50,
    });
    dispatcher.onZoom(
      dotNet,
      new CustomEvent("action", { detail: { ratio: 1, relatedEvent: wheelEvent } }),
      "c1",
    );

    const wheelPayload = dotNet.invokeMethodAsync.mock.calls[0][1] as {
      detail: { originalEvent: unknown };
    };
    expect(wheelPayload.detail.originalEvent).not.toBeInstanceOf(Event);
    expect(wheelPayload.detail.originalEvent).toMatchObject({
      type: "wheel",
      deltaX: 12,
      deltaY: -120,
      clientX: 40,
      clientY: 50,
    });

    dotNet.invokeMethodAsync.mockClear();
    dispatcher.onZoom(dotNet, new CustomEvent("action", { detail: { ratio: 1 } }), "c1");

    const emptyPayload = dotNet.invokeMethodAsync.mock.calls[0][1] as {
      detail: { originalEvent: unknown };
    };
    expect(emptyPayload.detail.originalEvent).toBeNull();
  });

  it("swallows rejected invokeMethodAsync promises safely when Blazor circuit disconnects", async () => {
    const { dispatcher } = createDispatcherHarness();
    const dotNet = {
      invokeMethodAsync: vi.fn().mockRejectedValue(new Error("circuit disconnected")),
    } as any;

    dispatcher.onReady(dotNet, "c1");
    dispatcher.onCropStart(dotNet, new Event("actionstart"), "c1");
    dispatcher.onCropEnd(dotNet, new Event("actionend"), "c1");
    await Promise.resolve();

    expect(dotNet.invokeMethodAsync).toHaveBeenCalledTimes(3);
  });

  it("skips image zoom adjustment when zooming a zoomable static cropper-selection", () => {
    const { dispatcher, zoomMock, state } = createDispatcherHarness();
    const dotNet = createMockCropperComponentReceiver();

    const selection = document.createElement("cropper-selection") as HTMLElement & {
      zoomable?: boolean;
      dynamic?: boolean;
    };
    selection.zoomable = true;
    selection.dynamic = false;

    const wheelEvent = new WheelEvent("wheel", { deltaY: -100 });
    Object.defineProperty(wheelEvent, "target", { value: selection });

    state.currentImageRatio = 1;
    state.clampedRatio = 1.2;
    const event = new CustomEvent("action", {
      cancelable: true,
      detail: { ratio: 2.0, relatedEvent: wheelEvent },
    });

    dispatcher.onZoom(dotNet, event, "c1");

    expect(event.defaultPrevented).toBe(false);
    expect(zoomMock).not.toHaveBeenCalled();
    expect(dotNet.invokeMethodAsync).toHaveBeenCalledWith("CropperIsZoomed", expect.any(Object));
  });
});
