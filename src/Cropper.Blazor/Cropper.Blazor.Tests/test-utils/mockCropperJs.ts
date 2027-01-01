import { vi, type Mock } from "vitest";
import { createMockCanvas } from "./mockBrowserApis";

export interface MockCropperCanvas extends HTMLElement {
  action?: string;
  disabled?: boolean;
  $setAction: Mock<(action: string) => void>;
  $toCanvas: Mock<
    (options?: {
      beforeDraw?: (context: CanvasRenderingContext2D, canvas: HTMLCanvasElement) => void;
    }) => Promise<HTMLCanvasElement>
  >;
}

export interface MockCropperImage extends HTMLElement {
  src?: string;
  alt?: string;
  centerSize?: string;
  initialFit?: string;
  minFit?: string;
  maxFit?: string;
  minInset?: string;
  maxInset?: string;
  zoomAroundCenter?: boolean;
  $image: { naturalWidth: number; naturalHeight: number };
  $center: Mock<(size?: string) => MockCropperImage>;
  $move: Mock<(x: number, y?: number) => MockCropperImage>;
  $moveTo: Mock<(x: number, y?: number) => MockCropperImage>;
  $resetTransform: Mock<() => void>;
  $rotate: Mock<(angle: number | string, x?: number, y?: number) => MockCropperImage>;
  $getTransform: Mock<() => number[]>;
  $setTransform: Mock<(...next: number[] | [number[]]) => MockCropperImage>;
  $scale: Mock<(x: number, y?: number) => MockCropperImage>;
  $skew: Mock<(x: number | string, y?: number | string) => MockCropperImage>;
  $translate: Mock<(x: number, y?: number) => MockCropperImage>;
  $transform: Mock<
    (a: number, b: number, c: number, d: number, e: number, f: number) => MockCropperImage
  >;
  $zoom: Mock<(ratio: number, x?: number, y?: number) => MockCropperImage>;
  $ready: Mock<(callback?: () => void) => Promise<HTMLImageElement>>;
}

export interface MockCropperSelection extends HTMLElement {
  x: number;
  y: number;
  width: number;
  height: number;
  left?: number;
  top?: number;
  aspectRatio: number;
  initialAspectRatio?: number;
  active?: boolean;
  dynamic?: boolean;
  multiple?: boolean;
  resizable?: boolean;
  zoomable?: boolean;
  borderRadius?: string;
  linked?: boolean;
  minInset?: string;
  maxInset?: string;
  resizeAroundCenter?: boolean;
  zoomAroundCenter?: boolean;
  $change: Mock<
    (
      x: number,
      y: number,
      width: number,
      height: number,
      aspectRatio?: number,
    ) => MockCropperSelection
  >;
  $clear: Mock<() => void>;
  $render: Mock<() => MockCropperSelection>;
  $reset: Mock<() => MockCropperSelection>;
  $center: Mock<() => MockCropperSelection>;
  $move: Mock<(x: number, y?: number) => MockCropperSelection>;
  $moveTo: Mock<(x: number, y: number) => MockCropperSelection>;
  $resize: Mock<
    (
      action: string,
      offsetX?: number,
      offsetY?: number,
      aspectRatio?: number,
    ) => MockCropperSelection
  >;
  $zoom: Mock<(scale: number, x?: number, y?: number) => MockCropperSelection>;
  $toCanvas: Mock<
    (options?: {
      beforeDraw?: (context: CanvasRenderingContext2D, canvas: HTMLCanvasElement) => void;
    }) => Promise<HTMLCanvasElement>
  >;
}

export interface MockCropperShade extends HTMLElement {
  borderRadius?: string;
  $change?: Mock<(x: number, y: number, width?: number, height?: number) => void>;
  $reset?: Mock<() => void>;
  $render?: Mock<() => void>;
}

export interface MockCropperViewer extends HTMLElement {
  $selection?: MockCropperSelection | null;
  $render?: Mock<(selection?: MockCropperSelection) => void>;
  renderedSelection?: MockCropperSelection;
}

export interface MockCropperInstance {
  readonly container: HTMLElement;
  readonly root: HTMLElement;
  readonly canvas: MockCropperCanvas;
  readonly image: MockCropperImage;
  readonly selection: MockCropperSelection;
  readonly template: string;
  getCropperCanvas: () => MockCropperCanvas | null;
  getCropperImage: () => MockCropperImage | null;
  getCropperSelection: () => MockCropperSelection | null;
  getCropperSelections?: () => MockCropperSelection[];
  destroy: Mock<() => void>;
}

