import type { CropperCanvas, CropperImage, CropperSelection } from "cropperjs";
import type { CropperBlazor as DataOptionsTypes } from "../types/data/cropper-extended-options";
import type {
  CropperId,
  CropperInstanceParts,
  LegacyCropperData,
  LegacyCropperInstanceOptions,
} from "../cropperJsInterop.types";
import {
  CROPPER_DEFAULTS,
  CROPPER_SELECTORS,
  DEFAULT_SCALE_STEP,
} from "../constants/cropperInteropConstants";
import {
  getCanvasAction,
  getInitialCoverage,
  getSelectionMoveAction,
} from "../helpers/cropperTemplateBuilder";

export interface CropperOptionsApplierCallbacks {
  getCropperParts: (id: CropperId) => CropperInstanceParts;
  setInstanceOptions: (id: CropperId, options: LegacyCropperInstanceOptions) => void;
  setData: (id: CropperId, data: LegacyCropperData) => void;
  initializeViewer: (id: CropperId, element: HTMLElement) => void;
}

export function applyOptionalElementOptions(
  element: Element | null,
  options: Record<string, unknown>,
): void {
  if (!element) {
    return;
  }

  const target = element as unknown as Record<string, unknown>;

  for (const key of Object.keys(options)) {
    const value = options[key];

    if (value !== undefined && value !== null) {
      target[key] = value;
    }
  }
}

export function getPreviewElements(
  preview: DataOptionsTypes.Data.CropperExtendedOptions["preview"],
): Element[] {
  if (!preview) {
    return [];
  }

  if (typeof preview === "string") {
    return Array.from(document.querySelectorAll(preview));
  }

  if (preview instanceof Element) {
    return [preview];
  }

  return Array.from(preview as ArrayLike<Element>);
}

export function applyCropperOptions(
  id: CropperId,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
  callbacks: CropperOptionsApplierCallbacks,
): void {
  const { canvas, image, selection } = callbacks.getCropperParts(id);

  callbacks.setInstanceOptions(id, {
    selectionMaximumCount: options.selectionMaximumCount,
    zoomOnTouch: options.zoomOnTouch ?? true,
    zoomOnWheel: options.zoomOnWheel ?? true,
  });

  applyCanvasOptions(canvas, options);
  applyImageOptions(image, options);
  applySelectionOptions(selection, options);
  applyChildElementOptions(canvas, selection, options);

  if (options.minCanvasWidth) {
    canvas.style.minWidth = `${options.minCanvasWidth}px`;
  }

  if (options.minCanvasHeight) {
    canvas.style.minHeight = `${options.minCanvasHeight}px`;
  }

  if (options.minCropBoxWidth) {
    selection.style.minWidth = `${options.minCropBoxWidth}px`;
  }

  if (options.minCropBoxHeight) {
    selection.style.minHeight = `${options.minCropBoxHeight}px`;
  }

  if (options.setDataOptions) {
    callbacks.setData(id, options.setDataOptions);
  }

  for (const element of getPreviewElements(options.preview)) {
    callbacks.initializeViewer(id, element as HTMLElement);
  }
}

function applyCanvasOptions(
  canvas: CropperCanvas,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  canvas.background = options.canvasOptions?.background ?? options.background ?? true;
  canvas.hidden = options.canvasOptions?.hidden ?? options.canvasHidden ?? false;
  canvas.themeColor =
    options.canvasOptions?.themeColor ??
    options.canvasThemeColor ??
    CROPPER_DEFAULTS.CANVAS_THEME_COLOR;
  applyOptionalElementOptions(canvas, {
    slottable: options.canvasOptions?.slottable,
  });
  canvas.scaleStep =
    options.canvasOptions?.scaleStep ?? options.wheelZoomRatio ?? DEFAULT_SCALE_STEP;
  canvas.disabled = options.canvasOptions?.disabled ?? options.disabled ?? false;
}

function applyImageOptions(
  image: CropperImage,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  image.hidden = options.imageOptions?.hidden ?? options.imageHidden ?? false;
  image.translatable = options.imageOptions?.translatable ?? options.movable ?? true;
  image.rotatable = options.imageOptions?.rotatable ?? options.rotatable ?? true;
  image.scalable = options.imageOptions?.scalable ?? options.scalable ?? true;
  image.skewable = options.imageOptions?.skewable ?? options.skewable ?? true;
  image.initialFit =
    options.imageOptions?.initialFit ??
    options.imageInitialFit ??
    CROPPER_DEFAULTS.IMAGE_INITIAL_FIT;
  image.zoomAroundCenter =
    options.imageOptions?.zoomAroundCenter ?? options.imageZoomAroundCenter ?? false;
  applyOptionalElementOptions(image, {
    maxFit: options.imageOptions?.maxFit ?? options.imageMaxFit,
    minFit: options.imageOptions?.minFit ?? options.imageMinFit,
    maxInset: options.imageOptions?.maxInset ?? options.imageMaxInset,
    minInset: options.imageOptions?.minInset ?? options.imageMinInset,
    slottable: options.imageOptions?.slottable,
  });

  const imageAlt = options.imageOptions?.alt ?? options.imageAlt;

  if (imageAlt !== undefined && imageAlt !== null) {
    image.alt = imageAlt;
  }
}

