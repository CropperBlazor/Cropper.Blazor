import type { CropperSelection } from "cropperjs";
import { ACTION_SELECT } from "cropperjs";
import {
  CROPPER_ATTRIBUTES,
  CROPPER_DEFAULTS,
  CROPPER_SELECTORS,
} from "../constants/cropperDomConstants";
import { CROPPER_DOM_EVENTS } from "../constants/cropperEventConstants";
import type { CropperCanvasDimensionSource } from "../helpers/cropperCanvasExportHelpers";
import { getSyntheticSelectionChangeEvent } from "../helpers/cropperEventHelpers";
import {
  applySelectionAspectRatio,
  getElementOffset,
  invokeWithOptionalSecondArg,
} from "../helpers/cropperMathHelpers";
import {
  CropperSelectionLimitsManager,
  fitSelectionRectToAspectAndBounds,
} from "../services/cropperSelectionLimitsManager";
import type {
  CropperId,
  CropperInstanceParts,
  CropperSelectionData,
  CropperSelectionShape,
  CroppedCanvasExportOptions,
  LegacySelectionData,
  NullableNumber,
  SelectionLimits,
  SelectionRect,
} from "../cropperJsInterop.types";

type GetParts = (id: CropperId) => CropperInstanceParts;
type GetLimitedSelection = (
  id: CropperId,
  selection: LegacySelectionData,
) => { x: number; y: number; width: number; height: number };
type EnsureVisibleSelection = (selection: CropperSelection) => void;
type GetSelections = (id: CropperId) => CropperSelection[];
type GetSelectionCanvasOptions = (
  options?: CroppedCanvasExportOptions,
  source?: CropperCanvasDimensionSource,
) => {
  width?: number;
  height?: number;
  beforeDraw: (context: CanvasRenderingContext2D, canvas: HTMLCanvasElement) => void;
};

export class CropperSelectionInteropCommands {
  private readonly limitsManager: CropperSelectionLimitsManager;

  constructor(
    private readonly getParts: GetParts,
    private readonly getSelections: GetSelections,
    private readonly getLimitedSelection: GetLimitedSelection,
    private readonly ensureVisibleSelection: EnsureVisibleSelection,
    private readonly getSelectionCanvasOptions: GetSelectionCanvasOptions,
    selectionLimits: Map<CropperId, SelectionLimits> = new Map(),
    selectionIndexLimits: Map<CropperId, Map<number, SelectionLimits>> = new Map(),
    private readonly isSelectionRestrictedToImage: (id: CropperId) => boolean = () => false,
  ) {
    this.limitsManager = new CropperSelectionLimitsManager(
      getParts,
      getSelections,
      selectionLimits,
      selectionIndexLimits,
      isSelectionRestrictedToImage,
    );
  }

  resetSelection(id: CropperId) {
    const { selection } = this.getParts(id);

    return selection.$reset();
  }

  centerSelection(id: CropperId) {
    const { selection } = this.getParts(id);

    return selection.$center();
  }

  clearSelection(id: CropperId) {
    const { selection } = this.getParts(id);

    selection.$clear();
  }

  renderSelection(id: CropperId) {
    const { selection } = this.getParts(id);

    return selection.$render();
  }

  moveSelection(id: CropperId, x: number, y?: NullableNumber) {
    const { selection } = this.getParts(id);

    this.ensureVisibleSelection(selection);

    return invokeWithOptionalSecondArg(selection.$move.bind(selection), x, y);
  }

  moveSelectionTo(id: CropperId, x: number, y?: NullableNumber) {
    const { selection } = this.getParts(id);

    this.ensureVisibleSelection(selection);

    return selection.$moveTo(x, y ?? undefined);
  }

  resizeSelection(
    id: CropperId,
    action: string,
    offsetX?: NullableNumber,
    offsetY?: NullableNumber,
    aspectRatio?: NullableNumber,
  ) {
    const { selection } = this.getParts(id);

    this.ensureVisibleSelection(selection);

    return selection.$resize(
      action,
      offsetX ?? undefined,
      offsetY ?? undefined,
      aspectRatio ?? undefined,
    );
  }

  zoomSelection(id: CropperId, scale: number, x?: NullableNumber, y?: NullableNumber) {
    const { selection } = this.getParts(id);

    this.ensureVisibleSelection(selection);

    return selection.$zoom(scale, x ?? undefined, y ?? undefined);
  }

  zoomSelectionByIndex(
    id: CropperId,
    index: number,
    scale: number,
    x?: NullableNumber,
    y?: NullableNumber,
  ) {
    const selection = this.getSelections(id)[index];

    if (!selection) {
      return undefined;
    }

    this.ensureVisibleSelection(selection);

    return selection.$zoom(scale, x ?? undefined, y ?? undefined);
  }

