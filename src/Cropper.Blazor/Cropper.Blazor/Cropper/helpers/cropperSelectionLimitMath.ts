import {
  SELECTION_LIMIT_KEYS,
  SELECTION_RESIZE_DIRECTION_SETS,
} from "../constants/cropperDomConstants";
import {
  ANCHOR_EDGE_TOLERANCE_PX,
  CENTER_DIVISOR,
  MIN_PIXEL_DIMENSION,
  MIN_POSITIVE_RATIO,
  SELECTION_LIMIT_EPSILON,
} from "../constants/cropperMathConstants";
import { isPositiveFiniteNumber } from "./cropperMathHelpers";
import type {
  NullableNumber,
  SelectionBounds,
  SelectionLimits,
  SelectionRect,
  SelectionResizeAnchor,
} from "../cropperJsInterop.types";

type AxisAnchorMode = "start" | "end" | "center" | undefined;

type NormalizedSizeBounds = {
  effMinW: number;
  effMaxW: number | undefined;
  effMinH: number;
  effMaxH: number | undefined;
  normMinR: number | undefined;
  normMaxR: number | undefined;
};

export function normalizePositiveLimit(value: NullableNumber): number | undefined {
  return isPositiveFiniteNumber(value) ? value : undefined;
}

export function normalizeLimitRange(
  min: NullableNumber,
  max: NullableNumber,
): [number | undefined, number | undefined] {
  const nMin = normalizePositiveLimit(min);
  const nMax = normalizePositiveLimit(max);

  return nMin !== undefined && nMax !== undefined && nMin > nMax ? [nMax, nMin] : [nMin, nMax];
}

export function normalizeSelectionLimits(
  limits: SelectionLimits | null | undefined,
): SelectionLimits | undefined {
  return limits ? mergeSelectionLimits(limits, undefined) : undefined;
}

export function mergeSelectionLimits(
  globalLimits: SelectionLimits | undefined,
  indexLimits: SelectionLimits | undefined,
): SelectionLimits | undefined {
  const merged: SelectionLimits = {};
  let hasAny = false;

  for (const key of SELECTION_LIMIT_KEYS) {
    const value = normalizePositiveLimit(indexLimits?.[key] ?? globalLimits?.[key]);

    if (value !== undefined) {
      merged[key] = value;
      hasAny = true;
    }
  }

  return hasAny ? merged : undefined;
}

export function reindexSelectionLimitsMap(
  indexMap: Map<number, SelectionLimits> | undefined,
  removedIndex: number,
): void {
  if (!indexMap || indexMap.size === 0) {
    return;
  }

  const updatedEntries = Array.from(indexMap.entries())
    .filter(([index]) => index !== removedIndex)
    .map(([index, limits]): [number, SelectionLimits] => [
      index > removedIndex ? index - 1 : index,
      limits,
    ]);

  indexMap.clear();
  updatedEntries.forEach(([index, limits]) => indexMap.set(index, limits));
}

function minDefined(a: number | undefined, b: number | undefined): number | undefined {
  return a !== undefined && b !== undefined ? Math.min(a, b) : (a ?? b);
}

function clampBound(value: number, min: number, max: number | undefined): number {
  return Math.max(min, max !== undefined ? Math.min(value, max) : value);
}

function resolveAxisBounds(
  minLimit: NullableNumber,
  maxLimit: NullableNumber,
  availableMax: number | undefined,
): [number, number | undefined] {
  const [normMin, normMax] = normalizeLimitRange(minLimit, maxLimit);
  const avail =
    availableMax && availableMax > 0 ? Math.max(MIN_PIXEL_DIMENSION, availableMax) : undefined;
  const rawMax = minDefined(normMax, avail);
  const effMax = rawMax !== undefined ? Math.max(MIN_PIXEL_DIMENSION, rawMax) : undefined;
  const effMin = normMin ?? MIN_PIXEL_DIMENSION;

  return [effMax !== undefined && effMin > effMax ? effMax : effMin, effMax];
}

