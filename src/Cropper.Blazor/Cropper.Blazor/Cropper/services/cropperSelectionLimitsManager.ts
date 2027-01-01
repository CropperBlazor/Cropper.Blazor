import { OBJECT_FIT_CONTAIN } from "cropperjs";
import type { CropperCanvas, CropperImage, CropperSelection } from "cropperjs";
import { CROPPER_ATTRIBUTES } from "../constants/cropperDomConstants";
import {
  applySelectionAspectRatio,
  getAdjustedSizes,
  isPositiveFiniteNumber,
} from "../helpers/cropperMathHelpers";
import {
  getSelectionAvailableBounds,
  shouldClampSelectionPosition,
} from "../helpers/cropperSelectionLimits";
import {
  mergeSelectionLimits,
  normalizeSelectionLimits,
  reindexSelectionLimitsMap,
  resolveConstrainedSelectionRect,
} from "../helpers/cropperSelectionLimitMath";
import type {
  CropperId,
  CropperInstanceParts,
  LegacyCropperInstanceOptions,
  SelectionBounds,
  SelectionLimits,
  SelectionRect,
} from "../cropperJsInterop.types";

type GetParts = (id: CropperId) => CropperInstanceParts;
type GetSelections = (id: CropperId) => CropperSelection[];

type CropperSelectionInternal = {
  $changingAroundCenter?: boolean;
};

export class CropperSelectionLimitsManager {
  private readonly clampingSelections = new WeakSet<CropperSelection>();
  private readonly elementLimits = new WeakMap<CropperSelection, SelectionLimits>();

  constructor(
    private readonly getParts: GetParts,
    private readonly getSelections: GetSelections,
    private readonly selectionLimits: Map<CropperId, SelectionLimits>,
    private readonly selectionIndexLimits: Map<CropperId, Map<number, SelectionLimits>>,
    private readonly isSelectionRestrictedToImage?: (id: CropperId) => boolean,
  ) {}

  hasSelectionLimits(id: CropperId): boolean {
    if (this.selectionLimits.has(id)) {
      return true;
    }

    const indexMap = this.selectionIndexLimits.get(id);

    return Boolean(indexMap && indexMap.size > 0);
  }

  setSelectionLimits(id: CropperId, limits?: SelectionLimits | null): void {
    const normalized = normalizeSelectionLimits(limits);

    if (normalized) {
      this.selectionLimits.set(id, normalized);
    } else {
      this.selectionLimits.delete(id);
    }

    const selections = this.getSelections(id);

    selections.forEach((selection, index) => {
      this.enforceSelectionLimitsOnElement(id, selection, index);
    });
  }

  setSelectionLimitsByIndex(id: CropperId, index: number, limits?: SelectionLimits | null): void {
    const normalized = normalizeSelectionLimits(limits);
    const indexMap = this.selectionIndexLimits.get(id);
    const selection = this.getSelections(id)[index];

    if (normalized) {
      const targetMap = indexMap ?? new Map<number, SelectionLimits>();

      if (!indexMap) {
        this.selectionIndexLimits.set(id, targetMap);
      }

      targetMap.set(index, normalized);

      if (selection) {
        this.elementLimits.set(selection, normalized);
      }
    } else {
      if (selection) {
        this.elementLimits.delete(selection);
      }

      if (indexMap) {
        indexMap.delete(index);

        if (indexMap.size === 0) {
          this.selectionIndexLimits.delete(id);
        }
      }
    }

    if (selection) {
      this.enforceSelectionLimitsOnElement(id, selection, index);
    }
  }

  getEffectiveSelectionLimits(
    id: CropperId,
    index: number,
    selection?: CropperSelection,
  ): SelectionLimits | undefined {
    const perSelectionLimits =
      (selection ? this.elementLimits.get(selection) : undefined) ??
      this.selectionIndexLimits.get(id)?.get(index);

    return mergeSelectionLimits(this.selectionLimits.get(id), perSelectionLimits);
  }

  enforceSelectionLimitsByIndex(id: CropperId, index: number): void {
    const selection = this.getSelections(id)[index];

    if (selection) {
      this.enforceSelectionLimitsOnElement(id, selection, index);
    }
  }

  enforceAllSelectionsLimits(id: CropperId): void {
    const selections = this.getSelections(id);

    if (selections.length === 0) {
      return;
    }

    const restrictToImage = Boolean(this.isSelectionRestrictedToImage?.(id));
    const { canvas, image } = this.getParts(id);
    const sharedBounds = getSelectionAvailableBounds(canvas, image, restrictToImage);

    selections.forEach((selection, index) => {
      this.enforceSelectionLimitsOnElement(id, selection, index, sharedBounds);
    });
  }

  isSelectionClamping(selection: CropperSelection): boolean {
    return this.clampingSelections.has(selection);
  }

