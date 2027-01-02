import {
  OBJECT_FIT_CONTAIN,
  OBJECT_FIT_COVER,
  OBJECT_FIT_FILL,
  OBJECT_FIT_NONE,
  OBJECT_FIT_SCALE_DOWN,
} from "cropperjs";
import type { CropperCanvas, CropperImage } from "cropperjs";
import { CENTER_DIVISOR, IDENTITY_SCALE } from "../constants/cropperMathConstants";
import type { ZoomLimits } from "../cropperJsInterop.types";

export interface ImageFitZoomBounds {
  minFitRatio?: number;
  maxFitRatio?: number;
}

export function getCanvasFitScale(
  canvasWidth: number,
  canvasHeight: number,
  imgWidth: number,
  imgHeight: number,
  useCover: boolean,
): number {
  return useCover
    ? Math.max(canvasWidth / imgWidth, canvasHeight / imgHeight)
    : Math.min(canvasWidth / imgWidth, canvasHeight / imgHeight);
}

function resolveFitScale(
  fit: string | undefined,
  canvasWidth: number,
  canvasHeight: number,
  imgWidth: number,
  imgHeight: number,
  isMinFit: boolean,
): number | undefined {
  switch (fit) {
    case OBJECT_FIT_NONE:
      return IDENTITY_SCALE;
    case OBJECT_FIT_SCALE_DOWN:
      return Math.min(
        getCanvasFitScale(canvasWidth, canvasHeight, imgWidth, imgHeight, false),
        IDENTITY_SCALE,
      );
    case OBJECT_FIT_CONTAIN:
    case OBJECT_FIT_COVER:
    case OBJECT_FIT_FILL: {
      const useCover = fit === OBJECT_FIT_COVER || (isMinFit && fit === OBJECT_FIT_FILL);

      return getCanvasFitScale(canvasWidth, canvasHeight, imgWidth, imgHeight, useCover);
    }
    default:
      return undefined;
  }
}

function getFitDimensions(canvas: CropperCanvas, image: CropperImage) {
  const imgWidth = image.offsetWidth || image.$image.naturalWidth;
  const imgHeight = image.offsetHeight || image.$image.naturalHeight;
  const canvasRect = canvas.getBoundingClientRect();

  if (imgWidth <= 0 || imgHeight <= 0 || canvasRect.width <= 0 || canvasRect.height <= 0) {
    return null;
  }

  return {
    imgWidth,
    imgHeight,
    canvasWidth: canvasRect.width,
    canvasHeight: canvasRect.height,
  };
}

export function getImageFitZoomBounds(
  canvas: CropperCanvas,
  image: CropperImage,
): ImageFitZoomBounds {
  if (!image.minFit && !image.maxFit) {
    return {};
  }

  const dims = getFitDimensions(canvas, image);

  if (!dims) {
    return {};
  }

  return {
    minFitRatio: resolveFitScale(
      image.minFit,
      dims.canvasWidth,
      dims.canvasHeight,
      dims.imgWidth,
      dims.imgHeight,
      true,
    ),
    maxFitRatio: resolveFitScale(
      image.maxFit,
      dims.canvasWidth,
      dims.canvasHeight,
      dims.imgWidth,
      dims.imgHeight,
      false,
    ),
  };
}

const FIT_ORDER: Readonly<Record<string, number>> = {
  [OBJECT_FIT_SCALE_DOWN]: 1,
  [OBJECT_FIT_CONTAIN]: 2,
  [OBJECT_FIT_FILL]: 3,
  [OBJECT_FIT_COVER]: 4,
};

function matchesNoneMaxFit(
  size: string,
  natW: number,
  natH: number,
  contW: number,
  contH: number,
): boolean {
  return size === OBJECT_FIT_CONTAIN || size === OBJECT_FIT_SCALE_DOWN
    ? natW < contW && natH < contH
    : natW < contW || natH < contH;
}

function matchesNoneMinFit(
  size: string,
  natW: number,
  natH: number,
  contW: number,
  contH: number,
): boolean {
  return size === OBJECT_FIT_CONTAIN ? natW > contW || natH > contH : natW > contW && natH > contH;
}