  setSelectionAspectRatioByIndex(id: CropperId, index: number, aspectRatio: number) {
    const selection = this.getSelections(id)[index];

    if (!selection) {
      return;
    }

    const normalizedRatio = applySelectionAspectRatio(selection, aspectRatio);

    if (!selection.hidden && selection.width > 0 && selection.height > 0) {
      const { canvas, image } = this.getParts(id);
      const fitted = fitSelectionRectToAspectAndBounds(
        canvas,
        image,
        selection,
        normalizedRatio,
        this.isSelectionRestrictedToImage(id),
      );

      selection.$change(fitted.x, fitted.y, fitted.width, fitted.height, normalizedRatio, true);
      this.limitsManager.enforceSelectionLimitsByIndex(id, index);
    }
  }

  setSelectionZoomableByIndex(id: CropperId, index: number, zoomable: boolean) {
    const selection = this.getSelections(id)[index];

    if (!selection) {
      return;
    }

    selection.zoomable = zoomable;
  }

  hasSelectionLimits(id: CropperId): boolean {
    return this.limitsManager.hasSelectionLimits(id);
  }

  setSelectionLimits(id: CropperId, limits?: SelectionLimits | null) {
    this.limitsManager.setSelectionLimits(id, limits);
  }

  setSelectionLimitsByIndex(id: CropperId, index: number, limits?: SelectionLimits | null) {
    this.limitsManager.setSelectionLimitsByIndex(id, index, limits);
  }

  getEffectiveSelectionLimits(
    id: CropperId,
    index: number,
    selection?: CropperSelection,
  ): SelectionLimits | undefined {
    return this.limitsManager.getEffectiveSelectionLimits(id, index, selection);
  }

  enforceSelectionLimitsByIndex(id: CropperId, index: number): void {
    this.limitsManager.enforceSelectionLimitsByIndex(id, index);
  }

  enforceAllSelectionsLimits(id: CropperId): void {
    this.limitsManager.enforceAllSelectionsLimits(id);
  }

  isSelectionClamping(selection: CropperSelection): boolean {
    return this.limitsManager.isSelectionClamping(selection);
  }

  applyClampedSelection(selection: CropperSelection, rect: SelectionRect): void {
    this.limitsManager.applyClampedSelection(selection, rect);
  }

  changeSelection(
    id: CropperId,
    x: number,
    y: number,
    width?: NullableNumber,
    height?: NullableNumber,
    aspectRatio?: NullableNumber,
  ) {
    const { selection } = this.getParts(id);

    return this.applySelectionChange(id, selection, x, y, width, height, aspectRatio);
  }

  changeSelectionByIndex(
    id: CropperId,
    index: number,
    x: number,
    y: number,
    width?: NullableNumber,
    height?: NullableNumber,
    aspectRatio?: NullableNumber,
  ) {
    const selections = this.getSelections(id);
    const selection = selections[index];

    if (!selection) {
      return undefined;
    }

    selections.forEach((currentSelection) => {
      if (currentSelection.width > 0 && currentSelection.height > 0) {
        this.ensureVisibleSelection(currentSelection);
      }
    });

    const result = this.applySelectionChange(id, selection, x, y, width, height, aspectRatio);

    selections.forEach((currentSelection) => {
      if (currentSelection.width > 0 && currentSelection.height > 0) {
        this.ensureVisibleSelection(currentSelection);
      }
    });

    return result;
  }

  private applySelectionChange(
    id: CropperId,
    selection: CropperSelection,
    x: number,
    y: number,
    width?: NullableNumber,
    height?: NullableNumber,
    aspectRatio?: NullableNumber,
  ) {
    const resolvedWidth = width ?? undefined;
    const resolvedHeight = height ?? undefined;
    const nextSelection = this.getLimitedSelection(id, {
      x,
      y,
      width: resolvedWidth ?? selection.width,
      height: resolvedHeight ?? selection.height,
    });
    const resolvedAspectRatio =
      aspectRatio !== undefined && aspectRatio !== null
        ? applySelectionAspectRatio(selection, aspectRatio)
        : selection.aspectRatio;

    if (nextSelection.width > 0 && nextSelection.height > 0) {
      this.ensureVisibleSelection(selection);
    }

    const result = selection.$change(
      nextSelection.x,
      nextSelection.y,
      resolvedWidth !== undefined ? nextSelection.width : undefined,
      resolvedHeight !== undefined ? nextSelection.height : undefined,
      resolvedAspectRatio,
      true,
    );

    this.limitsManager.enforceSelectionLimitsByIndex(id, this.getSelections(id).indexOf(selection));

    return result;
  }

