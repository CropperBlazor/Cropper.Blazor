import type { CropperCanvas, CropperImage } from "cropperjs";
import {
  CROPPER_ATTRIBUTES,
  CROPPER_DOM_EVENTS,
  DEGREES_IN_HALF_CIRCLE,
  isBlobUrl,
  MATRIX_2D_INDEX,
  scheduleMacrotask,
} from "../constants/cropperInteropConstants";
import {
  extractTransformScales,
  fromCropperZoomScale,
  isPositiveFiniteNumber,
  toCropperZoomScale,
} from "../helpers/cropperEventHelpers";
import type {
  CropperId,
  CropperInstanceParts,
  NullableNumber,
  ZoomLimits,
} from "../cropperJsInterop.types";

type GetParts = (id: CropperId) => CropperInstanceParts;
type GetImageZoomRatio = (image: CropperImage) => number;
type ClampZoomRatio = (id: CropperId, ratio: number) => number;
type DispatchZoomEvent = (
  id: CropperId,
  canvas: CropperCanvas,
  oldRatio: number,
  ratio: number,
) => void;
type GetSyntheticEvent = (type: string) => Event;

export class CropperImageInteropCommands {
  constructor(
    private readonly getParts: GetParts,
    private readonly setZoomLimitsValue: (id: CropperId, value: ZoomLimits) => void,
    private readonly getImageZoomRatio: GetImageZoomRatio,
    private readonly clampZoomRatio: ClampZoomRatio,
    private readonly dispatchZoomEvent: DispatchZoomEvent,
    private readonly getSyntheticEvent: GetSyntheticEvent,
  ) {}

  center(id: CropperId, size: string) {
    const { image } = this.getParts(id);

    return image.$center(size);
  }

  move(id: CropperId, offsetX: number, offsetY?: NullableNumber) {
    const { image } = this.getParts(id);

    return image.$move(offsetX, offsetY ?? undefined);
  }

  moveTo(id: CropperId, x: number, y?: NullableNumber) {
    const { image } = this.getParts(id);

    return image.$moveTo(x, y ?? undefined);
  }

  replace(id: CropperId, url: string, revokePreviousBlobUrl = false) {
    const { image } = this.getParts(id);
    const previousSrc = image.getAttribute?.(CROPPER_ATTRIBUTES.SRC) ?? image.src;

    image.src = url;

    if (revokePreviousBlobUrl && isBlobUrl(previousSrc) && previousSrc !== url) {
      scheduleMacrotask(() => {
        URL.revokeObjectURL(previousSrc);
      });
    }
  }

  rotate(id: CropperId, degree: number, x?: NullableNumber, y?: NullableNumber) {
    const { image, selection } = this.getParts(id);
    const hasPivot = (x !== undefined && x !== null) || (y !== undefined && y !== null);
    const result = hasPivot
      ? image.$rotate(`${degree}deg`, x ?? undefined, y ?? undefined)
      : image.$rotate(`${degree}deg`);

    selection.dispatchEvent(this.getSyntheticEvent(CROPPER_DOM_EVENTS.CHANGE));

    return result;
  }

  rotateTo(id: CropperId, degree: number) {
    const { image } = this.getParts(id);
    const transform = image.$getTransform();
    const { scaleX, scaleY } = extractTransformScales(transform);
    const radians = (degree * Math.PI) / DEGREES_IN_HALF_CIRCLE;

    return image.$setTransform(
      Math.cos(radians) * scaleX,
      Math.sin(radians) * scaleX,
      -Math.sin(radians) * scaleY,
      Math.cos(radians) * scaleY,
      transform[MATRIX_2D_INDEX.TRANSLATE_X],
      transform[MATRIX_2D_INDEX.TRANSLATE_Y],
    );
  }

  scale(id: CropperId, x: number, y?: NullableNumber) {
    const { image } = this.getParts(id);

    return image.$scale(x, y ?? undefined);
  }

  scaleX(id: CropperId, x: number) {
    const { image, selection } = this.getParts(id);
    const result = image.$scale(x, 1);

    selection.dispatchEvent(this.getSyntheticEvent(CROPPER_DOM_EVENTS.CHANGE));

    return result;
  }

  scaleY(id: CropperId, y: number) {
    const { image } = this.getParts(id);

    return image.$scale(1, y);
  }

  zoom(id: CropperId, ratio: number, x?: NullableNumber, y?: NullableNumber) {
    if (!Number.isFinite(ratio)) {
      return;
    }

    const { canvas, image } = this.getParts(id);
    const oldRatio = this.getImageZoomRatio(image);
    const nextRatio = this.clampZoomRatio(id, oldRatio * fromCropperZoomScale(ratio));
    const relativeScale = toCropperZoomScale(nextRatio / oldRatio);
    const hasPivot = (x !== undefined && x !== null) || (y !== undefined && y !== null);
    const result = hasPivot
      ? image.$zoom(relativeScale, x ?? undefined, y ?? undefined)
      : image.$zoom(relativeScale);

    this.dispatchZoomEvent(id, canvas, oldRatio, this.getImageZoomRatio(image));

    return result;
  }

  zoomTo(id: CropperId, ratio: number, pivotX: number, pivotY: number) {
    if (!isPositiveFiniteNumber(ratio)) {
      return;
    }

    const { canvas, image } = this.getParts(id);
    const currentScale = this.getImageZoomRatio(image);
    const nextRatio = this.clampZoomRatio(id, ratio);
    const relativeScale = toCropperZoomScale(nextRatio / currentScale);
    const result = image.$zoom(relativeScale, pivotX, pivotY);

    this.dispatchZoomEvent(id, canvas, currentScale, this.getImageZoomRatio(image));

    return result;
  }

  setZoomLimits(id: CropperId, minRatio?: NullableNumber, maxRatio?: NullableNumber) {
    let normalizedMin = isPositiveFiniteNumber(minRatio) ? minRatio : undefined;
    let normalizedMax = isPositiveFiniteNumber(maxRatio) ? maxRatio : undefined;

    if (
      normalizedMin !== undefined &&
      normalizedMax !== undefined &&
      normalizedMin > normalizedMax
    ) {
      [normalizedMin, normalizedMax] = [normalizedMax, normalizedMin];
    }

    this.setZoomLimitsValue(id, {
      minRatio: normalizedMin,
      maxRatio: normalizedMax,
    });
  }

  skew(id: CropperId, x: number, y?: NullableNumber) {
    const { image } = this.getParts(id);

    return y === undefined || y === null ? image.$skew(x) : image.$skew(x, y);
  }

  translate(id: CropperId, x: number, y?: NullableNumber) {
    const { image } = this.getParts(id);

    return y === undefined || y === null ? image.$translate(x) : image.$translate(x, y);
  }

  transform(id: CropperId, a: number, b: number, c: number, d: number, e: number, f: number) {
    const { image } = this.getParts(id);

    return image.$transform(a, b, c, d, e, f);
  }

  setTransform(id: CropperId, matrix: number[]) {
    const { image } = this.getParts(id);

    return image.$setTransform(matrix);
  }

  getTransform(id: CropperId): number[] {
    const { image } = this.getParts(id);

    return image.$getTransform();
  }

  resetTransform(id: CropperId) {
    const { image } = this.getParts(id);

    return image.$resetTransform();
  }
}