function resolveNormalizedBounds(
  limits: SelectionLimits,
  bounds?: SelectionBounds,
): NormalizedSizeBounds {
  const [effMinW, effMaxW] = resolveAxisBounds(limits.minWidth, limits.maxWidth, bounds?.maxWidth);
  const [effMinH, effMaxH] = resolveAxisBounds(
    limits.minHeight,
    limits.maxHeight,
    bounds?.maxHeight,
  );
  const [normMinR, normMaxR] = normalizeLimitRange(limits.minAspectRatio, limits.maxAspectRatio);

  return { effMinW, effMaxW, effMinH, effMaxH, normMinR, normMaxR };
}

function resolveFixedRatioSize(
  width: number,
  ratio: number,
  sizeBounds: NormalizedSizeBounds,
): { width: number; height: number } {
  const wLo = Math.max(sizeBounds.effMinW, sizeBounds.effMinH * ratio);
  const wHi = minDefined(
    sizeBounds.effMaxW,
    sizeBounds.effMaxH !== undefined ? sizeBounds.effMaxH * ratio : undefined,
  );
  const resolvedWidth =
    wHi === undefined || wLo <= wHi
      ? clampBound(width, wLo, wHi)
      : Math.max(MIN_PIXEL_DIMENSION, wHi);

  return { width: resolvedWidth, height: resolvedWidth / ratio };
}

function resolveFreeRatioSize(
  width: number,
  height: number,
  sizeBounds: NormalizedSizeBounds,
  preferHeightAxis: boolean,
): { width: number; height: number } {
  const nextWidth = clampBound(width, sizeBounds.effMinW, sizeBounds.effMaxW);
  const nextHeight = clampBound(height, sizeBounds.effMinH, sizeBounds.effMaxH);

  if (sizeBounds.normMinR === undefined && sizeBounds.normMaxR === undefined) {
    return { width: nextWidth, height: nextHeight };
  }

  const currentRatio = nextWidth / nextHeight;
  const targetRatio = clampBound(
    currentRatio,
    sizeBounds.normMinR ?? MIN_POSITIVE_RATIO,
    sizeBounds.normMaxR,
  );

  if (Math.abs(targetRatio - currentRatio) <= MIN_POSITIVE_RATIO) {
    return { width: nextWidth, height: nextHeight };
  }

  const boxMinRatio =
    sizeBounds.effMaxH !== undefined ? sizeBounds.effMinW / sizeBounds.effMaxH : MIN_POSITIVE_RATIO;
  const boxMaxRatio =
    sizeBounds.effMaxW !== undefined ? sizeBounds.effMaxW / sizeBounds.effMinH : undefined;
  const feasibleRatio = Math.max(
    MIN_POSITIVE_RATIO,
    clampBound(targetRatio, boxMinRatio, boxMaxRatio),
  );
  const freeWLo = Math.max(sizeBounds.effMinW, sizeBounds.effMinH * feasibleRatio);
  const freeWHi = minDefined(
    sizeBounds.effMaxW,
    sizeBounds.effMaxH !== undefined ? sizeBounds.effMaxH * feasibleRatio : undefined,
  );
  const effectiveWLo = freeWHi !== undefined && freeWLo > freeWHi ? freeWHi : freeWLo;

  if (preferHeightAxis) {
    const adjustedHeight = clampBound(
      nextWidth / feasibleRatio,
      effectiveWLo / feasibleRatio,
      freeWHi !== undefined ? freeWHi / feasibleRatio : undefined,
    );

    return { width: adjustedHeight * feasibleRatio, height: adjustedHeight };
  }

  const adjustedWidth = clampBound(nextHeight * feasibleRatio, effectiveWLo, freeWHi);

  return { width: adjustedWidth, height: adjustedWidth / feasibleRatio };
}

