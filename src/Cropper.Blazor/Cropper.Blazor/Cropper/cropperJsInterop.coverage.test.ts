import { beforeEach, describe, expect, it, vi } from "vitest";
import {
  clamp,
  getCropperSelectionCanvasOptions,
  roundNumericProperties,
} from "./helpers/cropperEventHelpers";
import { buildCropperTemplate } from "./helpers/cropperTemplateBuilder";

type MockCropperPart = HTMLElement & Record<string, any>;

function createStreamableBlob(bytes: Uint8Array<ArrayBuffer>): Blob {
  const blob = new Blob([bytes.buffer]);

  blob.stream = () => {
    return new ReadableStream<Uint8Array<ArrayBuffer>>({
      start(controller) {
        controller.enqueue(bytes);
        controller.close();
      },
    });
  };

  return blob;
}

const state = vi.hoisted(() => ({
  instances: [] as any[],
}));

function assignRect(element: Element, rect: Partial<DOMRect>) {
  Object.defineProperty(element, "getBoundingClientRect", {
    configurable: true,
    value: () => ({
      left: rect.left ?? 0,
      top: rect.top ?? 0,
      width: rect.width ?? 300,
      height: rect.height ?? 200,
      right: (rect.left ?? 0) + (rect.width ?? 300),
      bottom: (rect.top ?? 0) + (rect.height ?? 200),
      x: rect.left ?? 0,
      y: rect.top ?? 0,
      toJSON: () => ({}),
    }),
  });
}

function patchCanvas(canvas: MockCropperPart) {
  canvas.$setAction = vi.fn((action: string) => {
    canvas.action = action;
  });
  assignRect(canvas, { left: 10, top: 20, width: 300, height: 200 });
}

function patchImage(image: MockCropperPart) {
  let transform = [1, 0, 0, 1, 0, 0];
  image.$image = { naturalWidth: 640, naturalHeight: 320 };
  image.$center = vi.fn((size?: string) => {
    image.centerSize = size;
    return image;
  });
  image.$move = vi.fn((x: number, y?: number) => {
    transform[4] += x;
    transform[5] += y ?? x;
    return image;
  });
  image.$moveTo = vi.fn((x: number, y?: number) => {
    transform[4] = x;
    transform[5] = y ?? x;
    return image;
  });
  image.$resetTransform = vi.fn(() => {
    transform = [1, 0, 0, 1, 0, 0];
  });
  image.$rotate = vi.fn(() => image);
  image.$getTransform = vi.fn(() => [...transform]);
  image.$setTransform = vi.fn((...next: number[] | [number[]]) => {
    transform = Array.isArray(next[0]) ? [...next[0]] : (next as number[]);
    return image;
  });
  image.$scale = vi.fn((x: number, y?: number) => {
    transform[0] = x;
    transform[3] = y ?? x;
    return image;
  });
  image.$zoom = vi.fn((ratio: number) => {
    const next = 1 + ratio;
    transform[0] *= next;
    transform[3] *= next;
    return image;
  });
  image.$ready = vi.fn((callback: () => void) => callback());
  assignRect(image, { left: 5, top: 6, width: 320, height: 160 });
}

function patchSelection(selection: MockCropperPart) {
  selection.x = 0;
  selection.y = 0;
  selection.width = 160;
  selection.height = 90;
  selection.aspectRatio = Number.NaN;
  selection.$change = vi.fn(
    (x: number, y: number, width: number, height: number, aspectRatio?: number) => {
      selection.x = x;
      selection.y = y;
      selection.width = width;
      selection.height = height;
      selection.aspectRatio = aspectRatio ?? selection.aspectRatio;
      selection.left = x;
      selection.top = y;
      return selection;
    },
  );
  selection.$clear = vi.fn(() => {
    selection.width = 0;
    selection.height = 0;
    selection.hidden = true;
  });
  selection.$reset = vi.fn(() => {
    selection.hidden = false;
    selection.width = 160;
    selection.height = 90;
    return selection;
  });
  selection.$center = vi.fn(() => selection);
  selection.$moveTo = vi.fn((x: number, y: number) => {
    selection.x = x;
    selection.y = y;
    return selection;
  });
  selection.$toCanvas = vi.fn(
    async (options?: { beforeDraw?: (context: any, canvas: HTMLCanvasElement) => void }) => {
      const canvas = document.createElement("canvas");
      canvas.width = 10;
      canvas.height = 10;
      canvas.toBlob = vi.fn((callback: BlobCallback) =>
        callback(createStreamableBlob(new Uint8Array([1]))),
      );
      options?.beforeDraw?.(
        { fillRect: vi.fn(), fillStyle: "", imageSmoothingEnabled: false },
        canvas,
      );
      return canvas;
    },
  );
  assignRect(selection, { left: 0, top: 0, width: 160, height: 90 });
}