  createSelection(id: CropperId, x: number, y: number, width: number, height: number) {
    const { canvas } = this.getParts(id);
    const offset = getElementOffset(canvas);
    const selections = this.getSelections(id);

    this.ensureVisibleSelections(selections);

    canvas.dispatchEvent(
      new CustomEvent(CROPPER_DOM_EVENTS.ACTION, {
        bubbles: true,
        cancelable: true,
        detail: {
          action: ACTION_SELECT,
          startX: offset.left + x,
          startY: offset.top + y,
          endX: offset.left + x + width,
          endY: offset.top + y + height,
        },
      }),
    );

    this.ensureVisibleSelections(this.getSelections(id));
  }

  private ensureVisibleSelections(selections: CropperSelection[]) {
    selections.forEach((selection) => {
      if (!selection.hidden) {
        this.ensureVisibleSelection(selection);
      }
    });
  }

  removeSelectionByIndex(id: CropperId, index: number) {
    const selections = this.getSelections(id);
    const selection = selections[index];

    if (!selection) {
      return;
    }

    const { canvas } = this.getParts(id);
    const shade = canvas.querySelector(CROPPER_SELECTORS.SHADE) as
      | (Element & { $change?: (x: number, y: number, width: number, height: number) => void })
      | null;
    const wasActive = Boolean(selection.active);

    if (selections.length === 1) {
      selection.$clear();
      this.limitsManager.reindexAfterRemoval(id, index, selection);
      shade?.$change?.(0, 0, 0, 0);
      selection.dispatchEvent(getSyntheticSelectionChangeEvent(selection));
      return;
    }

    selection.remove();
    this.limitsManager.reindexAfterRemoval(id, index, selection);

    const remainingSelections = this.getSelections(id);

    remainingSelections.forEach((currentSelection) =>
      this.ensureVisibleSelection(currentSelection),
    );

    if (
      remainingSelections.length > 0 &&
      (wasActive || !remainingSelections.some((s) => s.active))
    ) {
      const nextActive = remainingSelections[Math.min(index, remainingSelections.length - 1)];

      remainingSelections.forEach((currentSelection) => {
        currentSelection.active = currentSelection === nextActive;
      });
      shade?.$change?.(nextActive.x, nextActive.y, nextActive.width, nextActive.height);
      nextActive.dispatchEvent(getSyntheticSelectionChangeEvent(nextActive));
    }
  }

  setSelectionShapeByIndex(id: CropperId, index: number, shape: CropperSelectionShape) {
    const selections = this.getSelections(id);
    const selection = selections[index];

    if (!selection) {
      return;
    }

    this.applySelectionShape(selection, shape);
    selections.forEach((currentSelection) => this.ensureVisibleSelection(currentSelection));
  }

  getSelectionCount(id: CropperId) {
    return this.getSelections(id).length;
  }

  getSelectionsData(id: CropperId): CropperSelectionData[] {
    return this.getSelections(id).map((selection, index) => ({
      index,
      active: selection.active,
      zoomable: Boolean(selection.zoomable),
      x: selection.x,
      y: selection.y,
      width: selection.width,
      height: selection.height,
      aspectRatio: selection.aspectRatio,
      shape: selection.getAttribute(CROPPER_ATTRIBUTES.DATA_CROPPER_FACE),
    }));
  }

  selectionToCanvas(
    id: CropperId,
    options: CroppedCanvasExportOptions,
  ): Promise<HTMLCanvasElement> {
    const { image, selection } = this.getParts(id);

    this.ensureVisibleSelection(selection);

    return selection.$toCanvas(this.getSelectionCanvasOptions(options, { image, selection }));
  }

  async selectionToCanvasByIndex(
    id: CropperId,
    index: number,
    options: CroppedCanvasExportOptions,
  ) {
    const selection = this.getSelections(id)[index];

    if (!selection) {
      return null;
    }

    const { image } = this.getParts(id);

    this.ensureVisibleSelection(selection);

    const canvas = await selection.$toCanvas(
      this.getSelectionCanvasOptions(options, { image, selection }),
    );
    canvas.dataset.selectionIndex = index.toString();
    canvas.dataset.selectionBounds = `${Math.round(selection.x)},${Math.round(selection.y)},${Math.round(selection.width)},${Math.round(selection.height)}`;

    return canvas;
  }

  setSelectionShape(id: CropperId, shape: CropperSelectionShape) {
    const selections = this.getSelections(id);
    const activeSelection = selections.find((current) => current.active) ?? selections[0];

    if (!activeSelection) {
      return;
    }

    this.applySelectionShape(activeSelection, shape);
    selections.forEach((currentSelection) => this.ensureVisibleSelection(currentSelection));
  }

  applySelectionShape(selection: CropperSelection, shape: CropperSelectionShape) {
    if (!shape || shape === CROPPER_DEFAULTS.DEFAULT_SELECTION_SHAPE) {
      selection.removeAttribute(CROPPER_ATTRIBUTES.DATA_CROPPER_FACE);
      return;
    }

    selection.setAttribute(CROPPER_ATTRIBUTES.DATA_CROPPER_FACE, shape);
  }
}
