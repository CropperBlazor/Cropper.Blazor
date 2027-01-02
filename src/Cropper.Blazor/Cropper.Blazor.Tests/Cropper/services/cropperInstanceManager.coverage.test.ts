import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { CropperInstanceManager } from "../../../Cropper.Blazor/Cropper/services/cropperInstanceManager";
import type { CropperRuntimeState } from "../../../Cropper.Blazor/Cropper/cropperJsInterop.types";
import { INTEROP_ERROR_MESSAGES } from "../../../Cropper.Blazor/Cropper/constants/cropperProtocolConstants";
import {
  createAttachedImageElement,
  patchSelection,
  type MockCropperInstance,
} from "../../test-utils/mockCropperJs";
import { stubAnimationFrame, stubResizeObserver } from "../../test-utils/mockBrowserApis";
import { createMockCropperComponentReceiver } from "../../test-utils/mockDotNet";

const hoisted = vi.hoisted(() => ({
  instances: [] as MockCropperInstance[],
}));

vi.mock("cropperjs", async () => {
  const { createCropperJsMockModule } = await import("../../test-utils/mockCropperJs");
  return createCropperJsMockModule(hoisted.instances);
});

describe("CropperInstanceManager coverage", () => {
  beforeEach(() => {
    document.body.innerHTML = "";
    hoisted.instances.length = 0;
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  function createHarness() {
    const state: CropperRuntimeState = {
      instances: new Map(),
      eventHandlers: new Map(),
      instanceOptions: new Map(),
      resizeCleanups: new Map(),
      viewers: new WeakMap(),
      zoomLimits: new Map(),
      zoomEventRatios: new Map(),
      selectionLimits: new Map(),
      selectionIndexLimits: new Map(),
    };
    const applyOptions = vi.fn();
    const registerEvents = vi.fn();
    const unregisterEvents = vi.fn();
    const manager = new CropperInstanceManager({
      state,
      applyOptions,
      registerEvents,
      unregisterEvents,
    });

    return { state, applyOptions, registerEvents, unregisterEvents, manager };
  }

  it("validates null arguments and logs unsupported element types", () => {
    const { manager } = createHarness();
    const consoleError = vi.spyOn(console, "error").mockImplementation(() => undefined);

    expect(() => manager.initCropper("bad-image", null as any, {} as any)).toThrow(
      INTEROP_ERROR_MESSAGES.NULL_IMAGE_PARAMETER,
    );
    expect(() =>
      manager.initCropper("bad-options", createAttachedImageElement(), null as any),
    ).toThrow(INTEROP_ERROR_MESSAGES.NULL_OPTIONS_PARAMETER);

    expect(() =>
      manager.initCropper("unsupported", document.createElement("div") as any, {} as any),
    ).toThrow(TypeError);
    expect(consoleError).toHaveBeenCalledWith(expect.any(TypeError));
  });

  it("initializes image and canvas elements, preserves correlationId, and destroys cleanly", () => {
    const { state, applyOptions, registerEvents, unregisterEvents, manager } = createHarness();
    const dotNet = createMockCropperComponentReceiver();

    // Attached HTMLImageElement with default template, default correlationId, and explicit activeEvents
    const options: any = {};
    const activeEvents = { ready: true, crop: false };
    manager.initCropper("img-id", createAttachedImageElement(), options, dotNet, activeEvents);
    expect(options.correlationId).toBe("img-id");
    expect(options.activeEvents).toBe(activeEvents);
    expect(state.instances.has("img-id")).toBe(true);
    expect(applyOptions).toHaveBeenCalledWith("img-id", options);
    expect(registerEvents).toHaveBeenCalledWith("img-id", dotNet, "img-id");

    // Detached HTMLCanvasElement with custom template, explicit container, and explicit correlationId, no imageObject
    const canvas = document.createElement("canvas");
    const customContainer = document.createElement("div");
    const canvasOptions: any = {
      container: customContainer,
      correlationId: "custom-corr",
      template:
        "<cropper-canvas><cropper-image></cropper-image><cropper-selection></cropper-selection></cropper-canvas>",
    };
    manager.initCropper("canvas-id", canvas, canvasOptions);
    expect(canvasOptions.correlationId).toBe("custom-corr");
    expect(hoisted.instances[1]?.template).toBe(canvasOptions.template);

    // Detached HTMLCanvasElement without explicit container falls back to undefined
    manager.initCropper("detached-canvas-id", document.createElement("canvas"), {} as any);
    expect(state.instances.has("detached-canvas-id")).toBe(true);

    // Populate associated state maps and destroy
    state.instanceOptions.set("img-id", { zoomOnTouch: true, zoomOnWheel: true });
    state.zoomLimits.set("img-id", { minRatio: 0.5, maxRatio: 2 });
    state.zoomEventRatios.set("img-id", { oldRatio: 1, ratio: 1.5 });
    state.selectionLimits.set("img-id", { minWidth: 50 });
    state.selectionIndexLimits.set("img-id", new Map([[0, { maxWidth: 200 }]]));

    manager.destroy("img-id");
    expect(unregisterEvents).toHaveBeenCalledWith("img-id");
    expect(hoisted.instances[0]?.destroy).toHaveBeenCalledTimes(1);
    expect(state.instances.has("img-id")).toBe(false);
    expect(state.instanceOptions.has("img-id")).toBe(false);
    expect(state.zoomLimits.has("img-id")).toBe(false);
    expect(state.zoomEventRatios.has("img-id")).toBe(false);
    expect(state.selectionLimits.has("img-id")).toBe(false);
    expect(state.selectionIndexLimits.has("img-id")).toBe(false);

    // Destroying missing id still cleans up auxiliary maps and unregisters events
    state.instanceOptions.set("orphan-id", { zoomOnTouch: true, zoomOnWheel: true });
    state.zoomLimits.set("orphan-id", { minRatio: 0.5, maxRatio: 2 });
    state.zoomEventRatios.set("orphan-id", { oldRatio: 1, ratio: 1.5 });
    state.selectionLimits.set("orphan-id", { minHeight: 40 });
    state.selectionIndexLimits.set("orphan-id", new Map([[1, { maxHeight: 180 }]]));
    manager.destroy("orphan-id");
    expect(unregisterEvents).toHaveBeenCalledWith("orphan-id");
    expect(state.instanceOptions.has("orphan-id")).toBe(false);
    expect(state.zoomLimits.has("orphan-id")).toBe(false);
    expect(state.zoomEventRatios.has("orphan-id")).toBe(false);
    expect(state.selectionLimits.has("orphan-id")).toBe(false);
    expect(state.selectionIndexLimits.has("orphan-id")).toBe(false);
  });

  it("rolls back partially initialized instance when applyOptions or registerEvents throws", () => {
    const { state, applyOptions, unregisterEvents, manager } = createHarness();
    const consoleError = vi.spyOn(console, "error").mockImplementation(() => undefined);

    applyOptions.mockImplementationOnce(() => {
      state.instanceOptions.set("fail-id", { zoomOnTouch: true, zoomOnWheel: true });
      throw new Error("options failure");
    });

    expect(() =>
      manager.initCropper("fail-id", createAttachedImageElement(), {} as any),
    ).toThrow("options failure");

    expect(consoleError).toHaveBeenCalledWith(expect.any(Error));
    expect(state.instances.has("fail-id")).toBe(false);
    expect(state.instanceOptions.has("fail-id")).toBe(false);
    expect(unregisterEvents).toHaveBeenCalledWith("fail-id");
    expect(hoisted.instances[0]?.destroy).toHaveBeenCalledTimes(1);
  });

  it("resolves cropper parts, handles missing parts, and selects active selection", () => {
    const { manager } = createHarness();

    expect(manager.tryGetCropperParts("missing")).toBeUndefined();
    expect(() => manager.getCropperParts("missing")).toThrow(
      INTEROP_ERROR_MESSAGES.cropperNotFound("missing"),
    );

    manager.initCropper("parts-id", createAttachedImageElement(), {} as any);
    const instance = hoisted.instances[0]!;

    // Active selection takes precedence over getCropperSelection
    const secondSelection = patchSelection(document.createElement("cropper-selection"));
    secondSelection.active = true;
    instance.selection.active = false;
    instance.canvas.appendChild(secondSelection);

    const parts = manager.getCropperParts("parts-id");
    expect(parts.selection).toBe(secondSelection);

    // Falls back to getCropperSelection when no selection is marked active
    secondSelection.active = false;
    expect(manager.getCropperParts("parts-id").selection).toBe(instance.selection);

    // Missing canvas, image, or selection returns undefined
    const origCanvas = instance.getCropperCanvas;
    const origImage = instance.getCropperImage;
    const origSelection = instance.getCropperSelection;

    instance.getCropperCanvas = () => null;
    expect(manager.tryGetCropperParts("parts-id")).toBeUndefined();
    instance.getCropperCanvas = origCanvas;

    instance.getCropperImage = () => null;
    expect(manager.tryGetCropperParts("parts-id")).toBeUndefined();
    instance.getCropperImage = origImage;

    instance.getCropperSelection = () => null;
    expect(manager.tryGetCropperParts("parts-id")).toBeUndefined();
    instance.getCropperSelection = origSelection;
  });

  it("observes canvas resize when responsive is enabled and cleans up on destroy", () => {
    const { state, manager } = createHarness();
    const resizeObserver = stubResizeObserver();
    const raf = stubAnimationFrame();
    const stubbedResizeObserver = globalThis.ResizeObserver;

    try {
      // Disabled via responsive: false
      manager.initCropper("non-responsive", createAttachedImageElement(), {
        responsive: false,
      } as any);
      expect(state.resizeCleanups.has("non-responsive")).toBe(false);

      // Missing ResizeObserver global -> no-op
      (globalThis as { ResizeObserver?: typeof ResizeObserver }).ResizeObserver = undefined;
      manager.initCropper("no-ro", createAttachedImageElement(), {} as any);
      expect(state.resizeCleanups.has("no-ro")).toBe(false);

      // Missing parts on init -> no-op
      (globalThis as { ResizeObserver?: typeof ResizeObserver }).ResizeObserver =
        stubbedResizeObserver;
      const origTryGet = manager.tryGetCropperParts.bind(manager);
      vi.spyOn(manager, "tryGetCropperParts").mockReturnValueOnce(undefined);
      manager.initCropper("no-parts", createAttachedImageElement(), {} as any);
      expect(state.resizeCleanups.has("no-parts")).toBe(false);
      vi.spyOn(manager, "tryGetCropperParts").mockImplementation(origTryGet);

      // Full responsive resize lifecycle
      manager.initCropper("resp-id", createAttachedImageElement(), {} as any);
      const instance = hoisted.instances[hoisted.instances.length - 1]!;
      expect(state.resizeCleanups.has("resp-id")).toBe(true);
      expect(resizeObserver.observe).toHaveBeenCalledWith(instance.canvas);

      const triggerResize = resizeObserver.callbacks[resizeObserver.callbacks.length - 1]!;
      let canvasWidth = 0;
      let canvasHeight = 0;
      Object.defineProperty(instance.canvas, "clientWidth", {
        configurable: true,
        get: () => canvasWidth,
      });
      Object.defineProperty(instance.canvas, "clientHeight", {
        configurable: true,
        get: () => canvasHeight,
      });

      // Zero dimensions -> ignored
      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(instance.image.$setTransform).not.toHaveBeenCalled();

      // First positive dimensions when lastWidth/lastHeight were 0 -> records baseline only
      canvasWidth = 800;
      canvasHeight = 400;
      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(instance.image.$setTransform).not.toHaveBeenCalled();

      // Sub-epsilon delta -> ignored
      canvasWidth = 800.2;
      canvasHeight = 400.1;
      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(instance.image.$setTransform).not.toHaveBeenCalled();

      // Rapid double trigger coalesces rAF via cancelAnimationFrame
      canvasWidth = 400;
      canvasHeight = 200;
      Object.defineProperty(instance.image, "offsetWidth", { configurable: true, value: 0 });
      Object.defineProperty(instance.image, "offsetHeight", { configurable: true, value: 0 });
      instance.image.$image.naturalWidth = 1600;
      instance.image.$image.naturalHeight = 800;
      instance.image.$getTransform.mockReturnValue([0.5, 0, 0, 0.5, -400, -200]);
      instance.selection.hidden = false;
      instance.selection.x = 200;
      instance.selection.y = 100;
      instance.selection.width = 400;
      instance.selection.height = 200;

      // Add a hidden selection to verify skip branch
      const hiddenSelection = patchSelection(document.createElement("cropper-selection"));
      hiddenSelection.hidden = true;
      instance.canvas.appendChild(hiddenSelection);

      triggerResize([], {} as ResizeObserver);
      triggerResize([], {} as ResizeObserver);
      expect(raf.cancelAnimationFrame).toHaveBeenCalledTimes(1);
      raf.flushAll(0);

      expect(instance.image.$setTransform).toHaveBeenCalledWith(0.25, 0, 0, 0.25, -600, -300);
      expect(instance.selection.$change).toHaveBeenCalledWith(100, 50, 200, 100);
      expect(hiddenSelection.$change).not.toHaveBeenCalled();

      // Zero image dimensions skips image transform while still updating selection
      instance.image.$setTransform.mockClear();
      instance.image.$image.naturalWidth = 0;
      instance.image.$image.naturalHeight = 0;
      canvasWidth = 200;
      canvasHeight = 100;
      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(instance.image.$setTransform).not.toHaveBeenCalled();

      // Pending rAF + destroy cancels rAF and disconnects observer
      canvasWidth = 300;
      canvasHeight = 150;
      triggerResize([], {} as ResizeObserver);
      manager.destroy("resp-id");
      expect(resizeObserver.disconnect).toHaveBeenCalled();
      expect(raf.cancelAnimationFrame).toHaveBeenCalledTimes(2);
      expect(state.resizeCleanups.has("resp-id")).toBe(false);

      // Stale rAF callback after destroy safely no-ops
      manager.initCropper("stale-id", createAttachedImageElement(), {} as any);
      const staleTrigger = resizeObserver.callbacks[resizeObserver.callbacks.length - 1]!;
      staleTrigger([], {} as ResizeObserver);
      const staleCb =
        raf.requestAnimationFrame.mock.calls[raf.requestAnimationFrame.mock.calls.length - 1]![0]!;
      manager.destroy("stale-id");
      staleCb(0);

      // Destroy when no rAF is pending disconnects observer cleanly
      manager.initCropper("idle-destroy-id", createAttachedImageElement(), {} as any);
      manager.destroy("idle-destroy-id");
      expect(state.resizeCleanups.has("idle-destroy-id")).toBe(false);

      // runWithImageRestrictSuspended callback wraps responsive rescale when provided
      const runWithImageRestrictSuspended = vi.fn((_id: string, action: () => void) => action());
      const suspendedManager = new CropperInstanceManager({
        state,
        applyOptions: vi.fn(),
        registerEvents: vi.fn(),
        unregisterEvents: vi.fn(),
        runWithImageRestrictSuspended,
      });
      suspendedManager.initCropper("susp-id", createAttachedImageElement(), {} as any);
      const suspInstance = hoisted.instances[hoisted.instances.length - 1]!;
      let suspW = 400;
      let suspH = 200;
      Object.defineProperty(suspInstance.canvas, "clientWidth", {
        configurable: true,
        get: () => suspW,
      });
      Object.defineProperty(suspInstance.canvas, "clientHeight", {
        configurable: true,
        get: () => suspH,
      });
      const suspTrigger = resizeObserver.callbacks[resizeObserver.callbacks.length - 1]!;
      suspTrigger([], {} as ResizeObserver);
      raf.flushAll(0);
      suspW = 200;
      suspH = 100;
      suspTrigger([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(runWithImageRestrictSuspended).toHaveBeenCalledWith("susp-id", expect.any(Function));
      suspendedManager.destroy("susp-id");
    } finally {
      resizeObserver.restore();
      raf.restore();
    }
  });
});