vi.mock("cropperjs", () => {
  class MockCropperViewer extends HTMLElement {}

  if (!customElements.get("cropper-viewer")) {
    customElements.define("cropper-viewer", MockCropperViewer);
  }

  class MockCropper {
    readonly container: HTMLElement;
    readonly root: HTMLElement;
    readonly canvas: MockCropperPart;
    readonly image: MockCropperPart;
    readonly selection: MockCropperPart;
    readonly template: string;

    constructor(image: HTMLImageElement | HTMLCanvasElement, options: any) {
      this.container = options.container ?? document.createElement("div");
      this.template = options.template;
      this.root = document.createElement("div");
      this.root.innerHTML = options.template;
      this.container.appendChild(this.root);
      this.canvas = this.root.querySelector("cropper-canvas") as MockCropperPart;
      this.image = this.root.querySelector("cropper-image") as MockCropperPart;
      this.selection = this.root.querySelector("cropper-selection") as MockCropperPart;
      patchCanvas(this.canvas);
      patchImage(this.image);
      patchSelection(this.selection);
      image.dataset.cropperInitialized = "true";
      state.instances.push(this);
    }

    static noConflict() {
      return MockCropper;
    }

    getCropperCanvas() {
      return this.canvas;
    }

    getCropperImage() {
      return this.image;
    }

    getCropperSelection() {
      return this.selection;
    }

    getCropperSelections() {
      return Array.from(this.root.querySelectorAll("cropper-selection"));
    }

    destroy = vi.fn();
  }

  return {
    default: MockCropper,
    createCropper: (image: HTMLImageElement | HTMLCanvasElement, options: any) =>
      new MockCropper(image, options),
    CropperViewer: MockCropperViewer,
    ACTION_MOVE: "move",
    ACTION_NONE: "none",
    ACTION_SCALE: "scale",
    ACTION_SELECT: "select",
    CROPPER_SELECTION: "cropper-selection",
    DEFAULT_TEMPLATE:
      "<cropper-canvas><cropper-image></cropper-image><cropper-selection></cropper-selection></cropper-canvas>",
  };
});

