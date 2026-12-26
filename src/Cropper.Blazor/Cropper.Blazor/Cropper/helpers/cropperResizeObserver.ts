import { OBJECT_FIT_CONTAIN, OBJECT_FIT_COVER, OBJECT_FIT_FILL } from "cropperjs";
import type { CropperCanvas, CropperImage, CropperSelection } from "cropperjs";
import {
  CENTER_DIVISOR,
  JS_TYPES,
  MATRIX_2D_INDEX,
  MIN_PIXEL_DIMENSION,
  RESIZE_EPSILON_PX,
} from "../constants/cropperInteropConstants";
import { getAdjustedSizes, isPositiveFiniteNumber } from "./cropperEventHelpers";
import type { ZoomLimits } from "../cropperJsInterop.types";

export interface ImageFitZoomBounds {
  minFitRatio?: number;
  maxFitRatio?: number;
}

export interface ResizableCropperTargets {
  canvas: CropperCanvas;
  image: CropperImage | null;
  selections: CropperSelection[];
}

type SelectionRect = {
  x: number;
  y: number;
  width: number;
  height: number;
};

type SelectionWithInitial = {
  $initialSelection?: SelectionRect | null;
};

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
  if (fit !== OBJECT_FIT_CONTAIN && fit !== OBJECT_FIT_COVER && fit !== OBJECT_FIT_FILL) {
    return undefined;
  }

  const useCover = fit === OBJECT_FIT_COVER || (isMinFit && fit === OBJECT_FIT_FILL);

  return getCanvasFitScale(canvasWidth, canvasHeight, imgWidth, imgHeight, useCover);
}

