import { ACTION_MOVE, ACTION_SELECT } from "cropperjs";
import type { CropperCanvas, CropperImage, CropperSelection } from "cropperjs";
import {
  CROPPER_DEFAULTS,
  CROPPER_ELEMENT_TAGS,
  CROPPER_INSET_AUTO,
} from "../constants/cropperDomConstants";
import {
  CENTER_DIVISOR,
  MIN_PIXEL_DIMENSION,
  SELECTION_LIMIT_EPSILON,
} from "../constants/cropperMathConstants";
import { JS_TYPES } from "../constants/cropperProtocolConstants";
import { isFiniteNumber, isPositiveFiniteNumber } from "./cropperMathHelpers";
import {
  isSelectionRectDifferent,
  resolveConstrainedSelectionRect,
} from "./cropperSelectionLimitMath";
import type {
  SelectionBounds,
  SelectionLimits,
  SelectionRect,
  SelectionResizeAnchor,
} from "../cropperJsInterop.types";

export function hasExplicitInset(value: string | null | undefined): boolean {
  return Boolean(value && value !== CROPPER_INSET_AUTO);
}

export function shouldClampSelectionPosition(
  _canvas: CropperCanvas,
  selection: CropperSelection,
  restrictToImage = false,
): boolean {
  return (
    restrictToImage || hasExplicitInset(selection.minInset) || hasExplicitInset(selection.maxInset)
  );
}

export function shouldPreventImageChangeLeavingSelections(
  canvas: CropperCanvas,
  detail: Partial<SelectionRect> | null | undefined,
): boolean {
  if (
    !detail ||
    !isFiniteNumber(detail.x) ||
    !isFiniteNumber(detail.y) ||
    !isPositiveFiniteNumber(detail.width) ||
    !isPositiveFiniteNumber(detail.height)
  ) {
    return false;
  }

  const imgLeft = detail.x;
  const imgTop = detail.y;
  const imgRight = detail.x + detail.width;
  const imgBottom = detail.y + detail.height;
  const selections = canvas.querySelectorAll<CropperSelection>(CROPPER_ELEMENT_TAGS.SELECTION);

  for (const selection of Array.from(selections)) {
    if (
      selection.hidden ||
      !isPositiveFiniteNumber(selection.width) ||
      !isPositiveFiniteNumber(selection.height)
    ) {
      continue;
    }

    if (
      imgLeft > selection.x + SELECTION_LIMIT_EPSILON ||
      imgTop > selection.y + SELECTION_LIMIT_EPSILON ||
      imgRight < selection.x + selection.width - SELECTION_LIMIT_EPSILON ||
      imgBottom < selection.y + selection.height - SELECTION_LIMIT_EPSILON
    ) {
      return true;
    }
  }

  return false;
}

function intersectImageWithCanvas(
  canvasRect: DOMRect,
  imageRect: DOMRect,
  canvasWidth: number,
  canvasHeight: number,
): SelectionBounds {
  const hasVisibleRects =
    canvasRect.width > 0 && canvasRect.height > 0 && imageRect.width > 0 && imageRect.height > 0;

  if (hasVisibleRects) {
    const left = Math.max(0, imageRect.left - canvasRect.left);
    const top = Math.max(0, imageRect.top - canvasRect.top);
    const right = Math.min(canvasWidth, imageRect.right - canvasRect.left);
    const bottom = Math.min(canvasHeight, imageRect.bottom - canvasRect.top);

    if (right - left > MIN_PIXEL_DIMENSION && bottom - top > MIN_PIXEL_DIMENSION) {
      return { minX: left, minY: top, maxWidth: right - left, maxHeight: bottom - top };
    }
  }

  return { minX: 0, minY: 0, maxWidth: canvasWidth, maxHeight: canvasHeight };
}

export function getSelectionAvailableBounds(
  canvas: CropperCanvas,
  image: CropperImage,
  restrictToImage = false,
): SelectionBounds {
  if (!restrictToImage && canvas.offsetWidth > 0 && canvas.offsetHeight > 0) {
    return { minX: 0, minY: 0, maxWidth: canvas.offsetWidth, maxHeight: canvas.offsetHeight };
  }

  const canvasRect = canvas.getBoundingClientRect();
  const canvasWidth = canvas.offsetWidth > 0 ? canvas.offsetWidth : canvasRect.width;
  const canvasHeight = canvas.offsetHeight > 0 ? canvas.offsetHeight : canvasRect.height;

  if (canvasWidth <= 0 || canvasHeight <= 0) {
    return {};
  }

  return restrictToImage
    ? intersectImageWithCanvas(canvasRect, image.getBoundingClientRect(), canvasWidth, canvasHeight)
    : { minX: 0, minY: 0, maxWidth: canvasWidth, maxHeight: canvasHeight };
}

export function captureSelectionResizeAnchor(
  detail: { action?: unknown; relatedEvent?: { target?: EventTarget | null } | null } | undefined,
  fallbackSelection: CropperSelection | null,
  canvas?: CropperCanvas,
  image?: CropperImage,
  restrictToImage = false,
  cachedBounds?: SelectionBounds,
): SelectionResizeAnchor | null {
  const action = detail?.action;

  if (
    typeof action !== JS_TYPES.STRING ||
    !(action as string).endsWith(CROPPER_DEFAULTS.RESIZE_HANDLE_SUFFIX)
  ) {
    return null;
  }

  const target = detail?.relatedEvent?.target;
  const targetSelection =
    target instanceof Element
      ? (target.closest(CROPPER_ELEMENT_TAGS.SELECTION) as CropperSelection | null)
      : null;
  const anchorSelection = targetSelection ?? fallbackSelection;

  if (!anchorSelection) {
    return null;
  }

  const bounds =
    cachedBounds ??
    (canvas && image ? getSelectionAvailableBounds(canvas, image, restrictToImage) : undefined);

  return {
    selection: anchorSelection,
    action: action as string,
    left: anchorSelection.x,
    top: anchorSelection.y,
    right: anchorSelection.x + anchorSelection.width,
    bottom: anchorSelection.y + anchorSelection.height,
    centerX: anchorSelection.x + anchorSelection.width / CENTER_DIVISOR,
    centerY: anchorSelection.y + anchorSelection.height / CENTER_DIVISOR,
    ...(bounds ? { bounds } : {}),
  };
}

