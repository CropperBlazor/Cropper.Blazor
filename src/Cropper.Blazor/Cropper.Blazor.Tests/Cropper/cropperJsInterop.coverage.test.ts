import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { CROPPER_CONSTANTS } from "../../Cropper.Blazor/Cropper/constants";
import { getCropperSelectionCanvasOptions } from "../../Cropper.Blazor/Cropper/helpers/cropperCanvasExportHelpers";
import {
  clamp,
  roundNumericProperties,
} from "../../Cropper.Blazor/Cropper/helpers/cropperMathHelpers";
import { buildCropperTemplate } from "../../Cropper.Blazor/Cropper/helpers/cropperTemplateBuilder";
import { applyCropperOptions, getPreviewElements } from "../../Cropper.Blazor/Cropper/services/cropperOptionsApplier";
import {
  createMockCanvas,
  stubAnimationFrame,
  stubObjectUrls,
} from "../test-utils/mockBrowserApis";
import {
  assignElementRect,
  createAttachedImageElement,
  patchSelection,
  type MockCropperInstance,
  type MockCropperShade,
  type MockCropperViewer,
} from "../test-utils/mockCropperJs";
import {
  createMockCanvasReceiver,
  createMockCropperComponentReceiver,
  createMockImageReceiver,
  createMockStreamReference,
  installMockDotNetGlobal,
  type MockDotNetGlobalHandle,
} from "../test-utils/mockDotNet";
import { createStreamableBlob } from "../test-utils/mockStreams";

const state = vi.hoisted(() => ({
  instances: [] as MockCropperInstance[],
}));

vi.mock("cropperjs", async () => {
  const { createCropperJsMockModule } = await import("../test-utils/mockCropperJs");
  return createCropperJsMockModule(state.instances);
});