describe("cropperJsInterop coverage", () => {
  beforeEach(() => {
    document.body.innerHTML = "";
    state.instances.length = 0;
    (globalThis as any).DotNet = {
      createJSObjectReference: vi.fn((value) => ({ value })),
    };
  });

  async function createDecorator() {
    vi.resetModules();
    const module = await import("./cropperJsInterop.js");
    return new module.CropperDecorator();
  }

  function createImage() {
    const container = document.createElement("div");
    const image = document.createElement("img");
    container.appendChild(image);
    document.body.appendChild(container);
    return image;
  }

  function latestInstance() {
    return state.instances[state.instances.length - 1]!;
  }

  it("registers cropper globals", async () => {
    await import("./cropperJsInterop.js");

    expect(window.cropper).toBeDefined();
    expect(window.cropperUrlImageHelper).toBeDefined();
  });

  it("initializes templates and applies v2 options", async () => {
    const cropper = await createDecorator();
    const image = createImage();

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
          initialCenterSize: "cover",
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
      imageInitialCenterSize: "cover",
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
    expect(latestInstance().selection.width).toBe(3);
    expect(latestInstance().selection.dynamic).toBe(true);

    cropper.initCropper("auto-crop-off", createImage(), {
      autoCrop: false,
      cropBoxResizable: false,
      modal: false,
      guides: false,
      center: false,
      highlight: false,
    } as any);
    expect(latestInstance().template).toContain('initial-coverage="0"');
    expect(latestInstance().template).not.toContain("-resize");

    cropper.initCropper("static-selection", createImage(), { selectionDynamic: false } as any);
    expect(latestInstance().template).not.toContain("dynamic");
    expect(latestInstance().selection.dynamic).toBe(false);

    cropper.initCropper("dynamic-selection", createImage(), { selectionDynamic: true } as any);
    expect(latestInstance().template).toContain("dynamic");
    expect(latestInstance().selection.dynamic).toBe(true);
  });

  it("executes data commands and transformations", async () => {
    const cropper = await createDecorator();
    cropper.initCropper("id", createImage(), {} as any);
    const instance = latestInstance();

    expect(cropper.center("id", "cover")).toBe(instance.image);
    cropper.changeSelection("id", 1, 2, 10, 20);
    cropper.clear("id");
    cropper.crop("id");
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
    expect(cropper.moveTo("id", 3, 4)).toBe(instance.image);
    cropper.replace("id", "next.png");
    cropper.reset("id");
    cropper.resetSelection("id");
    cropper.centerSelection("id");
    cropper.clearSelection("id");
    cropper.moveSelectionTo("id", 5, 6);
    cropper.changeSelection("id", 1, 2, 10, 20, 2);
    expect(instance.selection.aspectRatio).toBe(2);
    instance.getCropperSelections = () => [instance.selection];
    cropper.changeSelectionByIndex("id", 0, 2, 3, 11, 22, 3);
    expect(instance.selection.aspectRatio).toBe(3);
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
        x: 2,
        y: 3,
        width: 11,
        height: 22,
        aspectRatio: 3,
        shape: "circle",
      },
    ]);
    cropper.setSelectionShape("id", "default");
    expect(instance.selection.hasAttribute("data-cropper-face")).toBe(false);
    cropper.setSelectionShape("id", "pentagon");
    expect(instance.selection.getAttribute("data-cropper-face")).toBe("pentagon");
    cropper.rotate("id", 45);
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
    cropper.setCanvasData("id", {});
    assignRect(instance.image, { left: 5, top: 6, width: 0, height: 0 });
    cropper.setCanvasData("id", { width: 10, height: 10 });
    assignRect(instance.image, { left: 5, top: 6, width: 320, height: 160 });
    cropper.setCropBoxData("id", { left: 1, top: 2, width: 20, height: 30 });
    cropper.setCropBoxData("id", {});
    cropper.setData("id", { x: 1, y: 2, width: 20, height: 30, rotate: 30, scaleX: 2, scaleY: 2 });
    cropper.setData("id", {});
    cropper.setData("id", { rotate: 10 });
    cropper.setData("id", { scaleX: 3 });
    cropper.setData("id", { scaleY: 4 });
    cropper.setDragMode("id", "move");
    cropper.setDragMode("id", "select");
    cropper.setDragMode("id", "invalid");

    expect(instance.canvas.disabled).toBe(false);
  });

  it("executes crop canvas and streaming commands", async () => {
    vi.useFakeTimers();
    const cropper = await createDecorator();
    cropper.initCropper("id", createImage(), {} as any);
    const receiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const selectionReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const indexedSelectionReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const missingSelectionReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const imageReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const canvasImageReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };

    const croppedCanvas = document.createElement("canvas");
    croppedCanvas.toBlob = vi.fn((callback: BlobCallback) =>
      callback(createStreamableBlob(new Uint8Array([1]))),
    );
    await cropper.readBlobInChunks(
      createStreamableBlob(new Uint8Array([1, 2, 3])),
      imageReceiver as any,
      10,
    );
    cropper.getCroppedCanvasInBackground(
      "id",
      { width: 1, minWidth: 2, maxWidth: 3, height: 1, minHeight: 2, maxHeight: 3 },
      receiver as any,
    );
    cropper.getSelectionCanvasInBackground(
      "id",
      { fillColor: "red", imageSmoothingEnabled: true, imageSmoothingQuality: "high" },
      selectionReceiver as any,
    );
    cropper.getSelectionCanvasByIndexInBackground("id", 0, {}, indexedSelectionReceiver as any);
    cropper.getSelectionCanvasByIndexInBackground("id", 99, {}, missingSelectionReceiver as any);
    cropper.sendCanvasInChunks(croppedCanvas, canvasImageReceiver as any, "image/png", 1, 10);
    cropper.sendImageInChunks("id", {}, imageReceiver as any, "image/png", 1, 10);
    await vi.runAllTimersAsync();
    vi.useRealTimers();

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
    vi.useFakeTimers();
    const createObjectUrlSpy = vi
      .spyOn(URL, "createObjectURL")
      .mockReturnValue("blob:http://localhost/cropped");
    const objectUrlReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const croppedObjectUrlReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const nullBlobReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const throwingCanvasReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const chunkErrorReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const missingCropperReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const missingCanvasReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    const missingSelectionCanvasReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };

    const nullBlobCanvas = document.createElement("canvas");
    nullBlobCanvas.toBlob = vi.fn((callback: BlobCallback) => callback(null));
    const throwingCanvas = document.createElement("canvas");
    throwingCanvas.toBlob = vi.fn(() => {
      throw new Error("toBlob exploded");
    });

    cropper.sendCanvasObjectUrlInBackground(
      croppedCanvas,
      objectUrlReceiver as any,
      "image/png",
      1,
    );
    cropper.sendCroppedCanvasObjectUrlInBackground(
      "id",
      {},
      croppedObjectUrlReceiver as any,
      "image/png",
      1,
    );
    cropper.sendCanvasObjectUrlInBackground(
      nullBlobCanvas,
      nullBlobReceiver as any,
      "image/png",
      1,
    );
    cropper.sendCanvasObjectUrlInBackground(
      throwingCanvas,
      throwingCanvasReceiver as any,
      "image/png",
      1,
    );
    cropper.sendCanvasInChunks(nullBlobCanvas, chunkErrorReceiver as any, "image/png", 1);
    cropper.sendCanvasInChunks(throwingCanvas, chunkErrorReceiver as any, "image/png", 1);
    cropper.sendImageInChunks("missing", {}, missingCropperReceiver as any, "image/png", 1);
    cropper.sendCroppedCanvasObjectUrlInBackground(
      "missing",
      {},
      missingCropperReceiver as any,
      "image/png",
      1,
    );
    cropper.getCroppedCanvasInBackground("missing", {}, missingCanvasReceiver as any);
    cropper.getSelectionCanvasInBackground("missing", {}, missingSelectionCanvasReceiver as any);
    cropper.getSelectionCanvasByIndexInBackground(
      "missing",
      0,
      {},
      missingSelectionCanvasReceiver as any,
    );
    await vi.runAllTimersAsync();
    vi.useRealTimers();
    createObjectUrlSpy.mockRestore();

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
  });

  it("executes zoom limits and event serialization", async () => {
    const cropper = await createDecorator();
    const dotNet = { invokeMethodAsync: vi.fn(async () => undefined) };
    cropper.initCropper(
      "id",
      createImage(),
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

    cropper.initCropper("disabled-zoom", createImage(), {
      zoomOnWheel: false,
      zoomOnTouch: false,
    } as any);
    expect(cropper.zoom("disabled-zoom", 1)).toBe(latestInstance().image);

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
      cropper.getJSEventData(new CustomEvent("change", { detail: { action: "move" } }), "id").type,
    ).toBe("crop");
    expect(
      cropper.getJSEventData(new CustomEvent("change", { detail: { action: "move" } }), "id")
        .correlationId,
    ).toBe("id");
    cropper.onReady(dotNet as any, "id");
    cropper.onCropStart(
      dotNet as any,
      new CustomEvent("actionstart", { detail: { action: "move" } }),
      "id",
    );
    cropper.onCropMove(
      dotNet as any,
      new CustomEvent("actionmove", { detail: { action: "move" } }),
      "id",
    );
    cropper.onCropEnd(
      dotNet as any,
      new CustomEvent("actionend", { detail: { action: "move" } }),
      "id",
    );
    cropper.onZoom(
      dotNet as any,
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
      dotNet as any,
      new CustomEvent("action", { detail: { action: "scale", scale: 0.1 } }),
      "id",
    );
    expect(dotNet.invokeMethodAsync).toHaveBeenLastCalledWith(
      "CropperIsZoomed",
      expect.objectContaining({ detail: expect.objectContaining({ oldRatio: 1 / 1.1, ratio: 1 }) }),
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
    cropper.initCropper("", createImage(), {} as any);
    cropper.onCrop(
      dotNet as any,
      new CustomEvent("change", { detail: { action: "move" } }),
      undefined,
    );
    cropper.initCropper(
      "id",
      createImage(),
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
    const removableSelection = document.createElement("cropper-selection") as MockCropperPart;
    registeredInstance.canvas.appendChild(removableSelection);
    patchSelection(removableSelection);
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
    expect((cropper as any).state.eventHandlers.id).toBeUndefined();
    expect((cropper as any).state.instances.id).toBeUndefined();
    expect((cropper as any).state.instanceOptions.id).toBeUndefined();
    expect((cropper as any).state.zoomLimits.id).toBeUndefined();
    expect((cropper as any).state.zoomEventRatios.id).toBeUndefined();
  });

  it("routes events to the registered cropper component with correlation ids", async () => {
    const cropper = await createDecorator();
    const firstDotNet = { invokeMethodAsync: vi.fn(async () => undefined) };
    const secondDotNet = { invokeMethodAsync: vi.fn(async () => undefined) };

    cropper.initCropper("first-id", createImage(), {} as any, firstDotNet);
    const firstInstance = latestInstance();
    cropper.initCropper("second-id", createImage(), {} as any, secondDotNet);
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
      "CropperIsCroped",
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
      "CropperIsCroped",
      expect.anything(),
    );
  });

  it("covers helper fallback branches", async () => {
    const cropper = await createDecorator();
    cropper.initCropper("id", createImage(), {} as any);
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
    expect(getCropperSelectionCanvasOptions().width).toBeUndefined();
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
    expect(() => cropper.initCropper("bad-options", createImage(), null as any)).toThrow(
      "Parameter 'optionsImage' must not be null",
    );
  });

  it("handles viewers, preview inputs, errors, and destroy", async () => {
    const cropper = await createDecorator();
    const image = createImage();
    const preview = document.createElement("div");
    preview.className = "preview";
    document.body.appendChild(preview);
    cropper.initCropper("id", image, { preview: ".preview" } as any);
    const idInstance = latestInstance();
    cropper.initCropper("element-preview", createImage(), { preview } as any);
    cropper.initCropper("array-preview", createImage(), { preview: [preview] } as any);
    cropper.initCropper("no-preview", createImage(), { preview: null } as any);
    expect((cropper as any).getPreviewElements(null)).toEqual([]);

    const viewer = document.createElement("div");
    cropper.initializeViewer("id", viewer, "viewer-id");
    const pendingViewer = document.createElement("div");
    pendingViewer.innerHTML = "pending";
    cropper.initializeViewer("pending", pendingViewer);
    expect(pendingViewer.innerHTML).toBe("pending");
    idInstance.selection.removeAttribute("id");
    idInstance.selection.id = "";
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
    cropper.initCropper("bad", {} as any, {} as any);
    expect(consoleError).toHaveBeenCalled();
    consoleError.mockRestore();

    idInstance.getCropperSelection = () => null;
    expect(() => cropper.getCanvasData("id")).toThrow("Cropper instance 'id' was not found.");
    idInstance.getCropperSelection = () => idInstance.selection;

    const defaultOptionsDotNet = { invokeMethodAsync: vi.fn(async () => undefined) };
    cropper.initCropper("default-options", createImage(), {} as any, defaultOptionsDotNet);
    latestInstance().selection.dispatchEvent(
      new CustomEvent("change", { cancelable: true, detail: { width: 1, height: 1 } }),
    );

    // Cover remaining branch paths for 100% Codecov across Data, Selection, and Viewer commands
    cropper.initCropper("cov-branches", createImage(), {} as any);
    const covInstance = latestInstance();
    cropper.setCropBoxData("cov-branches", { width: 0, height: 0 });
    cropper.setData("cov-branches", { width: 0, height: 0 });
    cropper.changeSelection("cov-branches", 0, 0, 0, 0);
    covInstance.selection.width = 0;
    covInstance.selection.height = 0;
    cropper.changeSelectionByIndex("cov-branches", 0, 0, 0, 0, 0);
    covInstance.selection.width = 120;
    covInstance.selection.height = 80;

    // Remove inactive selection while another selection stays active
    const extraSel = document.createElement("cropper-selection") as MockCropperPart;
    patchSelection(extraSel);
    extraSel.active = false;
    covInstance.selection.active = true;
    covInstance.canvas.appendChild(extraSel);
    cropper.removeSelectionByIndex("cov-branches", 1);

    // Indexed viewers: single selection (selectionCount === 1), out-of-range index, multi-selection active/inactive, and viewer re-render branch
    const indexedViewerHost = document.createElement("div");
    covInstance.selection.removeAttribute("id");
    covInstance.selection.id = "";
    cropper.initializeViewer("cov-branches", indexedViewerHost);
    expect(indexedViewerHost.firstElementChild?.getAttribute("selection")).toBe(
      "#cropper-selection-cov-branches",
    );
    const createdViewer = indexedViewerHost.firstElementChild as any;
    createdViewer.$render = vi.fn();
    createdViewer.$selection = null;
    cropper.initializeViewer("cov-branches", indexedViewerHost, 0);
    expect(createdViewer.$render).toHaveBeenCalledTimes(1);
    createdViewer.$selection = covInstance.selection;
    cropper.initializeViewer("cov-branches", indexedViewerHost, 0);
    expect(createdViewer.$render).toHaveBeenCalledTimes(2);

    cropper.initializeViewer("cov-branches", indexedViewerHost, 99);
    expect(indexedViewerHost.children.length).toBe(0);

    const secondViewerSel = document.createElement("cropper-selection") as MockCropperPart;
    patchSelection(secondViewerSel);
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

  it("applies Cropper.js 2.3.1 options, switches active selection on remove, and replaces image in background", async () => {
    const cropper = await createDecorator();
    cropper.initCropper("v231", createImage(), {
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
    const shade = instance.canvas.querySelector("cropper-shade") as MockCropperPart;
    expect(shade.borderRadius).toBe("16px");

    shade.$change = vi.fn();
    const secondSelection = document.createElement("cropper-selection") as MockCropperPart;
    patchSelection(secondSelection);
    instance.canvas.appendChild(secondSelection);
    const selections = instance.getCropperSelections();
    expect(selections.length).toBe(2);
    selections[1].active = true;
    selections[0].active = false;
    selections[0].x = 5;
    selections[0].y = 6;
    selections[0].width = 160;
    selections[0].height = 90;

    cropper.removeSelectionByIndex("v231", 1);
    expect(instance.getCropperSelections().length).toBe(1);
    expect(selections[0].active).toBe(true);
    expect(shade.$change).toHaveBeenCalledWith(5, 6, 160, 90);

    cropper.removeSelectionByIndex("v231", 0);
    expect(shade.$change).toHaveBeenCalledWith(0, 0, 0, 0);

    const createObjectUrl = vi
      .spyOn(URL, "createObjectURL")
      .mockReturnValueOnce("blob:replaced-1")
      .mockReturnValueOnce("blob:replaced-2");

    const receiverSuccess = { invokeMethodAsync: vi.fn(async () => undefined) };
    cropper.replaceImageInBackground(
      "v231",
      { arrayBuffer: async () => new Uint8Array([1, 2, 3]).buffer } as any,
      receiverSuccess as any,
    );
    await new Promise((resolve) => setTimeout(resolve, 25));
    expect(receiverSuccess.invokeMethodAsync).toHaveBeenCalledTimes(1);
    expect(receiverSuccess.invokeMethodAsync).toHaveBeenNthCalledWith(
      1,
      "CompleteImageTransferWithChunk",
      new TextEncoder().encode("blob:replaced-1"),
    );

    const file = new File(["img"], "test.png", { type: "image/png" });
    const inputEl = { files: [file] } as unknown as HTMLInputElement;
    const receiverInputSuccess = { invokeMethodAsync: vi.fn(async () => true) };
    cropper.replaceImageFromInputElementInBackground(
      "v231",
      inputEl,
      receiverInputSuccess as any,
      0,
      undefined,
      true,
    );
    await new Promise((resolve) => setTimeout(resolve, 25));
    expect(receiverInputSuccess.invokeMethodAsync).toHaveBeenCalledTimes(1);
    expect(receiverInputSuccess.invokeMethodAsync).toHaveBeenNthCalledWith(
      1,
      "CompleteImageTransferWithChunk",
      new TextEncoder().encode("blob:replaced-2"),
    );

    const selectionObjectUrlReceiver = { invokeMethodAsync: vi.fn(async () => true) };
    const selectionByIndexObjectUrlReceiver = { invokeMethodAsync: vi.fn(async () => true) };
    cropper.sendSelectionCanvasObjectUrlInBackground(
      "v231",
      {},
      selectionObjectUrlReceiver as any,
      "image/png",
      1,
    );
    cropper.sendSelectionCanvasObjectUrlByIndexInBackground(
      "v231",
      0,
      {},
      selectionByIndexObjectUrlReceiver as any,
      "image/png",
      1,
    );
    await new Promise((resolve) => setTimeout(resolve, 25));
    expect(selectionObjectUrlReceiver.invokeMethodAsync).toHaveBeenCalled();
    expect(selectionByIndexObjectUrlReceiver.invokeMethodAsync).toHaveBeenCalled();

    const receiverError = { invokeMethodAsync: vi.fn(async () => undefined) };
    cropper.replaceImageInBackground(
      "v231",
      {
        arrayBuffer: async () => {
          throw new Error("stream failed");
        },
      } as any,
      receiverError as any,
    );
    await new Promise((resolve) => setTimeout(resolve, 25));
    expect(receiverError.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "stream failed",
    );

    const receiverInputError = { invokeMethodAsync: vi.fn(async () => undefined) };
    cropper.replaceImageFromInputElementInBackground("v231", null, receiverInputError as any);
    await new Promise((resolve) => setTimeout(resolve, 25));
    expect(receiverInputError.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "A valid file input element with selected files is required.",
    );

    cropper.destroy("v231");
    createObjectUrl.mockRestore();
  });

  it("coalesces rapid onCrop and onCropMove bursts per animation frame and cleans up capture listeners on destroy", async () => {
    const rafCallbacks: FrameRequestCallback[] = [];
    const rafSpy = vi.spyOn(globalThis, "requestAnimationFrame").mockImplementation((cb) => {
      rafCallbacks.push(cb);
      return rafCallbacks.length;
    });
    const cancelSpy = vi.spyOn(globalThis, "cancelAnimationFrame").mockImplementation(() => {});

    try {
      const cropper = await createDecorator();
      const dotNet = {
        invokeMethodAsync: vi.fn<(method: string, ...args: unknown[]) => Promise<void>>(
          async () => undefined,
        ),
      };
      cropper.initCropper("perf", createImage(), {} as any, dotNet);
      const instance = latestInstance();
      dotNet.invokeMethodAsync.mockClear();

      // Rapid burst of 5 move events inside one frame -> 1 leading + 1 trailing after rAF
      for (let i = 0; i < 5; i++) {
        instance.canvas.dispatchEvent(new CustomEvent("actionmove", { bubbles: true }));
      }
      expect(
        dotNet.invokeMethodAsync.mock.calls.filter(([m]) => m === "CropperIsMoved").length,
      ).toBe(1);

      // Duplicate identical onCrop events in same frame -> deduplicated
      instance.selection.x = 10;
      instance.selection.width = 120;
      instance.canvas.dispatchEvent(new CustomEvent("action", { detail: { action: "move" } }));
      instance.canvas.dispatchEvent(new CustomEvent("change"));
      expect(
        dotNet.invokeMethodAsync.mock.calls.filter(([m]) => m === "CropperIsCroped").length,
      ).toBe(1);

      // Flush pending rAF callbacks after geometry changes
      instance.selection.x = 25;
      while (rafCallbacks.length > 0) {
        rafCallbacks.shift()?.(16);
      }
      expect(
        dotNet.invokeMethodAsync.mock.calls.filter(([m]) => m === "CropperIsMoved").length,
      ).toBe(2);
      expect(
        dotNet.invokeMethodAsync.mock.calls.filter(([m]) => m === "CropperIsCroped").length,
      ).toBe(2);

      // Trigger another pending rAF then destroy -> cancels rAF and removes capture listeners
      instance.canvas.dispatchEvent(new CustomEvent("actionmove", { bubbles: true }));
      cropper.destroy("perf");
      expect(cancelSpy).toHaveBeenCalled();
    } finally {
      rafSpy.mockRestore();
      cancelSpy.mockRestore();
    }
  });
});
