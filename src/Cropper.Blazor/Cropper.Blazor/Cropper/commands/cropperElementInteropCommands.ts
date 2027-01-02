import type { CropperCanvas, CropperImage, CropperSelection, CropperShade } from "cropperjs";
import type { CropperBlazor as CroppedCanvasReceiverTypes } from "../types/components/cropped-canvas-receiver.custom";
import type { CropperBlazor as ImageReceiverTypes } from "../types/components/image-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import type { CroppedCanvasExportOptions, NullableNumber } from "../cropperJsInterop.types";
import { CROPPER_ELEMENT_TAGS } from "../constants/cropperDomConstants";
import {
  getCanvasToCanvasOptions,
  getCropperSelectionCanvasOptions,
  type CropperCanvasDimensionSource,
} from "../helpers/cropperCanvasExportHelpers";
import {
  invokeWithOptionalPivot,
  invokeWithOptionalSecondArg,
} from "../helpers/cropperMathHelpers";
import { getCanvasAction } from "../helpers/cropperOptionResolvers";
import { observeCanvasElementResize } from "../helpers/cropperResizeObserver";
import { requireElement } from "./cropperElementEventCommands";

type CanvasExportableElement = CropperCanvas | CropperSelection;

export interface CropperElementExportHandlers {
  exportCanvasReferenceInBackground: (
    resolveCanvas: () => Promise<HTMLCanvasElement>,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) => void;
  exportCanvasObjectUrlInBackground: (
    resolveCanvas: () => Promise<HTMLCanvasElement>,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) => void;
  exportCanvasChunksInBackground: (
    resolveCanvas: () => Promise<HTMLCanvasElement>,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) => void;
}

export class CropperElementInteropCommands {
  private readonly canvasResizeCleanups = new WeakMap<HTMLElement, () => void>();

  constructor(private readonly exportHandlers: CropperElementExportHandlers) {}

  // --------------------------
  // <cropper-canvas> commands
  // --------------------------

  canvasObserveResize(element: CropperCanvas | null): void {
    const canvas = requireElement(element);

    if (this.canvasResizeCleanups.has(canvas)) {
      return;
    }

    const cleanup = observeCanvasElementResize(canvas, () => {
      if (!canvas.isConnected) {
        this.canvasUnobserveResize(canvas);
        return undefined;
      }

      return {
        canvas,
        image: canvas.querySelector<CropperImage>(CROPPER_ELEMENT_TAGS.IMAGE),
        selections: Array.from(
          canvas.querySelectorAll<CropperSelection>(CROPPER_ELEMENT_TAGS.SELECTION),
        ),
      };
    });

    if (cleanup) {
      this.canvasResizeCleanups.set(canvas, cleanup);
    }
  }

  canvasUnobserveResize(element: CropperCanvas | null): void {
    if (!element) {
      return;
    }

    const cleanup = this.canvasResizeCleanups.get(element);

    if (cleanup) {
      cleanup();
      this.canvasResizeCleanups.delete(element);
    }
  }

  canvasSetAction(element: CropperCanvas | null, action: string): void {
    requireElement(element).$setAction(getCanvasAction(action));
  }

  canvasToCanvasInBackground(
    element: CropperCanvas | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ): void {
    this.exportElementCanvasInBackground(
      element,
      (target) => getCanvasToCanvasOptions(target, options),
      dotNetCanvasReceiverRef,
    );
  }