  applyClampedSelection(selection: CropperSelection, rect: SelectionRect): void {
    const internalSelection = selection as unknown as CropperSelectionInternal;
    const previousChangingAroundCenter = internalSelection.$changingAroundCenter;

    this.clampingSelections.add(selection);
    internalSelection.$changingAroundCenter = false;

    try {
      selection.$change(rect.x, rect.y, rect.width, rect.height, Number.NaN, false);
    } finally {
      internalSelection.$changingAroundCenter = previousChangingAroundCenter;
      this.clampingSelections.delete(selection);
    }
  }

  reindexAfterRemoval(
    id: CropperId,
    removedIndex: number,
    removedSelection: CropperSelection,
  ): void {
    this.elementLimits.delete(removedSelection);

    const indexLimitsMap = this.selectionIndexLimits.get(id);

    reindexSelectionLimitsMap(indexLimitsMap, removedIndex);

    if (indexLimitsMap && indexLimitsMap.size === 0) {
      this.selectionIndexLimits.delete(id);
    }
  }

  private enforceSelectionLimitsOnElement(
    id: CropperId,
    selection: CropperSelection,
    index: number,
    cachedBounds?: SelectionBounds,
  ): void {
    if (selection.hidden || selection.width <= 0 || selection.height <= 0) {
      return;
    }

    const restrictToImage = Boolean(this.isSelectionRestrictedToImage?.(id));
    const limits =
      this.getEffectiveSelectionLimits(id, index, selection) ?? (restrictToImage ? {} : undefined);

    if (!limits) {
      return;
    }

    const { canvas, image } = this.getParts(id);
    const bounds = cachedBounds ?? getSelectionAvailableBounds(canvas, image, restrictToImage);
    const currentRect: SelectionRect = {
      x: selection.x,
      y: selection.y,
      width: selection.width,
      height: selection.height,
    };
    const clamped = resolveConstrainedSelectionRect({
      proposed: currentRect,
      current: currentRect,
      limits,
      fixedAspectRatio: selection.aspectRatio,
      precise: Boolean(selection.precise),
      resizeAroundCenter: Boolean(selection.resizeAroundCenter),
      bounds,
      clampPositionToBounds: shouldClampSelectionPosition(canvas, selection, restrictToImage),
    });

    if (clamped.changed) {
      this.applyClampedSelection(selection, clamped);
    }
  }
}

export function fitSelectionRectToAspectAndBounds(
  canvas: CropperCanvas,
  image: CropperImage,
  selection: CropperSelection,
  aspectRatio: number,
  restrictToImage = false,
  cachedBounds?: SelectionBounds,
): SelectionRect {
  let { x, y, width, height } = selection;

  if (!shouldClampSelectionPosition(canvas, selection, restrictToImage)) {
    return { x, y, width, height };
  }

  const { minX, minY, maxWidth, maxHeight } =
    cachedBounds ?? getSelectionAvailableBounds(canvas, image, restrictToImage);

  if (
    minX === undefined ||
    minY === undefined ||
    maxWidth === undefined ||
    maxHeight === undefined
  ) {
    return { x, y, width, height };
  }

  width = Math.min(width, maxWidth);
  height = Math.min(height, maxHeight);

  if (isPositiveFiniteNumber(aspectRatio)) {
    const fitted = getAdjustedSizes(aspectRatio, width, height, OBJECT_FIT_CONTAIN);
    width = fitted.width;
    height = fitted.height;
  }

  x = Math.min(Math.max(x, minX), Math.max(minX, minX + maxWidth - width));
  y = Math.min(Math.max(y, minY), Math.max(minY, minY + maxHeight - height));

  return { x, y, width, height };
}

export function normalizeCreatedSelections(
  parts: CropperInstanceParts,
  selections: CropperSelection[],
  createdSelections: CropperSelection[],
  instanceOptions: LegacyCropperInstanceOptions | undefined,
): void {
  const globalRatio = instanceOptions?.globalAspectRatio ?? 0;
  const globalZoomable = Boolean(instanceOptions?.globalZoomable);
  const globalBorderRadius = instanceOptions?.globalSelectionBorderRadius ?? "";
  const restrictToImage = Boolean(instanceOptions?.restrictSelectionToImage);
  const sharedBounds = getSelectionAvailableBounds(parts.canvas, parts.image, restrictToImage);

  for (const created of createdSelections) {
    if (selections[selections.length - 1] !== created) {
      parts.canvas.appendChild(created);
    }

    created.removeAttribute(CROPPER_ATTRIBUTES.DATA_CROPPER_FACE);
    created.borderRadius = globalBorderRadius;

    if (!globalBorderRadius) {
      created.removeAttribute(CROPPER_ATTRIBUTES.BORDER_RADIUS);
    }

    created.zoomable = globalZoomable;
    const normalizedRatio = applySelectionAspectRatio(created, globalRatio);

    if (created.width > 0 && created.height > 0) {
      const fitted = fitSelectionRectToAspectAndBounds(
        parts.canvas,
        parts.image,
        created,
        normalizedRatio,
        restrictToImage,
        sharedBounds,
      );
      created.$change(fitted.x, fitted.y, fitted.width, fitted.height, normalizedRatio, true);
    }
  }
}
