import { IDENTITY_SCALE, MATRIX_2D_INDEX } from "../constants/cropperMathConstants";
import {
  getCanvasToCanvasOptions,
  type CropperCanvasDimensionSource,
} from "../helpers/cropperCanvasExportHelpers";
import {
  applyRotationScaleTransform,
  applySelectionAspectRatio,
  extractTransformScales,
  isFiniteNumber,
  isPositiveFiniteNumber,
} from "../helpers/cropperMathHelpers";
import { getSelectionAvailableBounds } from "../helpers/cropperSelectionLimits";
import { fitSelectionRectToAspectAndBounds } from "../services/cropperSelectionLimitsManager";
import { getCropperSelections } from "./cropperViewerInteropCommands";
import type {
  CropperId,
  CropperInstanceParts,
  LegacyCanvasData,
  LegacyCropBoxData,
  CroppedCanvasExportOptions,
  LegacyCropperData,
  LegacySelectionData,
  NullableNumber,
} from "../cropperJsInterop.types";

type GetParts = (id: CropperId) => CropperInstanceParts;
type GetLimitedSelection = (
  id: CropperId,
  selection: LegacySelectionData,
) => { x: number; y: number; width: number; height: number };
type EnsureVisibleSelection = (selection: CropperInstanceParts["selection"]) => void;
type RoundNumericProperties = <T extends Record<string, unknown>>(data: T) => T;
type GetRotationInDegrees = (transform: number[]) => number;
type GetSelectionCanvasOptions = (
  options?: CroppedCanvasExportOptions,
  source?: CropperCanvasDimensionSource,
) => {
  width?: number;
  height?: number;
  beforeDraw: (context: CanvasRenderingContext2D, canvas: HTMLCanvasElement) => void;
};

export class CropperDataInteropCommands {
  constructor(
    private readonly getParts: GetParts,
    private readonly getLimitedSelection: GetLimitedSelection,
    private readonly ensureVisibleSelection: EnsureVisibleSelection,
    private readonly roundNumericProperties: RoundNumericProperties,
    private readonly getRotationInDegrees: GetRotationInDegrees,
    private readonly getSelectionCanvasOptions: GetSelectionCanvasOptions,
    private readonly isSelectionRestrictedToImage?: (id: CropperId) => boolean,
  ) {}

  getCanvasData(id: CropperId) {
    const { canvas } = this.getParts(id);
    const containerBounds = canvas.getBoundingClientRect();

    return {
      left: containerBounds.left,
      top: containerBounds.top,
      width: containerBounds.width,
      height: containerBounds.height,
      naturalWidth: containerBounds.width,
      naturalHeight: containerBounds.height,
    };
  }

  getContainerData(id: CropperId) {
    const { instance } = this.getParts(id);
    const containerBounds = instance.container.getBoundingClientRect();

    return {
      width: containerBounds.width,
      height: containerBounds.height,
    };
  }

  getCropBoxData(id: CropperId) {
    const { selection } = this.getParts(id);

    return {
      left: selection.x,
      top: selection.y,
      width: selection.width,
      height: selection.height,
    };
  }

  getCanvas(
    id: CropperId,
    options?: CroppedCanvasExportOptions | null,
  ): Promise<HTMLCanvasElement> {
    const { canvas } = this.getParts(id);

    return canvas.$toCanvas(getCanvasToCanvasOptions(canvas, options));
  }

  getCroppedCanvas(id: CropperId, options: CroppedCanvasExportOptions): Promise<HTMLCanvasElement> {
    const { image, selection } = this.getParts(id);

    this.ensureVisibleSelection(selection);

    return selection.$toCanvas(this.getSelectionCanvasOptions(options, { image, selection }));
  }

  getData(id: CropperId, rounded?: boolean) {
    const { image, selection } = this.getParts(id);
    const transform = image.$getTransform();
    const { scaleX, scaleY } = extractTransformScales(transform);
    const data = {
      x: selection.x,
      y: selection.y,
      width: selection.width,
      height: selection.height,
      rotate: this.getRotationInDegrees(transform),
      scaleX,
      scaleY,
    };

    return rounded ? this.roundNumericProperties(data) : data;
  }

  getImageData(id: CropperId) {
    const { image } = this.getParts(id);
    const bounds = image.getBoundingClientRect();
    const transform = image.$getTransform();
    const { scaleX, scaleY } = extractTransformScales(transform);
    const naturalWidth = image.$image.naturalWidth;
    const naturalHeight = image.$image.naturalHeight;

    return {
      left: bounds.left,
      top: bounds.top,
      width: bounds.width,
      height: bounds.height,
      rotate: this.getRotationInDegrees(transform),
      scaleX,
      scaleY,
      naturalWidth,
      naturalHeight,
      aspectRatio: naturalHeight ? naturalWidth / naturalHeight : 0,
    };
  }

