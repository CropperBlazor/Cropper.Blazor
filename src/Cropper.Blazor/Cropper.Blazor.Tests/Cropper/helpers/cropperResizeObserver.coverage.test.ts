import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  observeCanvasElementResize,
  rescaleCropperElementsToCanvas,
  type ResizableCropperTargets,
} from "../../../Cropper.Blazor/Cropper/helpers/cropperResizeObserver";
import { stubAnimationFrame, stubResizeObserver } from "../../test-utils/mockBrowserApis";
import { patchCanvas, patchImage, patchSelection } from "../../test-utils/mockCropperJs";

describe("cropperResizeObserver coverage", () => {
  beforeEach(() => {
    document.body.innerHTML = "";
  });

  afterEach(() => {
    vi.restoreAllMocks();
  });

  it("rescales image and selection invertibly across non-uniform resize and supports cover/fill fallback, aspectRatio, precise, and $initialSelection", () => {
    const canvas = patchCanvas(document.createElement("cropper-canvas"));
    const image = patchImage(document.createElement("cropper-image"));
    const selection = patchSelection(document.createElement("cropper-selection"));

    Object.defineProperty(image, "offsetWidth", { configurable: true, value: 0 });
    Object.defineProperty(image, "offsetHeight", { configurable: true, value: 0 });
    image.$image.naturalWidth = 1600;
    image.$image.naturalHeight = 800;

    // 1. Round-trip invertibility: 800x400 -> 400x300 -> 800x400
    let currentMatrix = [0.5, 0, 0, 0.5, -400, -200];
    image.$getTransform.mockImplementation(() => [...currentMatrix]);
    image.$setTransform.mockImplementation((...args: number[] | [number[]]) => {
      currentMatrix = Array.isArray(args[0]) ? [...args[0]] : [...(args as number[])];
      return image;
    });

    selection.hidden = false;
    (selection as unknown as { precise: boolean }).precise = true;
    selection.aspectRatio = 2;
    selection.x = 200;
    selection.y = 100;
    selection.width = 400;
    selection.height = 200;
    (selection as unknown as { $initialSelection: unknown }).$initialSelection = {
      x: 200,
      y: 100,
      width: 400,
      height: 200,
    };

    rescaleCropperElementsToCanvas(
      { canvas: canvas as any, image: image as any, selections: [selection as any] },
      800,
      400,
      400,
      300,
    );
    expect(currentMatrix[0]).toBeCloseTo(0.25, 5);
    expect(selection.width).toBeCloseTo(200, 5);
    expect(selection.height).toBeCloseTo(100, 5);

    rescaleCropperElementsToCanvas(
      { canvas: canvas as any, image: image as any, selections: [selection as any] },
      400,
      300,
      800,
      400,
    );
    expect(currentMatrix[0]).toBeCloseTo(0.5, 5);
    expect(currentMatrix[4]).toBeCloseTo(-400, 5);
    expect(selection.width).toBeCloseTo(400, 5);
    expect(selection.height).toBeCloseTo(200, 5);

    // 2. minFit = "cover" with rejected $setTransform falls back to $center
    image.minFit = "cover";
    image.initialFit = "cover";
    image.$setTransform.mockImplementationOnce(() => image);
    image.$center.mockClear();
    rescaleCropperElementsToCanvas(
      { canvas: canvas as any, image: image as any, selections: [selection as any] },
      800,
      400,
      1000,
      400,
    );
    expect(image.$center).toHaveBeenCalledWith("cover");

    // 3. minFit = "fill" with null image fallback branch
    image.minFit = "fill";
    rescaleCropperElementsToCanvas(
      { canvas: canvas as any, image: null, selections: [selection as any] },
      1000,
      400,
      500,
      400,
    );
    expect(selection.$change).toHaveBeenCalled();
  });

  it("preserves user transform and skips $setTransform and $center on a no-op axis resize", () => {
    const canvas = patchCanvas(document.createElement("cropper-canvas"));
    const image = patchImage(document.createElement("cropper-image"));

    Object.defineProperty(image, "offsetWidth", { configurable: true, value: 1600 });
    Object.defineProperty(image, "offsetHeight", { configurable: true, value: 800 });

    const userTransform = [0.7, 0.2, -0.2, 0.7, -310, -140];
    image.$getTransform.mockReturnValue([...userTransform]);
    image.$setTransform.mockClear();
    image.$center.mockClear();

    rescaleCropperElementsToCanvas(
      { canvas, image, selections: [] } as unknown as ResizableCropperTargets,
      800,
      400,
      800,
      400,
    );

    expect(image.$setTransform).not.toHaveBeenCalled();
    expect(image.$center).not.toHaveBeenCalled();
    expect(image.$getTransform()).toEqual(userTransform);
  });

  it("returns undefined when ResizeObserver is unavailable and ignores mismatched canvas targets", () => {
    const canvas = patchCanvas(document.createElement("cropper-canvas"));
    const otherCanvas = patchCanvas(document.createElement("cropper-canvas"));
    const resizeObserver = stubResizeObserver();
    const raf = stubAnimationFrame();
    const stubbedResizeObserver = globalThis.ResizeObserver;

    try {
      (globalThis as { ResizeObserver?: typeof ResizeObserver }).ResizeObserver = undefined;
      expect(observeCanvasElementResize(canvas as any, () => undefined)).toBeUndefined();

      (globalThis as { ResizeObserver?: typeof ResizeObserver }).ResizeObserver =
        stubbedResizeObserver;

      const cleanup = observeCanvasElementResize(canvas as any, () => ({
        canvas: otherCanvas as any,
        image: null,
        selections: [],
      }));
      resizeObserver.triggerAll();
      raf.flushAll(0);
      cleanup?.();
    } finally {
      resizeObserver.restore();
      raf.restore();
    }
  });
});
