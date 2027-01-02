import { OBJECT_FIT_CONTAIN, type OBJECT_FIT_COVER } from "cropperjs";
import type { CropperImage, CropperSelection } from "cropperjs";
import {
  DEGREES_IN_HALF_CIRCLE,
  IDENTITY_SCALE,
  MATRIX_2D_INDEX,
} from "../constants/cropperMathConstants";
import { JS_TYPES } from "../constants/cropperProtocolConstants";
import type { NullableNumber } from "../cropperJsInterop.types";

export function clamp(
  value: number | undefined,
  min?: NullableNumber,
  max?: NullableNumber,
): number | undefined {
  if (value === undefined) {
    return value;
  }

  let result = value;

  if (min !== undefined && min !== null) {
    result = Math.max(result, min);
  }

  if (max !== undefined && max !== null) {
    result = Math.min(result, max);
  }

  return result;
}

export function invokeWithOptionalPivot<TValue, TResult>(
  fn: (value: TValue, x?: number, y?: number) => TResult,
  value: TValue,
  x?: NullableNumber,
  y?: NullableNumber,
): TResult {
  const hasPivot = (x !== undefined && x !== null) || (y !== undefined && y !== null);

  return hasPivot ? fn(value, x ?? undefined, y ?? undefined) : fn(value);
}

export function invokeWithOptionalSecondArg<TFirst, TResult>(
  fn: (first: TFirst, second?: number) => TResult,
  first: TFirst,
  second?: NullableNumber,
): TResult {
  return second === undefined || second === null ? fn(first) : fn(first, second);
}

export function applyRotationScaleTransform(
  image: CropperImage,
  transform: number[],
  degrees: number,
  scaleX: number,
  scaleY: number,
) {
  const radians = (degrees * Math.PI) / DEGREES_IN_HALF_CIRCLE;

  return image.$setTransform(
    Math.cos(radians) * scaleX,
    Math.sin(radians) * scaleX,
    -Math.sin(radians) * scaleY,
    Math.cos(radians) * scaleY,
    transform[MATRIX_2D_INDEX.TRANSLATE_X],
    transform[MATRIX_2D_INDEX.TRANSLATE_Y],
  );
}

export function getElementOffset(element: Element): { left: number; top: number } {
  const bounds = element.getBoundingClientRect();

  return {
    left: bounds.left + window.scrollX,
    top: bounds.top + window.scrollY,
  };
}

export function getNumericStyleValue(value: string): number {
  const parsedValue = Number.parseFloat(value);

  return Number.isFinite(parsedValue) ? parsedValue : 0;
}

export function getRotationInDegrees(transform: number[]): number {
  const degrees =
    Math.atan2(-transform[MATRIX_2D_INDEX.SKEW_X], transform[MATRIX_2D_INDEX.SCALE_Y]) *
    (DEGREES_IN_HALF_CIRCLE / Math.PI);

  return degrees === 0 ? 0 : degrees;
}

export function extractTransformScales(transform: number[]): { scaleX: number; scaleY: number } {
  const a = transform[MATRIX_2D_INDEX.SCALE_X];
  const b = transform[MATRIX_2D_INDEX.SKEW_Y];
  const c = transform[MATRIX_2D_INDEX.SKEW_X];
  const d = transform[MATRIX_2D_INDEX.SCALE_Y];
  const rawScaleX = Math.hypot(a, b) || IDENTITY_SCALE;
  const scaleX = a * d - b * c < 0 ? -rawScaleX : rawScaleX;
  const scaleY = Math.hypot(c, d) || IDENTITY_SCALE;

  return { scaleX, scaleY };
}

export function roundNumericProperties<T extends Record<string, unknown>>(data: T): T {
  const mutableData = data as Record<string, unknown>;

  for (const key of Object.keys(mutableData)) {
    if (typeof mutableData[key] === JS_TYPES.NUMBER) {
      mutableData[key] = Math.round(mutableData[key] as number);
    }
  }

  return data;
}

export function isFiniteNumber(value: NullableNumber | undefined): value is number {
  return typeof value === JS_TYPES.NUMBER && Number.isFinite(value);
}

export function isPositiveFiniteNumber(value: NullableNumber | undefined): value is number {
  return isFiniteNumber(value) && value > 0;
}

export function applySelectionAspectRatio(
  selection: CropperSelection,
  aspectRatio: number,
): number {
  const normalizedRatio = isPositiveFiniteNumber(aspectRatio) ? aspectRatio : Number.NaN;

  selection.aspectRatio = normalizedRatio;

  if (Number.isNaN(normalizedRatio)) {
    selection.initialAspectRatio = Number.NaN;
  }

  return normalizedRatio;
}

export function fromCropperZoomScale(scale: number): number {
  return scale < 0 ? 1 / (1 - scale) : 1 + scale;
}

export function toCropperZoomScale(factor: number): number {
  return factor >= 1 ? factor - 1 : 1 - 1 / factor;
}

export function getAdjustedSizes(
  aspectRatio: number,
  width: NullableNumber | undefined,
  height: NullableNumber | undefined,
  mode: typeof OBJECT_FIT_CONTAIN | typeof OBJECT_FIT_COVER,
): { width: number; height: number } {
  const hasWidth = isPositiveFiniteNumber(width);
  const hasHeight = isPositiveFiniteNumber(height);

  if (hasWidth && hasHeight) {
    const adjustedWidth = height * aspectRatio;
    const adjustByWidth =
      mode === OBJECT_FIT_CONTAIN ? adjustedWidth > width : adjustedWidth < width;

    return adjustByWidth
      ? { width, height: width / aspectRatio }
      : { width: adjustedWidth, height };
  }

  if (hasWidth) {
    return { width, height: width / aspectRatio };
  }

  return { width: (height as number) * aspectRatio, height: height as number };
}
