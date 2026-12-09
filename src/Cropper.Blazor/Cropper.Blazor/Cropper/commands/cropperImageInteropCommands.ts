import type { CropperCanvas, CropperImage } from "cropperjs";
import {
  CROPPER_ATTRIBUTES,
  CROPPER_DOM_EVENTS,
  DEGREES_IN_HALF_CIRCLE,
  isBlobUrl,
  MATRIX_2D_INDEX,
  scheduleMacrotask,
} from "../constants/cropperInteropConstants";
import type {
  CropperId,
  CropperInstanceParts,
  LegacyCropperInstanceOptions,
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
    private readonly getInstanceOptions: (
      id: CropperId,
    ) => LegacyCropperInstanceOptions | undefined,
    private readonly setZoomLimitsValue: (id: CropperId, value: ZoomLimits) => void,
    private readonly getImageZoomRatio: GetImageZoomRatio,
    private readonly clampZoomRatio: ClampZoomRatio,
    private readonly dispatchZoomEvent: DispatchZoomEvent,
    private readonly getSyntheticEvent: GetSyntheticEvent,
    private readonly scheduleTimeout: (id: CropperId, task: () => void) => void = (_id, task) => {
      scheduleMacrotask(task);
    },
  ) {}

  center(id: CropperId, size: string) {
    const { image } = this.getParts(id);

    return image.$center(size);
  }

  move(id: CropperId, offsetX: number, offsetY?: number) {
    const { image } = this.getParts(id);

    return image.$move(offsetX, offsetY);
  }

  moveTo(id: CropperId, x: number, y?: number) {
    const { image } = this.getParts(id);

    return image.$moveTo(x, y);
  }

  replace(id: CropperId, url: string, revokePreviousBlobUrl = false) {
    const { image } = this.getParts(id);
    const previousSrc = image.getAttribute?.(CROPPER_ATTRIBUTES.SRC) ?? image.src;

    image.src = url;

    if (revokePreviousBlobUrl && isBlobUrl(previousSrc) && previousSrc !== url) {
      this.scheduleTimeout(id, () => {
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
    const scaleX =
      Math.hypot(transform[MATRIX_2D_INDEX.SCALE_X], transform[MATRIX_2D_INDEX.SKEW_Y]) || 1;
    const scaleY =
      Math.hypot(transform[MATRIX_2D_INDEX.SKEW_X], transform[MATRIX_2D_INDEX.SCALE_Y]) || 1;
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

  scale(id: CropperId, x: number, y?: number) {
    const { image } = this.getParts(id);

    return image.$scale(x, y);
  }

  scaleX(id: CropperId, x: number) {
    const { image, selection } = this.getParts(id);
    const transform = image.$getTransform();
    const currentScaleY = transform[MATRIX_2D_INDEX.SCALE_Y] || 1;
    const result = image.$scale(x, currentScaleY);

    selection.dispatchEvent(this.getSyntheticEvent(CROPPER_DOM_EVENTS.CHANGE));

    return result;
  }

  scaleY(id: CropperId, y: number) {
    const { image } = this.getParts(id);
    const transform = image.$getTransform();
    const currentScaleX = transform[MATRIX_2D_INDEX.SCALE_X] || 1;

    return image.$scale(currentScaleX, y);
  }

  zoom(id: CropperId, ratio: number, x?: NullableNumber, y?: NullableNumber) {
    const { canvas, image } = this.getParts(id);
    const options = this.getInstanceOptions(id);

    if (options?.zoomOnWheel === false && options?.zoomOnTouch === false) {
      return image;
    }

    const oldRatio = this.getImageZoomRatio(image);
    const nextRatio = this.clampZoomRatio(id, oldRatio * (1 + ratio));
    const relativeRatio = nextRatio / oldRatio - 1;
    const hasPivot = (x !== undefined && x !== null) || (y !== undefined && y !== null);
    const result = hasPivot
      ? image.$zoom(relativeRatio, x ?? undefined, y ?? undefined)
      : image.$zoom(relativeRatio);

    this.dispatchZoomEvent(id, canvas, oldRatio, this.getImageZoomRatio(image));

    return result;
  }

  zoomTo(id: CropperId, ratio: number, pivotX: number, pivotY: number) {
    const { canvas, image } = this.getParts(id);
    const currentScale = this.getImageZoomRatio(image);
    const nextRatio = this.clampZoomRatio(id, ratio);
    const relativeRatio = nextRatio / currentScale - 1;
    const result = image.$zoom(relativeRatio, pivotX, pivotY);

    this.dispatchZoomEvent(id, canvas, currentScale, this.getImageZoomRatio(image));

    return result;
  }

  setZoomLimits(id: CropperId, minRatio?: NullableNumber, maxRatio?: NullableNumber) {
    this.setZoomLimitsValue(id, { minRatio, maxRatio });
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
