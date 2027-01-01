import { describe, expect, it, vi } from "vitest";
import type { CropperCanvas, CropperImage, CropperSelection } from "cropperjs";
import {
  captureSelectionActionContext,
  captureSelectionResizeAnchor,
  enforceSelectionChangeEventLimits,
  getSelectionAvailableBounds,
  hasExplicitInset,
  shouldClampSelectionPosition,
  shouldPreventImageChangeLeavingSelections,
} from "../../Cropper.Blazor/Cropper/helpers/cropperSelectionLimits";
import {
  isSelectionRectDifferent,
  mergeSelectionLimits,
  normalizeLimitRange,
  normalizePositiveLimit,
  normalizeSelectionLimits,
  reindexSelectionLimitsMap,
  resolveConstrainedSelectionRect,
  resolveConstrainedSelectionSize,
} from "../../Cropper.Blazor/Cropper/helpers/cropperSelectionLimitMath";
import type {
  SelectionLimits,
  SelectionRect,
  SelectionResizeAnchor,
} from "../../Cropper.Blazor/Cropper/cropperJsInterop.types";
import {
  assignElementRect,
  patchCanvas,
  patchImage,
  patchSelection,
} from "../test-utils/mockCropperJs";

describe("cropperSelectionLimits coverage", () => {
  function createAnchor(
    selection: CropperSelection,
    action: string,
    rect: SelectionRect = { x: 50, y: 40, width: 100, height: 80 },
  ): SelectionResizeAnchor {
    return {
      selection,
      action,
      left: rect.x,
      top: rect.y,
      right: rect.x + rect.width,
      bottom: rect.y + rect.height,
      centerX: rect.x + rect.width / 2,
      centerY: rect.y + rect.height / 2,
    };
  }

  it("normalizes positive limits and limit ranges including swapped and invalid inputs", () => {
      expect(normalizePositiveLimit(50)).toBe(50);
      expect(normalizePositiveLimit(0.25)).toBe(0.25);
      expect(normalizePositiveLimit(0)).toBeUndefined();
      expect(normalizePositiveLimit(-10)).toBeUndefined();
      expect(normalizePositiveLimit(Number.NaN)).toBeUndefined();
      expect(normalizePositiveLimit(Number.POSITIVE_INFINITY)).toBeUndefined();
      expect(normalizePositiveLimit(null)).toBeUndefined();
      expect(normalizePositiveLimit(undefined)).toBeUndefined();

      expect(normalizeLimitRange(20, 100)).toEqual([20, 100]);
      expect(normalizeLimitRange(100, 20)).toEqual([20, 100]);
      expect(normalizeLimitRange(20, 20)).toEqual([20, 20]);
      expect(normalizeLimitRange(20, null)).toEqual([20, undefined]);
      expect(normalizeLimitRange(undefined, 100)).toEqual([undefined, 100]);
      expect(normalizeLimitRange(0, -5)).toEqual([undefined, undefined]);
      expect(normalizeLimitRange(Number.NaN, undefined)).toEqual([undefined, undefined]);
    });

    it("normalizes and merges global and per-selection limits", () => {
      expect(normalizeSelectionLimits(null)).toBeUndefined();
      expect(normalizeSelectionLimits(undefined)).toBeUndefined();
      expect(normalizeSelectionLimits({ minWidth: 0, maxWidth: -10, minHeight: Number.NaN })).toBeUndefined();
      expect(
        normalizeSelectionLimits({
          minWidth: 40,
          maxWidth: 200,
          minHeight: -5,
          minAspectRatio: 0.5,
        }),
      ).toEqual({
        minWidth: 40,
        maxWidth: 200,
        minAspectRatio: 0.5,
      });

      expect(mergeSelectionLimits(undefined, undefined)).toBeUndefined();
      expect(
        mergeSelectionLimits(
          { minWidth: 50, maxWidth: 300, minHeight: 40, maxAspectRatio: 2 },
          { minWidth: 80, minHeight: null, maxHeight: 200, maxAspectRatio: 0 },
        ),
      ).toEqual({
        minWidth: 80,
        maxWidth: 300,
        minHeight: 40,
        maxHeight: 200,
      });
    });

    it("re-indexes selection limits map on removal", () => {
      expect(() => reindexSelectionLimitsMap(undefined, 0)).not.toThrow();

      const emptyMap = new Map<number, SelectionLimits>();
      reindexSelectionLimitsMap(emptyMap, 0);
      expect(emptyMap.size).toBe(0);

      const limitsMap = new Map<number, SelectionLimits>([
        [0, { minWidth: 10 }],
        [1, { minWidth: 20 }],
        [2, { minWidth: 30 }],
        [4, { minWidth: 50 }],
      ]);
      reindexSelectionLimitsMap(limitsMap, 1);

      expect(Array.from(limitsMap.entries())).toEqual([
        [0, { minWidth: 10 }],
        [1, { minWidth: 30 }],
        [3, { minWidth: 50 }],
      ]);
    });

    it("handles non-resize actions, DOM target selection, fallback selection, and null targets", () => {
      const fallback = patchSelection(document.createElement("cropper-selection"));
      fallback.x = 10;
      fallback.y = 20;
      fallback.width = 100;
      fallback.height = 60;

      // Missing detail or non-string / non-resize action
      expect(captureSelectionResizeAnchor(undefined, fallback as unknown as CropperSelection)).toBeNull();
      expect(captureSelectionResizeAnchor({ action: 123 }, fallback as unknown as CropperSelection)).toBeNull();
      expect(captureSelectionResizeAnchor({ action: "move" }, fallback as unknown as CropperSelection)).toBeNull();

      // DOM target inside a specific <cropper-selection>
      const targetSelection = patchSelection(document.createElement("cropper-selection"));
      targetSelection.x = 30;
      targetSelection.y = 40;
      targetSelection.width = 80;
      targetSelection.height = 50;
      const handle = document.createElement("cropper-handle");
      targetSelection.appendChild(handle);

      expect(
        captureSelectionResizeAnchor(
          { action: "se-resize", relatedEvent: { target: handle } },
          fallback as unknown as CropperSelection,
        ),
      ).toEqual({
        selection: targetSelection,
        action: "se-resize",
        left: 30,
        top: 40,
        right: 110,
        bottom: 90,
        centerX: 70,
        centerY: 65,
      });

      // Element target outside any selection falls back to fallbackSelection
      const outsideDiv = document.createElement("div");
      expect(
        captureSelectionResizeAnchor(
          { action: "nw-resize", relatedEvent: { target: outsideDiv } },
          fallback as unknown as CropperSelection,
        ),
      ).toEqual({
        selection: fallback,
        action: "nw-resize",
        left: 10,
        top: 20,
        right: 110,
        bottom: 80,
        centerX: 60,
        centerY: 50,
      });

      // Non-Element target falls back to fallbackSelection
      expect(
        captureSelectionResizeAnchor(
          { action: "e-resize", relatedEvent: { target: window } },
          fallback as unknown as CropperSelection,
        )?.selection,
      ).toBe(fallback);

      // Null fallback with no target selection returns null
      expect(
        captureSelectionResizeAnchor({ action: "n-resize", relatedEvent: { target: null } }, null),
      ).toBeNull();

      // Passing canvas and image caches bounds on the resize anchor
      const canvas = patchCanvas(document.createElement("cropper-canvas"));
      const image = patchImage(document.createElement("cropper-image"));
      Object.defineProperty(canvas, "offsetWidth", { configurable: true, value: 320 });
      Object.defineProperty(canvas, "offsetHeight", { configurable: true, value: 240 });
      const cachedAnchor = captureSelectionResizeAnchor(
        { action: "se-resize", relatedEvent: { target: handle } },
        fallback as unknown as CropperSelection,
        canvas as unknown as CropperCanvas,
        image as unknown as CropperImage,
      );
      expect(cachedAnchor?.bounds).toEqual({ minX: 0, minY: 0, maxWidth: 320, maxHeight: 240 });
    });

    it("computes bounds for zero canvas, offsetWidth fallback, auto inset, and explicit inset image intersections", () => {
      const canvas = patchCanvas(document.createElement("cropper-canvas"));
      const image = patchImage(document.createElement("cropper-image"));
      const selection = patchSelection(document.createElement("cropper-selection"));

      expect(hasExplicitInset(undefined)).toBe(false);
      expect(hasExplicitInset("")).toBe(false);
      expect(hasExplicitInset("auto")).toBe(false);
      expect(hasExplicitInset("0px")).toBe(true);

      // Zero canvas size -> empty bounds
      Object.defineProperty(canvas, "offsetWidth", { configurable: true, value: 0 });
      Object.defineProperty(canvas, "offsetHeight", { configurable: true, value: 0 });
      assignElementRect(canvas, { left: 0, top: 0, width: 0, height: 0 });
      expect(
        getSelectionAvailableBounds(
          canvas as unknown as CropperCanvas,
          image as unknown as CropperImage,
        ),
      ).toEqual({});

      // offsetWidth === 0 falls back to getBoundingClientRect() (unrestricted)
      assignElementRect(canvas, { left: 10, top: 20, width: 300, height: 200 });
      assignElementRect(image, { left: 60, top: 50, width: 100, height: 100 });
      expect(
        getSelectionAvailableBounds(
          canvas as unknown as CropperCanvas,
          image as unknown as CropperImage,
        ),
      ).toEqual({ minX: 0, minY: 0, maxWidth: 300, maxHeight: 200 });

      // Positive offsetWidth/offsetHeight skips getBoundingClientRect() when restrictToImage is false
      Object.defineProperty(canvas, "offsetWidth", { configurable: true, value: 400 });
      Object.defineProperty(canvas, "offsetHeight", { configurable: true, value: 250 });
      const rectSpy = vi.spyOn(canvas, "getBoundingClientRect");
      expect(
        getSelectionAvailableBounds(
          canvas as unknown as CropperCanvas,
          image as unknown as CropperImage,
        ),
      ).toEqual({ minX: 0, minY: 0, maxWidth: 400, maxHeight: 250 });
      expect(rectSpy).not.toHaveBeenCalled();
      rectSpy.mockRestore();

      // restrictToImage=true with overlapping image rect returns clamped intersection
      assignElementRect(canvas, { left: 50, top: 30, width: 400, height: 250 });
      assignElementRect(image, { left: 100, top: 60, width: 300, height: 200 });
      expect(
        getSelectionAvailableBounds(
          canvas as unknown as CropperCanvas,
          image as unknown as CropperImage,
          true,
        ),
      ).toEqual({ minX: 50, minY: 30, maxWidth: 300, maxHeight: 200 });

      // restrictToImage=true with offsetWidth=0 falls back to canvasRect dimensions
      Object.defineProperty(canvas, "offsetWidth", { configurable: true, value: 0 });
      Object.defineProperty(canvas, "offsetHeight", { configurable: true, value: 0 });
      expect(
        getSelectionAvailableBounds(
          canvas as unknown as CropperCanvas,
          image as unknown as CropperImage,
          true,
        ),
      ).toEqual({ minX: 50, minY: 30, maxWidth: 300, maxHeight: 200 });
      Object.defineProperty(canvas, "offsetWidth", { configurable: true, value: 400 });
      Object.defineProperty(canvas, "offsetHeight", { configurable: true, value: 250 });

      // restrictToImage=true with zero image rect falls back to full canvas bounds
      assignElementRect(image, { left: 100, top: 60, width: 0, height: 0 });
      expect(
        getSelectionAvailableBounds(
          canvas as unknown as CropperCanvas,
          image as unknown as CropperImage,
          true,
        ),
      ).toEqual({ minX: 0, minY: 0, maxWidth: 400, maxHeight: 250 });

      // restrictToImage=true with non-overlapping image rect falls back to full canvas bounds
      assignElementRect(image, { left: 600, top: 500, width: 100, height: 100 });
      expect(
        getSelectionAvailableBounds(
          canvas as unknown as CropperCanvas,
          image as unknown as CropperImage,
          true,
        ),
      ).toEqual({ minX: 0, minY: 0, maxWidth: 400, maxHeight: 250 });

      // captureSelectionActionContext returns null for non-selection actions and caches bounds for selection actions
      const parts = {
        canvas: canvas as unknown as CropperCanvas,
        image: image as unknown as CropperImage,
        selection: selection as unknown as CropperSelection,
      };
      expect(captureSelectionActionContext({ action: "move" }, undefined)).toBeNull();
      expect(captureSelectionActionContext({ action: "none" }, parts, false, true)).toBeNull();
      expect(captureSelectionActionContext({ action: "move" }, parts, false, true)).toBeNull();
      assignElementRect(image, { left: 100, top: 60, width: 300, height: 200 });
      const selectContext = captureSelectionActionContext({ action: "select" }, parts, false, true);
      expect(selectContext?.anchor).toBeNull();
      expect(selectContext?.bounds).toEqual({ minX: 50, minY: 30, maxWidth: 300, maxHeight: 200 });
      const moveContext = captureSelectionActionContext({ action: "move" }, parts, true, true);
      expect(moveContext?.anchor).toBeNull();
      expect(moveContext?.bounds).toEqual({ minX: 50, minY: 30, maxWidth: 300, maxHeight: 200 });

      // enforceSelectionChangeEventLimits reuses cachedBounds without recomputing getBoundingClientRect
      const cachedMoveEvent = new CustomEvent("change", {
        cancelable: true,
        detail: { x: 0, y: 0, width: 80, height: 60 },
      });
      const applyCached = vi.fn();
      const imageRectSpy = vi.spyOn(image, "getBoundingClientRect");
      enforceSelectionChangeEventLimits({
        event: cachedMoveEvent,
        canvas: canvas as unknown as CropperCanvas,
        image: image as unknown as CropperImage,
        selection: selection as unknown as CropperSelection,
        limits: {},
        activeResizeAnchor: null,
        applyClampedSelection: applyCached,
        restrictToImage: true,
        cachedBounds: moveContext?.bounds,
      });
      expect(imageRectSpy).not.toHaveBeenCalled();
      expect(applyCached).toHaveBeenCalledWith(
        selection,
        expect.objectContaining({ x: 50, y: 30 }),
      );
      imageRectSpy.mockRestore();
    });

    it("resolves fixed aspect ratio sizes across unbounded, clamped, and conflicting bounds", () => {
      // Unbounded max with minWidth/minHeight
      expect(
        resolveConstrainedSelectionSize(40, 20, { minWidth: 80, minHeight: 50 }, 2),
      ).toEqual({ width: 100, height: 50 });

      // Clamped by maxWidth and maxHeight
      expect(
        resolveConstrainedSelectionSize(
          300,
          150,
          { minWidth: 50, maxWidth: 220, minHeight: 40, maxHeight: 90 },
          2,
        ),
      ).toEqual({ width: 180, height: 90 });

      // Conflicting fixed-ratio bounds (wLo > wHi): minWidth=200 > maxHeight*ratio=100 -> falls back to wHi
      expect(
        resolveConstrainedSelectionSize(150, 75, { minWidth: 200, maxHeight: 50 }, 2),
      ).toEqual({ width: 100, height: 50 });

      // Bounds maxWidth smaller than minWidth clamps effMin to effMax
      expect(
        resolveConstrainedSelectionSize(
          150,
          150,
          { minWidth: 300 },
          1,
          { maxWidth: 120, maxHeight: 120 },
        ),
      ).toEqual({ width: 120, height: 120 });
    });

    it("resolves free aspect ratio sizes with and without ratio bounds and both axis preferences", () => {
      // No aspect ratio bounds -> pure axis clamp
      expect(
        resolveConstrainedSelectionSize(50, 300, { minWidth: 80, maxHeight: 200 }, Number.NaN),
      ).toEqual({ width: 80, height: 200 });

      // Already within min/max aspect ratio -> unchanged after axis clamp
      expect(
        resolveConstrainedSelectionSize(
          150,
          100,
          { minAspectRatio: 1, maxAspectRatio: 2 },
          undefined,
        ),
      ).toEqual({ width: 150, height: 100 });

      // Below minAspectRatio with preferHeightAxis=false (e.g. e-resize / se-resize) adjusts width
      expect(
        resolveConstrainedSelectionSize(50, 100, { minAspectRatio: 1.5 }, null, undefined, false),
      ).toEqual({ width: 150, height: 100 });

      // Above maxAspectRatio with preferHeightAxis=true (e.g. n-resize / s-resize) and unbounded max
      expect(
        resolveConstrainedSelectionSize(200, 50, { maxAspectRatio: 2 }, null, undefined, true),
      ).toEqual({ width: 200, height: 100 });

      // preferHeightAxis=true with bounded maxWidth/maxHeight
      expect(
        resolveConstrainedSelectionSize(
          200,
          40,
          { maxWidth: 180, maxHeight: 100, maxAspectRatio: 1.5 },
          null,
          undefined,
          true,
        ),
      ).toEqual({ width: 150, height: 100 });

      // Box-infeasible requested ratio (minAspectRatio=4 impossible in maxWidth=100, minHeight=50 -> feasibleRatio=2)
      expect(
        resolveConstrainedSelectionSize(
          80,
          60,
          { maxWidth: 100, minHeight: 50, minAspectRatio: 4 },
          null,
        ),
      ).toEqual({ width: 100, height: 50 });

      // Extreme box where boxMaxRatio < MIN_POSITIVE_RATIO triggers freeWLo > freeWHi fallback
      const extreme = resolveConstrainedSelectionSize(
        1,
        20000,
        { maxWidth: 1, minHeight: 20000, minAspectRatio: 1 },
        null,
        undefined,
        false,
      );
      expect(extreme.width).toBe(1);
      expect(extreme.height).toBeCloseTo(10000);
    });

    it("handles unchanged fast-path, precise vs rounded mode, and all 8 resize handles", () => {
      const selection = patchSelection(document.createElement("cropper-selection")) as unknown as CropperSelection;
      const current: SelectionRect = { x: 50, y: 40, width: 100, height: 80 };

      // Fast-path unchanged
      expect(
        resolveConstrainedSelectionRect({
          proposed: { x: 50, y: 40, width: 100, height: 80 },
          current,
          limits: { minWidth: 50, maxWidth: 200, minHeight: 40, maxHeight: 200 },
          fixedAspectRatio: Number.NaN,
          precise: false,
          resizeAroundCenter: false,
        }),
      ).toEqual({ x: 50, y: 40, width: 100, height: 80, changed: false });

      // All 8 resize handles: n, s, e, w, ne, nw, se, sw
      const handleCases: Array<{
        action: string;
        proposed: SelectionRect;
        expected: Partial<SelectionRect>;
      }> = [
        // n-resize anchors bottom (120) and centerX (100)
        {
          action: "n-resize",
          proposed: { x: 50, y: 100, width: 100, height: 20 },
          expected: { x: 50, y: 70, width: 100, height: 50 },
        },
        // s-resize anchors top (40) and centerX (100)
        {
          action: "s-resize",
          proposed: { x: 50, y: 40, width: 100, height: 20 },
          expected: { x: 50, y: 40, width: 100, height: 50 },
        },
        // e-resize anchors left (50) and centerY (80)
        {
          action: "e-resize",
          proposed: { x: 50, y: 40, width: 20, height: 80 },
          expected: { x: 50, y: 40, width: 60, height: 80 },
        },
        // w-resize anchors right (150) and centerY (80)
        {
          action: "w-resize",
          proposed: { x: 130, y: 40, width: 20, height: 80 },
          expected: { x: 90, y: 40, width: 60, height: 80 },
        },
        // ne-resize anchors left (50) and bottom (120)
        {
          action: "ne-resize",
          proposed: { x: 50, y: 100, width: 20, height: 20 },
          expected: { x: 50, y: 70, width: 60, height: 50 },
        },
        // nw-resize anchors right (150) and bottom (120)
        {
          action: "nw-resize",
          proposed: { x: 130, y: 100, width: 20, height: 20 },
          expected: { x: 90, y: 70, width: 60, height: 50 },
        },
        // se-resize anchors left (50) and top (40)
        {
          action: "se-resize",
          proposed: { x: 50, y: 40, width: 20, height: 20 },
          expected: { x: 50, y: 40, width: 60, height: 50 },
        },
        // sw-resize anchors right (150) and top (40)
        {
          action: "sw-resize",
          proposed: { x: 130, y: 40, width: 20, height: 20 },
          expected: { x: 90, y: 40, width: 60, height: 50 },
        },
      ];

      for (const testCase of handleCases) {
        const result = resolveConstrainedSelectionRect({
          proposed: testCase.proposed,
          current,
          limits: { minWidth: 60, minHeight: 50 },
          fixedAspectRatio: Number.NaN,
          precise: false,
          resizeAroundCenter: false,
          resizeAnchor: createAnchor(selection, testCase.action, current),
        });
        expect(result).toEqual({ ...testCase.expected, changed: true });
      }

      // resizeAroundCenter preserves centerX & centerY; precise=true keeps decimals
      const centered = resolveConstrainedSelectionRect({
        proposed: { x: 80, y: 60, width: 40, height: 40 },
        current,
        limits: { minWidth: 60.5, minHeight: 50.5 },
        fixedAspectRatio: Number.NaN,
        precise: true,
        resizeAroundCenter: true,
        resizeAnchor: createAnchor(selection, "se-resize", current),
      });
      expect(centered).toEqual({
        x: 69.75,
        y: 54.75,
        width: 60.5,
        height: 50.5,
        changed: true,
      });
    });

    it("detects horizontal and vertical drag inversion across opposite anchor edges", () => {
      const selection = patchSelection(document.createElement("cropper-selection")) as unknown as CropperSelection;
      const current: SelectionRect = { x: 50, y: 40, width: 100, height: 80 };

      // West handle dragged past anchor right (150) -> inverted horizontally
      const westInverted = resolveConstrainedSelectionRect({
        proposed: { x: 150, y: 40, width: 90, height: 80 },
        current,
        limits: { minWidth: 60, minHeight: 50 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
        resizeAnchor: createAnchor(selection, "w-resize", current),
      });
      expect(westInverted).toEqual({ x: 90, y: 40, width: 60, height: 80, changed: true });

      // East handle dragged past anchor left (50) -> inverted horizontally
      const eastInverted = resolveConstrainedSelectionRect({
        proposed: { x: -40, y: 40, width: 90, height: 80 },
        current,
        limits: { minWidth: 60, minHeight: 50 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
        resizeAnchor: createAnchor(selection, "e-resize", current),
      });
      expect(eastInverted).toEqual({ x: 50, y: 40, width: 60, height: 80, changed: true });

      // North handle dragged past anchor bottom (120) -> inverted vertically
      const northInverted = resolveConstrainedSelectionRect({
        proposed: { x: 50, y: 120, width: 100, height: 90 },
        current,
        limits: { minWidth: 60, minHeight: 50 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
        resizeAnchor: createAnchor(selection, "n-resize", current),
      });
      expect(northInverted).toEqual({ x: 50, y: 70, width: 100, height: 50, changed: true });

      // South handle dragged past anchor top (40) -> inverted vertically
      const southInverted = resolveConstrainedSelectionRect({
        proposed: { x: 50, y: -50, width: 100, height: 90 },
        current,
        limits: { minWidth: 60, minHeight: 50 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
        resizeAnchor: createAnchor(selection, "s-resize", current),
      });
      expect(southInverted).toEqual({ x: 50, y: 40, width: 100, height: 50, changed: true });

      // Fixed aspectRatio=2 with only minHeight=50 enforces horizontal inversion too (min width = 100)
      const fixedRatioHorizontalInverted = resolveConstrainedSelectionRect({
        proposed: { x: 160, y: 40, width: 140, height: 70 },
        current: { x: 50, y: 40, width: 100, height: 50 },
        limits: { minHeight: 50 },
        fixedAspectRatio: 2,
        precise: false,
        resizeAroundCenter: false,
        resizeAnchor: createAnchor(selection, "w-resize", { x: 50, y: 40, width: 100, height: 50 }),
      });
      expect(fixedRatioHorizontalInverted).toEqual({
        x: 50,
        y: 40,
        width: 100,
        height: 50,
        changed: true,
      });

      // Fixed aspectRatio=2 with only minWidth=80 enforces vertical inversion (min height = 40)
      const fixedRatioVerticalInverted = resolveConstrainedSelectionRect({
        proposed: { x: 50, y: -60, width: 160, height: 80 },
        current: { x: 50, y: 40, width: 100, height: 50 },
        limits: { minWidth: 80 },
        fixedAspectRatio: 2,
        precise: false,
        resizeAroundCenter: false,
        resizeAnchor: createAnchor(selection, "s-resize", { x: 50, y: 40, width: 100, height: 50 }),
      });
      expect(fixedRatioVerticalInverted).toEqual({
        x: 60,
        y: 40,
        width: 80,
        height: 40,
        changed: true,
      });
    });

    it("infers anchored edges without a resizeAnchor and clamps position to bounds when enabled", () => {
      const current: SelectionRect = { x: 50, y: 40, width: 100, height: 80 };

      // Right/bottom edge preserved (no anchor)
      const rightBottomAnchored = resolveConstrainedSelectionRect({
        proposed: { x: 130, y: 100, width: 20, height: 20 },
        current,
        limits: { minWidth: 60, minHeight: 50 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
      });
      expect(rightBottomAnchored).toEqual({ x: 90, y: 70, width: 60, height: 50, changed: true });

      // Center preserved (e.g., selection zoom without anchor)
      const centerInferred = resolveConstrainedSelectionRect({
        proposed: { x: 80, y: 65, width: 40, height: 30 },
        current,
        limits: { minWidth: 60, minHeight: 50 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
      });
      expect(centerInferred).toEqual({ x: 70, y: 55, width: 60, height: 50, changed: true });

      // Left/top edge fallback when neither end nor center matches
      const leftTopFallback = resolveConstrainedSelectionRect({
        proposed: { x: 10, y: 10, width: 20, height: 20 },
        current,
        limits: { minWidth: 60, minHeight: 50 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
      });
      expect(leftTopFallback).toEqual({ x: 10, y: 10, width: 60, height: 50, changed: true });

      // clampPositionToBounds = true with explicit minX/minY vs default 0 and missing bounds
      const clampedWithMin = resolveConstrainedSelectionRect({
        proposed: { x: 260, y: 180, width: 20, height: 20 },
        current,
        limits: { minWidth: 80, minHeight: 60 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
        bounds: { minX: 10, minY: 20, maxWidth: 200, maxHeight: 150 },
        clampPositionToBounds: true,
      });
      expect(clampedWithMin).toEqual({ x: 130, y: 110, width: 80, height: 60, changed: true });

      const clampedWithDefaultMin = resolveConstrainedSelectionRect({
        proposed: { x: -20, y: -10, width: 20, height: 20 },
        current,
        limits: { minWidth: 80, minHeight: 60 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
        bounds: { maxWidth: 200, maxHeight: 150 },
        clampPositionToBounds: true,
      });
      expect(clampedWithDefaultMin).toEqual({ x: 0, y: 0, width: 80, height: 60, changed: true });

      const clampedWithoutBounds = resolveConstrainedSelectionRect({
        proposed: { x: -20, y: -10, width: 20, height: 20 },
        current,
        limits: { minWidth: 80, minHeight: 60 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
        bounds: {},
        clampPositionToBounds: true,
      });
      expect(clampedWithoutBounds).toEqual({ x: -20, y: -10, width: 80, height: 60, changed: true });
    });

    it("compares rects across all four coordinates with epsilon tolerance", () => {
      const base: SelectionRect = { x: 10, y: 20, width: 100, height: 80 };
      expect(isSelectionRectDifferent(base, { x: 10.01, y: 20.01, width: 100.01, height: 80.01 })).toBe(
        false,
      );
      expect(isSelectionRectDifferent(base, { ...base, x: 11 })).toBe(true);
      expect(isSelectionRectDifferent(base, { ...base, y: 21 })).toBe(true);
      expect(isSelectionRectDifferent(base, { ...base, width: 101 })).toBe(true);
      expect(isSelectionRectDifferent(base, { ...base, height: 81 })).toBe(true);
    });

    it("enforces selection change event limits across no-op, hard-stop, snap, and fallback paths", () => {
      const canvas = patchCanvas(document.createElement("cropper-canvas"));
      const image = patchImage(document.createElement("cropper-image"));
      const selection = patchSelection(document.createElement("cropper-selection"));
      const otherSelection = patchSelection(document.createElement("cropper-selection"));
      selection.x = 20;
      selection.y = 30;
      selection.width = 100;
      selection.height = 80;

      const applyClampedSelection = vi.fn();

      // 0. Already defaultPrevented event -> early return without calling applyClampedSelection
      const preventedEvent = new CustomEvent("change", {
        cancelable: true,
        detail: { x: 20, y: 30, width: 10, height: 10 },
      });
      preventedEvent.preventDefault();
      enforceSelectionChangeEventLimits({
        event: preventedEvent,
        canvas: canvas as unknown as CropperCanvas,
        image: image as unknown as CropperImage,
        selection: selection as unknown as CropperSelection,
        limits: { minWidth: 60 },
        activeResizeAnchor: null,
        applyClampedSelection,
      });
      expect(applyClampedSelection).not.toHaveBeenCalled();

      // 1. Missing/invalid/zero detail -> no-op
      for (const detail of [undefined, { width: Number.NaN, height: 50 }, { width: 50, height: Number.NaN }, { width: 0, height: 0 }]) {
        const event = new CustomEvent("change", { cancelable: true, detail });
        enforceSelectionChangeEventLimits({
          event,
          canvas: canvas as unknown as CropperCanvas,
          image: image as unknown as CropperImage,
          selection: selection as unknown as CropperSelection,
          limits: { minWidth: 60 },
          activeResizeAnchor: null,
          applyClampedSelection,
        });
        expect(event.defaultPrevented).toBe(false);
      }

      // 2. Pure move (unchanged width/height and mismatched/null anchor) -> no-op
      const moveEvent = new CustomEvent("change", {
        cancelable: true,
        detail: { x: 40, y: 50, width: 100, height: 80 },
      });
      enforceSelectionChangeEventLimits({
        event: moveEvent,
        canvas: canvas as unknown as CropperCanvas,
        image: image as unknown as CropperImage,
        selection: selection as unknown as CropperSelection,
        limits: { minWidth: 60 },
        activeResizeAnchor: createAnchor(otherSelection as unknown as CropperSelection, "e-resize"),
        applyClampedSelection,
      });
      expect(moveEvent.defaultPrevented).toBe(false);

      // 3. Within limits -> unchanged fast-path no-op
      const withinLimitsEvent = new CustomEvent("change", {
        cancelable: true,
        detail: { x: 20, y: 30, width: 120, height: 90 },
      });
      enforceSelectionChangeEventLimits({
        event: withinLimitsEvent,
        canvas: canvas as unknown as CropperCanvas,
        image: image as unknown as CropperImage,
        selection: selection as unknown as CropperSelection,
        limits: { minWidth: 60, maxWidth: 200 },
        activeResizeAnchor: null,
        applyClampedSelection,
      });
      expect(withinLimitsEvent.defaultPrevented).toBe(false);

      // 4. Hard-stop when selection is already at the exact boundary (0 applyClampedSelection calls)
      selection.width = 60;
      selection.height = 80;
      const hardStopEvent = new CustomEvent("change", {
        cancelable: true,
        detail: { x: 20, y: 30, width: 40, height: 80 },
      });
      const stopImmediateSpy = vi.spyOn(hardStopEvent, "stopImmediatePropagation");
      enforceSelectionChangeEventLimits({
        event: hardStopEvent,
        canvas: canvas as unknown as CropperCanvas,
        image: image as unknown as CropperImage,
        selection: selection as unknown as CropperSelection,
        limits: { minWidth: 60 },
        activeResizeAnchor: createAnchor(selection as unknown as CropperSelection, "e-resize", {
          x: 20,
          y: 30,
          width: 60,
          height: 80,
        }),
        applyClampedSelection,
      });
      expect(hardStopEvent.defaultPrevented).toBe(true);
      expect(stopImmediateSpy).toHaveBeenCalledTimes(1);
      expect(applyClampedSelection).not.toHaveBeenCalled();

      // 5. Boundary snap when fast drag jumps past limit + detail.x/y omitted fallback
      selection.width = 100;
      selection.height = 80;
      const snapEvent = new CustomEvent("change", {
        cancelable: true,
        detail: { width: 30, height: 80 },
      });
      enforceSelectionChangeEventLimits({
        event: snapEvent,
        canvas: canvas as unknown as CropperCanvas,
        image: image as unknown as CropperImage,
        selection: selection as unknown as CropperSelection,
        limits: { minWidth: 60 },
        activeResizeAnchor: createAnchor(selection as unknown as CropperSelection, "e-resize", {
          x: 20,
          y: 30,
          width: 100,
          height: 80,
        }),
        applyClampedSelection,
      });
      expect(snapEvent.defaultPrevented).toBe(true);
      expect(applyClampedSelection).toHaveBeenCalledWith(selection, {
        x: 20,
        y: 30,
        width: 60,
        height: 80,
        changed: true,
      });

      // 6. Cached bounds on anchor and explicit minInset clamp position inside bounds
      applyClampedSelection.mockClear();
      selection.minInset = "0px";
      selection.maxInset = "auto";
      const cachedAnchor = {
        ...createAnchor(selection as unknown as CropperSelection, "e-resize", {
          x: 20,
          y: 30,
          width: 100,
          height: 80,
        }),
        bounds: { minX: 0, minY: 0, maxWidth: 100, maxHeight: 100 },
      };
      const insetSnapEvent = new CustomEvent("change", {
        cancelable: true,
        detail: { x: 80, y: 30, width: 30, height: 80 },
      });
      enforceSelectionChangeEventLimits({
        event: insetSnapEvent,
        canvas: canvas as unknown as CropperCanvas,
        image: image as unknown as CropperImage,
        selection: selection as unknown as CropperSelection,
        limits: { minWidth: 60 },
        activeResizeAnchor: cachedAnchor,
        applyClampedSelection,
      });
      expect(insetSnapEvent.defaultPrevented).toBe(true);
      expect(applyClampedSelection).toHaveBeenCalled();

      // 7. Directional resize bounds (east/west/north/south/center), pure-move position clamping, view-mode attributes, and off-center zoom pivot hard-stop
      const directionalBase: SelectionRect = { x: 40, y: 30, width: 100, height: 80 };
      const eastClamped = resolveConstrainedSelectionRect({
        proposed: { x: 40, y: 30, width: 200, height: 80 },
        current: directionalBase,
        limits: { maxWidth: 300 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
        resizeAnchor: createAnchor(selection as unknown as CropperSelection, "e-resize", directionalBase),
        bounds: { maxWidth: 180, maxHeight: 150 },
        clampPositionToBounds: true,
      });
      expect(eastClamped).toEqual({ x: 40, y: 30, width: 140, height: 80, changed: true });

      const nwClamped = resolveConstrainedSelectionRect({
        proposed: { x: -30, y: -20, width: 200, height: 150 },
        current: directionalBase,
        limits: { maxWidth: 300 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
        resizeAnchor: createAnchor(selection as unknown as CropperSelection, "nw-resize", directionalBase),
        bounds: { minX: 10, minY: 10, maxWidth: 180, maxHeight: 150 },
        clampPositionToBounds: true,
      });
      expect(nwClamped).toEqual({ x: 10, y: 10, width: 130, height: 100, changed: true });

      const centerBounded = resolveConstrainedSelectionRect({
        proposed: { x: 0, y: 0, width: 200, height: 160 },
        current: directionalBase,
        limits: { maxWidth: 300 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: true,
        resizeAnchor: createAnchor(selection as unknown as CropperSelection, "se-resize", directionalBase),
        bounds: { minX: 0, minY: 0, maxWidth: 200, maxHeight: 200 },
        clampPositionToBounds: true,
      });
      expect(centerBounded.width).toBe(180);
      expect(centerBounded.height).toBe(140);

      // Position-only move when size is unchanged: unchanged inside bounds vs clamped outside bounds
      const moveInside = resolveConstrainedSelectionRect({
        proposed: { x: 20, y: 20, width: 100, height: 80 },
        current: directionalBase,
        limits: { minWidth: 60 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
        bounds: { minX: 0, minY: 0, maxWidth: 200, maxHeight: 200 },
        clampPositionToBounds: true,
      });
      expect(moveInside.changed).toBe(false);

      const moveOutside = resolveConstrainedSelectionRect({
        proposed: { x: 150, y: 160, width: 100, height: 80 },
        current: directionalBase,
        limits: { minWidth: 60 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
        bounds: { minX: 0, minY: 0, maxWidth: 200, maxHeight: 200 },
        clampPositionToBounds: true,
      });
      expect(moveOutside).toEqual({ x: 100, y: 120, width: 100, height: 80, changed: true });

      // Off-center pointer wheel zoom at maxWidth hard-stop keeps (x, y) stationary
      const atLimit: SelectionRect = { x: 50, y: 40, width: 160, height: 120 };
      const wheelAtMax = resolveConstrainedSelectionRect({
        proposed: { x: 46, y: 37, width: 176, height: 132 },
        current: atLimit,
        limits: { maxWidth: 160, maxHeight: 120 },
        fixedAspectRatio: Number.NaN,
        precise: false,
        resizeAroundCenter: false,
      });
      expect(wheelAtMax).toEqual({ x: 50, y: 40, width: 160, height: 120, changed: true });

      // Explicit minInset activates position clamping even when size is unchanged
      selection.minInset = "0";
      selection.maxInset = "auto";
      applyClampedSelection.mockClear();
      const insetMoveOut = new CustomEvent("change", {
        cancelable: true,
        detail: { x: -25, y: -15, width: selection.width, height: selection.height },
      });
      enforceSelectionChangeEventLimits({
        event: insetMoveOut,
        canvas: canvas as unknown as CropperCanvas,
        image: image as unknown as CropperImage,
        selection: selection as unknown as CropperSelection,
        limits: { minWidth: 40 },
        activeResizeAnchor: null,
        applyClampedSelection,
      });
      expect(insetMoveOut.defaultPrevented).toBe(true);

      // restrictToImage = true clamps selection to image/canvas intersection and guards image changes
      selection.minInset = "auto";
      selection.maxInset = "auto";
      expect(
        shouldClampSelectionPosition(
          canvas as unknown as CropperCanvas,
          selection as unknown as CropperSelection,
        ),
      ).toBe(false);
      expect(
        shouldClampSelectionPosition(
          canvas as unknown as CropperCanvas,
          selection as unknown as CropperSelection,
          true,
        ),
      ).toBe(true);

      const hiddenSel = Object.assign(document.createElement("cropper-selection"), {
        x: 0,
        y: 0,
        width: 50,
        height: 50,
        hidden: true,
      });
      const zeroSel = Object.assign(document.createElement("cropper-selection"), {
        x: 0,
        y: 0,
        width: 0,
        height: 50,
      });
      const visibleSel = Object.assign(document.createElement("cropper-selection"), {
        x: 50,
        y: 40,
        width: 100,
        height: 80,
      });
      const checkCanvas = document.createElement("cropper-canvas");
      checkCanvas.appendChild(hiddenSel);
      checkCanvas.appendChild(zeroSel);
      checkCanvas.appendChild(visibleSel);

      expect(
        shouldPreventImageChangeLeavingSelections(checkCanvas as unknown as CropperCanvas, null),
      ).toBe(false);
      expect(
        shouldPreventImageChangeLeavingSelections(checkCanvas as unknown as CropperCanvas, {
          x: Number.NaN,
          y: 0,
          width: 200,
          height: 200,
        }),
      ).toBe(false);
      expect(
        shouldPreventImageChangeLeavingSelections(checkCanvas as unknown as CropperCanvas, {
          x: 0,
          y: 0,
          width: 0,
          height: 200,
        }),
      ).toBe(false);
      expect(
        shouldPreventImageChangeLeavingSelections(checkCanvas as unknown as CropperCanvas, {
          x: 0,
          y: 0,
          width: 200,
          height: 200,
        }),
      ).toBe(false);
      expect(
        shouldPreventImageChangeLeavingSelections(checkCanvas as unknown as CropperCanvas, {
          x: 60,
          y: 0,
          width: 200,
          height: 200,
        }),
      ).toBe(true);
      expect(
        shouldPreventImageChangeLeavingSelections(checkCanvas as unknown as CropperCanvas, {
          x: 0,
          y: 50,
          width: 200,
          height: 200,
        }),
      ).toBe(true);
      expect(
        shouldPreventImageChangeLeavingSelections(checkCanvas as unknown as CropperCanvas, {
          x: 0,
          y: 0,
          width: 140,
          height: 200,
        }),
      ).toBe(true);
      expect(
        shouldPreventImageChangeLeavingSelections(checkCanvas as unknown as CropperCanvas, {
          x: 0,
          y: 0,
          width: 200,
          height: 110,
        }),
      ).toBe(true);
    });
});