export function resolveConstrainedSelectionSize(
  width: number,
  height: number,
  limits: SelectionLimits,
  fixedAspectRatio: NullableNumber,
  bounds?: SelectionBounds,
  preferHeightAxis = false,
): { width: number; height: number } {
  const sizeBounds = resolveNormalizedBounds(limits, bounds);
  const positiveFixedRatio = normalizePositiveLimit(fixedAspectRatio);

  return positiveFixedRatio !== undefined
    ? resolveFixedRatioSize(width, positiveFixedRatio, sizeBounds)
    : resolveFreeRatioSize(width, height, sizeBounds, preferHeightAxis);
}

function hasAxisInversion(
  proposedStart: number,
  proposedSize: number,
  anchorStart: number,
  anchorEnd: number,
  isLeadingEdge: boolean,
  isTrailingEdge: boolean,
): boolean {
  return isLeadingEdge
    ? proposedStart >= anchorEnd - ANCHOR_EDGE_TOLERANCE_PX
    : isTrailingEdge && proposedStart + proposedSize <= anchorStart + ANCHOR_EDGE_TOLERANCE_PX;
}

function detectResizeInversion(
  proposed: SelectionRect,
  limits: SelectionLimits,
  fixedAspectRatio: NullableNumber,
  anchor: SelectionResizeAnchor | null | undefined,
  resizeAroundCenter: boolean,
): { horizontal: boolean; vertical: boolean } {
  if (!anchor || resizeAroundCenter) {
    return { horizontal: false, vertical: false };
  }

  const hasFixedAspectRatio = normalizePositiveLimit(fixedAspectRatio) !== undefined;
  const checkHorizontal =
    limits.minWidth !== undefined || (hasFixedAspectRatio && limits.minHeight !== undefined);
  const checkVertical =
    limits.minHeight !== undefined || (hasFixedAspectRatio && limits.minWidth !== undefined);

  return {
    horizontal:
      checkHorizontal &&
      hasAxisInversion(
        proposed.x,
        proposed.width,
        anchor.left,
        anchor.right,
        SELECTION_RESIZE_DIRECTION_SETS.WEST.has(anchor.action),
        SELECTION_RESIZE_DIRECTION_SETS.EAST.has(anchor.action),
      ),
    vertical:
      checkVertical &&
      hasAxisInversion(
        proposed.y,
        proposed.height,
        anchor.top,
        anchor.bottom,
        SELECTION_RESIZE_DIRECTION_SETS.NORTH.has(anchor.action),
        SELECTION_RESIZE_DIRECTION_SETS.SOUTH.has(anchor.action),
      ),
  };
}

function resolveAxisAnchorMode(
  anchor: SelectionResizeAnchor | null | undefined,
  leading: ReadonlySet<string>,
  trailing: ReadonlySet<string>,
): AxisAnchorMode {
  return !anchor
    ? undefined
    : leading.has(anchor.action)
      ? "end"
      : trailing.has(anchor.action)
        ? "start"
        : "center";
}

function resolveAnchoredAxisPosition(
  proposedStart: number,
  proposedSize: number,
  currentStart: number,
  currentSize: number,
  clampedSize: number,
  resizeAroundCenter: boolean,
  anchorMode: AxisAnchorMode,
  anchorStart?: number,
  anchorEnd?: number,
  anchorCenter?: number,
): number {
  if ((resizeAroundCenter || anchorMode === "center") && anchorCenter !== undefined) {
    return anchorCenter - clampedSize / CENTER_DIVISOR;
  }

  if (anchorMode === "end" && anchorEnd !== undefined) {
    return anchorEnd - clampedSize;
  }

  if (anchorMode === "start" && anchorStart !== undefined) {
    return anchorStart;
  }

  const sizeDelta = proposedSize - currentSize;

  if (Math.abs(sizeDelta) > SELECTION_LIMIT_EPSILON) {
    const pivotRatio = (currentStart - proposedStart) / sizeDelta;

    if (pivotRatio >= 0 && pivotRatio <= 1) {
      return currentStart - pivotRatio * (clampedSize - currentSize);
    }
  }

  return proposedStart;
}

