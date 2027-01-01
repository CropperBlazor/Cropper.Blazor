import { afterEach, describe, expect, it, vi } from "vitest";
import { ACTION_MOVE, ACTION_NONE, ACTION_SCALE } from "cropperjs";
import { getCropperSelectionCanvasOptions } from "../../../Cropper.Blazor/Cropper/helpers/cropperCanvasExportHelpers";
import {
  findCanvasHandle,
  getJSEventData,
  getJSEventDataDetail,
  getLegacyEventName,
  getSanitizedOriginalEvent,
  getSyntheticEvent,
  getSyntheticJSEventData,
  isZoomableStaticSelectionTarget,
} from "../../../Cropper.Blazor/Cropper/helpers/cropperEventHelpers";
import {
  clamp,
  fromCropperZoomScale,
  getNumericStyleValue,
  getRotationInDegrees,
  isFiniteNumber,
  isPositiveFiniteNumber,
  roundNumericProperties,
  toCropperZoomScale,
} from "../../../Cropper.Blazor/Cropper/helpers/cropperMathHelpers";

describe("cropperEventHelpers coverage", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  // --- numeric & geometry helpers ---
    it("clamps values against optional min/max bounds", () => {
      expect(clamp(undefined, 1, 10)).toBeUndefined();
      expect(clamp(5, 10, 20)).toBe(10);
      expect(clamp(25, 10, 20)).toBe(20);
      expect(clamp(15, null, null)).toBe(15);
    });

    it("validates finite/positive numbers and converts Cropper.js v2 zoom scales", () => {
      expect(isFiniteNumber(0)).toBe(true);
      expect(isFiniteNumber(-3.5)).toBe(true);
      expect(isFiniteNumber(Number.NaN)).toBe(false);
      expect(isFiniteNumber(null)).toBe(false);
      expect(isPositiveFiniteNumber(1.5)).toBe(true);
      expect(isPositiveFiniteNumber(0)).toBe(false);
      expect(isPositiveFiniteNumber(-1)).toBe(false);

      expect(fromCropperZoomScale(0.5)).toBe(1.5);
      expect(fromCropperZoomScale(0)).toBe(1);
      expect(fromCropperZoomScale(-1)).toBe(0.5);
      expect(toCropperZoomScale(1.5)).toBe(0.5);
      expect(toCropperZoomScale(1)).toBe(0);
      expect(toCropperZoomScale(0.5)).toBe(-1);
    });

    it("detects zoomable static cropper-selection targets", () => {
      expect(isZoomableStaticSelectionTarget(null)).toBe(false);
      expect(isZoomableStaticSelectionTarget(new Event("wheel"))).toBe(false);

      const outside = document.createElement("div");
      const outsideEvent = new Event("wheel");
      Object.defineProperty(outsideEvent, "target", { value: outside });
      expect(isZoomableStaticSelectionTarget(outsideEvent)).toBe(false);

      const selection = document.createElement("cropper-selection") as HTMLElement & {
        zoomable?: boolean;
        dynamic?: boolean;
      };
      const child = document.createElement("span");
      selection.appendChild(child);

      const insideEvent = new Event("wheel");
      Object.defineProperty(insideEvent, "target", { value: child });

      selection.zoomable = false;
      selection.dynamic = false;
      expect(isZoomableStaticSelectionTarget(insideEvent)).toBe(false);

      selection.zoomable = true;
      selection.dynamic = true;
      expect(isZoomableStaticSelectionTarget(insideEvent)).toBe(false);

      selection.zoomable = true;
      selection.dynamic = false;
      expect(isZoomableStaticSelectionTarget(insideEvent)).toBe(true);
    });

    it("parses numeric CSS style values and falls back to zero", () => {
      expect(getNumericStyleValue("42.5px")).toBe(42.5);
      expect(getNumericStyleValue("auto")).toBe(0);
    });

    it("computes rotation degrees and rounds only numeric properties", () => {
      expect(getRotationInDegrees([0, 1, -1, 0])).toBeCloseTo(90);
      expect(getRotationInDegrees([-1, 0, 0, 1])).toBe(0);
      expect(roundNumericProperties({ x: 1.6, label: "keep", y: 2.2 })).toEqual({
        x: 2,
        label: "keep",
        y: 2,
      });
    });

  // --- getCropperSelectionCanvasOptions ---
    it("applies clamped dimensions and beforeDraw fill/smoothing options", () => {
      const ctx = {
        fillStyle: "",
        fillRect: vi.fn(),
        imageSmoothingEnabled: true,
        imageSmoothingQuality: "low" as ImageSmoothingQuality,
      };

      const drawOpts = getCropperSelectionCanvasOptions({
        width: 50,
        minWidth: 100,
        height: 500,
        maxHeight: 200,
        fillColor: "#fff",
        imageSmoothingEnabled: false,
        imageSmoothingQuality: "high",
      });

      expect(drawOpts.width).toBe(100);
      expect(drawOpts.height).toBe(200);
      drawOpts.beforeDraw(
        ctx as unknown as CanvasRenderingContext2D,
        { width: 100, height: 200 } as HTMLCanvasElement,
      );
      expect(ctx.fillStyle).toBe("#fff");
      expect(ctx.fillRect).toHaveBeenCalledWith(0, 0, 100, 200);
      expect(ctx.imageSmoothingEnabled).toBe(false);
      expect(ctx.imageSmoothingQuality).toBe("high");

      const defaultDrawOpts = getCropperSelectionCanvasOptions();
      expect(defaultDrawOpts.width).toBeUndefined();
      expect(getCropperSelectionCanvasOptions(null)).toMatchObject({
        width: undefined,
        height: undefined,
      });
      defaultDrawOpts.beforeDraw(
        ctx as unknown as CanvasRenderingContext2D,
        { width: 10, height: 10 } as HTMLCanvasElement,
      );
    });

    it("clips to an inscribed ellipse in beforeDraw when rounded is true", () => {
      const callOrder: string[] = [];
      const ctx = {
        beginPath: vi.fn(() => callOrder.push("beginPath")),
        ellipse: vi.fn(() => callOrder.push("ellipse")),
        clip: vi.fn(() => callOrder.push("clip")),
        fillStyle: "",
        fillRect: vi.fn(() => callOrder.push("fillRect")),
      };

      const drawOpts = getCropperSelectionCanvasOptions({
        rounded: true,
        fillColor: "#000",
      });

      drawOpts.beforeDraw(
        ctx as unknown as CanvasRenderingContext2D,
        { width: 100, height: 200 } as HTMLCanvasElement,
      );

      expect(ctx.beginPath).toHaveBeenCalledTimes(1);
      expect(ctx.ellipse).toHaveBeenCalledWith(50, 100, 50, 100, 0, 0, Math.PI * 2);
      expect(ctx.clip).toHaveBeenCalledTimes(1);
      expect(callOrder).toEqual(["beginPath", "ellipse", "clip", "fillRect"]);
    });

    it("supports explicit width-only and height-only constraints without source context", () => {
      expect(getCropperSelectionCanvasOptions({ width: 320 })).toMatchObject({
        width: 320,
        height: undefined,
      });
      expect(getCropperSelectionCanvasOptions({ height: 240 })).toMatchObject({
        width: undefined,
        height: 240,
      });
    });

    it("derives natural pixel dimensions from image transform and applies proportional clamping", () => {
      const scaledSource = {
        image: { $getTransform: () => [0.25, 0, 0, 0.25, 0, 0] },
        selection: { width: 400, height: 200 },
      };

      expect(getCropperSelectionCanvasOptions({}, scaledSource)).toMatchObject({
        width: 1600,
        height: 800,
      });
      expect(
        getCropperSelectionCanvasOptions(
          { width: 0, height: 0, minWidth: 0, minHeight: 0 },
          scaledSource,
        ),
      ).toMatchObject({
        width: 1600,
        height: 800,
      });
      expect(
        getCropperSelectionCanvasOptions({ width: 2000, maxHeight: 500 }, scaledSource),
      ).toMatchObject({
        width: 1000,
        height: 500,
      });
      expect(
        getCropperSelectionCanvasOptions({ width: 100, height: 100 }, scaledSource),
      ).toMatchObject({
        width: 100,
        height: 50,
      });
      expect(
        getCropperSelectionCanvasOptions({ width: 1000, height: 100 }, scaledSource),
      ).toMatchObject({
        width: 200,
        height: 100,
      });
      expect(
        getCropperSelectionCanvasOptions({ maxWidth: 800, maxHeight: 600 }, scaledSource),
      ).toMatchObject({
        width: 800,
        height: 400,
      });
      expect(getCropperSelectionCanvasOptions({ maxHeight: 300 }, scaledSource)).toMatchObject({
        width: 600,
        height: 300,
      });
      expect(
        getCropperSelectionCanvasOptions({ minWidth: 2000, minHeight: 1500 }, scaledSource),
      ).toMatchObject({
        width: 3000,
        height: 1500,
      });
      expect(
        getCropperSelectionCanvasOptions({ minWidth: 2400, minHeight: 1000 }, scaledSource),
      ).toMatchObject({
        width: 2400,
        height: 1200,
      });
      expect(
        getCropperSelectionCanvasOptions({ minWidth: 2000, maxWidth: 800 }, scaledSource),
      ).toMatchObject({
        width: 800,
        height: 400,
      });
    });

    it("falls back to undefined dimensions when image transform or selection size is invalid", () => {
      expect(
        getCropperSelectionCanvasOptions({}, { selection: { width: 100, height: 100 } }),
      ).toMatchObject({
        width: undefined,
        height: undefined,
      });
      expect(
        getCropperSelectionCanvasOptions(
          {},
          {
            image: { $getTransform: () => [0, 0, 0, 0, 0, 0] },
            selection: { width: 100, height: 100 },
          },
        ),
      ).toMatchObject({
        width: undefined,
        height: undefined,
      });
      expect(
        getCropperSelectionCanvasOptions(
          {},
          {
            image: { $getTransform: () => [1, 0, 0, 1, 0, 0] },
            selection: { width: 0, height: 100 },
          },
        ),
      ).toMatchObject({
        width: undefined,
        height: undefined,
      });
    });

  // --- event normalization and serialization ---
    it("maps Cropper.js v2 DOM events to legacy event names", () => {
      const synthetic = getSyntheticEvent("change") as CustomEvent;
      expect(synthetic.type).toBe("change");
      expect(synthetic.detail.action).toBe(ACTION_NONE);

      expect(getLegacyEventName(new Event("actionstart"))).toBe("cropstart");
      expect(getLegacyEventName(new Event("actionmove"))).toBe("cropmove");
      expect(getLegacyEventName(new Event("actionend"))).toBe("cropend");
      expect(getLegacyEventName(new CustomEvent("action", { detail: { action: "scale" } }))).toBe(
        "zoom",
      );
      expect(getLegacyEventName(new CustomEvent("action", { detail: { action: "move" } }))).toBe(
        "crop",
      );
      expect(getLegacyEventName(new Event("change"))).toBe("crop");
      expect(getLegacyEventName(new Event("custom"))).toBe("custom");
    });

    it("sanitizes plain, WheelEvent, and PointerEvent original events", () => {
      expect(getSanitizedOriginalEvent(null)).toBeNull();
      expect(getSanitizedOriginalEvent(new Event("plain"))?.type).toBe("plain");

      const wheel = new WheelEvent("wheel", { deltaX: 3, deltaY: -4, clientX: 10, clientY: 20 });
      const sanitizedWheel = getSanitizedOriginalEvent(wheel);
      expect(sanitizedWheel?.deltaX).toBe(3);
      expect(sanitizedWheel?.deltaY).toBe(-4);

      class MockPointerEvent extends MouseEvent {
        pointerType = "pen";
      }

      const windowRecord = window as unknown as Record<string, unknown>;
      const prevPointer = windowRecord.PointerEvent;
      windowRecord.PointerEvent = MockPointerEvent;
      try {
        const sanitizedPointer = getSanitizedOriginalEvent(new MockPointerEvent("pointerdown"));
        expect(sanitizedPointer?.pointerType).toBe("pen");
      } finally {
        if (prevPointer === undefined) {
          delete windowRecord.PointerEvent;
        } else {
          windowRecord.PointerEvent = prevPointer;
        }
      }
    });

    it("serializes JS event data detail, overrides, and synthetic events with correlation IDs", () => {
      expect(
        getJSEventDataDetail(
          new CustomEvent("action", { detail: { action: ACTION_SCALE, scale: 1.5 } }),
        ),
      ).toMatchObject({ oldRatio: 0, ratio: 1.5 });

      expect(
        getJSEventDataDetail(new CustomEvent("action", { detail: { action: ACTION_SCALE } })),
      ).toMatchObject({ oldRatio: 0, ratio: 0 });

      expect(
        getJSEventDataDetail(
          new CustomEvent("action", { detail: { action: ACTION_SCALE, oldRatio: 1, ratio: 2 } }),
        ),
      ).toMatchObject({ oldRatio: 1, ratio: 2 });

      expect(getJSEventDataDetail(new Event("change"))).toMatchObject({
        action: ACTION_NONE,
        originalEvent: null,
      });

      const eventData = getJSEventData(new Event("change"), "corr-1");
      expect(eventData.type).toBe("crop");
      expect(eventData.correlationId).toBe("corr-1");

      const overrideDetail = getJSEventData(new Event("change"), "corr-2", {
        action: ACTION_MOVE,
        originalEvent: null,
      });
      expect(overrideDetail.detail).toMatchObject({ action: ACTION_MOVE });

      const synthData = getSyntheticJSEventData("ready", "corr-3");
      expect(synthData.type).toBe("ready");
      expect(synthData.correlationId).toBe("corr-3");
    });

    it("finds direct non-plain canvas handle or falls back to nested plain handle", () => {
      const canvas = document.createElement("cropper-canvas") as any;
      expect(findCanvasHandle(canvas)).toBeNull();

      const wrapper = document.createElement("div");
      const nestedPlainHandle = document.createElement("cropper-handle");
      nestedPlainHandle.setAttribute("plain", "");
      wrapper.appendChild(nestedPlainHandle);
      canvas.appendChild(wrapper);
      expect(findCanvasHandle(canvas)).toBe(nestedPlainHandle);

      const directNonPlainHandle = document.createElement("cropper-handle");
      directNonPlainHandle.setAttribute("action", "select");
      canvas.appendChild(directNonPlainHandle);
      expect(findCanvasHandle(canvas)).toBe(directNonPlainHandle);
    });
});
