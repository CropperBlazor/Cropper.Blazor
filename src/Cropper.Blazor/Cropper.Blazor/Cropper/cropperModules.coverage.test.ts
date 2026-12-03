import { afterEach, describe, expect, it, vi } from "vitest";
import { ACTION_MOVE, ACTION_NONE, ACTION_SCALE, ACTION_SELECT } from "cropperjs";
import { CropperBackgroundExports, getErrorMessage } from "./services/cropperBackgroundExports";
import { CropperEventDispatcher } from "./services/cropperEventDispatcher";
import { CropperImageInteropCommands } from "./commands/cropperImageInteropCommands";
import { BLOB_URL_PREFIX, isBlobUrl } from "./constants/cropperInteropConstants";
import {
  clamp,
  getCropperSelectionCanvasOptions,
  getJSEventData,
  getJSEventDataDetail,
  getLegacyEventName,
  getNumericStyleValue,
  getRotationInDegrees,
  getSanitizedOriginalEvent,
  getSyntheticEvent,
  getSyntheticJSEventData,
  roundNumericProperties,
} from "./helpers/cropperEventHelpers";
import {
  booleanAttribute,
  buildCropperTemplate,
  escapeAttribute,
  getCanvasAction,
  getInitialCoverage,
  getResizeHandles,
  getSelectionMoveAction,
  numberAttribute,
  resizeHandleAttributes,
  stringAttribute,
} from "./helpers/cropperTemplateBuilder";