function resolveDirectionalAxisSpan(
  bStart: number,
  bSpan: number,
  aroundCenter: boolean,
  mode: AxisAnchorMode,
  aStart: number,
  aEnd: number,
  aCenter: number,
): number {
  const bEnd = bStart + bSpan;
  if (aroundCenter || mode === "center") {
    return Math.min(aCenter - bStart, bEnd - aCenter) * CENTER_DIVISOR;
  }
  return mode === "end" ? aEnd - bStart : bEnd - aStart;
}

function resolveDirectionalResizeBounds(
  bounds: SelectionBounds | undefined,
  anchor: SelectionResizeAnchor | null | undefined,
  clampPos: boolean | undefined,
  aroundCenter: boolean,
  xMode: AxisAnchorMode,
  yMode: AxisAnchorMode,
): SelectionBounds | undefined {
  if (!clampPos || !anchor || bounds?.maxWidth === undefined || bounds.maxHeight === undefined) {
    return bounds;
  }
  const minX = bounds.minX ?? 0;
  const minY = bounds.minY ?? 0;
  const maxW = resolveDirectionalAxisSpan(
    minX,
    bounds.maxWidth,
    aroundCenter,
    xMode,
    anchor.left,
    anchor.right,
    anchor.centerX,
  );
  const maxH = resolveDirectionalAxisSpan(
    minY,
    bounds.maxHeight,
    aroundCenter,
    yMode,
    anchor.top,
    anchor.bottom,
    anchor.centerY,
  );
  return {
    minX,
    minY,
    maxWidth: Math.max(MIN_PIXEL_DIMENSION, maxW),
    maxHeight: Math.max(MIN_PIXEL_DIMENSION, maxH),
  };
}

function clampPositionInsideBounds(
  x: number,
  y: number,
  width: number,
  height: number,
  bounds?: SelectionBounds,
): { x: number; y: number } {
  if (bounds?.maxWidth === undefined || bounds?.maxHeight === undefined) {
    return { x, y };
  }

  const minX = bounds.minX ?? 0;
  const minY = bounds.minY ?? 0;

  return {
    x: clampBound(x, minX, Math.max(minX, minX + bounds.maxWidth - width)),
    y: clampBound(y, minY, Math.max(minY, minY + bounds.maxHeight - height)),
  };
}

function isSelectionSizeUnchanged(
  inversion: { horizontal: boolean; vertical: boolean },
  proposed: SelectionRect,
  clampedWidth: number,
  clampedHeight: number,
): boolean {
  return (
    !inversion.horizontal &&
    !inversion.vertical &&
    Math.abs(clampedWidth - proposed.width) <= SELECTION_LIMIT_EPSILON &&
    Math.abs(clampedHeight - proposed.height) <= SELECTION_LIMIT_EPSILON
  );
}

function resolvePositionOnlySelectionRect(
  proposed: SelectionRect,
  clampedWidth: number,
  clampedHeight: number,
  clampPositionToBounds: boolean | undefined,
  bounds: SelectionBounds | undefined,
  round: (value: number) => number,
): SelectionRect & { changed: boolean } {
  if (!clampPositionToBounds) {
    return { ...proposed, changed: false };
  }

  const clampedPos = clampPositionInsideBounds(
    proposed.x,
    proposed.y,
    clampedWidth,
    clampedHeight,
    bounds,
  );
  const roundedX = round(clampedPos.x);
  const roundedY = round(clampedPos.y);
  const changed =
    Math.abs(roundedX - proposed.x) > SELECTION_LIMIT_EPSILON ||
    Math.abs(roundedY - proposed.y) > SELECTION_LIMIT_EPSILON;

  return changed
    ? { x: roundedX, y: roundedY, width: clampedWidth, height: clampedHeight, changed: true }
    : { ...proposed, changed: false };
}

