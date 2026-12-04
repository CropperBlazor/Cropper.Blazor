import { CropperSelection, CropperViewer } from "cropperjs";
import {
  CROPPER_ATTRIBUTES,
  CROPPER_DEFAULTS,
  INTEROP_ERROR_MESSAGES,
} from "../constants/cropperInteropConstants";
import { CropperId, CropperInstanceParts, CropperWithSelections } from "../cropperJsInterop.types";

type TryGetParts = (id: CropperId) => CropperInstanceParts | undefined;

interface CropperViewerInternal {
  $selection?: CropperSelection;
  $render: (selection: CropperSelection) => void;
}

export class CropperViewerInteropCommands {
  constructor(
    private readonly tryGetParts: TryGetParts,
    private readonly viewers: WeakMap<HTMLElement, CropperViewer>,
  ) {}

  initializeViewer(
    id: CropperId,
    viewerElement: HTMLElement | null,
    selectionIndexOrViewerElementId?: number | string,
    viewerElementId?: string,
  ) {
    const selectionIndex =
      typeof selectionIndexOrViewerElementId === "number"
        ? selectionIndexOrViewerElementId
        : undefined;
    const resolvedViewerElementId =
      typeof selectionIndexOrViewerElementId === "string"
        ? selectionIndexOrViewerElementId
        : viewerElementId;
    const element =
      viewerElement ??
      (resolvedViewerElementId ? document.getElementById(resolvedViewerElementId) : null);

    if (!element) {
      throw new Error(INTEROP_ERROR_MESSAGES.VIEWER_ELEMENT_NOT_FOUND);
    }

    const parts = this.tryGetParts(id);

    if (!parts) {
      return;
    }

    const selections = selectionIndex === undefined ? [] : this.getSelections(parts.instance);
    const selection = selectionIndex === undefined ? parts.selection : selections[selectionIndex];

    if (!selection) {
      element.replaceChildren();
      return;
    }

    const selectionId = this.getSelectionId(id, selection, selectionIndex, selections.length);
    selection.setAttribute(CROPPER_ATTRIBUTES.ID, selectionId);
    const selectionSelector = `#${selectionId}`;

    let viewer = this.viewers.get(element);

    if (
      !viewer ||
      viewer.parentElement !== element ||
      viewer.getAttribute(CROPPER_ATTRIBUTES.SELECTION) !== selectionSelector
    ) {
      viewer = new CropperViewer();
      viewer.setAttribute(CROPPER_ATTRIBUTES.SELECTION, selectionSelector);
      element.replaceChildren(viewer);

      this.viewers.set(element, viewer);
    } else {
      viewer.setAttribute(CROPPER_ATTRIBUTES.SELECTION, selectionSelector);
      const viewerInternal = viewer as unknown as CropperViewerInternal;

      if (viewerInternal.$selection !== selection) {
        viewerInternal.$selection = selection;
      }

      viewerInternal.$render(selection);
    }
  }

  private getSelections(instance: CropperInstanceParts["instance"]): CropperSelection[] {
    return Array.from((instance as CropperWithSelections).getCropperSelections?.() ?? []);
  }

  private getSelectionId(
    id: CropperId,
    selection: CropperSelection,
    selectionIndex?: number,
    selectionCount?: number,
  ): string {
    if (selectionIndex === undefined) {
      return selection.id || `${CROPPER_DEFAULTS.SELECTION_ID_PREFIX}${id}`;
    }

    if (selectionIndex === 0 && selectionCount === 1) {
      return `${CROPPER_DEFAULTS.SELECTION_ID_PREFIX}${id}`;
    }

    return selection.active && selection.id
      ? selection.id
      : `${CROPPER_DEFAULTS.SELECTION_ID_PREFIX}${id}-${selectionIndex}`;
  }
}