export function getImageFitZoomBounds(
  canvas: CropperCanvas,
  image: CropperImage,
): ImageFitZoomBounds {
  if (!image.minFit && !image.maxFit) {
    return {};
  }

  const imgWidth = image.offsetWidth || image.$image.naturalWidth;
  const imgHeight = image.offsetHeight || image.$image.naturalHeight;
  const canvasRect = canvas.getBoundingClientRect();

  if (imgWidth <= 0 || imgHeight <= 0 || canvasRect.width <= 0 || canvasRect.height <= 0) {
    return {};
  }

  return {
    minFitRatio: resolveFitScale(
      image.minFit,
      canvasRect.width,
      canvasRect.height,
      imgWidth,
      imgHeight,
      true,
    ),
    maxFitRatio: resolveFitScale(
      image.maxFit,
      canvasRect.width,
      canvasRect.height,
      imgWidth,
      imgHeight,
      false,
    ),
  };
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

function rescaleAxisOrigin(
  origin: number,
  prevCanvasSize: number,
  nextCanvasSize: number,
  nextItemSize: number,
  scaleRatio: number,
  precise: boolean,
): number {
  const rawOrigin =
    nextCanvasSize / CENTER_DIVISOR + (origin - prevCanvasSize / CENTER_DIVISOR) * scaleRatio;
  const clamped = Math.max(0, Math.min(rawOrigin, nextCanvasSize - nextItemSize));

  return precise ? clamped : Math.floor(clamped);
}

function matricesEqual(first: number[], second: number[]): boolean {
  return first.length === second.length && first.every((value, index) => value === second[index]);
}

function rescaleSelectionGeometry(
  rect: SelectionRect,
  prevWidth: number,
  prevHeight: number,
  nextWidth: number,
  nextHeight: number,
  scaleRatio: number,
  aspectRatio: number,
  precise: boolean,
): SelectionRect {
  const rawWidth = Math.min(rect.width * scaleRatio, nextWidth);
  const rawHeight = Math.min(rect.height * scaleRatio, nextHeight);
  const fitted = isPositiveFiniteNumber(aspectRatio)
    ? getAdjustedSizes(aspectRatio, rawWidth, rawHeight, OBJECT_FIT_CONTAIN)
    : { width: rawWidth, height: rawHeight };
  const nextSelectionWidth = precise
    ? fitted.width
    : Math.max(MIN_PIXEL_DIMENSION, Math.floor(fitted.width));
  const nextSelectionHeight = precise
    ? fitted.height
    : Math.max(MIN_PIXEL_DIMENSION, Math.floor(fitted.height));

  return {
    x: rescaleAxisOrigin(rect.x, prevWidth, nextWidth, nextSelectionWidth, scaleRatio, precise),
    y: rescaleAxisOrigin(rect.y, prevHeight, nextHeight, nextSelectionHeight, scaleRatio, precise),
    width: nextSelectionWidth,
    height: nextSelectionHeight,
  };
}

function rescaleImageToCanvas(
  image: CropperImage,
  imgWidth: number,
  imgHeight: number,
  prevWidth: number,
  prevHeight: number,
  nextWidth: number,
  nextHeight: number,
  scaleRatio: number,
): void {
  const transform = image.$getTransform();
  const halfImgWidth = imgWidth / CENTER_DIVISOR;
  const halfImgHeight = imgHeight / CENTER_DIVISOR;
  const relX = halfImgWidth + transform[MATRIX_2D_INDEX.TRANSLATE_X] - prevWidth / CENTER_DIVISOR;
  const relY = halfImgHeight + transform[MATRIX_2D_INDEX.TRANSLATE_Y] - prevHeight / CENTER_DIVISOR;
  const nextE = nextWidth / CENTER_DIVISOR + relX * scaleRatio - halfImgWidth;
  const nextF = nextHeight / CENTER_DIVISOR + relY * scaleRatio - halfImgHeight;
  const nextTransform: [number, number, number, number, number, number] = [
    transform[MATRIX_2D_INDEX.SCALE_X] * scaleRatio,
    transform[MATRIX_2D_INDEX.SKEW_Y] * scaleRatio,
    transform[MATRIX_2D_INDEX.SKEW_X] * scaleRatio,
    transform[MATRIX_2D_INDEX.SCALE_Y] * scaleRatio,
    nextE,
    nextF,
  ];

  if (matricesEqual(transform, nextTransform)) {
    return;
  }

  image.$setTransform(...nextTransform);

  if (matricesEqual(transform, image.$getTransform())) {
    image.$center(image.initialFit);
  }
}

export function rescaleCropperElementsToCanvas(
  targets: ResizableCropperTargets,
  prevWidth: number,
  prevHeight: number,
  nextWidth: number,
  nextHeight: number,
): void {
  const { image, selections } = targets;
  const imgWidth = image ? image.offsetWidth || image.$image.naturalWidth : 0;
  const imgHeight = image ? image.offsetHeight || image.$image.naturalHeight : 0;
  let scaleRatio = Math.min(nextWidth / prevWidth, nextHeight / prevHeight);

  if (image && imgWidth > 0 && imgHeight > 0) {
    const useCover = image.minFit === OBJECT_FIT_COVER || image.minFit === OBJECT_FIT_FILL;
    scaleRatio =
      getCanvasFitScale(nextWidth, nextHeight, imgWidth, imgHeight, useCover) /
      getCanvasFitScale(prevWidth, prevHeight, imgWidth, imgHeight, useCover);

    rescaleImageToCanvas(
      image,
      imgWidth,
      imgHeight,
      prevWidth,
      prevHeight,
      nextWidth,
      nextHeight,
      scaleRatio,
    );
  }

  for (const selection of selections) {
    if (selection.hidden || selection.width <= 0 || selection.height <= 0) {
      continue;
    }

    const precise = Boolean(selection.precise);
    const nextRect = rescaleSelectionGeometry(
      selection,
      prevWidth,
      prevHeight,
      nextWidth,
      nextHeight,
      scaleRatio,
      selection.aspectRatio,
      precise,
    );

    selection.$change(nextRect.x, nextRect.y, nextRect.width, nextRect.height);

    const selectionWithInitial = selection as unknown as SelectionWithInitial;

    if (selectionWithInitial.$initialSelection) {
      selectionWithInitial.$initialSelection = rescaleSelectionGeometry(
        selectionWithInitial.$initialSelection,
        prevWidth,
        prevHeight,
        nextWidth,
        nextHeight,
        scaleRatio,
        selection.aspectRatio,
        precise,
      );
    }
  }
}

export function observeCanvasElementResize(
  canvas: CropperCanvas,
  resolveTargets: () => ResizableCropperTargets | undefined,
): (() => void) | undefined {
  if (typeof ResizeObserver === JS_TYPES.UNDEFINED) {
    return undefined;
  }

  let lastWidth = canvas.clientWidth;
  let lastHeight = canvas.clientHeight;
  let rafId: number | null = null;

  const handleResize = () => {
    rafId = null;
    const targets = resolveTargets();

    if (!targets || targets.canvas !== canvas) {
      return;
    }

    const nextWidth = canvas.clientWidth;
    const nextHeight = canvas.clientHeight;

    if (nextWidth <= 0 || nextHeight <= 0) {
      return;
    }

    if (lastWidth <= 0 || lastHeight <= 0) {
      lastWidth = nextWidth;
      lastHeight = nextHeight;
      return;
    }

    if (
      Math.abs(nextWidth - lastWidth) < RESIZE_EPSILON_PX &&
      Math.abs(nextHeight - lastHeight) < RESIZE_EPSILON_PX
    ) {
      return;
    }

    rescaleCropperElementsToCanvas(targets, lastWidth, lastHeight, nextWidth, nextHeight);
    lastWidth = nextWidth;
    lastHeight = nextHeight;
  };

  const observer = new ResizeObserver(() => {
    if (rafId !== null) {
      cancelAnimationFrame(rafId);
    }

    rafId = requestAnimationFrame(handleResize);
  });

  observer.observe(canvas);

  return () => {
    observer.disconnect();

    if (rafId !== null) {
      cancelAnimationFrame(rafId);
      rafId = null;
    }
  };
}