  setAspectRatio(id: CropperId, ratio: number) {
    const { instance, canvas, image } = this.getParts(id);
    const selections = getCropperSelections(instance);

    if (selections.length === 0) {
      return;
    }

    const restrictToImage = Boolean(this.isSelectionRestrictedToImage?.(id));
    const sharedBounds = getSelectionAvailableBounds(canvas, image, restrictToImage);

    for (const currentSelection of selections) {
      const normalizedRatio = applySelectionAspectRatio(currentSelection, ratio);

      if (!currentSelection.hidden && currentSelection.width > 0 && currentSelection.height > 0) {
        const fitted = fitSelectionRectToAspectAndBounds(
          canvas,
          image,
          currentSelection,
          normalizedRatio,
          restrictToImage,
          sharedBounds,
        );

        currentSelection.$change(
          fitted.x,
          fitted.y,
          fitted.width,
          fitted.height,
          normalizedRatio,
          true,
        );
      }
    }
  }

  setCanvasData(id: CropperId, data: LegacyCanvasData | null | undefined) {
    if (!data) {
      return;
    }

    const { image } = this.getParts(id);
    const transform = image.$getTransform();

    if (isFiniteNumber(data.left)) {
      transform[MATRIX_2D_INDEX.TRANSLATE_X] = data.left;
    }

    if (isFiniteNumber(data.top)) {
      transform[MATRIX_2D_INDEX.TRANSLATE_Y] = data.top;
    }

    const hasWidth = isPositiveFiniteNumber(data.width);
    const hasHeight = isPositiveFiniteNumber(data.height);

    if (hasWidth || hasHeight) {
      const bounds = image.getBoundingClientRect();

      if (hasWidth) {
        const scaleRatio = bounds.width ? (data.width as number) / bounds.width : IDENTITY_SCALE;
        transform[MATRIX_2D_INDEX.SCALE_X] *= scaleRatio;
        transform[MATRIX_2D_INDEX.SKEW_Y] *= scaleRatio;
      }

      if (hasHeight) {
        const scaleRatio = bounds.height ? (data.height as number) / bounds.height : IDENTITY_SCALE;
        transform[MATRIX_2D_INDEX.SKEW_X] *= scaleRatio;
        transform[MATRIX_2D_INDEX.SCALE_Y] *= scaleRatio;
      }
    }

    return image.$setTransform(transform);
  }

  setCropBoxData(id: CropperId, data: LegacyCropBoxData | null | undefined) {
    if (!data) {
      return;
    }

    const { selection } = this.getParts(id);
    const nextSelection = this.getLimitedSelection(id, {
      x: CropperDataInteropCommands.finiteOrFallback(data.left, selection.x),
      y: CropperDataInteropCommands.finiteOrFallback(data.top, selection.y),
      width: CropperDataInteropCommands.finiteOrFallback(data.width, selection.width),
      height: CropperDataInteropCommands.finiteOrFallback(data.height, selection.height),
    });

    if (nextSelection.width > 0 && nextSelection.height > 0) {
      this.ensureVisibleSelection(selection);
    }

    return selection.$change(
      nextSelection.x,
      nextSelection.y,
      nextSelection.width,
      nextSelection.height,
      selection.aspectRatio,
      true,
    );
  }

  setData(id: CropperId, data: LegacyCropperData | null | undefined) {
    if (!data) {
      return;
    }

    const { image, selection } = this.getParts(id);
    const nextSelection = this.getLimitedSelection(id, {
      x: CropperDataInteropCommands.finiteOrFallback(data.x, selection.x),
      y: CropperDataInteropCommands.finiteOrFallback(data.y, selection.y),
      width: CropperDataInteropCommands.finiteOrFallback(data.width, selection.width),
      height: CropperDataInteropCommands.finiteOrFallback(data.height, selection.height),
    });

    if (nextSelection.width > 0 && nextSelection.height > 0) {
      this.ensureVisibleSelection(selection);
    }

    selection.$change(
      nextSelection.x,
      nextSelection.y,
      nextSelection.width,
      nextSelection.height,
      selection.aspectRatio,
      true,
    );

    this.applyImageTransformData(image, data);
  }

  private applyImageTransformData(
    image: CropperInstanceParts["image"],
    data: LegacyCropperData,
  ): void {
    const rotate = isFiniteNumber(data.rotate) ? data.rotate : undefined;
    const targetScaleX = isFiniteNumber(data.scaleX) ? data.scaleX : undefined;
    const targetScaleY = isFiniteNumber(data.scaleY) ? data.scaleY : undefined;

    if (rotate === undefined && targetScaleX === undefined && targetScaleY === undefined) {
      return;
    }

    const transform = image.$getTransform();
    const { scaleX: derivedScaleX, scaleY: derivedScaleY } = extractTransformScales(transform);

    applyRotationScaleTransform(
      image,
      transform,
      rotate ?? this.getRotationInDegrees(transform),
      targetScaleX ?? derivedScaleX,
      targetScaleY ?? derivedScaleY,
    );
  }

  private static finiteOrFallback(value: NullableNumber | undefined, fallback: number): number {
    return isFiniteNumber(value) ? value : fallback;
  }
}
