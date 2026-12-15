import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { CropperInstanceManager } from "../../../Cropper.Blazor/Cropper/services/cropperInstanceManager";
import type { CropperRuntimeState } from "../../../Cropper.Blazor/Cropper/cropperJsInterop.types";
import { INTEROP_ERROR_MESSAGES } from "../../../Cropper.Blazor/Cropper/constants/cropperInteropConstants";
import {
  createAttachedImageElement,
  patchSelection,
  type MockCropperInstance,
} from "../../test-utils/mockCropperJs";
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
      viewers: new WeakMap(),
      zoomLimits: new Map(),
      zoomEventRatios: new Map(),
      pendingTimers: new Map(),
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

    manager.initCropper("unsupported", document.createElement("div") as any, {} as any);
    expect(consoleError).toHaveBeenCalledWith(expect.any(TypeError));
  });

  it("initializes image and canvas elements, preserves correlationId, and destroys cleanly", () => {
    const { state, applyOptions, registerEvents, unregisterEvents, manager } = createHarness();
    const dotNet = createMockCropperComponentReceiver();

    // Attached HTMLImageElement with default template and default correlationId
    const options: any = {};
    manager.initCropper("img-id", createAttachedImageElement(), options, dotNet);
    expect(options.correlationId).toBe("img-id");
    expect(state.instances.has("img-id")).toBe(true);
    expect(applyOptions).toHaveBeenCalledWith("img-id", options);
    expect(registerEvents).toHaveBeenCalledWith("img-id", dotNet, "img-id");

    // Detached HTMLCanvasElement with custom template and explicit correlationId, no imageObject
    const canvas = document.createElement("canvas");
    const canvasOptions: any = {
      correlationId: "custom-corr",
      template:
        "<cropper-canvas><cropper-image></cropper-image><cropper-selection></cropper-selection></cropper-canvas>",
    };
    manager.initCropper("canvas-id", canvas, canvasOptions);
    expect(canvasOptions.correlationId).toBe("custom-corr");
    expect(hoisted.instances[1]?.template).toBe(canvasOptions.template);

    // Populate associated state maps and destroy
    state.instanceOptions.set("img-id", { zoomOnTouch: true, zoomOnWheel: true });
    state.zoomLimits.set("img-id", { minRatio: 0.5, maxRatio: 2 });
    state.zoomEventRatios.set("img-id", { oldRatio: 1, ratio: 1.5 });

    manager.destroy("img-id");
    expect(unregisterEvents).toHaveBeenCalledWith("img-id");
    expect(hoisted.instances[0]?.destroy).toHaveBeenCalledTimes(1);
    expect(state.instances.has("img-id")).toBe(false);
    expect(state.instanceOptions.has("img-id")).toBe(false);
    expect(state.zoomLimits.has("img-id")).toBe(false);
    expect(state.zoomEventRatios.has("img-id")).toBe(false);

    // Destroying missing id is a safe no-op
    manager.destroy("missing-id");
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

  it("tracks, executes, and clears per-instance pending timers", () => {
    vi.useFakeTimers();
    const { state, manager } = createHarness();

    const firstTask = vi.fn();
    const secondTask = vi.fn();
    const cancelledTask = vi.fn();

    // Schedule two timers on the same instance with staggered delays
    manager.scheduleInstanceTimeout("t-id", firstTask, 10);
    manager.scheduleInstanceTimeout("t-id", secondTask, 50);
    expect(state.pendingTimers.get("t-id")?.size).toBe(2);

    // First timer fires while second remains pending
    vi.advanceTimersByTime(10);
    expect(firstTask).toHaveBeenCalledTimes(1);
    expect(state.pendingTimers.get("t-id")?.size).toBe(1);

    // Second timer fires and deletes the empty timer set entry
    vi.advanceTimersByTime(40);
    expect(secondTask).toHaveBeenCalledTimes(1);
    expect(state.pendingTimers.has("t-id")).toBe(false);

    // Default delay timer cancelled by clearPendingTimers
    manager.scheduleInstanceTimeout("t-id", cancelledTask);
    expect(state.pendingTimers.get("t-id")?.size).toBe(1);
    manager.clearPendingTimers("t-id");
    expect(state.pendingTimers.has("t-id")).toBe(false);

    vi.runAllTimers();
    expect(cancelledTask).not.toHaveBeenCalled();

    // Clearing when no timers exist is a no-op
    manager.clearPendingTimers("no-timers");
  });
});