export function assignElementRect(element: Element, rect: Partial<DOMRect>): void {
  const left = rect.left ?? 0;
  const top = rect.top ?? 0;
  const width = rect.width ?? 300;
  const height = rect.height ?? 200;

  Object.defineProperty(element, "getBoundingClientRect", {
    configurable: true,
    value: () => ({
      left,
      top,
      width,
      height,
      right: left + width,
      bottom: top + height,
      x: left,
      y: top,
      toJSON: () => ({}),
    }),
  });
}

export function patchCanvas(element: HTMLElement): MockCropperCanvas {
  const canvas = element as MockCropperCanvas;
  canvas.$setAction = vi.fn((action: string) => {
    canvas.action = action;
  });
  canvas.$toCanvas = vi.fn(
    async (options?: {
      beforeDraw?: (context: CanvasRenderingContext2D, canvas: HTMLCanvasElement) => void;
    }) => {
      const output = createMockCanvas();
      options?.beforeDraw?.(
        {
          fillRect: vi.fn(),
          fillStyle: "",
          imageSmoothingEnabled: false,
        } as unknown as CanvasRenderingContext2D,
        output,
      );
      return output;
    },
  );
  assignElementRect(canvas, { left: 10, top: 20, width: 300, height: 200 });
  return canvas;
}

export function patchImage(element: HTMLElement): MockCropperImage {
  const image = element as MockCropperImage;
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
    transform = Array.isArray(next[0]) ? [...next[0]] : [...(next as number[])];
    return image;
  });
  image.$scale = vi.fn((x: number, y?: number) => {
    transform[0] = x;
    transform[3] = y ?? x;
    return image;
  });
  image.$skew = vi.fn(() => image);
  image.$translate = vi.fn((x: number, y?: number) => {
    transform[4] += x;
    transform[5] += y ?? 0;
    return image;
  });
  image.$transform = vi.fn((a: number, b: number, c: number, d: number, e: number, f: number) => {
    transform = [a, b, c, d, e, f];
    return image;
  });
  image.$zoom = vi.fn((ratio: number) => {
    const next = ratio < 0 ? 1 / (1 - ratio) : 1 + ratio;
    transform[0] *= next;
    transform[3] *= next;
    return image;
  });
  image.$ready = vi.fn((callback?: () => void) => {
    callback?.();
    return Promise.resolve(image as unknown as HTMLImageElement);
  });
  assignElementRect(image, { left: 5, top: 6, width: 320, height: 160 });

  return image;
}

