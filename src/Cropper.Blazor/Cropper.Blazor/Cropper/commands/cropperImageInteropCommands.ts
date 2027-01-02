import type { CropperCanvas, CropperImage } from "cropperjs";
import { CROPPER_ATTRIBUTES } from "../constants/cropperDomConstants";
import { DEGREE_UNIT, IDENTITY_SCALE } from "../constants/cropperMathConstants";
import { isBlobUrl } from "../helpers/cropper-url-image-helper";
import { getSyntheticSelectionChangeEvent } from "../helpers/cropperEventHelpers";
import {
  applyRotationScaleTransform,
  extractTransformScales,
  fromCropperZoomScale,
  invokeWithOptionalPivot,
  invokeWithOptionalSecondArg,
  isPositiveFiniteNumber,
  toCropperZoomScale,
} from "../helpers/cropperMathHelpers";
import { scheduleMacrotask } from "../helpers/dotNetInteropHelpers";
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

export class CropperImageInteropCommands {
  constructor(
    private readonly getParts: GetParts,
    private readonly setZoomLimitsValue: (id: CropperId, value: ZoomLimits) => void,
    private readonly getImageZoomRatio: GetImageZoomRatio,
    private readonly clampZoomRatio: ClampZoomRatio,
    private readonly dispatchZoomEvent: DispatchZoomEvent,
  ) {}

  center(id: CropperId, size?: string | null) {
    const { image } = this.getParts(id);

    return size ? image.$center(size) : image.$center();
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
    const result = invokeWithOptionalPivot(
      image.$rotate.bind(image),
      `${degree}${DEGREE_UNIT}`,
      x,
      y,
    );

    selection.dispatchEvent(getSyntheticSelectionChangeEvent(selection));

    return result;
  }

  rotateTo(id: CropperId, degree: number) {
    const { image } = this.getParts(id);
    const transform = image.$getTransform();
    const { scaleX, scaleY } = extractTransformScales(transform);

    return applyRotationScaleTransform(image, transform, degree, scaleX, scaleY);
  }

  scale(id: CropperId, x: number, y?: NullableNumber) {
    const { image } = this.getParts(id);

    return image.$scale(x, y ?? undefined);
  }

  scaleX(id: CropperId, x: number) {
    const { image, selection } = this.getParts(id);
    const result = image.$scale(x, IDENTITY_SCALE);

    selection.dispatchEvent(getSyntheticSelectionChangeEvent(selection));

    return result;
  }

  scaleY(id: CropperId, y: number) {
    const { image } = this.getParts(id);

    return image.$scale(IDENTITY_SCALE, y);
  }

  zoom(id: CropperId, ratio: number, x?: NullableNumber, y?: NullableNumber) {
    if (!Number.isFinite(ratio)) {
      return;
    }

    const { canvas, image } = this.getParts(id);
    const oldRatio = this.getImageZoomRatio(image);
    const nextRatio = this.clampZoomRatio(id, oldRatio * fromCropperZoomScale(ratio));
    const relativeScale = toCropperZoomScale(nextRatio / oldRatio);
    const result = invokeWithOptionalPivot(image.$zoom.bind(image), relativeScale, x, y);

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

    return invokeWithOptionalSecondArg(image.$skew.bind(image), x, y);
  }

  translate(id: CropperId, x: number, y?: NullableNumber) {
    const { image } = this.getParts(id);

    return invokeWithOptionalSecondArg(image.$translate.bind(image), x, y);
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