function applySelectionOptions(
  selection: CropperSelection,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  selection.initialCoverage =
    options.selectionOptions?.initialCoverage ?? getInitialCoverage(options);
  selection.aspectRatio = options.selectionOptions?.aspectRatio ?? options.aspectRatio ?? NaN;
  selection.initialAspectRatio =
    options.selectionOptions?.initialAspectRatio ?? options.initialAspectRatio ?? NaN;
  applyOptionalElementOptions(selection, {
    x: options.selectionOptions?.x,
    y: options.selectionOptions?.y,
    width: options.selectionOptions?.width,
    height: options.selectionOptions?.height,
    borderRadius: options.selectionOptions?.borderRadius ?? options.selectionBorderRadius,
    maxInset: options.selectionOptions?.maxInset ?? options.selectionMaxInset,
    minInset: options.selectionOptions?.minInset ?? options.selectionMinInset,
    slottable: options.selectionOptions?.slottable,
  });
  selection.movable = options.selectionOptions?.movable ?? options.cropBoxMovable ?? true;
  selection.resizable = options.selectionOptions?.resizable ?? options.cropBoxResizable ?? true;
  selection.resizeAroundCenter =
    options.selectionOptions?.resizeAroundCenter ?? options.selectionResizeAroundCenter ?? false;
  selection.zoomable = options.selectionOptions?.zoomable ?? options.zoomable ?? false;
  selection.zoomAroundCenter =
    options.selectionOptions?.zoomAroundCenter ?? options.selectionZoomAroundCenter ?? false;
  selection.keyboard = options.selectionOptions?.keyboard ?? options.keyboard ?? false;
  selection.outlined = options.selectionOptions?.outlined ?? options.outlined ?? false;
  selection.hidden =
    options.selectionOptions?.hidden ?? options.selectionHidden ?? options.autoCrop === false;
  selection.dynamic = options.selectionOptions?.dynamic ?? options.selectionDynamic ?? false;
  selection.linked = options.selectionOptions?.linked ?? options.selectionLinked ?? false;
  selection.multiple = options.selectionOptions?.multiple ?? options.selectionMultiple ?? false;
  selection.precise = options.selectionOptions?.precise ?? options.selectionPrecise ?? false;
}

function applyChildElementOptions(
  canvas: CropperCanvas,
  selection: CropperSelection,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  applyOptionalElementOptions(canvas.querySelector(CROPPER_SELECTORS.SHADE), {
    hidden: options.shadeOptions?.hidden ?? options.shadeHidden,
    x: options.shadeOptions?.x,
    y: options.shadeOptions?.y,
    width: options.shadeOptions?.width,
    height: options.shadeOptions?.height,
    borderRadius: options.shadeOptions?.borderRadius ?? options.shadeBorderRadius,
    themeColor: options.shadeOptions?.themeColor ?? options.shadeThemeColor,
    slottable: options.shadeOptions?.slottable,
  });
  applyOptionalElementOptions(canvas.querySelector(CROPPER_SELECTORS.PLAIN_HANDLE), {
    hidden: options.handleOptions?.hidden ?? options.handleHidden,
    action: getCanvasAction(
      options.handleOptions?.action ?? options.handleAction ?? options.dragMode,
    ),
    plain: options.handleOptions?.plain ?? options.handlePlain,
    themeColor: options.handleOptions?.themeColor ?? options.handleThemeColor,
    slottable: options.handleOptions?.slottable,
  });
  applyOptionalElementOptions(selection.querySelector(CROPPER_SELECTORS.GRID), {
    hidden: options.gridOptions?.hidden ?? options.gridHidden,
    rows: options.gridOptions?.rows ?? options.gridRows,
    columns: options.gridOptions?.columns ?? options.gridColumns,
    bordered: options.gridOptions?.bordered ?? options.gridBordered,
    covered: options.gridOptions?.covered ?? options.gridCovered,
    themeColor: options.gridOptions?.themeColor ?? options.gridThemeColor,
    slottable: options.gridOptions?.slottable,
  });
  applyOptionalElementOptions(selection.querySelector(CROPPER_SELECTORS.CROSSHAIR), {
    hidden: options.crosshairOptions?.hidden ?? options.crosshairHidden,
    centered: options.crosshairOptions?.centered ?? options.crosshairCentered,
    themeColor: options.crosshairOptions?.themeColor ?? options.crosshairThemeColor,
    slottable: options.crosshairOptions?.slottable,
  });
  applyOptionalElementOptions(selection.querySelector(CROPPER_SELECTORS.MOVE_HANDLE), {
    hidden: options.moveHandleOptions?.hidden ?? options.moveHandleHidden,
    action: getSelectionMoveAction(options.moveHandleOptions?.action ?? options.moveHandleAction),
    themeColor: options.moveHandleOptions?.themeColor ?? options.moveHandleThemeColor,
    slottable: options.moveHandleOptions?.slottable,
  });

  const resizeHandles = selection.querySelectorAll(
    CROPPER_SELECTORS.RESIZE_HANDLES,
  ) as NodeListOf<Element>;

  for (const handle of Array.from(resizeHandles)) {
    applyOptionalElementOptions(handle, {
      hidden: options.resizeHandleOptions?.hidden ?? options.resizeHandleHidden,
      themeColor: options.resizeHandleOptions?.themeColor ?? options.resizeHandleThemeColor,
      slottable: options.resizeHandleOptions?.slottable,
    });
  }
}
