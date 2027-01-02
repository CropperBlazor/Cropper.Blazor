import { OBJECT_FIT_CONTAIN, OBJECT_FIT_COVER } from "cropperjs";
import type { CropperCanvas } from "cropperjs";
import {
  CANVAS_ORIGIN,
  CENTER_DIVISOR,
  COORDINATE_PAIR_STRIDE,
  DEFAULT_ROTATION_ANGLE,
  FULL_CIRCLE_RADIANS,
  MATRIX_2D_INDEX,
  MIN_PIXEL_DIMENSION,
  MIN_POLYGON_COORDINATES,
  PERCENTAGE_DIVISOR,
  RADIAN_START,
} from "../constants/cropperMathConstants";
import type { CroppedCanvasExportOptions } from "../cropperJsInterop.types";
import { clamp, getAdjustedSizes, isPositiveFiniteNumber } from "./cropperMathHelpers";

export interface CropperCanvasDimensionSource {
  image?: {
    $getTransform?: () => number[];
  };
  selection?: {
    width: number;
    height: number;
  };
}

function clampProportionalBounds(
  width: number,
  height: number,
  aspectRatio: number,
  options: CroppedCanvasExportOptions,
): { width: number; height: number } {
  let nextWidth = width;
  let nextHeight = height;

  if (isPositiveFiniteNumber(options.minWidth) || isPositiveFiniteNumber(options.minHeight)) {
    const minSizes = getAdjustedSizes(
      aspectRatio,
      options.minWidth,
      options.minHeight,
      OBJECT_FIT_COVER,
    );
    nextWidth = Math.max(minSizes.width, nextWidth);
    nextHeight = Math.max(minSizes.height, nextHeight);
  }

  if (isPositiveFiniteNumber(options.maxWidth) || isPositiveFiniteNumber(options.maxHeight)) {
    const maxSizes = getAdjustedSizes(
      aspectRatio,
      options.maxWidth,
      options.maxHeight,
      OBJECT_FIT_CONTAIN,
    );
    nextWidth = Math.min(maxSizes.width, nextWidth);
    nextHeight = Math.min(maxSizes.height, nextHeight);
  }

  return {
    width: Math.max(MIN_PIXEL_DIMENSION, Math.round(nextWidth)),
    height: Math.max(MIN_PIXEL_DIMENSION, Math.round(nextHeight)),
  };
}

function resolveCanvasDimensions(
  options: CroppedCanvasExportOptions,
  source?: CropperCanvasDimensionSource,
): { width?: number; height?: number } {
  const hasExplicitSize =
    isPositiveFiniteNumber(options.width) || isPositiveFiniteNumber(options.height);
  const selection = source?.selection;

  if (!selection || selection.width <= 0 || selection.height <= 0) {
    return {
      width: clamp(
        isPositiveFiniteNumber(options.width) ? options.width : undefined,
        options.minWidth,
        options.maxWidth,
      ),
      height: clamp(
        isPositiveFiniteNumber(options.height) ? options.height : undefined,
        options.minHeight,
        options.maxHeight,
      ),
    };
  }

  const aspectRatio = selection.width / selection.height;

  if (hasExplicitSize) {
    const target = getAdjustedSizes(aspectRatio, options.width, options.height, OBJECT_FIT_CONTAIN);

    return clampProportionalBounds(target.width, target.height, aspectRatio, options);
  }

  const transform = source?.image?.$getTransform?.();

  if (!transform) {
    return { width: undefined, height: undefined };
  }

  const scaleX = Math.hypot(transform[MATRIX_2D_INDEX.SCALE_X], transform[MATRIX_2D_INDEX.SKEW_Y]);
  const scaleY = Math.hypot(transform[MATRIX_2D_INDEX.SKEW_X], transform[MATRIX_2D_INDEX.SCALE_Y]);
  const effectiveScale = Math.min(scaleX, scaleY);

  if (effectiveScale <= 0) {
    return { width: undefined, height: undefined };
  }

  return clampProportionalBounds(
    selection.width / effectiveScale,
    selection.height / effectiveScale,
    aspectRatio,
    options,
  );
}

function applyPolygonClip(
  context: CanvasRenderingContext2D,
  width: number,
  height: number,
  polygon: readonly number[],
): void {
  context.beginPath();
  context.moveTo(
    (polygon[0] * width) / PERCENTAGE_DIVISOR,
    (polygon[1] * height) / PERCENTAGE_DIVISOR,
  );

  for (
    let index = COORDINATE_PAIR_STRIDE;
    index + 1 < polygon.length;
    index += COORDINATE_PAIR_STRIDE
  ) {
    context.lineTo(
      (polygon[index] * width) / PERCENTAGE_DIVISOR,
      (polygon[index + 1] * height) / PERCENTAGE_DIVISOR,
    );
  }

  context.closePath();
  context.clip();
}

export function getCropperSelectionCanvasOptions(
  options?: CroppedCanvasExportOptions | null,
  source?: CropperCanvasDimensionSource,
) {
  const safeOptions = options ?? {};
  const { width, height } = resolveCanvasDimensions(safeOptions, source);

  return {
    width,
    height,
    beforeDraw: (context: CanvasRenderingContext2D, canvas: HTMLCanvasElement) => {
      if (safeOptions.rounded) {
        const halfWidth = canvas.width / CENTER_DIVISOR;
        const halfHeight = canvas.height / CENTER_DIVISOR;
        context.beginPath();
        context.ellipse(
          halfWidth,
          halfHeight,
          halfWidth,
          halfHeight,
          DEFAULT_ROTATION_ANGLE,
          RADIAN_START,
          FULL_CIRCLE_RADIANS,
        );
        context.clip();
      } else if (
        Array.isArray(safeOptions.polygon) &&
        safeOptions.polygon.length >= MIN_POLYGON_COORDINATES
      ) {
        applyPolygonClip(context, canvas.width, canvas.height, safeOptions.polygon);
      }

      if (safeOptions.fillColor) {
        context.fillStyle = safeOptions.fillColor;
        context.fillRect(CANVAS_ORIGIN, CANVAS_ORIGIN, canvas.width, canvas.height);
      }

      if (
        safeOptions.imageSmoothingEnabled !== undefined &&
        safeOptions.imageSmoothingEnabled !== null
      ) {
        context.imageSmoothingEnabled = safeOptions.imageSmoothingEnabled;
      }

      if (safeOptions.imageSmoothingQuality) {
        context.imageSmoothingQuality = safeOptions.imageSmoothingQuality;
      }
    },
  };
}

function hasCanvasDimensionBounds(options?: CroppedCanvasExportOptions | null): boolean {
  if (!options || isPositiveFiniteNumber(options.width) || isPositiveFiniteNumber(options.height)) {
    return false;
  }

  return (
    isPositiveFiniteNumber(options.minWidth) ||
    isPositiveFiniteNumber(options.maxWidth) ||
    isPositiveFiniteNumber(options.minHeight) ||
    isPositiveFiniteNumber(options.maxHeight)
  );
}

export function getCanvasToCanvasOptions(
  canvas: CropperCanvas,
  options?: CroppedCanvasExportOptions | null,
): Record<string, unknown> {
  if (hasCanvasDimensionBounds(options)) {
    const bounds = canvas.getBoundingClientRect();

    if (bounds.width > 0 && bounds.height > 0) {
      return getCropperSelectionCanvasOptions(
        {
          ...options,
          width: bounds.width,
          height: bounds.height,
        },
        { selection: { width: bounds.width, height: bounds.height } },
      );
    }
  }

  return getCropperSelectionCanvasOptions(options);
}