describe("Extracted Cropper TypeScript modules coverage", () => {
  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it("covers cropperEventHelpers functions and edge branches", () => {
    expect(clamp(undefined, 1, 10)).toBeUndefined();
    expect(clamp(5, 10, 20)).toBe(10);
    expect(clamp(25, 10, 20)).toBe(20);
    expect(clamp(15, null, null)).toBe(15);

    expect(getNumericStyleValue("42.5px")).toBe(42.5);
    expect(getNumericStyleValue("auto")).toBe(0);

    expect(getRotationInDegrees([0, 1])).toBeCloseTo(90);
    expect(roundNumericProperties({ x: 1.6, label: "keep", y: 2.2 })).toEqual({
      x: 2,
      label: "keep",
      y: 2,
    });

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
      {
        width: 100,
        height: 200,
      } as HTMLCanvasElement,
    );
    expect(ctx.fillStyle).toBe("#fff");
    expect(ctx.fillRect).toHaveBeenCalledWith(0, 0, 100, 200);
    expect(ctx.imageSmoothingEnabled).toBe(false);
    expect(ctx.imageSmoothingQuality).toBe("high");

    const defaultDrawOpts = getCropperSelectionCanvasOptions();
    defaultDrawOpts.beforeDraw(
      ctx as unknown as CanvasRenderingContext2D,
      {
        width: 10,
        height: 10,
      } as HTMLCanvasElement,
    );

    // Explicit width-only and height-only branches
    expect(getCropperSelectionCanvasOptions({ width: 320 })).toMatchObject({
      width: 320,
      height: undefined,
    });
    expect(getCropperSelectionCanvasOptions({ height: 240 })).toMatchObject({
      width: undefined,
      height: 240,
    });

    // Natural pixel resolution scaling from image transform & v1.5.1/v2.3.1 proportional clamping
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
    expect(
      getCropperSelectionCanvasOptions(
        {},
        {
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

    expect(getSanitizedOriginalEvent(null)).toBeNull();
    expect(getSanitizedOriginalEvent(new Event("plain"))?.type).toBe("plain");
    const wheel = new WheelEvent("wheel", { deltaX: 3, deltaY: -4, clientX: 10, clientY: 20 });
    const sanitizedWheel = getSanitizedOriginalEvent(wheel);
    expect(sanitizedWheel?.deltaX).toBe(3);
    expect(sanitizedWheel?.deltaY).toBe(-4);

    // Simulate PointerEvent branch in jsdom
    class MockPointerEvent extends MouseEvent {
      pointerType = "pen";
    }
    const prevPointer = (window as unknown as Record<string, unknown>).PointerEvent;
    (window as unknown as Record<string, unknown>).PointerEvent = MockPointerEvent;
    try {
      const sanitizedPointer = getSanitizedOriginalEvent(new MockPointerEvent("pointerdown"));
      expect(sanitizedPointer?.pointerType).toBe("pen");
    } finally {
      if (prevPointer === undefined) {
        delete (window as unknown as Record<string, unknown>).PointerEvent;
      } else {
        (window as unknown as Record<string, unknown>).PointerEvent = prevPointer;
      }
    }

    const scaleDetail = getJSEventDataDetail(
      new CustomEvent("action", { detail: { action: ACTION_SCALE, scale: 1.5 } }),
    );
    expect(scaleDetail).toMatchObject({ oldRatio: 0, ratio: 1.5 });
    const scaleFallback = getJSEventDataDetail(
      new CustomEvent("action", { detail: { action: ACTION_SCALE } }),
    );
    expect(scaleFallback).toMatchObject({ oldRatio: 0, ratio: 0 });
    const scaleWithRatios = getJSEventDataDetail(
      new CustomEvent("action", { detail: { action: ACTION_SCALE, oldRatio: 1, ratio: 2 } }),
    );
    expect(scaleWithRatios).toMatchObject({ oldRatio: 1, ratio: 2 });

    const defaultDetail = getJSEventDataDetail(new Event("change"));
    expect(defaultDetail).toMatchObject({ action: ACTION_NONE, originalEvent: null });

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

  it("covers cropperTemplateBuilder functions and branches", () => {
    expect(buildCropperTemplate(null)).toContain("<cropper-canvas");
    expect(getCanvasAction("crop")).toBe(ACTION_SELECT);
    expect(getCanvasAction(ACTION_SELECT)).toBe(ACTION_SELECT);
    expect(getCanvasAction(ACTION_MOVE)).toBe(ACTION_MOVE);
    expect(getCanvasAction("other")).toBe(ACTION_NONE);

    expect(getSelectionMoveAction(ACTION_NONE)).toBe(ACTION_NONE);
    expect(getSelectionMoveAction(ACTION_MOVE)).toBe(ACTION_MOVE);
    expect(getSelectionMoveAction("other")).toBe(ACTION_SELECT);

    expect(getInitialCoverage({ autoCrop: false } as any)).toBe(0);
    expect(getInitialCoverage({ autoCropArea: 0.8 } as any)).toBe(0.8);
    expect(getInitialCoverage({} as any)).toBe(0.5);

    expect(booleanAttribute("hidden", true)).toBe("hidden");
    expect(booleanAttribute("hidden", false)).toBe("");
    expect(numberAttribute("x", 12)).toBe('x="12"');
    expect(numberAttribute("x", null)).toBe("");
    expect(escapeAttribute('a&b"c<d>')).toBe("a&amp;b&quot;c&lt;d&gt;");
    expect(stringAttribute("alt", "")).toBe("");
    expect(stringAttribute("alt", "hi")).toBe('alt="hi"');

    expect(getResizeHandles({ cropBoxResizable: false } as any)).toBe("");
    expect(resizeHandleAttributes({ resizeHandleHidden: true } as any)).toContain("hidden");

    const defaultTpl = buildCropperTemplate({} as any);
    expect(defaultTpl).toContain("<cropper-canvas");
    expect(defaultTpl).toContain("<cropper-shade");
    expect(defaultTpl).toContain("<cropper-grid");
    expect(defaultTpl).toContain("<cropper-crosshair");

    const minimalTpl = buildCropperTemplate({
      correlationId: "cid-1",
      modal: false,
      guides: false,
      center: false,
      highlight: false,
      autoCrop: false,
      canvasOptions: {
        hidden: true,
        background: false,
        disabled: true,
        scaleStep: 0.2,
        themeColor: "#111",
        slottable: true,
      },
      imageOptions: {
        hidden: true,
        rotatable: false,
        scalable: false,
        skewable: false,
        translatable: false,
        initialFit: "contain",
        maxFit: "cover",
        minFit: "contain",
        maxInset: "0",
        minInset: "0",
        zoomAroundCenter: true,
        alt: "img",
        slottable: true,
      },
      shadeOptions: {
        hidden: false,
        x: 1,
        y: 2,
        width: 3,
        height: 4,
        borderRadius: "5px",
        themeColor: "#222",
        slottable: true,
      },
      handleOptions: {
        action: "move",
        hidden: true,
        plain: false,
        themeColor: "#333",
        slottable: true,
      },
      selectionOptions: {
        hidden: true,
        x: 1,
        y: 2,
        width: 3,
        height: 4,
        initialCoverage: 0.7,
        aspectRatio: 1,
        borderRadius: "4px",
        initialAspectRatio: 1,
        dynamic: true,
        linked: true,
        maxInset: "1px",
        minInset: "1px",
        movable: false,
        resizable: false,
        resizeAroundCenter: true,
        zoomable: true,
        zoomAroundCenter: true,
        multiple: true,
        keyboard: true,
        outlined: true,
        precise: true,
        slottable: true,
      },
      gridOptions: {
        hidden: true,
        rows: 4,
        columns: 4,
        bordered: false,
        covered: false,
        themeColor: "#444",
        slottable: true,
      },
      crosshairOptions: { hidden: true, centered: false, themeColor: "#555", slottable: true },
      moveHandleOptions: { action: "none", hidden: true, themeColor: "#666", slottable: true },
      resizeHandleOptions: { hidden: true, themeColor: "#777", slottable: true },
    } as any);
    expect(minimalTpl).not.toContain("<cropper-shade");
    expect(minimalTpl).not.toContain("<cropper-grid");
    expect(minimalTpl).not.toContain("<cropper-crosshair");
  });

  it("covers CropperBackgroundExports success and error branches", async () => {
    vi.useFakeTimers();
    expect(getErrorMessage(new Error("boom"))).toBe("boom");
    expect(getErrorMessage("raw")).toBe("raw");

    const prevDotNet = (globalThis as unknown as Record<string, unknown>).DotNet;
    (globalThis as unknown as Record<string, unknown>).DotNet = {
      createJSObjectReference: vi.fn((obj: unknown) => ({ ref: obj })),
    };

    try {
      const mockCanvas = {
        toBlob: vi.fn((cb: (b: Blob | null) => void) => cb(new Blob([new Uint8Array([1, 2])]))),
      } as unknown as HTMLCanvasElement;
      const throwingCanvas = {
        toBlob: vi.fn(() => {
          throw new Error("toBlob sync error");
        }),
      } as unknown as HTMLCanvasElement;
      const nullBlobCanvas = {
        toBlob: vi.fn((cb: (b: Blob | null) => void) => cb(null)),
      } as unknown as HTMLCanvasElement;

      const dataCommands = { getCroppedCanvas: vi.fn(async () => mockCanvas) };
      const selectionCommands = {
        selectionToCanvas: vi.fn(async () => mockCanvas),
        selectionToCanvasByIndex: vi.fn(async (_id: string, index: number) =>
          index === 0 ? mockCanvas : null,
        ),
      };
      const replaceFn = vi.fn();
      const readBlob = vi.fn(async () => undefined);
      const urlHelper = {
        getImageUsingStreaming: vi.fn(async () => "blob:streamed"),
        getObjectUrlFromInputElement: vi.fn(() => "blob:input"),
        sendTextToImageReceiver: vi.fn(async () => true),
        revokeObjectUrl: vi.fn(),
      };

      expect(BLOB_URL_PREFIX).toBe("blob:");
      expect(isBlobUrl("blob:abc")).toBe(true);
      expect(isBlobUrl("BLOB:abc")).toBe(true);
      expect(isBlobUrl("https://example.com")).toBe(false);
      expect(isBlobUrl(null)).toBe(false);
      expect(isBlobUrl(undefined)).toBe(false);

      const prevCreateObjUrl = URL.createObjectURL;
      URL.createObjectURL = vi.fn(() => "blob:canvas");

      const exportsHelper = new CropperBackgroundExports(
        dataCommands,
        selectionCommands,
        replaceFn,
        readBlob,
        () => urlHelper as any,
      );

      // Default URL helper getter coverage (both defined and undefined window.cropperUrlImageHelper)
      const defaultGetterExports = new CropperBackgroundExports(
        dataCommands,
        selectionCommands,
        replaceFn,
        readBlob,
      );
      const prevWindowHelper = window.cropperUrlImageHelper;
      (window as any).cropperUrlImageHelper = undefined;
      const receiverFallback = { invokeMethodAsync: vi.fn(async () => undefined) };
      defaultGetterExports.replaceImageFromInputElementInBackground(
        "id",
        null,
        receiverFallback as any,
      );
      await vi.runAllTimersAsync();
      expect(receiverFallback.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        expect.any(String),
      );
      window.cropperUrlImageHelper = prevWindowHelper;

      const canvasReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
      await exportsHelper.getCroppedCanvasInBackground("id", {}, canvasReceiver as any);
      await exportsHelper.getSelectionCanvasInBackground("id", {}, canvasReceiver as any);
      await exportsHelper.getSelectionCanvasByIndexInBackground("id", 0, {}, canvasReceiver as any);
      await exportsHelper.getSelectionCanvasByIndexInBackground("id", 5, {}, canvasReceiver as any);
      await vi.runAllTimersAsync();
      expect(canvasReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleCanvasProcessingError",
        "Selection at index 5 was not found.",
      );

      // Error branches on canvas receivers (including disposed receiver throwing in error callback)
      dataCommands.getCroppedCanvas.mockRejectedValueOnce(new Error("crop fail"));
      selectionCommands.selectionToCanvas.mockRejectedValueOnce(new Error("sel fail"));
      selectionCommands.selectionToCanvasByIndex.mockRejectedValueOnce(new Error("idx fail"));
      const disposedCanvasReceiver = {
        invokeMethodAsync: vi.fn(async () => {
          throw new Error("disposed");
        }),
      };
      await exportsHelper.getCroppedCanvasInBackground("id", {}, disposedCanvasReceiver as any);
      await exportsHelper.getSelectionCanvasInBackground("id", {}, canvasReceiver as any);
      await exportsHelper.getSelectionCanvasByIndexInBackground("id", 0, {}, canvasReceiver as any);
      await vi.runAllTimersAsync();

      const imgReceiver = { invokeMethodAsync: vi.fn(async () => true) };
      exportsHelper.replaceImageInBackground("id", {} as any, imgReceiver as any, undefined, true);
      exportsHelper.replaceImageFromInputElementInBackground(
        "id",
        {} as any,
        imgReceiver as any,
        0,
        undefined,
        true,
      );
      exportsHelper.sendCanvasInChunks(mockCanvas, imgReceiver as any);
      exportsHelper.sendImageInChunks("id", {}, imgReceiver as any);
      exportsHelper.sendCanvasObjectUrlInBackground(mockCanvas, imgReceiver as any);
      exportsHelper.sendCroppedCanvasObjectUrlInBackground("id", {}, imgReceiver as any);
      exportsHelper.sendSelectionCanvasObjectUrlInBackground("id", {}, imgReceiver as any);
      exportsHelper.sendSelectionCanvasObjectUrlByIndexInBackground(
        "id",
        0,
        {},
        imgReceiver as any,
      );
      exportsHelper.sendSelectionCanvasObjectUrlByIndexInBackground(
        "id",
        9,
        {},
        imgReceiver as any,
      );
      await vi.runAllTimersAsync();
      expect(replaceFn).toHaveBeenCalledWith("id", "blob:streamed", true);
      expect(replaceFn).toHaveBeenCalledWith("id", "blob:input", true);
      expect(imgReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "Selection at index 9 was not found.",
      );

      // Orphan blob revocation on replaceImage failure before binding, cancel, and send error
      replaceFn.mockImplementationOnce(() => {
        throw new Error("replace stream failed");
      });
      exportsHelper.replaceImageInBackground("id", {} as any, imgReceiver as any);
      replaceFn.mockImplementationOnce(() => {
        throw new Error("replace input failed");
      });
      exportsHelper.replaceImageFromInputElementInBackground("id", {} as any, imgReceiver as any);
      urlHelper.sendTextToImageReceiver.mockResolvedValueOnce(false);
      exportsHelper.sendCanvasObjectUrlInBackground(mockCanvas, imgReceiver as any);
      urlHelper.sendTextToImageReceiver.mockRejectedValueOnce(new Error("url send failed"));
      exportsHelper.sendCanvasObjectUrlInBackground(mockCanvas, imgReceiver as any);
      await vi.runAllTimersAsync();
      expect(urlHelper.revokeObjectUrl).toHaveBeenCalledWith("blob:streamed");
      expect(urlHelper.revokeObjectUrl).toHaveBeenCalledWith("blob:input");
      expect(urlHelper.revokeObjectUrl).toHaveBeenCalledWith("blob:canvas");

      // Error branches on image receivers
      urlHelper.getImageUsingStreaming.mockRejectedValueOnce(new Error("stream err"));
      exportsHelper.replaceImageInBackground("id", {} as any, imgReceiver as any);
      readBlob.mockRejectedValueOnce(new Error("chunk err"));
      exportsHelper.sendCanvasInChunks(mockCanvas, imgReceiver as any);
      exportsHelper.sendCanvasInChunks(throwingCanvas, imgReceiver as any);
      dataCommands.getCroppedCanvas.mockRejectedValueOnce(new Error("sendImg err"));
      exportsHelper.sendImageInChunks("id", {}, imgReceiver as any);
      exportsHelper.sendCanvasObjectUrlInBackground(nullBlobCanvas, imgReceiver as any);
      exportsHelper.sendCanvasObjectUrlInBackground(throwingCanvas, imgReceiver as any);
      dataCommands.getCroppedCanvas.mockRejectedValueOnce(new Error("sendUrl err"));
      exportsHelper.sendCroppedCanvasObjectUrlInBackground("id", {}, imgReceiver as any);
      selectionCommands.selectionToCanvas.mockRejectedValueOnce(new Error("selUrl err"));
      exportsHelper.sendSelectionCanvasObjectUrlInBackground("id", {}, imgReceiver as any);
      selectionCommands.selectionToCanvasByIndex.mockRejectedValueOnce(new Error("selIdxUrl err"));
      exportsHelper.sendSelectionCanvasObjectUrlByIndexInBackground(
        "id",
        0,
        {},
        imgReceiver as any,
      );
      await vi.runAllTimersAsync();
      expect(imgReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "Failed to create image Blob from canvas.",
      );
      expect(imgReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "toBlob sync error",
      );

      URL.createObjectURL = prevCreateObjUrl;
    } finally {
      (globalThis as unknown as Record<string, unknown>).DotNet = prevDotNet;
    }
  });

  it("covers CropperImageInteropCommands.replace revokePreviousBlobUrl branches", async () => {
    vi.useFakeTimers();
    const revokeSpy = vi.fn();
    const prevRevoke = URL.revokeObjectURL;
    URL.revokeObjectURL = revokeSpy;

    try {
      const imageWithAttr: Record<string, unknown> = {
        src: "blob:http://localhost/old-1",
        getAttribute: () => "blob:http://localhost/old-1",
      };
      const imageWithoutAttr: Record<string, unknown> = {
        src: "BLOB:http://localhost/old-2",
      };

      let currentImage = imageWithAttr;
      const commands = new CropperImageInteropCommands(
        () => ({ image: currentImage }) as any,
        () => undefined,
        vi.fn(),
        () => 1,
        (_id, r) => r,
        vi.fn(),
        () => new Event("change"),
      );

      // Default revokePreviousBlobUrl = false preserves previous blob URL
      commands.replace("id", "blob:http://localhost/new-1");
      await vi.runAllTimersAsync();
      expect(revokeSpy).not.toHaveBeenCalled();

      // Explicit revokePreviousBlobUrl = true with different blob URL revokes old URL
      commands.replace("id", "blob:http://localhost/new-2", true);
      await vi.runAllTimersAsync();
      expect(revokeSpy).toHaveBeenCalledWith("blob:http://localhost/old-1");

      // Explicit revokePreviousBlobUrl = true with fallback image.src (no getAttribute)
      currentImage = imageWithoutAttr;
      commands.replace("id", "https://example.com/static.jpg", true);
      await vi.runAllTimersAsync();
      expect(revokeSpy).toHaveBeenCalledWith("BLOB:http://localhost/old-2");
    } finally {
      URL.revokeObjectURL = prevRevoke;
    }
  });

  it("covers CropperEventDispatcher coalescing, deduplication, zoom clamping, and fallback branches", () => {
    const zoomMock = vi.fn();
    let activeInstance = true;
    let currentImageRatio = 1;
    let clampedRatio: number | null = null;
    let cachedZoom: { oldRatio: number; ratio: number } | undefined = undefined;
    const data = { x: 1, y: 2, width: 3, height: 4, rotate: 0, scaleX: 1, scaleY: 1 };

    const dispatcher = new CropperEventDispatcher({
      hasInstance: () => activeInstance,
      getCropperParts: () => ({ image: { $zoom: zoomMock } }) as any,
      getData: () => ({ ...data }),
      getZoomEventRatios: () => cachedZoom,
      getImageZoomRatio: () => currentImageRatio,
      clampZoomRatio: (_id, ratio) => clampedRatio ?? ratio,
    });

    const dotNet = {
      invokeMethodAsync: vi.fn(async (_method: string, ..._args: unknown[]) => undefined),
    };

    // Immediate fallback when id is undefined
    dispatcher.onCropMove(dotNet as any, new Event("actionmove"), undefined);
    dispatcher.onCrop(dotNet as any, new Event("change"), undefined);
    expect(dotNet.invokeMethodAsync).toHaveBeenCalledWith("CropperIsMoved", expect.any(Object));
    expect(dotNet.invokeMethodAsync).toHaveBeenCalledWith("CropperIsCroped", expect.any(Object));

    // Coalescing & deduplication with requestAnimationFrame
    const queued: FrameRequestCallback[] = [];
    const prevRaf = globalThis.requestAnimationFrame;
    const prevCancelRaf = globalThis.cancelAnimationFrame;
    const cancelSpy = vi.fn();
    globalThis.requestAnimationFrame = vi.fn((cb: FrameRequestCallback) => {
      queued.push(cb);
      return queued.length;
    });
    globalThis.cancelAnimationFrame = cancelSpy;

    try {
      dotNet.invokeMethodAsync.mockClear();
      dispatcher.onCropMove(dotNet as any, new Event("actionmove"), "c1");
      dispatcher.onCropMove(dotNet as any, new Event("actionmove"), "c1");
      dispatcher.onCrop(dotNet as any, new Event("change"), "c1");
      dispatcher.onCrop(dotNet as any, new Event("change"), "c1");

      // Execute queued rAF callbacks while instance is active (crop deduplicates identical signature)
      while (queued.length > 0) {
        queued.shift()!(0);
      }
      expect(dotNet.invokeMethodAsync).toHaveBeenCalledWith("CropperIsMoved", expect.any(Object));
      expect(
        dotNet.invokeMethodAsync.mock.calls.filter(([m]) => m === "CropperIsCroped").length,
      ).toBe(1);

      // Pending callback skipped when instance is already destroyed
      activeInstance = false;
      dispatcher.onCropMove(dotNet as any, new Event("actionmove"), "c1");
      dispatcher.onCropMove(dotNet as any, new Event("actionmove"), "c1");
      dispatcher.onCrop(dotNet as any, new Event("change"), "c1");
      dispatcher.onCrop(dotNet as any, new Event("change"), "c1");
      while (queued.length > 0) {
        queued.shift()!(0);
      }

      // Cancel active rAF dispatches cleanly
      activeInstance = true;
      dispatcher.onCropMove(dotNet as any, new Event("actionmove"), "c1");
      dispatcher.onCrop(dotNet as any, new Event("change"), "c1");
      dispatcher.cancelPendingDispatches("c1");
      expect(cancelSpy).toHaveBeenCalled();

      // onZoom branches: no id (zero fallbacks), cached ratios, scale clamping (preventDefault), imageRatio drift
      dispatcher.onZoom(dotNet as any, new CustomEvent("action", { detail: {} }), undefined);
      cachedZoom = { oldRatio: 1, ratio: 1.5 };
      currentImageRatio = 1;
      clampedRatio = 1.2;
      const clampedEvent = new CustomEvent("action", {
        cancelable: true,
        detail: { ratio: 2.0, originalEvent: new Event("wheel") },
      });
      const stopSpy = vi.spyOn(clampedEvent, "stopImmediatePropagation");
      dispatcher.onZoom(dotNet as any, clampedEvent, "c1");
      expect(clampedEvent.defaultPrevented).toBe(true);
      expect(stopSpy).toHaveBeenCalled();
      expect(zoomMock).toHaveBeenCalled();

      // imageRatio drift without clamping
      zoomMock.mockClear();
      clampedRatio = null;
      currentImageRatio = 1;
      dispatcher.onZoom(dotNet as any, new CustomEvent("action", { detail: { ratio: 1.5 } }), "c1");
      expect(zoomMock).toHaveBeenCalled();

      // Scale calculation fallback & 0 fallback when no cached ratios
      dispatcher.onZoom(dotNet as any, new CustomEvent("action", { detail: { scale: 0.5 } }), "c1");
      cachedZoom = undefined;
      currentImageRatio = 0;
      dispatcher.onZoom(dotNet as any, new CustomEvent("action", { detail: {} }), "c1");
    } finally {
      globalThis.requestAnimationFrame = prevRaf;
      globalThis.cancelAnimationFrame = prevCancelRaf;
    }
  });
});
