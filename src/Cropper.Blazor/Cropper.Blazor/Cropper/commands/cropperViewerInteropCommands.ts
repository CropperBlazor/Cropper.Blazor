import { CropperSelection, CropperViewer } from "cropperjs";
import {
  CROPPER_ATTRIBUTES,
  CROPPER_DEFAULTS,
  INTEROP_ERROR_MESSAGES,
} from "../constants/cropperInteropConstants";
import {
  CropperId,
  CropperInstanceParts,
  CropperViewerOptions,
  CropperWithSelections,
} from "../cropperJsInterop.types";

type TryGetParts = (id: CropperId) => CropperInstanceParts | undefined;

interface CropperViewerInternal {
  $selection?: CropperSelection;
  $render: (selection: CropperSelection) => void;
}

export function getCropperSelections(
  instance: CropperInstanceParts["instance"],
): CropperSelection[] {
  return Array.from((instance as CropperWithSelections).getCropperSelections?.() ?? []);
}

export class CropperViewerInteropCommands {
  constructor(
    private readonly tryGetParts: TryGetParts,
    private readonly viewers: WeakMap<HTMLElement, CropperViewer>,
  ) {}

  initializeViewer(
    id: CropperId,
    viewerElement: HTMLElement | null,
    selectionIndexOrViewerElementId?: number | string | null,
    viewerElementIdOrOptions?: string | CropperViewerOptions | null,
    viewerOptions?: CropperViewerOptions | null,
  ) {
    const { selectionIndex, resolvedOptions, element } = this.resolveViewerInputs(
      viewerElement,
      selectionIndexOrViewerElementId,
      viewerElementIdOrOptions,
      viewerOptions,
    );

    const parts = this.tryGetParts(id);

    if (!parts) {
      return;
    }

    const selections = selectionIndex === undefined ? [] : getCropperSelections(parts.instance);
    const selection = selectionIndex === undefined ? parts.selection : selections[selectionIndex];

    if (!selection) {
      element.replaceChildren();
      return;
    }

    const selectionId = this.getSelectionId(id, selection, selectionIndex, selections.length);
    selection.setAttribute(CROPPER_ATTRIBUTES.ID, selectionId);
    const selectionSelector = `#${selectionId}`;
    this.mountOrUpdateViewer(element, selection, selectionSelector, resolvedOptions);
  }

  private resolveViewerInputs(
    viewerElement: HTMLElement | null,
    selectionIndexOrViewerElementId?: number | string | null,
    viewerElementIdOrOptions?: string | CropperViewerOptions | null,
    viewerOptions?: CropperViewerOptions | null,
  ): {
    selectionIndex: number | undefined;
    resolvedOptions: CropperViewerOptions | null | undefined;
    element: HTMLElement;
  } {
    const selectionIndex =
      typeof selectionIndexOrViewerElementId === "number"
        ? selectionIndexOrViewerElementId
        : undefined;
    const resolvedViewerElementId =
      typeof selectionIndexOrViewerElementId === "string"
        ? selectionIndexOrViewerElementId
        : typeof viewerElementIdOrOptions === "string"
          ? viewerElementIdOrOptions
          : undefined;
    const resolvedOptions: CropperViewerOptions | null | undefined =
      viewerElementIdOrOptions && typeof viewerElementIdOrOptions === "object"
        ? viewerElementIdOrOptions
        : viewerOptions;
    const element =
      viewerElement ??
      (resolvedViewerElementId ? document.getElementById(resolvedViewerElementId) : null);

    if (!element) {
      throw new Error(INTEROP_ERROR_MESSAGES.VIEWER_ELEMENT_NOT_FOUND);
    }

    return { selectionIndex, resolvedOptions, element };
  }

  private mountOrUpdateViewer(
    element: HTMLElement,
    selection: CropperSelection,
    selectionSelector: string,
    resolvedOptions: CropperViewerOptions | null | undefined,
  ): void {
    let viewer = this.viewers.get(element);
    const shadowRootModeChanged =
      Boolean(resolvedOptions?.shadowRootMode) &&
      viewer?.getAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE) !== resolvedOptions?.shadowRootMode;

    if (
      !viewer ||
      viewer.parentElement !== element ||
      viewer.getAttribute(CROPPER_ATTRIBUTES.SELECTION) !== selectionSelector ||
      shadowRootModeChanged
    ) {
      viewer = new CropperViewer();
      viewer.setAttribute(CROPPER_ATTRIBUTES.SELECTION, selectionSelector);
      this.applyViewerOptions(viewer, resolvedOptions);
      element.replaceChildren(viewer);
      this.viewers.set(element, viewer);
      return;
    }

    viewer.setAttribute(CROPPER_ATTRIBUTES.SELECTION, selectionSelector);
    this.applyViewerOptions(viewer, resolvedOptions);
    const viewerInternal = viewer as unknown as CropperViewerInternal;

    if (viewerInternal.$selection !== selection) {
      viewerInternal.$selection = selection;
    }

    viewerInternal.$render(selection);
  }

  private applyViewerOptions(
    viewer: CropperViewer,
    options: CropperViewerOptions | null | undefined,
  ): void {
    if (!options) {
      return;
    }

    if (options.resize) {
      viewer.setAttribute(CROPPER_ATTRIBUTES.RESIZE, options.resize);
    }

    if (options.slottable !== undefined && options.slottable !== null) {
      viewer.setAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, String(options.slottable));
    }

    if (options.themeColor) {
      viewer.setAttribute(CROPPER_ATTRIBUTES.THEME_COLOR, options.themeColor);
    }

    if (options.shadowRootMode) {
      viewer.setAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, options.shadowRootMode);
    }

    if (options.hidden !== undefined && options.hidden !== null) {
      if (options.hidden) {
        viewer.setAttribute(CROPPER_ATTRIBUTES.HIDDEN, "");
      } else {
        viewer.removeAttribute(CROPPER_ATTRIBUTES.HIDDEN);
      }
    }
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