function resolveBoundedCenterFit(
  size: string,
  sizeRank: number,
  minFit: string,
  maxFit: string,
  natW: number,
  natH: number,
  contW: number,
  contH: number,
): string {
  const maxRank = FIT_ORDER[maxFit];

  if (
    (maxRank !== undefined && maxRank < sizeRank) ||
    (maxFit === OBJECT_FIT_NONE && matchesNoneMaxFit(size, natW, natH, contW, contH))
  ) {
    return maxFit;
  }

  const minRank = FIT_ORDER[minFit];

  if (
    (minRank !== undefined && minRank > sizeRank) ||
    (minFit === OBJECT_FIT_NONE && matchesNoneMinFit(size, natW, natH, contW, contH))
  ) {
    return minFit;
  }

  return size;
}

function resolveEffectiveCenterFit(
  size: string,
  minFit: string,
  maxFit: string,
  natW: number,
  natH: number,
  contW: number,
  contH: number,
): string {
  const sizeRank = FIT_ORDER[size];

  if (sizeRank !== undefined) {
    return resolveBoundedCenterFit(size, sizeRank, minFit, maxFit, natW, natH, contW, contH);
  }

  if (FIT_ORDER[maxFit] !== undefined && (natW > contW || natH > contH)) {
    return maxFit;
  }

  if (FIT_ORDER[minFit] !== undefined && natW < contW && natH < contH) {
    return minFit;
  }

  return size;
}

export function computeCenteredInitialFitMatrix(
  canvas: CropperCanvas,
  image: CropperImage,
): [number, number, number, number, number, number] | null {
  const dims = getFitDimensions(canvas, image);

  if (!dims) {
    return null;
  }

  const { imgWidth, imgHeight, canvasWidth, canvasHeight } = dims;
  const tx = (canvasWidth - imgWidth) / CENTER_DIVISOR - (canvas.clientLeft + image.offsetLeft);
  const ty = (canvasHeight - imgHeight) / CENTER_DIVISOR - (canvas.clientTop + image.offsetTop);
  const effectiveFit = resolveEffectiveCenterFit(
    image.initialFit,
    image.minFit,
    image.maxFit,
    image.$image.naturalWidth || imgWidth,
    image.$image.naturalHeight || imgHeight,
    canvasWidth,
    canvasHeight,
  );

  if (effectiveFit === OBJECT_FIT_FILL) {
    return [canvasWidth / imgWidth, 0, 0, canvasHeight / imgHeight, tx, ty];
  }

  const scale =
    resolveFitScale(effectiveFit, canvasWidth, canvasHeight, imgWidth, imgHeight, false) ??
    IDENTITY_SCALE;

  return [scale, 0, 0, scale, tx, ty];
}

function normalizeZoomLimits(limits?: ZoomLimits): {
  minRatio?: number;
  maxRatio?: number;
} {
  const minRatio = limits?.minRatio ?? undefined;
  const maxRatio = limits?.maxRatio ?? undefined;

  if (minRatio !== undefined && maxRatio !== undefined && minRatio > maxRatio) {
    return { minRatio: maxRatio, maxRatio: minRatio };
  }

  return { minRatio, maxRatio };
}

function combineBound(
  first: number | undefined,
  second: number | undefined,
  combine: (a: number, b: number) => number,
): number | undefined {
  if (first !== undefined && second !== undefined) {
    return combine(first, second);
  }

  return first ?? second;
}

export function clampZoomRatioWithBounds(
  ratio: number,
  limits?: ZoomLimits,
  fitBounds?: ImageFitZoomBounds,
): number {
  const { minRatio, maxRatio } = normalizeZoomLimits(limits);
  const minFitRatio = fitBounds?.minFitRatio;
  const maxFitRatio = fitBounds?.maxFitRatio;
  const effectiveMin = combineBound(minRatio, minFitRatio, Math.max);
  const effectiveMax = combineBound(maxRatio, maxFitRatio, Math.min);

  if (effectiveMin !== undefined && effectiveMax !== undefined && effectiveMin > effectiveMax) {
    return minFitRatio !== undefined && maxRatio !== undefined && minFitRatio > maxRatio
      ? minFitRatio
      : effectiveMax;
  }

  let clamped = ratio;

  if (effectiveMin !== undefined) {
    clamped = Math.max(clamped, effectiveMin);
  }

  if (effectiveMax !== undefined) {
    clamped = Math.min(clamped, effectiveMax);
  }

  return clamped;
}