describe("cropperJsInterop coverage", () => {
  let dotNetGlobal: MockDotNetGlobalHandle;

  beforeEach(() => {
    document.body.innerHTML = "";
    state.instances.length = 0;
    dotNetGlobal = installMockDotNetGlobal();
  });

  afterEach(() => {
    vi.useRealTimers();
    dotNetGlobal.restore();
    vi.restoreAllMocks();
  });

  async function createDecorator() {
    vi.resetModules();
    const module = await import("../../Cropper.Blazor/Cropper/cropperJsInterop.js");
    return new module.CropperFacade();
  }

  function latestInstance(): MockCropperInstance {
    return state.instances[state.instances.length - 1]!;
  }

  // --- initialization and v2 options ---
    it("registers cropper globals on window", async () => {
      await import("../../Cropper.Blazor/Cropper/cropperJsInterop.js");

      expect(window.cropper).toBeDefined();
      expect(window.cropperUrlImageHelper).toBeDefined();
    });

    it("initializes templates and applies v2 options", async () => {
      const cropper = await createDecorator();
      const image = createAttachedImageElement();

      expect(buildCropperTemplate(null)).toContain("cropper-canvas");
      expect(
        buildCropperTemplate({
          canvasOptions: {
            hidden: true,
            background: false,
            disabled: true,
            scaleStep: 0.2,
            themeColor: "red",
          },
          imageOptions: {
            hidden: true,
            rotatable: false,
            scalable: false,
            skewable: false,
            translatable: false,
            initialFit: "cover",
            alt: "Nested",
          },
          shadeOptions: { hidden: false, themeColor: "black" },
          handleOptions: { hidden: true, action: "select", plain: false, themeColor: "blue" },
          selectionOptions: {
            hidden: true,
            dynamic: true,
            movable: false,
            resizable: false,
            zoomable: true,
            multiple: true,
            keyboard: true,
            outlined: true,
            precise: true,
          },
          gridOptions: {
            hidden: true,
            rows: 6,
            columns: 7,
            bordered: false,
            covered: false,
            themeColor: "white",
          },
          crosshairOptions: { hidden: true, centered: false, themeColor: "green" },
          moveHandleOptions: { hidden: true, action: "none", themeColor: "yellow" },
          resizeHandleOptions: { hidden: true, themeColor: "purple" },
        } as any),
      ).toContain('alt="Nested"');

      cropper.initCropper("id", image, {
        autoCropArea: 0.5,
        canvasHidden: true,
        background: false,
        disabled: true,
        wheelZoomRatio: 0.2,
        canvasThemeColor: "<red&blue>",
        imageHidden: true,
        rotatable: false,
        scalable: false,
        skewable: false,
        movable: false,
        imageInitialFit: "cover",
        imageAlt: "Alt",
        shadeHidden: false,
        shadeThemeColor: "#000000",
        handleHidden: true,
        handleAction: "move",
        handlePlain: false,
        handleThemeColor: "#111111",
        selectionHidden: true,
        initialAspectRatio: 1,
        aspectRatio: 2,
        selectionDynamic: true,
        cropBoxMovable: false,
        cropBoxResizable: true,
        zoomable: false,
        selectionMultiple: true,
        keyboard: false,
        outlined: false,
        selectionPrecise: true,
        gridHidden: true,
        gridRows: 4,
        gridColumns: 5,
        gridBordered: false,
        gridCovered: false,
        gridThemeColor: "#222222",
        crosshairHidden: true,
        crosshairCentered: false,
        crosshairThemeColor: "#333333",
        moveHandleHidden: true,
        moveHandleAction: "none",
        moveHandleThemeColor: "#444444",
        resizeHandleHidden: true,
        resizeHandleThemeColor: "#555555",
        minCanvasWidth: 10,
        minCanvasHeight: 20,
        minCropBoxWidth: 30,
        minCropBoxHeight: 40,
        preview: ".preview",
        setDataOptions: { x: 1, y: 2, width: 3, height: 4, rotate: 45, scaleX: 2, scaleY: 3 },
      } as any);

      expect(latestInstance().template).toContain("&lt;red&amp;blue&gt;");
      expect(latestInstance().canvas.hidden).toBe(true);
      expect(latestInstance().image.alt).toBe("Alt");
      expect(latestInstance().selection.width).toBe(80);
      expect(latestInstance().selection.height).toBe(40);
      expect(latestInstance().selection.dynamic).toBe(true);

      cropper.initCropper("auto-crop-off", createAttachedImageElement(), {
        autoCrop: false,
        cropBoxResizable: false,
        modal: false,
        guides: false,
        center: false,
        highlight: false,
      } as any);
      expect(latestInstance().template).toContain('initial-coverage="0"');
      expect(latestInstance().template).not.toContain("-resize");

      cropper.initCropper("static-selection", createAttachedImageElement(), {
        selectionDynamic: false,
      } as any);
      expect(latestInstance().template).not.toContain("dynamic");
      expect(latestInstance().selection.dynamic).toBe(false);

      cropper.initCropper("dynamic-selection", createAttachedImageElement(), {
        selectionDynamic: true,
      } as any);
      expect(latestInstance().template).toContain("dynamic");
      expect(latestInstance().selection.dynamic).toBe(true);
    });

    it("applies Cropper.js 2.3.1 fit/inset/borderRadius options and switches active selection on remove", async () => {
      const cropper = await createDecorator();
      cropper.initCropper("v231", createAttachedImageElement(), {
        imageOptions: {
          initialFit: "cover",
          minFit: "contain",
          maxFit: "fill",
          minInset: "8px",
          maxInset: "20%",
          zoomAroundCenter: true,
        },
        shadeOptions: {
          borderRadius: "16px",
        },
        selectionOptions: {
          borderRadius: "50%",
          linked: true,
          minInset: "4px",
          maxInset: "15%",
          resizeAroundCenter: true,
          zoomAroundCenter: true,
        },
      } as any);

      const instance = latestInstance();
      expect(instance.image.initialFit).toBe("cover");
      expect(instance.image.minFit).toBe("contain");
      expect(instance.image.maxFit).toBe("fill");
      expect(instance.image.minInset).toBe("8px");
      expect(instance.image.maxInset).toBe("20%");
      expect(instance.image.zoomAroundCenter).toBe(true);
      expect(instance.selection.borderRadius).toBe("50%");
      expect(instance.selection.linked).toBe(true);
      expect(instance.selection.minInset).toBe("4px");
      expect(instance.selection.maxInset).toBe("15%");
      expect(instance.selection.resizeAroundCenter).toBe(true);
      expect(instance.selection.zoomAroundCenter).toBe(true);

      const shade = instance.canvas.querySelector("cropper-shade") as MockCropperShade;
      expect(shade.borderRadius).toBe("16px");

      shade.$change = vi.fn();
      const secondSelection = patchSelection(document.createElement("cropper-selection"));
      instance.canvas.appendChild(secondSelection);
      const selections = instance.getCropperSelections!();
      expect(selections.length).toBe(2);
      selections[1].active = true;
      selections[0].active = false;
      selections[0].x = 5;
      selections[0].y = 6;
      selections[0].width = 160;
      selections[0].height = 90;

      cropper.removeSelectionByIndex("v231", 1);
      expect(instance.getCropperSelections!().length).toBe(1);
      expect(selections[0].active).toBe(true);
      expect(shade.$change).toHaveBeenCalledWith(5, 6, 160, 90);

      cropper.removeSelectionByIndex("v231", 0);
      expect(shade.$change).toHaveBeenCalledWith(0, 0, 0, 0);
      cropper.destroy("v231");
    });

  // --- data, selection, and transform commands ---
    it("executes data commands, selection management, and image transformations", async () => {
      const cropper = await createDecorator();
      cropper.initCropper("id", createAttachedImageElement(), {} as any);
      const instance = latestInstance();

      expect(cropper.center("id", "cover")).toBe(instance.image);
      cropper.changeSelection("id", 1, 2, 10, 20);
      const changeEvents: CustomEvent[] = [];
      const captureChange = (event: Event) => changeEvents.push(event as CustomEvent);
      instance.selection.addEventListener("change", captureChange);
      cropper.clear("id");
      expect(changeEvents[0]?.detail).toEqual({ x: 1, y: 2, width: 0, height: 0 });
      cropper.crop("id");
      expect(changeEvents[1]?.detail).toEqual({ x: 1, y: 2, width: 160, height: 90 });
      instance.selection.removeEventListener("change", captureChange);
      cropper.disable("id");
      cropper.enable("id");
      expect(cropper.getCanvasData("id").width).toBe(300);
      expect(cropper.getContainerData("id").width).toBe(0);
      expect(cropper.getCropBoxData("id").width).toBe(160);
      expect(cropper.getData("id", true).width).toBe(160);
      expect(cropper.getImageData("id").aspectRatio).toBe(2);

      instance.image.$image.naturalHeight = 0;
      expect(cropper.getImageData("id").aspectRatio).toBe(0);
      instance.image.$image.naturalHeight = 320;

      expect(cropper.move("id", 1, 2)).toBe(instance.image);
      expect(cropper.move("id", 1, null)).toBe(instance.image);
      expect(cropper.moveTo("id", 3, 4)).toBe(instance.image);
      expect(cropper.moveTo("id", 3, null)).toBe(instance.image);
      expect(cropper.scale("id", 2, null)).toBe(instance.image);
      cropper.replace("id", "next.png");
      cropper.reset("id");
      cropper.resetSelection("id");
      cropper.centerSelection("id");
      cropper.clearSelection("id");
      expect(cropper.renderSelection("id")).toBe(instance.selection);
      expect(instance.selection.$render).toHaveBeenCalledTimes(1);
      cropper.moveSelectionTo("id", 5, 6);
      cropper.moveSelectionTo("id", 5, null);
      cropper.changeSelection("id", 1, 2, 10, 20, 2);
      expect(instance.selection.aspectRatio).toBe(2);
      cropper.changeSelection("id", 1, 2, null, null);

      instance.getCropperSelections = () => [instance.selection];
      cropper.changeSelectionByIndex("id", 0, 2, 3, 11, 22, 3);
      expect(instance.selection.aspectRatio).toBe(3);
      cropper.changeSelectionByIndex("id", 0, 2, 3, null, null);
      cropper.changeSelectionByIndex("id", 0, 2, 3, 11, 22);
      expect(cropper.changeSelectionByIndex("id", 2, 2, 3, 11, 22, 3)).toBeUndefined();

      cropper.createSelection("id", 1, 2, 3, 4);
      cropper.setSelectionShapeByIndex("id", 0, "circle");
      expect(instance.selection.getAttribute("data-cropper-face")).toBe("circle");
      cropper.setSelectionShapeByIndex("id", 2, "circle");
      expect(cropper.getSelectionCount("id")).toBe(1);
      expect(cropper.getSelectionsData("id")).toEqual([
        {
          index: 0,
          active: undefined,
          zoomable: false,
          x: 2,
          y: 3,
          width: 11,
          height: 22,
          aspectRatio: 3,
          shape: "circle",
        },
      ]);

      expect(cropper.zoomSelectionByIndex("id", 0, 0.25, 10, 20)).toBe(instance.selection);
      expect(instance.selection.$zoom).toHaveBeenLastCalledWith(0.25, 10, 20);
      expect(cropper.zoomSelectionByIndex("id", 0, 0.1, null, null)).toBe(instance.selection);
      expect(instance.selection.$zoom).toHaveBeenLastCalledWith(0.1, undefined, undefined);
      expect(cropper.zoomSelectionByIndex("id", 2, 0.1)).toBeUndefined();

      cropper.setSelectionAspectRatioByIndex("id", 0, 16 / 9);
      expect(instance.selection.aspectRatio).toBeCloseTo(16 / 9);
      cropper.setSelectionAspectRatioByIndex("id", 0, 0);
      expect(Number.isNaN(instance.selection.aspectRatio)).toBe(true);
      cropper.setSelectionAspectRatioByIndex("id", 2, 1);

      cropper.setSelectionZoomableByIndex("id", 0, true);
      expect(cropper.getSelectionsData("id")[0]?.zoomable).toBe(true);
      cropper.setSelectionZoomableByIndex("id", 0, false);
      expect(cropper.getSelectionsData("id")[0]?.zoomable).toBe(false);
      cropper.setSelectionZoomableByIndex("id", 2, true);

      cropper.setSelectionLimits("id", { minWidth: 20, maxWidth: 200 });
      cropper.setSelectionLimitsByIndex("id", 0, { minHeight: 25 });
      cropper.setSelectionLimitsByIndex("id", 0, null);
      cropper.setSelectionLimits("id", null);

      cropper.setSelectionShape("id", "default");
      expect(instance.selection.hasAttribute("data-cropper-face")).toBe(false);
      cropper.setSelectionShape("id", "pentagon");
      expect(instance.selection.getAttribute("data-cropper-face")).toBe("pentagon");

      cropper.rotate("id", 45);
      cropper.rotate("id", 15, 100, 200);
      expect(instance.image.$rotate).toHaveBeenLastCalledWith("15deg", 100, 200);
      cropper.zoom("id", 0.1, 50, 60);
      expect(instance.image.$zoom).toHaveBeenLastCalledWith(expect.any(Number), 50, 60);
      cropper.rotateTo("id", 90);
      instance.image.$setTransform(0, 0, 0, 0, 0, 0);
      cropper.rotateTo("id", 180);
      cropper.scale("id", 2, 3);
      instance.image.$setTransform(1, 0, 0, 0, 0, 0);
      cropper.scaleX("id", -1);
      instance.image.$setTransform(0, 0, 0, 1, 0, 0);
      cropper.scaleY("id", -1);

      cropper.setAspectRatio("id", 1);
      cropper.setCanvasData("id", { left: 1, top: 2, width: 100, height: 50 });
      cropper.setCanvasData("id", { width: 120 });
      cropper.setCanvasData("id", { height: 60 });
      cropper.setCanvasData("id", {});
      assignElementRect(instance.image, { left: 5, top: 6, width: 0, height: 0 });
      cropper.setCanvasData("id", { width: 10, height: 10 });
      assignElementRect(instance.image, { left: 5, top: 6, width: 320, height: 160 });

      cropper.setCropBoxData("id", { left: 1, top: 2, width: 20, height: 30 });
      cropper.setCropBoxData("id", {});
      instance.selection.aspectRatio = 16 / 9;
      const changeSpy = vi.spyOn(instance.selection, "$change");
      cropper.setCropBoxData("id", { left: 10, top: 20, width: null, height: null });
      expect(changeSpy).toHaveBeenCalledWith(10, 20, expect.any(Number), expect.any(Number), 16 / 9, true);
      changeSpy.mockRestore();

      const setTransformSpy = vi.spyOn(instance.image, "$setTransform");
      setTransformSpy.mockClear();
      cropper.setData("id", { x: 1, y: 2, rotate: null, scaleX: null, scaleY: null });
      expect(setTransformSpy).not.toHaveBeenCalled();
      setTransformSpy.mockRestore();

      cropper.setCanvasData("id", null as any);
      cropper.setCanvasData("id", { left: Number.NaN, top: Number.POSITIVE_INFINITY, width: Number.NaN, height: -5 });
      cropper.setCropBoxData("id", null as any);
      cropper.setCropBoxData("id", { left: Number.NaN, top: Number.NaN, width: Number.NaN, height: Number.NaN });
      cropper.setData("id", null as any);
      cropper.setData("id", { x: Number.NaN, y: Number.NaN, width: Number.NaN, height: Number.NaN, rotate: Number.NaN, scaleX: Number.NaN, scaleY: Number.NaN });

      cropper.setData("id", {
        x: 1,
        y: 2,
        width: 20,
        height: 30,
        rotate: 30,
        scaleX: 2,
        scaleY: 2,
      });
      cropper.setData("id", {});
      cropper.setData("id", { rotate: 10 });
      cropper.setData("id", { scaleX: 3 });
      cropper.setData("id", { scaleY: 4 });
      instance.image.$setTransform(-2, 0, 0, 2, 5, 6);
      cropper.setData("id", { rotate: 90 });
      const flippedTransform = instance.image.$getTransform();
      expect(
        flippedTransform[0] * flippedTransform[3] - flippedTransform[1] * flippedTransform[2],
      ).toBeLessThan(0);
      instance.image.$setTransform(0, 0, 0, 0, 0, 0);
      cropper.setData("id", { rotate: 45 });
      cropper.setDragMode("id", "move");
      cropper.setDragMode("id", "select");
      cropper.setDragMode("id", "invalid");

      const shade = instance.canvas.querySelector("cropper-shade") as MockCropperShade;
      shade.$render = vi.fn();
      cropper.renderShade("id");
      expect(shade.$render).toHaveBeenCalledTimes(1);
      shade.remove();
      cropper.renderShade("id");

      expect(instance.canvas.disabled).toBe(false);
    });

    it("covers helper fallback branches and invalid parameter guards", async () => {
      const cropper = await createDecorator();
      cropper.initCropper("id", createAttachedImageElement(), {} as any);
      const instance = latestInstance();

      instance.selection.style.minWidth = "5px";
      instance.selection.style.minHeight = "6px";
      cropper.changeSelection("id", 1, 2, 1, 1);
      expect(buildCropperTemplate({})).toContain("cropper-selection");
      expect((cropper as any).getLimitedSelection("id", { left: 1, top: 2 })).toEqual({
        x: 1,
        y: 2,
        width: 0,
        height: 0,
      });
      expect((cropper as any).getLimitedSelection("id", { width: 1, height: 1 })).toEqual({
        x: 0,
        y: 0,
        width: 1,
        height: 1,
      });
      expect((cropper as any).getLimitedSelection("id", { top: 2, width: 1, height: 1 })).toEqual({
        x: 0,
        y: 2,
        width: 1,
        height: 1,
      });
      expect(CROPPER_CONSTANTS.DOM.CROPPER_ELEMENT_TAGS.CANVAS).toBe("cropper-canvas");
      expect(getCropperSelectionCanvasOptions().width).toBeUndefined();

      // Verify built-in polygon clipping (even points >= 6, odd trailing value ignored, and < 6 skipped)
      const polyCtx = {
        beginPath: vi.fn(),
        moveTo: vi.fn(),
        lineTo: vi.fn(),
        closePath: vi.fn(),
        clip: vi.fn(),
      } as unknown as CanvasRenderingContext2D;
      const polyCanvas = { width: 200, height: 100 } as HTMLCanvasElement;
      getCropperSelectionCanvasOptions({ polygon: [50, 0, 100, 50, 0, 100, 99] }).beforeDraw(
        polyCtx,
        polyCanvas,
      );
      expect(polyCtx.moveTo).toHaveBeenCalledWith(100, 0);
      expect(polyCtx.lineTo).toHaveBeenCalledWith(200, 50);
      expect(polyCtx.lineTo).toHaveBeenCalledWith(0, 100);
      expect(polyCtx.closePath).toHaveBeenCalledTimes(1);
      expect(polyCtx.clip).toHaveBeenCalledTimes(1);

      const shortPolyCtx = {
        beginPath: vi.fn(),
        clip: vi.fn(),
      } as unknown as CanvasRenderingContext2D;
      getCropperSelectionCanvasOptions({ polygon: [50, 0, 100, 50] }).beforeDraw(
        shortPolyCtx,
        polyCanvas,
      );
      expect(shortPolyCtx.clip).not.toHaveBeenCalled();
      expect(clamp(1, null, null)).toBe(1);
      expect(roundNumericProperties({ value: 1.2, text: "x" })).toEqual({
        value: 1,
        text: "x",
      });

      instance.canvas.querySelector("cropper-handle[plain]")?.remove();
      cropper.setDragMode("id", "move");

      instance.image.$setTransform(0, 0, 0, 0, 0, 0);
      cropper.setData("id", { rotate: 10 });
      expect(() => cropper.initCropper("bad-image", null as any, {} as any)).toThrow(
        "Parameter 'image' must not be null",
      );
      expect(() =>
        cropper.initCropper("bad-options", createAttachedImageElement(), null as any),
      ).toThrow("Parameter 'optionsImage' must not be null");
    });

  // --- background canvas, streaming, and image replacement exports ---
    it("executes background canvas exports, chunked streaming, and object URL error paths", async () => {
      vi.useFakeTimers();
      const cropper = await createDecorator();
      cropper.initCropper("id", createAttachedImageElement(), {} as any);

      const receiver = createMockCanvasReceiver();
      const selectionReceiver = createMockCanvasReceiver();
      const indexedSelectionReceiver = createMockCanvasReceiver();
      const missingSelectionReceiver = createMockCanvasReceiver();
      const imageReceiver = createMockImageReceiver();
      const canvasImageReceiver = createMockImageReceiver();

      const croppedCanvas = createMockCanvas();
      await cropper.readBlobInChunks(
        createStreamableBlob(new Uint8Array([1, 2, 3])),
        imageReceiver,
        10,
      );
      cropper.getCroppedCanvasInBackground(
        "id",
        { width: 1, minWidth: 2, maxWidth: 3, height: 1, minHeight: 2, maxHeight: 3 },
        receiver,
      );
      cropper.getSelectionCanvasInBackground(
        "id",
        { fillColor: "red", imageSmoothingEnabled: true, imageSmoothingQuality: "high" },
        selectionReceiver,
      );
      cropper.getSelectionCanvasByIndexInBackground("id", 0, {}, indexedSelectionReceiver);
      cropper.getSelectionCanvasByIndexInBackground("id", 99, {}, missingSelectionReceiver);
      cropper.sendCanvasInChunks(croppedCanvas, canvasImageReceiver, "image/png", 1, 10);
      cropper.sendImageInChunks("id", {}, imageReceiver, "image/png", 1, 10);
      await vi.runAllTimersAsync();

      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "ReceiveCanvasReference",
        expect.anything(),
      );
      expect(selectionReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "ReceiveCanvasReference",
        expect.anything(),
      );
      expect(indexedSelectionReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "ReceiveCanvasReference",
        expect.anything(),
      );
      expect(missingSelectionReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleCanvasProcessingError",
        "Selection at index 99 was not found.",
      );
      expect(canvasImageReceiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");
      expect(imageReceiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");

      // Zero-copy Object URL export & error reporting paths
      const objectUrls = stubObjectUrls("blob:http://localhost/cropped");
      try {
        const objectUrlReceiver = createMockImageReceiver();
        const croppedObjectUrlReceiver = createMockImageReceiver();
        const nullBlobReceiver = createMockImageReceiver();
        const throwingCanvasReceiver = createMockImageReceiver();
        const chunkErrorReceiver = createMockImageReceiver();
        const missingCropperReceiver = createMockImageReceiver();
        const missingCanvasReceiver = createMockCanvasReceiver();
        const missingSelectionCanvasReceiver = createMockCanvasReceiver();

        const nullBlobCanvas = createMockCanvas({ blob: null });
        const throwingCanvas = createMockCanvas({ throwOnToBlob: new Error("toBlob exploded") });

        cropper.sendCanvasObjectUrlInBackground(croppedCanvas, objectUrlReceiver, "image/png", 1);
        cropper.sendFullCanvasObjectUrlInBackground(
          "id",
          {},
          croppedObjectUrlReceiver,
          "image/png",
          1,
        );
        cropper.sendCroppedCanvasObjectUrlInBackground(
          "id",
          {},
          croppedObjectUrlReceiver,
          "image/png",
          1,
        );
        cropper.sendCanvasObjectUrlInBackground(nullBlobCanvas, nullBlobReceiver, "image/png", 1);
        cropper.sendCanvasObjectUrlInBackground(
          throwingCanvas,
          throwingCanvasReceiver,
          "image/png",
          1,
        );
        cropper.sendCanvasInChunks(nullBlobCanvas, chunkErrorReceiver, "image/png", 1);
        cropper.sendCanvasInChunks(throwingCanvas, chunkErrorReceiver, "image/png", 1);
        cropper.sendImageInChunks("missing", {}, missingCropperReceiver, "image/png", 1);
        cropper.sendCroppedCanvasObjectUrlInBackground(
          "missing",
          {},
          missingCropperReceiver,
          "image/png",
          1,
        );
        cropper.getCroppedCanvasInBackground("missing", {}, missingCanvasReceiver);
        cropper.getSelectionCanvasInBackground("missing", {}, missingSelectionCanvasReceiver);
        cropper.getSelectionCanvasByIndexInBackground(
          "missing",
          0,
          {},
          missingSelectionCanvasReceiver,
        );
        await vi.runAllTimersAsync();

        expect(objectUrlReceiver.invokeMethodAsync).toHaveBeenCalledWith(
          "CompleteImageTransferWithChunk",
          new TextEncoder().encode("blob:http://localhost/cropped"),
        );
        expect(croppedObjectUrlReceiver.invokeMethodAsync).toHaveBeenCalledWith(
          "CompleteImageTransferWithChunk",
          new TextEncoder().encode("blob:http://localhost/cropped"),
        );
        expect(nullBlobReceiver.invokeMethodAsync).toHaveBeenCalledWith(
          "HandleImageProcessingError",
          "Failed to create image Blob from canvas.",
        );
        expect(throwingCanvasReceiver.invokeMethodAsync).toHaveBeenCalledWith(
          "HandleImageProcessingError",
          "toBlob exploded",
        );
        expect(chunkErrorReceiver.invokeMethodAsync).toHaveBeenCalledWith(
          "HandleImageProcessingError",
          expect.any(String),
        );
        expect(missingCropperReceiver.invokeMethodAsync).toHaveBeenCalledWith(
          "HandleImageProcessingError",
          expect.stringContaining("missing"),
        );
        expect(missingCanvasReceiver.invokeMethodAsync).toHaveBeenCalledWith(
          "HandleCanvasProcessingError",
          expect.stringContaining("missing"),
        );
        expect(missingSelectionCanvasReceiver.invokeMethodAsync).toHaveBeenCalledWith(
          "HandleCanvasProcessingError",
          expect.stringContaining("missing"),
        );
      } finally {
        objectUrls.restore();
      }
    });

    it("replaces images in background from streams and input elements and exports selection object URLs", async () => {
      vi.useFakeTimers();
      const cropper = await createDecorator();
      cropper.initCropper("v231", createAttachedImageElement(), {} as any);

      const urls = ["blob:replaced-1", "blob:replaced-2", "blob:selection-1", "blob:selection-2"];
      let urlIndex = 0;
      const objectUrls = stubObjectUrls(() => urls[urlIndex++] ?? "blob:fallback");

      try {
        const receiverSuccess = createMockImageReceiver();
        cropper.replaceImageInBackground(
          "v231",
          createMockStreamReference(new Uint8Array([1, 2, 3]).buffer, { includeStream: false }),
          receiverSuccess,
        );
        await vi.runAllTimersAsync();
        expect(receiverSuccess.invokeMethodAsync).toHaveBeenCalledTimes(1);
        expect(receiverSuccess.invokeMethodAsync).toHaveBeenNthCalledWith(
          1,
          "CompleteImageTransferWithChunk",
          new TextEncoder().encode("blob:replaced-1"),
        );

        const file = new File(["img"], "test.png", { type: "image/png" });
        const inputEl = { files: [file] } as unknown as HTMLInputElement;
        const receiverInputSuccess = createMockImageReceiver();
        cropper.replaceImageFromInputElementInBackground(
          "v231",
          inputEl,
          receiverInputSuccess,
          0,
          undefined,
          true,
        );
        await vi.runAllTimersAsync();
        expect(receiverInputSuccess.invokeMethodAsync).toHaveBeenCalledTimes(1);
        expect(receiverInputSuccess.invokeMethodAsync).toHaveBeenNthCalledWith(
          1,
          "CompleteImageTransferWithChunk",
          new TextEncoder().encode("blob:replaced-2"),
        );

        const selectionObjectUrlReceiver = createMockImageReceiver();
        const selectionByIndexObjectUrlReceiver = createMockImageReceiver();
        cropper.sendSelectionCanvasObjectUrlInBackground(
          "v231",
          {},
          selectionObjectUrlReceiver,
          "image/png",
          1,
        );
        cropper.sendSelectionCanvasObjectUrlByIndexInBackground(
          "v231",
          0,
          {},
          selectionByIndexObjectUrlReceiver,
          "image/png",
          1,
        );
        await vi.runAllTimersAsync();
        expect(selectionObjectUrlReceiver.invokeMethodAsync).toHaveBeenCalled();
        expect(selectionByIndexObjectUrlReceiver.invokeMethodAsync).toHaveBeenCalled();

        const receiverError = createMockImageReceiver(async () => undefined);
        cropper.replaceImageInBackground(
          "v231",
          createMockStreamReference(new ArrayBuffer(0), {
            includeStream: false,
            failWith: new Error("stream failed"),
          }),
          receiverError,
        );
        await vi.runAllTimersAsync();
        expect(receiverError.invokeMethodAsync).toHaveBeenCalledWith(
          "HandleImageProcessingError",
          "stream failed",
        );

        const receiverInputError = createMockImageReceiver(async () => undefined);
        cropper.replaceImageFromInputElementInBackground("v231", null, receiverInputError);
        await vi.runAllTimersAsync();
        expect(receiverInputError.invokeMethodAsync).toHaveBeenCalledWith(
          "HandleImageProcessingError",
          "A valid file input element with selected files is required.",
        );
      } finally {
        cropper.destroy("v231");
        objectUrls.restore();
      }
    });

  // --- events, zoom limits, correlation routing, and rAF coalescing ---
    it("executes zoom limits, event serialization, and destroy cleanup", async () => {
      const cropper = await createDecorator();
      const dotNet = createMockCropperComponentReceiver();
      cropper.initCropper(
        "id",
        createAttachedImageElement(),
        { zoomOnWheel: true, zoomOnTouch: true } as any,
        dotNet,
      );
      const instance = latestInstance();

      cropper.setZoomLimits("id", 0.5, 2);
      instance.selection.width = 400;
      instance.selection.height = 300;
      cropper.zoom("id", 0.5);
      instance.selection.width = 10;
      instance.selection.height = 10;
      cropper.zoom("id", 0);
      instance.image.$setTransform(0, 0, 0, 0, 0, 0);
      cropper.setZoomLimits("id", undefined, undefined);
      cropper.zoom("id", 0.5);
      cropper.zoomTo("id", 1, 0, 0);

      cropper.initCropper("disabled-zoom", createAttachedImageElement(), {
        zoomOnWheel: false,
        zoomOnTouch: false,
      } as any);
      const disabledZoomInstance = latestInstance();
      expect(cropper.zoom("disabled-zoom", 1)).toBe(disabledZoomInstance.image);
      expect(disabledZoomInstance.image.$zoom).toHaveBeenCalled();

      expect(
        cropper.getJSEventData(
          new CustomEvent("action", { detail: { action: "scale", oldRatio: 1, ratio: 2 } }),
          "id",
        ).type,
      ).toBe("zoom");
      expect(
        cropper.getJSEventData(new CustomEvent("actionstart", { detail: { action: "move" } }), "id")
          .type,
      ).toBe("cropstart");
      expect(
        cropper.getJSEventData(new CustomEvent("actionmove", { detail: { action: "move" } }), "id")
          .type,
      ).toBe("cropmove");
      expect(
        cropper.getJSEventData(new CustomEvent("actionend", { detail: { action: "move" } }), "id")
          .type,
      ).toBe("cropend");
      expect(
        cropper.getJSEventData(new CustomEvent("change", { detail: { action: "move" } }), "id")
          .type,
      ).toBe("crop");
      expect(
        cropper.getJSEventData(new CustomEvent("change", { detail: { action: "move" } }), "id")
          .correlationId,
      ).toBe("id");

      cropper.onReady(dotNet, "id");
      cropper.onCropStart(
        dotNet,
        new CustomEvent("actionstart", { detail: { action: "move" } }),
        "id",
      );
      cropper.onCropMove(
        dotNet,
        new CustomEvent("actionmove", { detail: { action: "move" } }),
        "id",
      );
      cropper.onCropEnd(dotNet, new CustomEvent("actionend", { detail: { action: "move" } }), "id");
      cropper.onZoom(
        dotNet,
        new CustomEvent("action", { detail: { action: "scale", oldRatio: 1, ratio: 1.2 } }),
        "id",
      );
      expect(dotNet.invokeMethodAsync).toHaveBeenLastCalledWith(
        "CropperIsZoomed",
        expect.objectContaining({
          correlationId: "id",
          detail: expect.objectContaining({ oldRatio: 1, ratio: 1.2 }),
        }),
      );

      instance.image.$setTransform(1, 0, 0, 1, 0, 0);
      cropper.setZoomLimits("id", undefined, undefined);
      cropper.onZoom(
        dotNet,
        new CustomEvent("action", { detail: { action: "scale", scale: 0.1 } }),
        "id",
      );
      expect(dotNet.invokeMethodAsync).toHaveBeenLastCalledWith(
        "CropperIsZoomed",
        expect.objectContaining({
          detail: expect.objectContaining({ oldRatio: 1 / 1.1, ratio: 1 }),
        }),
      );

      expect(
        cropper.getJSEventData(
          new CustomEvent("action", {
            detail: { action: "scale", relatedEvent: new Event("wheel") },
          }),
          "id",
        ).detail.originalEvent,
      ).toEqual(expect.anything());
      expect(
        cropper.getJSEventData(
          new CustomEvent("action", { detail: { originalEvent: new Event("pointerdown") } }),
          "id",
        ).detail.originalEvent,
      ).toEqual(expect.anything());
      expect(
        cropper.getJSEventData(
          new CustomEvent("actionstart", {
            detail: { action: "select", relatedEvent: new Event("pointerdown") },
          }),
          "id",
        ).detail.originalEvent,
      ).toEqual(expect.anything());
      cropper.getJSEventData(new CustomEvent("custom"), "id");

      cropper.initCropper("", createAttachedImageElement(), {} as any);
      cropper.onCrop(dotNet, new CustomEvent("change", { detail: { action: "move" } }), undefined);

      cropper.initCropper(
        "id",
        createAttachedImageElement(),
        { zoomOnWheel: true, zoomOnTouch: true } as any,
        dotNet,
      );
      const registeredInstance = latestInstance();
      registeredInstance.canvas.dispatchEvent(
        new CustomEvent("actionstart", { detail: { action: "move" } }),
      );
      registeredInstance.canvas.dispatchEvent(
        new CustomEvent("actionmove", { detail: { action: "move" } }),
      );
      registeredInstance.canvas.dispatchEvent(
        new CustomEvent("actionend", { detail: { action: "move" } }),
      );
      registeredInstance.canvas.dispatchEvent(
        new CustomEvent("action", {
          cancelable: true,
          detail: { action: "select", startX: 30, startY: 50, endX: 70, endY: 100 },
        }),
      );
      expect(registeredInstance.selection.$change).toHaveBeenLastCalledWith(
        20,
        30,
        40,
        50,
        expect.any(Number),
        true,
      );

      cropper.removeSelectionByIndex("id", 10);
      cropper.removeSelectionByIndex("id", 0);
      expect(registeredInstance.selection.$clear).toHaveBeenCalled();

      const removableSelection = patchSelection(document.createElement("cropper-selection"));
      registeredInstance.canvas.appendChild(removableSelection);
      cropper.removeSelectionByIndex("id", 1);
      expect(removableSelection.isConnected).toBe(false);

      registeredInstance.canvas.dispatchEvent(
        new CustomEvent("action", { detail: { action: "move" } }),
      );
      registeredInstance.canvas.dispatchEvent(
        new CustomEvent("action", { detail: { action: "scale", ratio: 1.5 } }),
      );
      registeredInstance.selection.dispatchEvent(
        new CustomEvent("change", {
          cancelable: true,
          detail: { left: -10, top: -20, width: 400, height: 300 },
        }),
      );
      registeredInstance.selection.dispatchEvent(
        new CustomEvent("change", {
          cancelable: true,
          detail: { x: 1, y: 2, width: 10, height: 10 },
        }),
      );

      cropper.destroy("id");
      expect(dotNet.invokeMethodAsync).toHaveBeenCalled();
      expect((cropper as any).state.eventHandlers.has("id")).toBe(false);
      expect((cropper as any).state.instances.has("id")).toBe(false);
      expect((cropper as any).state.instanceOptions.has("id")).toBe(false);
      expect((cropper as any).state.zoomLimits.has("id")).toBe(false);
      expect((cropper as any).state.zoomEventRatios.has("id")).toBe(false);
      expect((cropper as any).state.selectionLimits.has("id")).toBe(false);
      expect((cropper as any).state.selectionIndexLimits.has("id")).toBe(false);
    });

    it("routes events to the registered cropper component with correlation ids", async () => {
      const cropper = await createDecorator();
      const firstDotNet = createMockCropperComponentReceiver();
      const secondDotNet = createMockCropperComponentReceiver();

      cropper.initCropper("first-id", createAttachedImageElement(), {} as any, firstDotNet);
      const firstInstance = latestInstance();
      cropper.initCropper("second-id", createAttachedImageElement(), {} as any, secondDotNet);
      const secondInstance = latestInstance();

      firstDotNet.invokeMethodAsync.mockClear();
      secondDotNet.invokeMethodAsync.mockClear();

      firstInstance.canvas.dispatchEvent(
        new CustomEvent("action", { bubbles: true, detail: { action: "move" } }),
      );
      secondInstance.canvas.dispatchEvent(
        new CustomEvent("action", { bubbles: true, detail: { action: "scale", ratio: 1.1 } }),
      );

      expect(firstDotNet.invokeMethodAsync).toHaveBeenCalledWith(
        "CropperIsCropped",
        expect.objectContaining({ correlationId: "first-id" }),
      );
      expect(secondDotNet.invokeMethodAsync).toHaveBeenCalledWith(
        "CropperIsZoomed",
        expect.objectContaining({ correlationId: "second-id" }),
      );
      expect(firstDotNet.invokeMethodAsync).not.toHaveBeenCalledWith(
        "CropperIsZoomed",
        expect.anything(),
      );
      expect(secondDotNet.invokeMethodAsync).not.toHaveBeenCalledWith(
        "CropperIsCropped",
        expect.anything(),
      );
    });

    it("coalesces rapid onCrop and onCropMove bursts per animation frame and cleans up on destroy", async () => {
      const raf = stubAnimationFrame();

      try {
        const cropper = await createDecorator();
        const dotNet = createMockCropperComponentReceiver();
        cropper.initCropper("perf", createAttachedImageElement(), {} as any, dotNet);
        const instance = latestInstance();
        dotNet.invokeMethodAsync.mockClear();

        // Rapid burst of 5 move events inside one frame -> 1 leading + 1 trailing after rAF
        for (let i = 0; i < 5; i++) {
          instance.canvas.dispatchEvent(new CustomEvent("actionmove", { bubbles: true }));
        }
        expect(
          dotNet.invokeMethodAsync.mock.calls.filter(([method]) => method === "CropperIsMoved")
            .length,
        ).toBe(1);

        // Duplicate identical onCrop events in same frame -> deduplicated
        instance.selection.x = 10;
        instance.selection.width = 120;
        instance.canvas.dispatchEvent(new CustomEvent("action", { detail: { action: "move" } }));
        instance.canvas.dispatchEvent(new CustomEvent("change"));
        expect(
          dotNet.invokeMethodAsync.mock.calls.filter(([method]) => method === "CropperIsCropped")
            .length,
        ).toBe(1);

        // Flush pending rAF callbacks after geometry changes
        instance.selection.x = 25;
        raf.flushAll(16);
        expect(
          dotNet.invokeMethodAsync.mock.calls.filter(([method]) => method === "CropperIsMoved")
            .length,
        ).toBe(2);
        expect(
          dotNet.invokeMethodAsync.mock.calls.filter(([method]) => method === "CropperIsCropped")
            .length,
        ).toBe(2);

        // Trigger another pending rAF then destroy -> cancels rAF and removes capture listeners
        instance.canvas.dispatchEvent(new CustomEvent("actionmove", { bubbles: true }));
        cropper.destroy("perf");
        expect(raf.cancelAnimationFrame).toHaveBeenCalled();
      } finally {
        raf.restore();
      }
    });

  // --- viewers, previews, and error handling ---
    it("handles viewers, preview inputs, indexed viewer branches, errors, and destroy", async () => {
      const cropper = await createDecorator();
      const image = createAttachedImageElement();
      const preview = document.createElement("div");
      preview.className = "preview";
      document.body.appendChild(preview);

      cropper.initCropper("id", image, { preview: ".preview" } as any);
      const idInstance = latestInstance();
      cropper.initCropper("element-preview", createAttachedImageElement(), { preview } as any);
      cropper.initCropper("array-preview", createAttachedImageElement(), {
        preview: [preview],
      } as any);
      cropper.initCropper("no-preview", createAttachedImageElement(), { preview: null } as any);
      expect(getPreviewElements(null)).toEqual([]);

      const viewer = document.createElement("div");
      cropper.initializeViewer("id", viewer, "viewer-id");
      cropper.syncStandaloneViewer(null);

      const pendingViewer = document.createElement("div");
      pendingViewer.innerHTML = "pending";
      cropper.initializeViewer("pending", pendingViewer);
      expect(pendingViewer.innerHTML).toBe("pending");

      idInstance.selection.removeAttribute("id");
      idInstance.selection.id = "existing-selection";
      const viewerById = document.createElement("div");
      viewerById.id = "viewer-by-id";
      document.body.appendChild(viewerById);
      cropper.initializeViewer("id", null, "viewer-by-id");
      expect(viewer.children.length).toBe(1);
      expect(() => cropper.initializeViewer("id", null)).toThrow("Viewer element was not found.");
      expect(() => cropper.getCanvasData("missing")).toThrow(
        "Cropper instance 'missing' was not found.",
      );

      const consoleError = vi.spyOn(console, "error").mockImplementation(() => undefined);
      expect(() => cropper.initCropper("bad", {} as any, {} as any)).toThrow(TypeError);
      expect(consoleError).toHaveBeenCalled();
      consoleError.mockRestore();

      idInstance.getCropperSelection = () => null;
      expect(() => cropper.getCanvasData("id")).toThrow("Cropper instance 'id' was not found.");
      idInstance.getCropperSelection = () => idInstance.selection;

      const defaultOptionsDotNet = createMockCropperComponentReceiver();
      cropper.initCropper(
        "default-options",
        createAttachedImageElement(),
        {} as any,
        defaultOptionsDotNet,
      );
      latestInstance().selection.dispatchEvent(
        new CustomEvent("change", { cancelable: true, detail: { width: 1, height: 1 } }),
      );

      // Cover remaining branch paths across Data, Selection, and Viewer commands
      cropper.initCropper("cov-branches", createAttachedImageElement(), {} as any);
      const covInstance = latestInstance();
      // Cover getCanvas with min/max bounds and omitted width/height, setAspectRatio(0) -> NaN, and rotated getData/getImageData
      const canvasReceiver = {
        invokeMethodAsync: vi.fn().mockResolvedValue(undefined),
      } as any;
      cropper.getCanvasInBackground("cov-branches", { minWidth: 100, maxWidth: 250 }, canvasReceiver);
      cropper.getCanvasInBackground("cov-branches", { maxHeight: 150 }, canvasReceiver);
      await new Promise((resolve) => setTimeout(resolve, 0));
      vi.spyOn(covInstance.canvas, "getBoundingClientRect").mockReturnValueOnce({
        left: 0,
        top: 0,
        width: 0,
        height: 0,
        right: 0,
        bottom: 0,
        x: 0,
        y: 0,
        toJSON: () => ({}),
      } as DOMRect);
      cropper.getCanvasInBackground("cov-branches", { minHeight: 50 }, canvasReceiver);
      await new Promise((resolve) => setTimeout(resolve, 0));

      cropper.setAspectRatio("cov-branches", 0);
      expect(Number.isNaN(covInstance.selection.aspectRatio)).toBe(true);

      covInstance.image.$getTransform.mockReturnValueOnce([0, 1, -1, 0, 10, 20]);
      const rotatedData = cropper.getData("cov-branches");
      expect(rotatedData.scaleX).toBe(1);
      expect(rotatedData.scaleY).toBe(1);

      cropper.setCropBoxData("cov-branches", { width: 0, height: 0 });
      cropper.setData("cov-branches", { width: 0, height: 0 });
      cropper.changeSelection("cov-branches", 0, 0, 0, 0);
      covInstance.selection.width = 0;
      covInstance.selection.height = 0;
      cropper.changeSelectionByIndex("cov-branches", 0, 0, 0, 0, 0);
      covInstance.selection.width = 120;
      covInstance.selection.height = 80;

      // Remove inactive selection while another selection stays active
      const extraSel = patchSelection(document.createElement("cropper-selection"));
      extraSel.active = false;
      covInstance.selection.active = true;
      covInstance.canvas.appendChild(extraSel);
      cropper.removeSelectionByIndex("cov-branches", 1);

      // Indexed viewers: single selection, out-of-range index, multi-selection, and re-render branch
      const indexedViewerHost = document.createElement("div");
      covInstance.selection.removeAttribute("id");
      covInstance.selection.id = "";
      cropper.initializeViewer("cov-branches", indexedViewerHost);
      expect(indexedViewerHost.firstElementChild?.getAttribute("selection")).toBe(
        "#cropper-selection-cov-branches",
      );

      const createdViewer = indexedViewerHost.firstElementChild as MockCropperViewer;
      createdViewer.$render = vi.fn();
      createdViewer.$selection = null;
      cropper.initializeViewer("cov-branches", indexedViewerHost, 0);
      const remountedViewer = indexedViewerHost.firstElementChild as MockCropperViewer;
      expect(remountedViewer).not.toBe(createdViewer);
      expect(createdViewer.$render).not.toHaveBeenCalled();
      remountedViewer.$render = vi.fn();
      remountedViewer.$selection = covInstance.selection;
      cropper.initializeViewer("cov-branches", indexedViewerHost, 0);
      expect(remountedViewer.$render).toHaveBeenCalledTimes(1);

      cropper.initializeViewer("cov-branches", indexedViewerHost, 99);
      expect(indexedViewerHost.children.length).toBe(0);

      const secondViewerSel = patchSelection(document.createElement("cropper-selection"));
      secondViewerSel.active = true;
      secondViewerSel.id = "custom-active-id";
      covInstance.selection.active = false;
      covInstance.canvas.appendChild(secondViewerSel);
      cropper.initializeViewer("cov-branches", indexedViewerHost, 1);
      expect(indexedViewerHost.firstElementChild?.getAttribute("selection")).toBe(
        "#custom-active-id",
      );
      cropper.initializeViewer("cov-branches", indexedViewerHost, 0);
      expect(indexedViewerHost.firstElementChild?.getAttribute("selection")).toBe(
        "#cropper-selection-cov-branches-0",
      );

      const originalGetSelections = covInstance.getCropperSelections;
      covInstance.getCropperSelections = undefined;
      cropper.initializeViewer("cov-branches", indexedViewerHost, 0);
      expect(indexedViewerHost.children.length).toBe(0);
      covInstance.getCropperSelections = originalGetSelections;

      cropper.destroy("cov-branches");
      cropper.destroy("id");
      cropper.destroy("id");
      expect(idInstance.destroy).toHaveBeenCalled();
    });

    it("supports v2.3.1 canvas/image/selection/shade/viewer commands, custom template, and options.data", async () => {
      vi.useFakeTimers();
      const cropper = await createDecorator();

      // Custom template & options.data JSON property
      const customTemplate =
        "<cropper-canvas><cropper-image></cropper-image><cropper-shade></cropper-shade><cropper-selection></cropper-selection></cropper-canvas>";
      cropper.initCropper("v231", createAttachedImageElement(), {
        template: customTemplate,
        data: { x: 12, y: 18, width: 100, height: 80 },
      } as any);
      const instance = latestInstance();
      expect(instance.template).toBe(customTemplate);
      expect(instance.selection.$change).toHaveBeenCalledWith(12, 18, 100, 80, Number.NaN, true);

      // Canvas setAction, shade change/reset (with and without shade element)
      cropper.setAction("v231", "rotate");
      expect(instance.canvas.$setAction).toHaveBeenCalledWith("rotate");

      const shade = instance.canvas.querySelector("cropper-shade") as MockCropperShade;
      shade.$change = vi.fn();
      shade.$reset = vi.fn();
      cropper.changeShade("v231", 5, 10, 80, 60);
      cropper.changeShade("v231", 5, 10, null, null);
      cropper.resetShade("v231");
      expect(shade.$change).toHaveBeenCalledWith(5, 10, 80, 60);
      expect(shade.$change).toHaveBeenCalledWith(5, 10, undefined, undefined);
      expect(shade.$reset).toHaveBeenCalledTimes(1);

      shade.remove();
      cropper.changeShade("v231", 1, 2);
      cropper.resetShade("v231");

      // Full canvas background export
      const canvasReceiver = createMockCanvasReceiver();
      await cropper.getCanvasInBackground("v231", { width: 200 }, canvasReceiver);
      await vi.runAllTimersAsync();
      expect(instance.canvas.$toCanvas).toHaveBeenCalled();
      expect(canvasReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "ReceiveCanvasReference",
        expect.anything(),
      );

      // Image skew, translate, transform, setTransform, getTransform, resetTransform
      cropper.skew("v231", 0.1);
      cropper.skew("v231", 0.1, 0.2);
      cropper.translate("v231", 15);
      cropper.translate("v231", 15, 25);
      cropper.transform("v231", 1, 0, 0, 1, 10, 20);
      cropper.setTransform("v231", [2, 0, 0, 2, 5, 6]);
      expect(cropper.getTransform("v231")).toEqual([2, 0, 0, 2, 5, 6]);
      cropper.resetTransform("v231");
      expect(instance.image.$skew).toHaveBeenCalledWith(0.1);
      expect(instance.image.$skew).toHaveBeenCalledWith(0.1, 0.2);
      expect(instance.image.$translate).toHaveBeenCalledWith(15);
      expect(instance.image.$translate).toHaveBeenCalledWith(15, 25);
      expect(instance.image.$transform).toHaveBeenCalledWith(1, 0, 0, 1, 10, 20);
      expect(instance.image.$setTransform).toHaveBeenCalledWith([2, 0, 0, 2, 5, 6]);
      expect(instance.image.$resetTransform).toHaveBeenCalled();

      // Selection move, resize, zoom
      cropper.moveSelection("v231", 5);
      cropper.moveSelection("v231", 5, 10);
      cropper.resizeSelection("v231", "ne-resize", 20, -10, 1.5);
      cropper.resizeSelection("v231", "se-resize", null, null, null);
      cropper.zoomSelection("v231", 0.2, 50, 60);
      cropper.zoomSelection("v231", -0.1, null, null);
      expect(instance.selection.$move).toHaveBeenCalledWith(5);
      expect(instance.selection.$move).toHaveBeenCalledWith(5, 10);
      expect(instance.selection.$resize).toHaveBeenCalledWith("ne-resize", 20, -10, 1.5);
      expect(instance.selection.$resize).toHaveBeenCalledWith(
        "se-resize",
        undefined,
        undefined,
        undefined,
      );
      expect(instance.selection.$zoom).toHaveBeenCalledWith(0.2, 50, 60);
      expect(instance.selection.$zoom).toHaveBeenCalledWith(-0.1, undefined, undefined);

      // Viewer options (resize, slottable, themeColor, hidden, shadowRootMode + re-creation on shadowRootMode change)
      const viewerHost = document.createElement("div");
      viewerHost.id = "v231-viewer";
      document.body.appendChild(viewerHost);
      cropper.initializeViewer("v231", viewerHost, 0, {
        resize: "both",
        slottable: true,
        themeColor: "#ff0000",
        hidden: true,
        shadowRootMode: "open",
      });
      const firstViewer = viewerHost.firstElementChild as MockCropperViewer;
      expect(firstViewer.getAttribute("resize")).toBe("both");
      expect(firstViewer.getAttribute("slottable")).toBe("true");
      expect(firstViewer.getAttribute("theme-color")).toBe("#ff0000");
      expect(firstViewer.hasAttribute("hidden")).toBe(true);
      expect(firstViewer.getAttribute("shadow-root-mode")).toBe("open");

      firstViewer.$selection = instance.selection;
      firstViewer.$render = vi.fn();
      cropper.initializeViewer("v231", null, 0, "v231-viewer", {
        hidden: false,
      });
      expect(firstViewer.hasAttribute("hidden")).toBe(false);
      expect(firstViewer.$render).toHaveBeenCalledTimes(1);

      // Changing shadowRootMode forces recreating <cropper-viewer>
      cropper.initializeViewer("v231", viewerHost, 0, {
        shadowRootMode: "closed",
      });
      const recreatedViewer = viewerHost.firstElementChild as MockCropperViewer;
      expect(recreatedViewer).not.toBe(firstViewer);
      expect(recreatedViewer.getAttribute("shadow-root-mode")).toBe("closed");

      // Clearing viewer attributes removes them cleanly
      recreatedViewer.$selection = instance.selection;
      recreatedViewer.$render = vi.fn();
      cropper.initializeViewer("v231", viewerHost, 0, {
        resize: null,
        slottable: null,
        themeColor: "",
        shadowRootMode: null,
        hidden: null,
      });
      expect(recreatedViewer.hasAttribute("resize")).toBe(false);
      expect(recreatedViewer.hasAttribute("slottable")).toBe(false);
      expect(recreatedViewer.hasAttribute("theme-color")).toBe(false);
      expect(recreatedViewer.hasAttribute("shadow-root-mode")).toBe(false);
      expect(recreatedViewer.hasAttribute("hidden")).toBe(false);

      cropper.destroy("v231");
    });

    it("applies multi-selection selectionsOptions and preserves caller correlationId", async () => {
      const cropper = await createDecorator();
      const options: any = {
        correlationId: "custom-corr",
        minCropBoxWidth: 20,
        minCropBoxHeight: 30,
        selectionsOptions: [
          { x: 10, y: 10, width: 50, height: 50, gridOptions: { rows: 5 } },
          { x: 80, y: 80, width: 60, height: 60 },
        ],
      };

      cropper.initCropper("multi-sel", createAttachedImageElement(), options);
      expect(options.correlationId).toBe("custom-corr");

      // Exercise applyCropperOptions with 2 DOM selections and 3 selectionsOptions entries (covers both truthy/falsy)
      const instance = latestInstance();
      const domSelection = document.createElement("cropper-selection") as any;
      instance.canvas.appendChild(domSelection);
      applyCropperOptions(
        "multi-sel",
        {
          ...options,
          imageOptions: {
            elementtiming: "hero-cropper",
            initialFit: "cover",
          },
          selectionsOptions: [
            { x: 10, y: 10, width: 50, height: 50, gridOptions: { rows: 5 } },
            { x: 80, y: 80, width: 60, height: 60 },
            { x: 120, y: 120, width: 40, height: 40 },
            { x: 160, y: 160, width: 30, height: 30 },
          ],
        },
        {
          getCropperParts: () =>
            ({
              instance,
              canvas: instance.canvas,
              image: instance.image,
              selection: instance.selection,
            }) as any,
          tryGetCropperParts: () =>
            ({
              instance,
              canvas: instance.canvas,
              image: instance.image,
              selection: instance.selection,
            }) as any,
          setInstanceOptions: vi.fn(),
          setData: vi.fn(),
          initializeViewer: vi.fn(),
        },
      );
      expect((instance.image as any).elementtiming).toBe("hero-cropper");
      expect((instance.image as any).initialFit).toBe("cover");
      expect(instance.selection.x).toBe(10);
      expect(domSelection.x).toBe(120);

      // Exercise standalone element background exports wired through CropperBackgroundExports
      vi.useFakeTimers();
      const mockCanvas = createMockCanvas();
      const standaloneCanvas = document.createElement("cropper-canvas") as any;
      standaloneCanvas.$toCanvas = vi.fn().mockResolvedValue(mockCanvas);
      const canvasReceiver = createMockCanvasReceiver();
      const imageReceiver = createMockImageReceiver();

      cropper.canvasElementToCanvasInBackground(standaloneCanvas, { width: 50 }, canvasReceiver);
      cropper.canvasElementToObjectUrlInBackground(
        standaloneCanvas,
        { width: 50 },
        imageReceiver,
        "image/png",
        0.9,
      );
      await vi.runAllTimersAsync();
      vi.useRealTimers();

      cropper.destroy("multi-sel");
    });

    it("ignores stale $ready callback when instance is destroyed before ready resolves", async () => {
      const cropper = await createDecorator();
      cropper.initCropper("stale-ready", createAttachedImageElement(), {} as any);
      const instance = latestInstance();
      let resolveReady: ((image: HTMLImageElement) => void) | undefined;
      instance.image.$ready = vi.fn(
        () =>
          new Promise<HTMLImageElement>((resolve) => {
            resolveReady = resolve;
          }),
      );

      const dotNetRef = createMockCropperComponentReceiver();
      (cropper as any).registerEvents("stale-ready", dotNetRef, "stale-ready");

      cropper.destroy("stale-ready");
      resolveReady?.(instance.image as unknown as HTMLImageElement);
      await Promise.resolve();

      expect(dotNetRef.invokeMethodAsync).not.toHaveBeenCalled();
    });

    it("revokes replaced blob URL via standalone macrotask even after immediate destroy", async () => {
      vi.useFakeTimers();
      const objectUrls = stubObjectUrls();
      try {
        const cropper = await createDecorator();
        cropper.initCropper("timer-id", createAttachedImageElement(), {} as any);
        const instance = latestInstance();
        instance.image.src = "blob:http://localhost/old-image";
        cropper.replace("timer-id", "blob:http://localhost/new-image", true);

        cropper.destroy("timer-id");
        vi.runAllTimers();
        expect(objectUrls.revokeObjectURL).toHaveBeenCalledWith("blob:http://localhost/old-image");
      } finally {
        objectUrls.restore();
        vi.useRealTimers();
      }
    });

    it("supports combined declarative selectionsOptions, imperative createSelection/removeSelectionByIndex, and Options.Template coexistence", async () => {
      const cropper = await createDecorator();
      const dotNetRef = createMockCropperComponentReceiver();

      // 1. Declarative multi-selection via selectionsOptions with selectionMaximumCount = 3
      cropper.initCropper(
        "mixed-sel",
        createAttachedImageElement(),
        {
          selectionMaximumCount: 3,
          selectionsOptions: [
            { x: 10, y: 15, width: 80, height: 60, active: true, multiple: true },
            { x: 100, y: 20, width: 70, height: 50, active: false, multiple: true },
          ],
        } as any,
        dotNetRef,
      );

      const mixedInstance = latestInstance();
      const initialSelections = mixedInstance.getCropperSelections!();
      expect(initialSelections).toHaveLength(2);
      expect(cropper.getSelectionCount("mixed-sel")).toBe(2);

      // Patch the second declarative selection so $change/$reset/geometry behave like CropperSelection
      patchSelection(initialSelections[1]!);
      initialSelections[1]!.x = 100;
      initialSelections[1]!.y = 20;
      initialSelections[1]!.width = 70;
      initialSelections[1]!.height = 50;
      initialSelections[1]!.active = false;
      (initialSelections[1] as any).multiple = true;

      // Simulate Cropper.js appending a new <cropper-selection> when canvas receives an uncancelled "select" action
      mixedInstance.canvas.addEventListener("action", (event) => {
        const customEvent = event as CustomEvent;
        if (customEvent.defaultPrevented || customEvent.detail?.action !== "select") {
          return;
        }
        const created = patchSelection(document.createElement("cropper-selection"));
        created.x = 180;
        created.y = 30;
        created.width = 40;
        created.height = 40;
        created.active = false;
        (created as any).multiple = true;
        mixedInstance.canvas.appendChild(created);
      });

      // 2. Imperative createSelection adds a 3rd selection alongside the 2 declarative ones
      cropper.createSelection("mixed-sel", 180, 30, 40, 40);
      expect(cropper.getSelectionCount("mixed-sel")).toBe(3);

      // 3. A 4th selection is blocked by selectionMaximumCount = 3
      cropper.createSelection("mixed-sel", 220, 40, 30, 30);
      expect(cropper.getSelectionCount("mixed-sel")).toBe(3);

      // 4. Removing the 2nd declarative selection (index 1) shifts the JS-created selection to index 1 cleanly
      dotNetRef.invokeMethodAsync.mockClear();
      cropper.removeSelectionByIndex("mixed-sel", 1);
      const remainingData = cropper.getSelectionsData("mixed-sel");
      expect(remainingData).toHaveLength(2);
      expect(remainingData[0]!.index).toBe(0);
      expect(remainingData[1]!.index).toBe(1);
      expect(remainingData[1]!.x).toBe(180);

      // Removing the active selection (index 0) activates the remaining JS-created selection and dispatches change
      cropper.removeSelectionByIndex("mixed-sel", 0);
      const afterActiveRemoval = cropper.getSelectionsData("mixed-sel");
      expect(afterActiveRemoval).toHaveLength(1);
      expect(afterActiveRemoval[0]!.active).toBe(true);
      expect(afterActiveRemoval[0]!.x).toBe(180);

      cropper.destroy("mixed-sel");

      // 5. Custom Options.Template coexists with event registration and selection commands
      const templateDotNetRef = createMockCropperComponentReceiver();
      const customTemplate =
        '<cropper-canvas background><cropper-image></cropper-image><cropper-shade></cropper-shade><cropper-handle action="select" plain></cropper-handle><cropper-selection id="custom-tpl-sel" initial-coverage="0.5"></cropper-selection></cropper-canvas>';
      cropper.initCropper(
        "custom-tpl",
        createAttachedImageElement(),
        { template: customTemplate } as any,
        templateDotNetRef,
      );

      const tplInstance = latestInstance();
      await Promise.resolve();
      expect(tplInstance.template).toBe(customTemplate);
      expect(cropper.getSelectionCount("custom-tpl")).toBe(1);
      expect(templateDotNetRef.invokeMethodAsync).toHaveBeenCalledWith(
        "IsReady",
        expect.objectContaining({ correlationId: "custom-tpl" }),
      );

      cropper.changeSelection("custom-tpl", 12, 14, 90, 60);
      expect(cropper.getCropBoxData("custom-tpl")).toEqual({
        left: 12,
        top: 14,
        width: 90,
        height: 60,
      });

      cropper.destroy("custom-tpl");

      // 6. Custom Options.Template with missing <cropper-selection> applies runtime-only options safely
      const setDataSpy = vi.fn();
      const initViewerSpy = vi.fn();
      const previewEl = document.createElement("div");
      applyCropperOptions(
        "custom-tpl-no-sel",
        {
          template: "<cropper-canvas><cropper-image></cropper-image></cropper-canvas>",
          data: { x: 1, y: 2, width: 30, height: 40 },
          preview: previewEl,
        } as any,
        {
          getCropperParts: () => {
            throw new Error("should not call getCropperParts");
          },
          tryGetCropperParts: () => undefined,
          setInstanceOptions: vi.fn(),
          setData: setDataSpy,
          initializeViewer: initViewerSpy,
        },
      );
      expect(setDataSpy).not.toHaveBeenCalled();
      expect(initViewerSpy).toHaveBeenCalledWith("custom-tpl-no-sel", previewEl);

      // 7. Standalone imageElementReady & standalone chunk-data export facade methods
      const standaloneImage = document.createElement("cropper-image") as any;
      standaloneImage.$ready = vi.fn().mockResolvedValue(standaloneImage);
      await cropper.imageElementReady(standaloneImage);
      expect(standaloneImage.$ready).toHaveBeenCalledTimes(1);

      const exportedCanvas = document.createElement("canvas");
      exportedCanvas.toBlob = vi.fn((cb: BlobCallback) =>
        cb(new Blob([new Uint8Array([1, 2])], { type: "image/png" })),
      ) as any;
      const standaloneCanvas = document.createElement("cropper-canvas") as any;
      standaloneCanvas.$toCanvas = vi.fn().mockResolvedValue(exportedCanvas);
      const standaloneSelection = document.createElement("cropper-selection") as any;
      standaloneSelection.$toCanvas = vi.fn().mockResolvedValue(exportedCanvas);
      const imgReceiver = { invokeMethodAsync: vi.fn().mockResolvedValue(true) } as any;

      cropper.canvasElementToDataInBackground(standaloneCanvas, null, imgReceiver, "image/png", 1);
      cropper.selectionElementToDataInBackground(
        standaloneSelection,
        null,
        imgReceiver,
        "image/png",
        1,
      );
      await new Promise((resolve) => setTimeout(resolve, 20));
      expect(standaloneCanvas.$toCanvas).toHaveBeenCalledTimes(1);
      expect(standaloneSelection.$toCanvas).toHaveBeenCalledTimes(1);
    });

    it("updates all selections in setAspectRatio and applies fit-aware zoom limits in CropperFacade", async () => {
      const cropper = await createDecorator();
      cropper.initCropper("multi-ar", createAttachedImageElement(), {
        selectionsOptions: [
          { x: 10, y: 10, width: 100, height: 100, active: true, multiple: true },
          { x: 120, y: 10, width: 80, height: 80, active: false, multiple: true },
        ],
      } as any);

      const instance = latestInstance();
      const selections = instance.getCropperSelections!();
      patchSelection(selections[1]!);
      selections[1]!.x = 120;
      selections[1]!.y = 10;
      selections[1]!.width = 80;
      selections[1]!.height = 80;
      selections[1]!.initialAspectRatio = 1;

      const hiddenSelection = patchSelection(document.createElement("cropper-selection"));
      hiddenSelection.hidden = true;
      hiddenSelection.width = 0;
      hiddenSelection.height = 0;
      hiddenSelection.initialAspectRatio = 1;
      instance.canvas.appendChild(hiddenSelection);

      // Positive ratio updates every selection and calls $change only on visible non-zero selections
      selections[0]!.$change.mockClear();
      selections[1]!.$change.mockClear();
      hiddenSelection.$change.mockClear();
      cropper.setAspectRatio("multi-ar", 16 / 9);
      expect(selections[0]!.aspectRatio).toBeCloseTo(16 / 9);
      expect(selections[1]!.aspectRatio).toBeCloseTo(16 / 9);
      expect(hiddenSelection.aspectRatio).toBeCloseTo(16 / 9);
      expect(selections[0]!.$change).toHaveBeenCalledTimes(1);
      expect(selections[1]!.$change).toHaveBeenCalledTimes(1);
      expect(hiddenSelection.$change).not.toHaveBeenCalled();

      // Clearing ratio (0 -> NaN) clears aspectRatio and initialAspectRatio across all selections
      cropper.setAspectRatio("multi-ar", 0);
      expect(Number.isNaN(selections[0]!.aspectRatio)).toBe(true);
      expect(Number.isNaN(selections[1]!.aspectRatio)).toBe(true);
      expect(Number.isNaN(selections[1]!.initialAspectRatio)).toBe(true);
      expect(Number.isNaN(hiddenSelection.aspectRatio)).toBe(true);
      expect(Number.isNaN(hiddenSelection.initialAspectRatio)).toBe(true);

      // Fit-aware zoom clamping: minFit="cover" (0.625 on 300x200 canvas / 640x320 image) + maxRatio=0.2
      instance.image.minFit = "cover";
      instance.image.maxFit = "";
      cropper.setZoomLimits("multi-ar", undefined, 0.2);
      instance.image.$setTransform(1, 0, 0, 1, 0, 0);
      cropper.zoom("multi-ar", -0.5);
      expect(instance.image.$getTransform()[0]).toBeCloseTo(0.625, 5);

      // Fit-aware zoom clamping: maxFit="contain" (0.46875) + minRatio=2.0
      instance.image.minFit = "";
      instance.image.maxFit = "contain";
      cropper.setZoomLimits("multi-ar", 2.0, undefined);
      instance.image.$setTransform(1, 0, 0, 1, 0, 0);
      cropper.zoomTo("multi-ar", 2.0, 0, 0);
      expect(instance.image.$getTransform()[0]).toBeCloseTo(0.46875, 5);

      // Fit-aware zoom clamping with scale-down & none fits and direct matrix reset()
      instance.image.minFit = "scale-down";
      instance.image.maxFit = "none";
      instance.image.initialFit = "none";
      instance.image.$setTransform(2, 0, 0, 2, 15, 25);
      cropper.reset("multi-ar");
      expect(instance.image.$getTransform()[0]).toBeCloseTo(1, 5);

      instance.image.initialFit = "scale-down";
      cropper.reset("multi-ar");
      expect(instance.image.$getTransform()[0]).toBeCloseTo(300 / 640, 5);

      // Direct matrix reset() for initialFit="fill" without minFit/maxFit
      instance.image.minFit = "";
      instance.image.maxFit = "";
      instance.image.initialFit = "fill";
      cropper.reset("multi-ar");
      expect(instance.image.$getTransform()[0]).toBeCloseTo(300 / 640, 5);
      expect(instance.image.$getTransform()[3]).toBeCloseTo(200 / 320, 5);

      // Direct matrix reset() with empty initialFit falls back to identity scale
      instance.image.initialFit = "";
      cropper.reset("multi-ar");
      expect(instance.image.$getTransform()[0]).toBeCloseTo(1, 5);

      // Zero-dimension canvas falls back cleanly to $resetTransform() + $center() in reset()
      vi.spyOn(instance.canvas, "getBoundingClientRect").mockReturnValueOnce({
        left: 0,
        top: 0,
        right: 0,
        bottom: 0,
        width: 0,
        height: 0,
        x: 0,
        y: 0,
        toJSON: () => ({}),
      });
      instance.image.$resetTransform.mockClear();
      instance.image.$center.mockClear();
      cropper.reset("multi-ar");
      expect(instance.image.$resetTransform).toHaveBeenCalledTimes(1);
      expect(instance.image.$center).toHaveBeenCalledTimes(1);

      // setAspectRatio is a safe no-op when no selections exist
      instance.getCropperSelections = () => [];
      cropper.setAspectRatio("multi-ar", 1);

      cropper.destroy("multi-ar");

      // Programmatic zoom() still dispatches OnZoomEvent when zoomOnWheel is false
      const zoomDotNet = createMockCropperComponentReceiver();
      cropper.initCropper(
        "prog-zoom",
        createAttachedImageElement(),
        { zoomOnWheel: false } as any,
        zoomDotNet,
      );
      zoomDotNet.invokeMethodAsync.mockClear();
      cropper.zoom("prog-zoom", 0.25);
      expect(zoomDotNet.invokeMethodAsync).toHaveBeenCalledWith(
        "CropperIsZoomed",
        expect.any(Object),
      );
      cropper.destroy("prog-zoom");
    });
});
