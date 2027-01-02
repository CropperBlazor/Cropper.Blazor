import { CropperViewer } from "cropperjs";
import type { CropperSelection } from "cropperjs";
import {
  CROPPER_ATTRIBUTES,
  CROPPER_DEFAULTS,
  CROPPER_ELEMENT_TAGS,
  CROPPER_VIEWER_RESIZE,
  CSS_ID_PREFIX,
} from "../constants/cropperDomConstants";
import { RESIZE_EPSILON_PX } from "../constants/cropperMathConstants";
import { INTEROP_ERROR_MESSAGES, JS_TYPES } from "../constants/cropperProtocolConstants";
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
  private readonly viewerResizeCleanups = new WeakMap<HTMLElement, () => void>();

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
      this.disconnectViewerResizeObserver(this.viewers.get(element));
      element.replaceChildren();
      this.viewers.delete(element);
      return;
    }

    const selectionId = this.getSelectionId(id, selection, selectionIndex, selections.length);
    selection.setAttribute(CROPPER_ATTRIBUTES.ID, selectionId);
    const selectionSelector = `${CSS_ID_PREFIX}${selectionId}`;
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
      this.disconnectViewerResizeObserver(viewerElement);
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
        this.observeViewerResize(viewerElement);
        return true;
      }

      return false;
    }

    CropperViewerInteropCommands.clearStaleResizeInlineStyles(viewerElement);
    viewerInternal.$render(targetSelection);
    this.observeViewerResize(viewerElement);
    return true;
  }

  unobserveViewerResize(viewerElement: HTMLElement | null): void {
    if (!viewerElement) {
      return;
    }

    this.disconnectViewerResizeObserver(viewerElement);
    const mountedViewer = this.viewers.get(viewerElement);

    if (mountedViewer) {
      this.disconnectViewerResizeObserver(mountedViewer);
      this.viewers.delete(viewerElement);
    }
  }

  private observeViewerResize(viewerElement: HTMLElement): void {
    if (
      typeof ResizeObserver === JS_TYPES.UNDEFINED ||
      this.viewerResizeCleanups.has(viewerElement)
    ) {
      return;
    }

    let lastWidth = viewerElement.clientWidth;
    let lastHeight = viewerElement.clientHeight;
    let rafId: number | null = null;

    const cancelScheduledRender = () => {
      if (rafId !== null) {
        cancelAnimationFrame(rafId);
        rafId = null;
      }
    };

    const observer = new ResizeObserver((entries) => {
      if (!viewerElement.isConnected) {
        this.disconnectViewerResizeObserver(viewerElement);
        return;
      }

      const contentRect = entries[0]?.contentRect;
      const nextWidth = contentRect ? contentRect.width : viewerElement.clientWidth;
      const nextHeight = contentRect ? contentRect.height : viewerElement.clientHeight;
      const widthChanged = Math.abs(nextWidth - lastWidth) >= RESIZE_EPSILON_PX;
      const heightChanged = Math.abs(nextHeight - lastHeight) >= RESIZE_EPSILON_PX;
      lastWidth = nextWidth;
      lastHeight = nextHeight;

      const resize = CropperViewerInteropCommands.getViewerResizeMode(viewerElement);
      const shouldRender =
        (resize === CROPPER_VIEWER_RESIZE.VERTICAL && widthChanged) ||
        (resize === CROPPER_VIEWER_RESIZE.HORIZONTAL && heightChanged) ||
        (resize === CROPPER_VIEWER_RESIZE.NONE && (widthChanged || heightChanged));

      if (!shouldRender) {
        return;
      }

      cancelScheduledRender();
      rafId = requestAnimationFrame(() => {
        rafId = null;
        const viewerInternal = viewerElement as unknown as CropperViewerInternal;

        if (viewerElement.isConnected && viewerInternal.$selection) {
          viewerInternal.$render(viewerInternal.$selection);
        }
      });
    });

    observer.observe(viewerElement);
    this.viewerResizeCleanups.set(viewerElement, () => {
      cancelScheduledRender();
      observer.disconnect();
    });
  }

  private disconnectViewerResizeObserver(viewerElement: HTMLElement | undefined): void {
    if (!viewerElement) {
      return;
    }

    const cleanup = this.viewerResizeCleanups.get(viewerElement);

    if (cleanup) {
      cleanup();
      this.viewerResizeCleanups.delete(viewerElement);
    }
  }

  private static getViewerResizeMode(viewerElement: HTMLElement): string {
    return (
      viewerElement.getAttribute(CROPPER_ATTRIBUTES.RESIZE) || CROPPER_VIEWER_RESIZE.VERTICAL
    ).toLowerCase();
  }

  private static clearStaleResizeInlineStyles(viewerElement: HTMLElement): void {
    const resize = CropperViewerInteropCommands.getViewerResizeMode(viewerElement);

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
      typeof selectionIndexOrViewerElementId === JS_TYPES.NUMBER
        ? (selectionIndexOrViewerElementId as number)
        : undefined;
    const resolvedViewerElementId =
      typeof selectionIndexOrViewerElementId === JS_TYPES.STRING
        ? (selectionIndexOrViewerElementId as string)
        : typeof viewerElementIdOrOptions === JS_TYPES.STRING
          ? (viewerElementIdOrOptions as string)
          : undefined;
    const resolvedOptions: CropperViewerOptions | null | undefined =
      viewerElementIdOrOptions && typeof viewerElementIdOrOptions === JS_TYPES.OBJECT
        ? (viewerElementIdOrOptions as CropperViewerOptions)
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
      (viewer as unknown as CropperViewerInternal).$selection !== selection ||
      shadowRootModeChanged
    ) {
      this.disconnectViewerResizeObserver(viewer);
      viewer = new CropperViewer();
      viewer.setAttribute(CROPPER_ATTRIBUTES.SELECTION, selectionSelector);
      this.applyViewerOptions(viewer, resolvedOptions);
      element.replaceChildren(viewer);
      this.viewers.set(element, viewer);
      this.observeViewerResize(viewer);
      return;
    }

    viewer.setAttribute(CROPPER_ATTRIBUTES.SELECTION, selectionSelector);
    this.applyViewerOptions(viewer, resolvedOptions);
    const viewerInternal = viewer as unknown as CropperViewerInternal;

    CropperViewerInteropCommands.clearStaleResizeInlineStyles(viewer);
    viewerInternal.$render(selection);
    this.observeViewerResize(viewer);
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
      CROPPER_VIEWER_RESIZE.VERTICAL,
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
    fallbackValue?: string,
  ): void {
    if (value) {
      viewer.setAttribute(name, value);
    } else if (fallbackValue) {
      if (viewer.hasAttribute(name)) {
        viewer.setAttribute(name, fallbackValue);
      }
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
