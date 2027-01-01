import { describe, expect, it, vi } from "vitest";
import { CropperElementInteropCommands } from "../../../Cropper.Blazor/Cropper/commands/cropperElementInteropCommands";
import { INTEROP_ERROR_MESSAGES } from "../../../Cropper.Blazor/Cropper/constants/cropperProtocolConstants";
import { stubAnimationFrame, stubResizeObserver } from "../../test-utils/mockBrowserApis";
import { createMockCanvasReceiver, createMockImageReceiver } from "../../test-utils/mockDotNet";

describe("CropperElementInteropCommands coverage", () => {
  function createExportHandlers() {
    const exportedCanvasResolvers: Array<() => Promise<HTMLCanvasElement>> = [];
    const exportedUrlResolvers: Array<() => Promise<HTMLCanvasElement>> = [];
    const exportedChunkResolvers: Array<() => Promise<HTMLCanvasElement>> = [];

    return {
      exportedCanvasResolvers,
      exportedUrlResolvers,
      exportedChunkResolvers,
      handlers: {
        exportCanvasReferenceInBackground: vi.fn((resolver: () => Promise<HTMLCanvasElement>) => {
          exportedCanvasResolvers.push(resolver);
        }),
        exportCanvasObjectUrlInBackground: vi.fn((resolver: () => Promise<HTMLCanvasElement>) => {
          exportedUrlResolvers.push(resolver);
        }),
        exportCanvasChunksInBackground: vi.fn((resolver: () => Promise<HTMLCanvasElement>) => {
          exportedChunkResolvers.push(resolver);
        }),
      },
    };
  }

  it("throws when target element is null", async () => {
    const { handlers } = createExportHandlers();
    const commands = new CropperElementInteropCommands(handlers);

    expect(() => commands.canvasSetAction(null, "move")).toThrow(
      INTEROP_ERROR_MESSAGES.ELEMENT_NOT_FOUND,
    );
    expect(() => commands.imageCenter(null)).toThrow(INTEROP_ERROR_MESSAGES.ELEMENT_NOT_FOUND);
    await expect(commands.imageReady(null)).rejects.toThrow(
      INTEROP_ERROR_MESSAGES.ELEMENT_NOT_FOUND,
    );
    expect(() => commands.selectionCenter(null)).toThrow(INTEROP_ERROR_MESSAGES.ELEMENT_NOT_FOUND);
    expect(() => commands.shadeReset(null)).toThrow(INTEROP_ERROR_MESSAGES.ELEMENT_NOT_FOUND);
  });

  it("executes all canvas, image, selection, and shade element commands", async () => {
    const { handlers, exportedCanvasResolvers, exportedUrlResolvers, exportedChunkResolvers } =
      createExportHandlers();
    const commands = new CropperElementInteropCommands(handlers);

    const mockCanvasOutput = document.createElement("canvas");
    const canvasEl = document.createElement("div") as any;
    canvasEl.$setAction = vi.fn();
    canvasEl.$toCanvas = vi.fn().mockResolvedValue(mockCanvasOutput);

    commands.canvasSetAction(canvasEl, "move");
    expect(canvasEl.$setAction).toHaveBeenCalledWith("move");

    const canvasReceiver = createMockCanvasReceiver();
    const imageReceiver = createMockImageReceiver();
    commands.canvasToCanvasInBackground(canvasEl, { width: 100 }, canvasReceiver);
    commands.canvasToObjectUrlInBackground(
      canvasEl,
      { height: 50 },
      imageReceiver,
      "image/png",
      0.9,
      1024,
    );
    commands.canvasToDataInBackground(
      canvasEl,
      { width: 80 },
      imageReceiver,
      "image/webp",
      0.85,
      2048,
    );

    await expect(exportedCanvasResolvers[0]()).resolves.toBe(mockCanvasOutput);
    await expect(exportedUrlResolvers[0]()).resolves.toBe(mockCanvasOutput);
    await expect(exportedChunkResolvers[0]()).resolves.toBe(mockCanvasOutput);

    // Image commands (both with and without optional args)
    const imageEl = document.createElement("div") as any;
    imageEl.$ready = vi.fn().mockResolvedValue(imageEl);
    imageEl.$center = vi.fn();
    imageEl.$move = vi.fn();
    imageEl.$moveTo = vi.fn();
    imageEl.$rotate = vi.fn();
    imageEl.$zoom = vi.fn();
    imageEl.$scale = vi.fn();
    imageEl.$skew = vi.fn();
    imageEl.$translate = vi.fn();
    imageEl.$transform = vi.fn();
    imageEl.$setTransform = vi.fn();
    imageEl.$getTransform = vi.fn().mockReturnValue([1, 0, 0, 1, 0, 0]);
    imageEl.$resetTransform = vi.fn();

    await commands.imageReady(imageEl);
    expect(imageEl.$ready).toHaveBeenCalledTimes(1);
    commands.imageCenter(imageEl);
    commands.imageCenter(imageEl, "cover");
    commands.imageMove(imageEl, 10);
    commands.imageMove(imageEl, 10, 20);
    commands.imageMoveTo(imageEl, 5);
    commands.imageMoveTo(imageEl, 5, 6);
    commands.imageRotate(imageEl, "45deg");
    commands.imageRotate(imageEl, "45deg", 10, 20);
    commands.imageRotate(imageEl, "45deg", 10, null);
    commands.imageRotate(imageEl, "45deg", null, 20);
    commands.imageZoom(imageEl, 0.2);
    commands.imageZoom(imageEl, 0.2, 10, 20);
    commands.imageZoom(imageEl, 0.2, 10, null);
    commands.imageZoom(imageEl, 0.2, null, 20);
    commands.imageScale(imageEl, 2);
    commands.imageScale(imageEl, 2, 3);
    commands.imageSkew(imageEl, 0.1);
    commands.imageSkew(imageEl, 0.1, 0.2);
    commands.imageTranslate(imageEl, 10);
    commands.imageTranslate(imageEl, 10, 20);
    commands.imageTransform(imageEl, 1, 0, 0, 1, 5, 6);
    commands.imageSetTransform(imageEl, [1, 0, 0, 1, 7, 8]);
    expect(commands.imageGetTransform(imageEl)).toEqual([1, 0, 0, 1, 0, 0]);
    commands.imageResetTransform(imageEl);

    expect(imageEl.$center).toHaveBeenCalledTimes(2);
    expect(imageEl.$rotate).toHaveBeenCalledWith("45deg", undefined, 20);
    expect(imageEl.$zoom).toHaveBeenCalledWith(0.2, undefined, 20);
    expect(imageEl.$resetTransform).toHaveBeenCalledTimes(1);

    // Selection commands
    const selectionEl = document.createElement("div") as any;
    selectionEl.$center = vi.fn();
    selectionEl.$move = vi.fn();
    selectionEl.$moveTo = vi.fn();
    selectionEl.$resize = vi.fn();
    selectionEl.$zoom = vi.fn();
    selectionEl.$change = vi.fn();
    selectionEl.$reset = vi.fn();
    selectionEl.$clear = vi.fn();
    selectionEl.$render = vi.fn();
    selectionEl.$toCanvas = vi.fn().mockResolvedValue(mockCanvasOutput);

    commands.selectionCenter(selectionEl);
    commands.selectionMove(selectionEl, 4);
    commands.selectionMove(selectionEl, 4, 5);
    commands.selectionMoveTo(selectionEl, 1, 2);
    commands.selectionMoveTo(selectionEl, 1, null);
    commands.selectionResize(selectionEl, "se-resize");
    commands.selectionResize(selectionEl, "se-resize", 10, 20, 1.5);
    commands.selectionZoom(selectionEl, 0.1);
    commands.selectionZoom(selectionEl, 0.1, 10, 20);
    commands.selectionZoom(selectionEl, 0.1, 10, null);
    commands.selectionZoom(selectionEl, 0.1, null, 20);
    commands.selectionChange(selectionEl, 1, 2, 30, 40);
    commands.selectionChange(selectionEl, 1, 2, null, null);
    commands.selectionChange(selectionEl, 1, 2, 30, 40, 1);
    commands.selectionReset(selectionEl);
    commands.selectionClear(selectionEl);
    commands.selectionRender(selectionEl);
    commands.selectionToCanvasInBackground(selectionEl, null, canvasReceiver);
    commands.selectionToObjectUrlInBackground(selectionEl, null, imageReceiver);
    commands.selectionToDataInBackground(selectionEl, null, imageReceiver, "image/png", 1, 4096);

    await expect(exportedCanvasResolvers[1]()).resolves.toBe(mockCanvasOutput);
    await expect(exportedUrlResolvers[1]()).resolves.toBe(mockCanvasOutput);
    await expect(exportedChunkResolvers[1]()).resolves.toBe(mockCanvasOutput);

    // Shade commands
    const shadeEl = document.createElement("div") as any;
    shadeEl.$change = vi.fn();
    shadeEl.$reset = vi.fn();
    shadeEl.$render = vi.fn();

    commands.shadeChange(shadeEl, 1, 2);
    commands.shadeChange(shadeEl, 1, 2, 30, 40);
    commands.shadeReset(shadeEl);
    commands.shadeRender(shadeEl);

    expect(shadeEl.$change).toHaveBeenCalledWith(1, 2, 30, 40);
    expect(shadeEl.$reset).toHaveBeenCalledTimes(1);
    expect(shadeEl.$render).toHaveBeenCalledTimes(1);
  });

  it("derives natural pixel dimensions from sibling cropper-image for selection exports", async () => {
    const { handlers, exportedCanvasResolvers, exportedUrlResolvers } = createExportHandlers();
    const commands = new CropperElementInteropCommands(handlers);

    const mockCanvasOutput = document.createElement("canvas");
    const cropperCanvas = document.createElement("cropper-canvas");
    const cropperImage = document.createElement("cropper-image") as any;
    cropperImage.$getTransform = vi.fn().mockReturnValue([0.5, 0, 0, 0.5, 0, 0]);
    const cropperSelection = document.createElement("cropper-selection") as any;
    cropperSelection.width = 200;
    cropperSelection.height = 100;
    cropperSelection.$toCanvas = vi.fn().mockResolvedValue(mockCanvasOutput);

    cropperCanvas.appendChild(cropperImage);
    cropperCanvas.appendChild(cropperSelection);

    const canvasReceiver = createMockCanvasReceiver();
    const imageReceiver = createMockImageReceiver();

    commands.selectionToCanvasInBackground(cropperSelection, null, canvasReceiver);
    commands.selectionToObjectUrlInBackground(cropperSelection, null, imageReceiver);

    await expect(exportedCanvasResolvers[0]()).resolves.toBe(mockCanvasOutput);
    await expect(exportedUrlResolvers[0]()).resolves.toBe(mockCanvasOutput);

    expect(cropperSelection.$toCanvas).toHaveBeenNthCalledWith(
      1,
      expect.objectContaining({ width: 400, height: 200 }),
    );
    expect(cropperSelection.$toCanvas).toHaveBeenNthCalledWith(
      2,
      expect.objectContaining({ width: 400, height: 200 }),
    );

    // Canvas without sibling <cropper-image> falls back to undefined dimensions
    cropperImage.remove();
    cropperSelection.$toCanvas.mockClear();
    commands.selectionToCanvasInBackground(cropperSelection, null, canvasReceiver);
    await expect(exportedCanvasResolvers[1]()).resolves.toBe(mockCanvasOutput);
    expect(cropperSelection.$toCanvas).toHaveBeenCalledWith(
      expect.objectContaining({ width: undefined, height: undefined }),
    );
  });

  it("observes and unobserves standalone cropper-canvas resize safely", () => {
    const resizeObserver = stubResizeObserver();
    const raf = stubAnimationFrame();
    const stubbedResizeObserver = globalThis.ResizeObserver;
    const { handlers } = createExportHandlers();
    const commands = new CropperElementInteropCommands(handlers);

    try {
      // Null unobserve is a no-op
      commands.canvasUnobserveResize(null);

      // Missing ResizeObserver global -> no-op
      (globalThis as { ResizeObserver?: typeof ResizeObserver }).ResizeObserver = undefined;
      const canvasNoRo = document.createElement("cropper-canvas") as any;
      commands.canvasObserveResize(canvasNoRo);
      commands.canvasUnobserveResize(canvasNoRo);

      // With ResizeObserver
      (globalThis as { ResizeObserver?: typeof ResizeObserver }).ResizeObserver =
        stubbedResizeObserver;
      const canvas = document.createElement("cropper-canvas") as any;
      document.body.appendChild(canvas);

      commands.canvasObserveResize(canvas);
      // Duplicate call is a no-op
      commands.canvasObserveResize(canvas);
      expect(resizeObserver.observe).toHaveBeenCalledTimes(1);

      // Connected resize callback resolves targets
      resizeObserver.triggerAll();
      raf.flushAll(0);

      // Disconnected canvas auto-unobserves
      canvas.remove();
      resizeObserver.triggerAll();
      raf.flushAll(0);
      expect(resizeObserver.disconnect).toHaveBeenCalledTimes(1);
    } finally {
      resizeObserver.restore();
      raf.restore();
    }
  });
});
