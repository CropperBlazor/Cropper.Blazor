import type { CropperSelection } from "cropperjs";
import { ACTION_SELECT } from "cropperjs";
import {
  CROPPER_ATTRIBUTES,
  CROPPER_DEFAULTS,
  CROPPER_DOM_EVENTS,
  CROPPER_SELECTORS,
} from "../constants/cropperInteropConstants";
import type { CropperCanvasDimensionSource } from "../helpers/cropperEventHelpers";
import type {
  CropperId,
  CropperInstanceParts,
  CropperSelectionData,
  CropperSelectionShape,
  LegacyCroppedCanvasOptions,
  LegacySelectionData,
  NullableNumber,
} from "../cropperJsInterop.types";

type GetParts = (id: CropperId) => CropperInstanceParts;
type GetLimitedSelection = (
  id: CropperId,
  selection: LegacySelectionData,
) => { x: number; y: number; width: number; height: number };
type EnsureVisibleSelection = (selection: CropperSelection) => void;
type GetSelections = (id: CropperId) => CropperSelection[];
type GetSelectionCanvasOptions = (
  options?: LegacyCroppedCanvasOptions,
  source?: CropperCanvasDimensionSource,
) => {
  width?: number;
  height?: number;
  beforeDraw: (context: CanvasRenderingContext2D, canvas: HTMLCanvasElement) => void;
};

export class CropperSelectionInteropCommands {
  constructor(
    private readonly getParts: GetParts,
    private readonly getSelections: GetSelections,
    private readonly getLimitedSelection: GetLimitedSelection,
    private readonly ensureVisibleSelection: EnsureVisibleSelection,
    private readonly getSelectionCanvasOptions: GetSelectionCanvasOptions,
  ) {}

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

    return y === undefined || y === null ? selection.$move(x) : selection.$move(x, y);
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

  changeSelection(
    id: CropperId,
    x: number,
    y: number,
    width?: NullableNumber,
    height?: NullableNumber,
    aspectRatio?: NullableNumber,
  ) {
    const { selection } = this.getParts(id);
    const resolvedWidth = width ?? undefined;
    const resolvedHeight = height ?? undefined;
    const nextSelection = this.getLimitedSelection(id, {
      x,
      y,
      width: resolvedWidth ?? selection.width,
      height: resolvedHeight ?? selection.height,
    });

    if (nextSelection.width > 0 && nextSelection.height > 0) {
      this.ensureVisibleSelection(selection);
    }

    return selection.$change(
      nextSelection.x,
      nextSelection.y,
      resolvedWidth !== undefined ? nextSelection.width : undefined,
      resolvedHeight !== undefined ? nextSelection.height : undefined,
      aspectRatio ?? selection.aspectRatio,
      true,
    );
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
    const resolvedWidth = width ?? undefined;
    const resolvedHeight = height ?? undefined;
    const nextSelection = this.getLimitedSelection(id, {
      x,
      y,
      width: resolvedWidth ?? selection.width,
      height: resolvedHeight ?? selection.height,
    });

    if (nextSelection.width > 0 && nextSelection.height > 0) {
      this.ensureVisibleSelection(selection);
    }

    const result = selection.$change(
      nextSelection.x,
      nextSelection.y,
      resolvedWidth !== undefined ? nextSelection.width : undefined,
      resolvedHeight !== undefined ? nextSelection.height : undefined,
      aspectRatio ?? selection.aspectRatio,
      true,
    );

    this.getSelections(id).forEach((currentSelection) => {
      if (currentSelection.width > 0 && currentSelection.height > 0) {
        this.ensureVisibleSelection(currentSelection);
      }
    });

    return result;
  }

  createSelection(id: CropperId, x: number, y: number, width: number, height: number) {
    const { canvas } = this.getParts(id);
    const bounds = canvas.getBoundingClientRect();
    const selections = this.getSelections(id);

    selections.forEach((selection) => this.ensureVisibleSelection(selection));

    canvas.dispatchEvent(
      new CustomEvent(CROPPER_DOM_EVENTS.ACTION, {
        bubbles: true,
        cancelable: true,
        detail: {
          action: ACTION_SELECT,
          startX: bounds.left + x,
          startY: bounds.top + y,
          endX: bounds.left + x + width,
          endY: bounds.top + y + height,
        },
      }),
    );

    this.getSelections(id).forEach((selection) => this.ensureVisibleSelection(selection));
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
      shade?.$change?.(0, 0, 0, 0);
      selection.dispatchEvent(
        new CustomEvent(CROPPER_DOM_EVENTS.CHANGE, {
          bubbles: true,
          cancelable: true,
          detail: { x: 0, y: 0, width: 0, height: 0 },
        }),
      );
      return;
    }

    selection.remove();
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
      nextActive.dispatchEvent(
        new CustomEvent(CROPPER_DOM_EVENTS.CHANGE, {
          bubbles: true,
          cancelable: true,
          detail: {
            x: nextActive.x,
            y: nextActive.y,
            width: nextActive.width,
            height: nextActive.height,
          },
        }),
      );
    }
  }

  setSelectionShapeByIndex(id: CropperId, index: number, shape: CropperSelectionShape) {
    const selection = this.getSelections(id)[index];

    if (!selection) {
      return;
    }

    this.applySelectionShape(selection, shape);
    this.getSelections(id).forEach((currentSelection) =>
      this.ensureVisibleSelection(currentSelection),
    );
  }

  getSelectionCount(id: CropperId) {
    return this.getSelections(id).length;
  }

  getSelectionsData(id: CropperId): CropperSelectionData[] {
    return this.getSelections(id).map((selection, index) => ({
      index,
      active: selection.active,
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
    options: LegacyCroppedCanvasOptions,
  ): Promise<HTMLCanvasElement> {
    const { image, selection } = this.getParts(id);

    this.ensureVisibleSelection(selection);

    return selection.$toCanvas(this.getSelectionCanvasOptions(options, { image, selection }));
  }

  async selectionToCanvasByIndex(
    id: CropperId,
    index: number,
    options: LegacyCroppedCanvasOptions,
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
    const { selection } = this.getParts(id);

    this.ensureVisibleSelection(selection);
    this.applySelectionShape(selection, shape);
    this.getSelections(id).forEach((currentSelection) =>
      this.ensureVisibleSelection(currentSelection),
    );
  }

  applySelectionShape(selection: CropperSelection, shape: CropperSelectionShape) {
    if (!shape || shape === CROPPER_DEFAULTS.DEFAULT_SELECTION_SHAPE) {
      selection.removeAttribute(CROPPER_ATTRIBUTES.DATA_CROPPER_FACE);
      return;
    }

    selection.setAttribute(CROPPER_ATTRIBUTES.DATA_CROPPER_FACE, shape);
  }
}