export function patchSelection(element: HTMLElement): MockCropperSelection {
  const selection = element as MockCropperSelection;
  selection.x = 0;
  selection.y = 0;
  selection.width = 160;
  selection.height = 90;
  selection.aspectRatio = Number.NaN;
  selection.minInset = "auto";
  selection.maxInset = "auto";

  selection.$change = vi.fn(
    (x: number, y: number, width: number, height: number) => {
      selection.x = x;
      selection.y = y;
      selection.width = width;
      selection.height = height;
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
  selection.$render = vi.fn(() => selection);
  selection.$reset = vi.fn(() => {
    selection.hidden = false;
    selection.width = 160;
    selection.height = 90;
    return selection;
  });
  selection.$center = vi.fn(() => selection);
  selection.$move = vi.fn((x: number, y?: number) => {
    selection.x += x;
    selection.y += y ?? x;
    return selection;
  });
  selection.$moveTo = vi.fn((x: number, y: number) => {
    selection.x = x;
    selection.y = y;
    return selection;
  });
  selection.$resize = vi.fn(() => selection);
  selection.$zoom = vi.fn(() => selection);
  selection.$toCanvas = vi.fn(
    async (options?: {
      beforeDraw?: (context: CanvasRenderingContext2D, canvas: HTMLCanvasElement) => void;
    }) => {
      const canvas = createMockCanvas();
      options?.beforeDraw?.(
        {
          fillRect: vi.fn(),
          fillStyle: "",
          imageSmoothingEnabled: false,
        } as unknown as CanvasRenderingContext2D,
        canvas,
      );
      return canvas;
    },
  );
  assignElementRect(selection, { left: 0, top: 0, width: 160, height: 90 });

  return selection;
}

export function createMockCropperSelection(
  overrides: Partial<MockCropperSelection> = {},
): MockCropperSelection {
  const selection = patchSelection(document.createElement("cropper-selection"));
  return Object.assign(selection, overrides);
}

export function createMockCropperImage(
  overrides: Partial<MockCropperImage> = {},
): MockCropperImage {
  const image = patchImage(document.createElement("cropper-image"));
  return Object.assign(image, overrides);
}

export function createAttachedImageElement(): HTMLImageElement {
  const container = document.createElement("div");
  const image = document.createElement("img");
  container.appendChild(image);
  document.body.appendChild(container);
  return image;
}

export function createCropperJsMockModule(instances: MockCropperInstance[] = []) {
  class MockCropperViewerElement extends HTMLElement {}

  if (!customElements.get("cropper-viewer")) {
    customElements.define("cropper-viewer", MockCropperViewerElement);
  }

  class MockCropper implements MockCropperInstance {
    readonly container: HTMLElement;
    readonly root: HTMLElement;
    readonly canvas: MockCropperCanvas;
    readonly image: MockCropperImage;
    readonly selection: MockCropperSelection;
    readonly template: string;
    destroy = vi.fn();

    constructor(
      image: HTMLImageElement | HTMLCanvasElement,
      options: { container?: HTMLElement; template: string },
    ) {
      this.container = options.container ?? document.createElement("div");
      this.template = options.template;
      this.root = document.createElement("div");
      this.root.innerHTML = options.template;
      this.container.appendChild(this.root);
      this.canvas = patchCanvas(this.root.querySelector("cropper-canvas") as HTMLElement);
      this.image = patchImage(this.root.querySelector("cropper-image") as HTMLElement);
      this.selection = patchSelection(this.root.querySelector("cropper-selection") as HTMLElement);
      image.dataset.cropperInitialized = "true";
      instances.push(this);
    }

    static noConflict() {
      return MockCropper;
    }

    getCropperCanvas(): MockCropperCanvas | null {
      return this.canvas;
    }

    getCropperImage(): MockCropperImage | null {
      return this.image;
    }

    getCropperSelection(): MockCropperSelection | null {
      return this.selection;
    }

    getCropperSelections(): MockCropperSelection[] {
      return Array.from(this.root.querySelectorAll("cropper-selection")) as MockCropperSelection[];
    }
  }

  return {
    default: MockCropper,
    createCropper: (
      image: HTMLImageElement | HTMLCanvasElement,
      options: { container?: HTMLElement; template: string },
    ) => new MockCropper(image, options),
    CropperViewer: MockCropperViewerElement,
    ACTION_MOVE: "move",
    ACTION_NONE: "none",
    ACTION_RESIZE_EAST: "e-resize",
    ACTION_RESIZE_NORTH: "n-resize",
    ACTION_RESIZE_NORTHEAST: "ne-resize",
    ACTION_RESIZE_NORTHWEST: "nw-resize",
    ACTION_RESIZE_SOUTH: "s-resize",
    ACTION_RESIZE_SOUTHEAST: "se-resize",
    ACTION_RESIZE_SOUTHWEST: "sw-resize",
    ACTION_RESIZE_WEST: "w-resize",
    ACTION_ROTATE: "rotate",
    ACTION_SCALE: "scale",
    ACTION_SELECT: "select",
    ACTION_TRANSFORM: "transform",
    ATTRIBUTE_ACTION: "action",
    CROPPER_CANVAS: "cropper-canvas",
    CROPPER_CROSSHAIR: "cropper-crosshair",
    CROPPER_GIRD: "cropper-grid",
    CROPPER_HANDLE: "cropper-handle",
    CROPPER_IMAGE: "cropper-image",
    CROPPER_SELECTION: "cropper-selection",
    CROPPER_SHADE: "cropper-shade",
    CROPPER_VIEWER: "cropper-viewer",
    EVENT_ACTION: "action",
    EVENT_ACTION_END: "actionend",
    EVENT_ACTION_MOVE: "actionmove",
    EVENT_ACTION_START: "actionstart",
    EVENT_CHANGE: "change",
    EVENT_TRANSFORM: "transform",
    EVENT_WHEEL: "wheel",
    OBJECT_FIT_CONTAIN: "contain",
    OBJECT_FIT_COVER: "cover",
    OBJECT_FIT_FILL: "fill",
    OBJECT_FIT_NONE: "none",
    OBJECT_FIT_SCALE_DOWN: "scale-down",
    DEFAULT_TEMPLATE:
      "<cropper-canvas><cropper-image></cropper-image><cropper-selection></cropper-selection></cropper-canvas>",
  };
}
