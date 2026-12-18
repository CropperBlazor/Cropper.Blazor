import { CropperViewer } from "cropperjs";
import type { CropperSelection } from "cropperjs";
import {
  CROPPER_ATTRIBUTES,
  CROPPER_DEFAULTS,
  CROPPER_ELEMENT_TAGS,
  CROPPER_VIEWER_RESIZE,
  INTEROP_ERROR_MESSAGES,
} from "../constants/cropperInteropConstants";
import type {
  CropperId,
  CropperInstanceParts,
  CropperViewerOptions,
  CropperWithSelections,
} from "../cropperJsInterop.types";

type TryGetParts = (id: CropperId) => CropperInstanceParts | undefined;

interface CropperViewerInternal {
  $selection?: CropperSelection;
  $sourceImage?: unknown;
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
      this.viewers.delete(element);
      return;
    }

    const selectionId = this.getSelectionId(id, selection, selectionIndex, selections.length);
    selection.setAttribute(CROPPER_ATTRIBUTES.ID, selectionId);
    const selectionSelector = `#${selectionId}`;
    this.mountOrUpdateViewer(element, selection, selectionSelector, resolvedOptions);
  }

  syncStandaloneViewer(viewerElement: HTMLElement | null): boolean {
    if (!viewerElement) {
      return false;
    }

    const selectionSelector = viewerElement.getAttribute(CROPPER_ATTRIBUTES.SELECTION)?.trim();
    let targetSelection: CropperSelection | null;

    if (selectionSelector) {
      try {
        targetSelection = document.querySelector<CropperSelection>(selectionSelector);
      } catch {
        return false;
      }
    } else {
      targetSelection = viewerElement.closest<CropperSelection>(CROPPER_ELEMENT_TAGS.SELECTION);
    }

    if (!targetSelection) {
      viewerElement.replaceChildren();
      this.viewers.delete(viewerElement);
      return false;
    }

    const viewerInternal = viewerElement as unknown as CropperViewerInternal;

    if (viewerInternal.$selection !== targetSelection || !viewerInternal.$sourceImage) {
      const parent = viewerElement.parentNode;

      if (parent) {
        CropperViewerInteropCommands.clearStaleResizeInlineStyles(viewerElement);
        const nextSibling = viewerElement.nextSibling;
        parent.removeChild(viewerElement);
        parent.insertBefore(viewerElement, nextSibling);
        return true;
      }

      return false;
    }

    CropperViewerInteropCommands.clearStaleResizeInlineStyles(viewerElement);
    viewerInternal.$render(targetSelection);
    return true;
  }

  private static clearStaleResizeInlineStyles(viewerElement: HTMLElement): void {
    const resize = (
      viewerElement.getAttribute(CROPPER_ATTRIBUTES.RESIZE) || CROPPER_VIEWER_RESIZE.VERTICAL
    ).toLowerCase();

    if (resize === CROPPER_VIEWER_RESIZE.VERTICAL || resize === CROPPER_VIEWER_RESIZE.NONE) {
      viewerElement.style.removeProperty(CROPPER_ATTRIBUTES.WIDTH);
    }

    if (resize === CROPPER_VIEWER_RESIZE.HORIZONTAL || resize === CROPPER_VIEWER_RESIZE.NONE) {
      const previousHeight = viewerElement.style.height;
      viewerElement.style.removeProperty(CROPPER_ATTRIBUTES.HEIGHT);

      if (viewerElement.clientHeight <= 0 && previousHeight) {
        viewerElement.style.height = previousHeight;
      }
    }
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

    CropperViewerInteropCommands.clearStaleResizeInlineStyles(viewer);
    viewerInternal.$render(selection);
  }

  private applyViewerOptions(
    viewer: CropperViewer,
    options: CropperViewerOptions | null | undefined,
  ): void {
    if (!options) {
      return;
    }

    CropperViewerInteropCommands.syncStringAttribute(
      viewer,
      CROPPER_ATTRIBUTES.RESIZE,
      options.resize,
    );
    CropperViewerInteropCommands.syncBooleanStringAttribute(
      viewer,
      CROPPER_ATTRIBUTES.SLOTTABLE,
      options.slottable,
    );
    CropperViewerInteropCommands.syncStringAttribute(
      viewer,
      CROPPER_ATTRIBUTES.THEME_COLOR,
      options.themeColor,
    );
    CropperViewerInteropCommands.syncStringAttribute(
      viewer,
      CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE,
      options.shadowRootMode,
    );
    CropperViewerInteropCommands.syncPresenceAttribute(
      viewer,
      CROPPER_ATTRIBUTES.HIDDEN,
      options.hidden,
    );
  }

  private static syncStringAttribute(
    viewer: CropperViewer,
    name: string,
    value: string | null | undefined,
  ): void {
    if (value) {
      viewer.setAttribute(name, value);
    } else {
      viewer.removeAttribute(name);
    }
  }

  private static syncBooleanStringAttribute(
    viewer: CropperViewer,
    name: string,
    value: boolean | null | undefined,
  ): void {
    if (value !== undefined && value !== null) {
      viewer.setAttribute(name, String(value));
    } else {
      viewer.removeAttribute(name);
    }
  }

  private static syncPresenceAttribute(
    viewer: CropperViewer,
    name: string,
    value: boolean | null | undefined,
  ): void {
    if (value === true) {
      viewer.setAttribute(name, "");
    } else {
      viewer.removeAttribute(name);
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