  canvasToObjectUrlInBackground(
    element: CropperCanvas | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ): void {
    this.exportElementObjectUrlInBackground(
      element,
      (target) => getCanvasToCanvasOptions(target, options),
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  canvasToDataInBackground(
    element: CropperCanvas | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ): void {
    this.exportElementDataInBackground(
      element,
      (target) => getCanvasToCanvasOptions(target, options),
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  // --------------------------
  // <cropper-image> commands
  // --------------------------

  async imageReady(element: CropperImage | null): Promise<void> {
    await requireElement(element).$ready();
  }

  imageCenter(element: CropperImage | null, size?: string | null): void {
    const target = requireElement(element);

    if (size) {
      target.$center(size);
    } else {
      target.$center();
    }
  }

  imageMove(element: CropperImage | null, offsetX: number, offsetY?: NullableNumber): void {
    const target = requireElement(element);

    invokeWithOptionalSecondArg(target.$move.bind(target), offsetX, offsetY);
  }

  imageMoveTo(element: CropperImage | null, x: number, y?: NullableNumber): void {
    const target = requireElement(element);

    invokeWithOptionalSecondArg(target.$moveTo.bind(target), x, y);
  }

  imageRotate(
    element: CropperImage | null,
    angle: string | number,
    x?: NullableNumber,
    y?: NullableNumber,
  ): void {
    const target = requireElement(element);

    invokeWithOptionalPivot(target.$rotate.bind(target), angle, x, y);
  }

  imageZoom(
    element: CropperImage | null,
    scale: number,
    x?: NullableNumber,
    y?: NullableNumber,
  ): void {
    const target = requireElement(element);

    invokeWithOptionalPivot(target.$zoom.bind(target), scale, x, y);
  }

  imageScale(element: CropperImage | null, x: number, y?: NullableNumber): void {
    const target = requireElement(element);

    invokeWithOptionalSecondArg(target.$scale.bind(target), x, y);
  }

  imageSkew(element: CropperImage | null, x: number, y?: NullableNumber): void {
    const target = requireElement(element);

    invokeWithOptionalSecondArg(target.$skew.bind(target), x, y);
  }

  imageTranslate(element: CropperImage | null, x: number, y?: NullableNumber): void {
    const target = requireElement(element);

    invokeWithOptionalSecondArg(target.$translate.bind(target), x, y);
  }

  imageTransform(
    element: CropperImage | null,
    a: number,
    b: number,
    c: number,
    d: number,
    e: number,
    f: number,
  ): void {
    requireElement(element).$transform(a, b, c, d, e, f);
  }

  imageSetTransform(element: CropperImage | null, matrix: number[]): void {
    requireElement(element).$setTransform(matrix);
  }

  imageGetTransform(element: CropperImage | null): number[] {
    return requireElement(element).$getTransform();
  }

  imageResetTransform(element: CropperImage | null): void {
    requireElement(element).$resetTransform();
  }

  // --------------------------
  // <cropper-selection> commands
  // --------------------------

  selectionCenter(element: CropperSelection | null): void {
    requireElement(element).$center();
  }

  selectionMove(element: CropperSelection | null, x: number, y?: NullableNumber): void {
    const target = requireElement(element);

    invokeWithOptionalSecondArg(target.$move.bind(target), x, y);
  }

  selectionMoveTo(element: CropperSelection | null, x: number, y?: NullableNumber): void {
    requireElement(element).$moveTo(x, y ?? undefined);
  }

  selectionResize(
    element: CropperSelection | null,
    action: string,
    offsetX?: NullableNumber,
    offsetY?: NullableNumber,
    aspectRatio?: NullableNumber,
  ): void {
    requireElement(element).$resize(
      action,
      offsetX ?? undefined,
      offsetY ?? undefined,
      aspectRatio ?? undefined,
    );
  }

  selectionZoom(
    element: CropperSelection | null,
    scale: number,
    x?: NullableNumber,
    y?: NullableNumber,
  ): void {
    const target = requireElement(element);

    invokeWithOptionalPivot(target.$zoom.bind(target), scale, x, y);
  }

  selectionChange(
    element: CropperSelection | null,
    x: number,
    y: number,
    width?: NullableNumber,
    height?: NullableNumber,
    aspectRatio?: NullableNumber,
  ): void {
    requireElement(element).$change(
      x,
      y,
      width ?? undefined,
      height ?? undefined,
      aspectRatio ?? undefined,
    );
  }

  selectionReset(element: CropperSelection | null): void {
    requireElement(element).$reset();
  }

  selectionClear(element: CropperSelection | null): void {
    requireElement(element).$clear();
  }

  selectionRender(element: CropperSelection | null): void {
    requireElement(element).$render();
  }

  selectionToCanvasInBackground(
    element: CropperSelection | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ): void {
    this.exportElementCanvasInBackground(
      element,
      (target) =>
        getCropperSelectionCanvasOptions(
          options,
          CropperElementInteropCommands.getSelectionDimensionSource(target),
        ),
      dotNetCanvasReceiverRef,
    );
  }

  selectionToObjectUrlInBackground(
    element: CropperSelection | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ): void {
    this.exportElementObjectUrlInBackground(
      element,
      (target) =>
        getCropperSelectionCanvasOptions(
          options,
          CropperElementInteropCommands.getSelectionDimensionSource(target),
        ),
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  selectionToDataInBackground(
    element: CropperSelection | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ): void {
    this.exportElementDataInBackground(
      element,
      (target) =>
        getCropperSelectionCanvasOptions(
          options,
          CropperElementInteropCommands.getSelectionDimensionSource(target),
        ),
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  private exportElementCanvasInBackground<TElement extends CanvasExportableElement>(
    element: TElement | null,
    resolveOptions: (target: TElement) => Record<string, unknown>,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ): void {
    this.exportHandlers.exportCanvasReferenceInBackground(() => {
      const target = requireElement(element);

      return target.$toCanvas(resolveOptions(target));
    }, dotNetCanvasReceiverRef);
  }

  private exportElementObjectUrlInBackground<TElement extends CanvasExportableElement>(
    element: TElement | null,
    resolveOptions: (target: TElement) => Record<string, unknown>,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ): void {
    this.exportHandlers.exportCanvasObjectUrlInBackground(
      () => {
        const target = requireElement(element);

        return target.$toCanvas(resolveOptions(target));
      },
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  private exportElementDataInBackground<TElement extends CanvasExportableElement>(
    element: TElement | null,
    resolveOptions: (target: TElement) => Record<string, unknown>,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ): void {
    this.exportHandlers.exportCanvasChunksInBackground(
      () => {
        const target = requireElement(element);

        return target.$toCanvas(resolveOptions(target));
      },
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  private static getSelectionDimensionSource(
    selection: CropperSelection,
  ): CropperCanvasDimensionSource | undefined {
    const image =
      selection
        .closest(CROPPER_ELEMENT_TAGS.CANVAS)
        ?.querySelector<CropperImage>(CROPPER_ELEMENT_TAGS.IMAGE) ?? null;

    return image ? { image, selection } : undefined;
  }

  // --------------------------
  // <cropper-shade> commands
  // --------------------------

  shadeChange(
    element: CropperShade | null,
    x: number,
    y: number,
    width?: NullableNumber,
    height?: NullableNumber,
  ): void {
    requireElement(element).$change(x, y, width ?? undefined, height ?? undefined);
  }

  shadeReset(element: CropperShade | null): void {
    requireElement(element).$reset();
  }

  shadeRender(element: CropperShade | null): void {
    requireElement(element).$render();
  }
}