function isValidChangeDetail(
  detail: Partial<SelectionRect> | undefined,
): detail is Partial<SelectionRect> & { width: number; height: number } {
  return Boolean(
    detail &&
    isFiniteNumber(detail.width) &&
    isFiniteNumber(detail.height) &&
    (detail.width !== 0 || detail.height !== 0),
  );
}

function isSizeUnchanged(
  detail: { width: number; height: number },
  selection: CropperSelection,
): boolean {
  return (
    Math.abs(detail.width - selection.width) <= SELECTION_LIMIT_EPSILON &&
    Math.abs(detail.height - selection.height) <= SELECTION_LIMIT_EPSILON
  );
}

export type ActiveSelectionActionContext = {
  anchor: SelectionResizeAnchor | null;
  bounds: SelectionBounds;
};

function isSelectionMutatingAction(action: unknown, actionStartedInSelection: boolean): boolean {
  return (
    action === ACTION_SELECT ||
    (action === ACTION_MOVE && actionStartedInSelection) ||
    (typeof action === JS_TYPES.STRING &&
      (action as string).endsWith(CROPPER_DEFAULTS.RESIZE_HANDLE_SUFFIX))
  );
}

export function captureSelectionActionContext(
  detail: { action?: unknown; relatedEvent?: { target?: EventTarget | null } | null } | undefined,
  parts: { canvas: CropperCanvas; image: CropperImage; selection: CropperSelection } | undefined,
  actionStartedInSelection = false,
  restrictToImage = false,
): ActiveSelectionActionContext | null {
  if (!parts || !isSelectionMutatingAction(detail?.action, actionStartedInSelection)) {
    return null;
  }

  const bounds = getSelectionAvailableBounds(parts.canvas, parts.image, restrictToImage);
  const anchor = captureSelectionResizeAnchor(
    detail,
    parts.selection,
    parts.canvas,
    parts.image,
    restrictToImage,
    bounds,
  );

  return { anchor, bounds };
}

function resolveChangeBounds(
  canvas: CropperCanvas,
  image: CropperImage,
  restrictToImage: boolean,
  anchor: SelectionResizeAnchor | null,
  cachedBounds?: SelectionBounds,
  actionContext?: ActiveSelectionActionContext | null,
): SelectionBounds {
  return (
    anchor?.bounds ??
    cachedBounds ??
    actionContext?.bounds ??
    getSelectionAvailableBounds(canvas, image, restrictToImage)
  );
}

function resolveAnchorForSelection(
  selection: CropperSelection,
  activeResizeAnchor?: SelectionResizeAnchor | null,
  actionContext?: ActiveSelectionActionContext | null,
): SelectionResizeAnchor | null {
  const candidate = activeResizeAnchor ?? actionContext?.anchor ?? null;

  return candidate?.selection === selection ? candidate : null;
}

export function enforceSelectionChangeEventLimits(params: {
  event: CustomEvent;
  canvas: CropperCanvas;
  image: CropperImage;
  selection: CropperSelection;
  limits: SelectionLimits;
  activeResizeAnchor?: SelectionResizeAnchor | null;
  actionContext?: ActiveSelectionActionContext | null;
  applyClampedSelection: (selection: CropperSelection, rect: SelectionRect) => void;
  restrictToImage?: boolean;
  cachedBounds?: SelectionBounds;
}): void {
  const {
    event,
    canvas,
    image,
    selection,
    limits,
    activeResizeAnchor,
    actionContext,
    applyClampedSelection,
    restrictToImage = false,
    cachedBounds,
  } = params;

  if (event.defaultPrevented) {
    return;
  }

  const detail = event.detail as Partial<SelectionRect> | undefined;

  if (!isValidChangeDetail(detail)) {
    return;
  }

  const anchor = resolveAnchorForSelection(selection, activeResizeAnchor, actionContext);
  const clampPositionToBounds = shouldClampSelectionPosition(canvas, selection, restrictToImage);

  if (!anchor && !clampPositionToBounds && isSizeUnchanged(detail, selection)) {
    return;
  }

  const current: SelectionRect = {
    x: selection.x,
    y: selection.y,
    width: selection.width,
    height: selection.height,
  };
  const clamped = resolveConstrainedSelectionRect({
    proposed: {
      x: isFiniteNumber(detail.x) ? detail.x : selection.x,
      y: isFiniteNumber(detail.y) ? detail.y : selection.y,
      width: detail.width,
      height: detail.height,
    },
    current,
    limits,
    fixedAspectRatio: selection.aspectRatio,
    precise: Boolean(selection.precise),
    resizeAroundCenter: Boolean(selection.resizeAroundCenter),
    resizeAnchor: anchor,
    bounds: resolveChangeBounds(
      canvas,
      image,
      restrictToImage,
      anchor,
      cachedBounds,
      actionContext,
    ),
    clampPositionToBounds,
  });

  if (!clamped.changed) {
    return;
  }

  event.preventDefault();
  event.stopImmediatePropagation();

  if (isSelectionRectDifferent(clamped, current)) {
    applyClampedSelection(selection, clamped);
  }
}