export function resolveConstrainedSelectionRect(options: {
  proposed: SelectionRect;
  current: SelectionRect;
  limits: SelectionLimits;
  fixedAspectRatio: NullableNumber;
  precise: boolean;
  resizeAroundCenter: boolean;
  resizeAnchor?: SelectionResizeAnchor | null;
  bounds?: SelectionBounds;
  clampPositionToBounds?: boolean;
}): SelectionRect & { changed: boolean } {
  const {
    proposed,
    current,
    limits,
    fixedAspectRatio,
    precise,
    resizeAroundCenter,
    resizeAnchor,
    bounds,
    clampPositionToBounds,
  } = options;
  const { WEST, EAST, NORTH, SOUTH, VERTICAL_ONLY } = SELECTION_RESIZE_DIRECTION_SETS;
  const xMode = resolveAxisAnchorMode(resizeAnchor, WEST, EAST);
  const yMode = resolveAxisAnchorMode(resizeAnchor, NORTH, SOUTH);
  const effectiveBounds = resolveDirectionalResizeBounds(
    bounds,
    resizeAnchor,
    clampPositionToBounds,
    resizeAroundCenter,
    xMode,
    yMode,
  );
  const inversion = detectResizeInversion(
    proposed,
    limits,
    fixedAspectRatio,
    resizeAnchor,
    resizeAroundCenter,
  );
  const invertedWidth =
    inversion.horizontal ||
    (inversion.vertical && normalizePositiveLimit(fixedAspectRatio) !== undefined);
  const constrainedSize = resolveConstrainedSelectionSize(
    invertedWidth ? MIN_PIXEL_DIMENSION : proposed.width,
    inversion.vertical ? MIN_PIXEL_DIMENSION : proposed.height,
    limits,
    fixedAspectRatio,
    effectiveBounds,
    Boolean(resizeAnchor && VERTICAL_ONLY.has(resizeAnchor.action)),
  );
  const round = (value: number) => (precise ? value : Math.round(value));
  const clampedWidth = Math.max(MIN_PIXEL_DIMENSION, round(constrainedSize.width));
  const clampedHeight = Math.max(MIN_PIXEL_DIMENSION, round(constrainedSize.height));

  if (isSelectionSizeUnchanged(inversion, proposed, clampedWidth, clampedHeight)) {
    return resolvePositionOnlySelectionRect(
      proposed,
      clampedWidth,
      clampedHeight,
      clampPositionToBounds,
      bounds,
      round,
    );
  }

  const anchoredX = resolveAnchoredAxisPosition(
    proposed.x,
    proposed.width,
    current.x,
    current.width,
    clampedWidth,
    resizeAroundCenter,
    xMode,
    resizeAnchor?.left,
    resizeAnchor?.right,
    resizeAnchor?.centerX,
  );
  const anchoredY = resolveAnchoredAxisPosition(
    proposed.y,
    proposed.height,
    current.y,
    current.height,
    clampedHeight,
    resizeAroundCenter,
    yMode,
    resizeAnchor?.top,
    resizeAnchor?.bottom,
    resizeAnchor?.centerY,
  );
  const pos = clampPositionToBounds
    ? clampPositionInsideBounds(anchoredX, anchoredY, clampedWidth, clampedHeight, bounds)
    : { x: anchoredX, y: anchoredY };

  return {
    x: round(pos.x),
    y: round(pos.y),
    width: clampedWidth,
    height: clampedHeight,
    changed: true,
  };
}

export function isSelectionRectDifferent(first: SelectionRect, second: SelectionRect): boolean {
  return (
    Math.abs(first.x - second.x) > SELECTION_LIMIT_EPSILON ||
    Math.abs(first.y - second.y) > SELECTION_LIMIT_EPSILON ||
    Math.abs(first.width - second.width) > SELECTION_LIMIT_EPSILON ||
    Math.abs(first.height - second.height) > SELECTION_LIMIT_EPSILON
  );
}
