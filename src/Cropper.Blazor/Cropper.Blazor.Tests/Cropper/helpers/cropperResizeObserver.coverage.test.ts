import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  observeCanvasElementResize,
  rescaleCropperElementsToCanvas,
  type ResizableCropperTargets,
} from "../../../Cropper.Blazor/Cropper/helpers/cropperResizeObserver";
import {
  clampZoomRatioWithBounds,
  computeCenteredInitialFitMatrix,
  getCanvasFitScale,
  getImageFitZoomBounds,
} from "../../../Cropper.Blazor/Cropper/helpers/cropperZoomBounds";
import { stubAnimationFrame, stubResizeObserver } from "../../test-utils/mockBrowserApis";
import {
  assignElementRect,
  patchCanvas,
  patchImage,
  patchSelection,
} from "../../test-utils/mockCropperJs";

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

  it("computes fit zoom bounds for contain/cover/fill and handles missing or zero dimensions", () => {
    const canvas = patchCanvas(document.createElement("cropper-canvas"));
    const image = patchImage(document.createElement("cropper-image"));

    // Neither minFit nor maxFit set -> empty bounds
    expect(getImageFitZoomBounds(canvas as any, image as any)).toEqual({});

    // Zero canvas dimensions -> empty bounds
    image.minFit = "cover";
    assignElementRect(canvas, { width: 0, height: 200 });
    expect(getImageFitZoomBounds(canvas as any, image as any)).toEqual({});

    // Zero image dimensions -> empty bounds
    assignElementRect(canvas, { width: 300, height: 200 });
    Object.defineProperty(image, "offsetWidth", { configurable: true, value: 0 });
    Object.defineProperty(image, "offsetHeight", { configurable: true, value: 0 });
    image.$image.naturalWidth = 0;
    image.$image.naturalHeight = 0;
    expect(getImageFitZoomBounds(canvas as any, image as any)).toEqual({});

    // Natural dimensions fallback (640x320 inside 300x200): contain = 300/640 = 0.46875, cover = 200/320 = 0.625
    image.$image.naturalWidth = 640;
    image.$image.naturalHeight = 320;
    image.minFit = "cover";
    image.maxFit = "contain";
    expect(getImageFitZoomBounds(canvas as any, image as any)).toEqual({
      minFitRatio: 0.625,
      maxFitRatio: 0.46875,
    });

    // offsetWidth/offsetHeight take precedence; minFit="fill" uses cover, maxFit="fill" uses contain
    Object.defineProperty(image, "offsetWidth", { configurable: true, value: 600 });
    Object.defineProperty(image, "offsetHeight", { configurable: true, value: 400 });
    image.minFit = "fill";
    image.maxFit = "fill";
    expect(getImageFitZoomBounds(canvas as any, image as any)).toEqual({
      minFitRatio: getCanvasFitScale(300, 200, 600, 400, true),
      maxFitRatio: getCanvasFitScale(300, 200, 600, 400, false),
    });

    // minFit="contain" and maxFit="cover"
    image.minFit = "contain";
    image.maxFit = "cover";
    expect(getImageFitZoomBounds(canvas as any, image as any)).toEqual({
      minFitRatio: 0.5,
      maxFitRatio: 0.5,
    });

    // "none" resolves to 1 and "scale-down" resolves to min(contain, 1)
    image.minFit = "none";
    image.maxFit = "scale-down";
    expect(getImageFitZoomBounds(canvas as any, image as any)).toEqual({
      minFitRatio: 1,
      maxFitRatio: 0.5,
    });

    // Unsupported fit values resolve to undefined
    image.minFit = "unknown";
    image.maxFit = "";
    expect(getImageFitZoomBounds(canvas as any, image as any)).toEqual({
      minFitRatio: undefined,
      maxFitRatio: undefined,
    });

    // Only maxFit set exercises the !minFit && maxFit path
    image.minFit = "";
    image.maxFit = "contain";
    expect(getImageFitZoomBounds(canvas as any, image as any)).toEqual({
      minFitRatio: undefined,
      maxFitRatio: 0.5,
    });
  });

  it("computes centered initialFit matrix matching CropperImage.$center across fit/minFit/maxFit and border offsets", () => {
    const canvas = patchCanvas(document.createElement("cropper-canvas"));
    const image = patchImage(document.createElement("cropper-image"));
    assignElementRect(canvas, { left: 0, top: 0, width: 400, height: 200 });
    Object.defineProperty(canvas, "clientLeft", { configurable: true, value: 4 });
    Object.defineProperty(canvas, "clientTop", { configurable: true, value: 6 });
    Object.defineProperty(image, "offsetLeft", { configurable: true, value: 2 });
    Object.defineProperty(image, "offsetTop", { configurable: true, value: 3 });
    Object.defineProperty(image, "offsetWidth", { configurable: true, value: 200 });
    Object.defineProperty(image, "offsetHeight", { configurable: true, value: 200 });
    image.$image.naturalWidth = 0;
    image.$image.naturalHeight = 0;

    // 1. minFit="fill" + maxFit="fill" resolves to non-uniform fill [2, 0, 0, 1] and subtracts border/padding offsets
    image.initialFit = "contain";
    image.minFit = "fill";
    image.maxFit = "fill";
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      2, 0, 0, 1, 94, -9,
    ]);

    // 2. cover + maxFit="fill" resolves to fill
    image.initialFit = "cover";
    image.minFit = "";
    image.maxFit = "fill";
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      2, 0, 0, 1, 94, -9,
    ]);

    // 3. scale-down with maxFit="none" on smaller image resolves to "none" (scale 1)
    image.$image.naturalWidth = 100;
    image.$image.naturalHeight = 100;
    image.initialFit = "scale-down";
    image.minFit = "";
    image.maxFit = "none";
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      1, 0, 0, 1, 94, -9,
    ]);

    // 4. initialFit="none" with minFit="cover" on smaller image resolves to "cover"
    image.initialFit = "none";
    image.minFit = "cover";
    image.maxFit = "";
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      2, 0, 0, 2, 94, -9,
    ]);

    // 5. initialFit="none" with maxFit="contain" when width or height exceeds container resolves to "contain"
    image.$image.naturalWidth = 800;
    image.$image.naturalHeight = 400;
    image.initialFit = "none";
    image.minFit = "";
    image.maxFit = "contain";
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      1, 0, 0, 1, 94, -9,
    ]);
    image.$image.naturalWidth = 200;
    image.$image.naturalHeight = 400;
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      1, 0, 0, 1, 94, -9,
    ]);

    // 6. contain + minFit="none" overrides when EITHER dimension exceeds container (||),
    //    contain + maxFit="none" requires BOTH smaller (&&), while cover + maxFit="none" uses || and cover + minFit="none" uses &&
    Object.defineProperty(image, "offsetWidth", { configurable: true, value: 800 });
    Object.defineProperty(image, "offsetHeight", { configurable: true, value: 100 });
    image.$image.naturalWidth = 800;
    image.$image.naturalHeight = 100;
    image.initialFit = "contain";
    image.minFit = "none";
    image.maxFit = "";
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      1, 0, 0, 1, -206, 41,
    ]);
    image.$image.naturalWidth = 200;
    image.$image.naturalHeight = 400;
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      1, 0, 0, 1, -206, 41,
    ]);

    image.$image.naturalWidth = 800;
    image.$image.naturalHeight = 100;
    image.initialFit = "contain";
    image.minFit = "";
    image.maxFit = "none";
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      0.5, 0, 0, 0.5, -206, 41,
    ]);

    image.initialFit = "cover";
    image.minFit = "";
    image.maxFit = "none";
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      1, 0, 0, 1, -206, 41,
    ]);

    image.$image.naturalWidth = 800;
    image.$image.naturalHeight = 400;
    image.initialFit = "cover";
    image.minFit = "none";
    image.maxFit = "";
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      1, 0, 0, 1, -206, 41,
    ]);
    image.$image.naturalHeight = 100;
    expect(computeCenteredInitialFitMatrix(canvas as any, image as any)).toEqual([
      2, 0, 0, 2, -206, 41,
    ]);
  });

  it("clamps zoom ratios with user limits and fit bounds without deadlocking on conflicts", () => {
    // No limits or fit bounds -> returns input ratio unchanged
    expect(clampZoomRatioWithBounds(1.25)).toBe(1.25);

    // Inverted user limits are normalized before clamping
    expect(clampZoomRatioWithBounds(0.2, { minRatio: 2, maxRatio: 0.5 })).toBe(0.5);
    expect(clampZoomRatioWithBounds(3.0, { minRatio: 2, maxRatio: 0.5 })).toBe(2);

    // Non-conflicting intersection: max(minRatio, minFitRatio) and min(maxRatio, maxFitRatio)
    expect(
      clampZoomRatioWithBounds(0.4, { minRatio: 0.5, maxRatio: 2.0 }, { minFitRatio: 0.8 }),
    ).toBe(0.8);
    expect(
      clampZoomRatioWithBounds(1.8, { minRatio: 0.5, maxRatio: 2.0 }, { maxFitRatio: 1.5 }),
    ).toBe(1.5);
    expect(
      clampZoomRatioWithBounds(1.0, { minRatio: 0.5, maxRatio: 2.0 }, { minFitRatio: 0.8, maxFitRatio: 1.5 }),
    ).toBe(1.0);

    // Conflict: minFit="cover" (0.8) > user maxRatio (0.2) -> lands on feasible minFitRatio (0.8)
    expect(
      clampZoomRatioWithBounds(0.5, { maxRatio: 0.2 }, { minFitRatio: 0.8 }),
    ).toBe(0.8);
    expect(
      clampZoomRatioWithBounds(1.2, { minRatio: 0.1, maxRatio: 0.2 }, { minFitRatio: 0.8 }),
    ).toBe(0.8);

    // Conflict: maxFit="contain" (0.5) < user minRatio (2.0) -> lands on feasible maxFitRatio (0.5)
    expect(
      clampZoomRatioWithBounds(1.0, { minRatio: 2.0 }, { maxFitRatio: 0.5 }),
    ).toBe(0.5);
    expect(
      clampZoomRatioWithBounds(1.0, { minRatio: 2.0 }, { minFitRatio: 0.3, maxFitRatio: 0.5 }),
    ).toBe(0.5);
  });
});
