import type { CropperCanvas, CropperImage, CropperSelection } from "cropperjs";
import type { CropperBlazor as DataOptionsTypes } from "../types/data/cropper-extended-options";
import type {
  CropperId,
  CropperInstanceParts,
  LegacyCropperData,
  LegacyCropperInstanceOptions,
  SelectionLimits,
} from "../cropperJsInterop.types";
import {
  CROPPER_DEFAULTS,
  CROPPER_ELEMENT_TAGS,
  CROPPER_SELECTORS,
  CSS_PIXEL_UNIT,
} from "../constants/cropperDomConstants";
import { DEFAULT_SCALE_STEP } from "../constants/cropperMathConstants";
import { JS_TYPES } from "../constants/cropperProtocolConstants";
import { findCanvasHandle } from "../helpers/cropperEventHelpers";
import {
  getCanvasAction,
  getInitialCoverage,
  getSelectionMoveAction,
  pickOption,
  pickOptionOrDefault,
  resolveSelectionOptions,
} from "../helpers/cropperOptionResolvers";

export interface CropperOptionsApplierCallbacks {
  getCropperParts: (id: CropperId) => CropperInstanceParts;
  tryGetCropperParts: (id: CropperId) => CropperInstanceParts | undefined;
  setInstanceOptions: (id: CropperId, options: LegacyCropperInstanceOptions) => void;
  setSelectionLimits?: (id: CropperId, limits: SelectionLimits | null | undefined) => void;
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

  if (typeof preview === JS_TYPES.STRING) {
    return Array.from(document.querySelectorAll(preview as string));
  }

  if (preview instanceof Element) {
    return [preview];
  }

  return Array.from(preview as ArrayLike<Element>);
}

function applyRuntimeDataAndPreviews(
  id: CropperId,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
  callbacks: CropperOptionsApplierCallbacks,
  hasParts: boolean,
): void {
  const initialData = options.data ?? options.setDataOptions;

  if (initialData && hasParts) {
    callbacks.setData(id, initialData);
  }

  for (const element of getPreviewElements(options.preview)) {
    callbacks.initializeViewer(id, element as HTMLElement);
  }
}

function applyMinCropBoxLimits(
  id: CropperId,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
  callbacks: CropperOptionsApplierCallbacks,
  hasParts: boolean,
): void {
  if (hasParts && (options.minCropBoxWidth || options.minCropBoxHeight)) {
    callbacks.setSelectionLimits?.(id, {
      minWidth: options.minCropBoxWidth,
      minHeight: options.minCropBoxHeight,
    });
  }
}

export function applyCropperOptions(
  id: CropperId,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
  callbacks: CropperOptionsApplierCallbacks,
): void {
  const selOpts = options.selectionOptions ?? {};

  callbacks.setInstanceOptions(id, {
    activeEvents: options.activeEvents,
    globalAspectRatio: pickOption(selOpts.aspectRatio, options.aspectRatio),
    globalSelectionBorderRadius: pickOption(selOpts.borderRadius, options.selectionBorderRadius),
    globalZoomable: pickOptionOrDefault(selOpts.zoomable, options.zoomable, false),
    restrictSelectionToImage: Boolean(options.restrictSelectionToImage),
    selectionMaximumCount: options.selectionMaximumCount,
    zoomOnTouch: options.zoomOnTouch ?? true,
    zoomOnWheel: options.zoomOnWheel ?? true,
  });

  if (options.template) {
    const hasParts = Boolean(callbacks.tryGetCropperParts(id));

    applyRuntimeDataAndPreviews(id, options, callbacks, hasParts);
    applyMinCropBoxLimits(id, options, callbacks, hasParts);
    return;
  }

  const { canvas, image, selection } = callbacks.getCropperParts(id);

  applyCanvasOptions(canvas, options);
  applyImageOptions(image, options);
  applyShadeAndPlainHandleOptions(canvas, options);
  applySelectionsAndChildren(canvas, selection, options);

  if (options.minCanvasWidth) {
    canvas.style.minWidth = `${options.minCanvasWidth}${CSS_PIXEL_UNIT}`;
  }

  if (options.minCanvasHeight) {
    canvas.style.minHeight = `${options.minCanvasHeight}${CSS_PIXEL_UNIT}`;
  }

  applyRuntimeDataAndPreviews(id, options, callbacks, true);
  applyMinCropBoxLimits(id, options, callbacks, true);
}

function applyCanvasOptions(
  canvas: CropperCanvas,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  const opts = options.canvasOptions ?? {};
  canvas.background = pickOptionOrDefault(opts.background, options.background, true);
  canvas.hidden = pickOptionOrDefault(opts.hidden, options.canvasHidden, false);
  canvas.themeColor = pickOptionOrDefault(
    opts.themeColor,
    options.canvasThemeColor,
    CROPPER_DEFAULTS.CANVAS_THEME_COLOR,
  );
  applyOptionalElementOptions(canvas, { slottable: opts.slottable });
  canvas.scaleStep = pickOptionOrDefault(
    opts.scaleStep,
    options.wheelZoomRatio,
    DEFAULT_SCALE_STEP,
  );
  canvas.disabled = pickOptionOrDefault(opts.disabled, options.disabled, false);
}

function applyImageTransformOptions(
  image: CropperImage,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  const opts = options.imageOptions ?? {};
  image.hidden = pickOptionOrDefault(opts.hidden, options.imageHidden, false);
  image.translatable = pickOptionOrDefault(opts.translatable, options.movable, true);
  image.rotatable = pickOptionOrDefault(opts.rotatable, options.rotatable, true);
  image.scalable = pickOptionOrDefault(opts.scalable, options.scalable, true);
  image.skewable = pickOptionOrDefault(opts.skewable, options.skewable, true);
  image.zoomAroundCenter = pickOptionOrDefault(
    opts.zoomAroundCenter,
    options.imageZoomAroundCenter,
    false,
  );
}

function applyImageOptions(
  image: CropperImage,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  const opts = options.imageOptions ?? {};
  applyImageTransformOptions(image, options);
  image.initialFit = pickOptionOrDefault(
    opts.initialFit,
    options.imageInitialFit,
    CROPPER_DEFAULTS.IMAGE_INITIAL_FIT,
  );
  applyOptionalElementOptions(image, {
    maxFit: pickOption(opts.maxFit, options.imageMaxFit),
    minFit: pickOption(opts.minFit, options.imageMinFit),
    maxInset: pickOption(opts.maxInset, options.imageMaxInset),
    minInset: pickOption(opts.minInset, options.imageMinInset),
    crossorigin: opts.crossOrigin,
    loading: opts.loading,
    decoding: opts.decoding,
    elementtiming: opts.elementtiming,
    fetchpriority: opts.fetchPriority,
    referrerpolicy: opts.referrerPolicy,
    srcset: opts.srcSet,
    sizes: opts.sizes,
    themeColor: opts.themeColor,
    slottable: opts.slottable,
  });

  const imageAlt = pickOption(opts.alt, options.imageAlt);

  if (imageAlt !== undefined && imageAlt !== null) {
    image.alt = imageAlt;
  }
}

function applySelectionGeometryOptions(
  selection: CropperSelection,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  const opts = options.selectionOptions ?? {};
  selection.initialCoverage = opts.initialCoverage ?? getInitialCoverage(options);
  selection.aspectRatio = pickOptionOrDefault(opts.aspectRatio, options.aspectRatio, NaN);
  selection.initialAspectRatio = pickOptionOrDefault(
    opts.initialAspectRatio,
    options.initialAspectRatio,
    NaN,
  );
  applyOptionalElementOptions(selection, {
    active: opts.active,
    x: opts.x,
    y: opts.y,
    width: opts.width,
    height: opts.height,
    borderRadius: pickOption(opts.borderRadius, options.selectionBorderRadius),
    maxInset: pickOption(opts.maxInset, options.selectionMaxInset),
    minInset: pickOption(opts.minInset, options.selectionMinInset),
    themeColor: opts.themeColor,
    slottable: opts.slottable,
  });
}

function applySelectionInteractionOptions(
  selection: CropperSelection,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  const opts = options.selectionOptions ?? {};
  selection.movable = pickOptionOrDefault(opts.movable, options.cropBoxMovable, true);
  selection.resizable = pickOptionOrDefault(opts.resizable, options.cropBoxResizable, true);
  selection.resizeAroundCenter = pickOptionOrDefault(
    opts.resizeAroundCenter,
    options.selectionResizeAroundCenter,
    false,
  );
  selection.zoomable = pickOptionOrDefault(opts.zoomable, options.zoomable, false);
  selection.zoomAroundCenter = pickOptionOrDefault(
    opts.zoomAroundCenter,
    options.selectionZoomAroundCenter,
    false,
  );
  selection.keyboard = pickOptionOrDefault(opts.keyboard, options.keyboard, false);
}

function applySelectionDisplayOptions(
  selection: CropperSelection,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  const opts = options.selectionOptions ?? {};
  selection.outlined = pickOptionOrDefault(opts.outlined, options.outlined, false);
  selection.hidden = pickOptionOrDefault(
    opts.hidden,
    options.selectionHidden,
    options.autoCrop === false,
  );
  selection.dynamic = pickOptionOrDefault(opts.dynamic, options.selectionDynamic, false);
  selection.linked = pickOptionOrDefault(opts.linked, options.selectionLinked, false);
  selection.multiple = pickOptionOrDefault(opts.multiple, options.selectionMultiple, false);
  selection.precise = pickOptionOrDefault(opts.precise, options.selectionPrecise, false);
}

function applySelectionOptions(
  selection: CropperSelection,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  applySelectionGeometryOptions(selection, options);
  applySelectionInteractionOptions(selection, options);
  applySelectionDisplayOptions(selection, options);
}

function applyShadeAndPlainHandleOptions(
  canvas: CropperCanvas,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  const shadeOpts = options.shadeOptions ?? {};
  applyOptionalElementOptions(canvas.querySelector(CROPPER_SELECTORS.SHADE), {
    hidden: pickOption(shadeOpts.hidden, options.shadeHidden),
    x: shadeOpts.x,
    y: shadeOpts.y,
    width: shadeOpts.width,
    height: shadeOpts.height,
    borderRadius: pickOption(shadeOpts.borderRadius, options.shadeBorderRadius),
    themeColor: pickOption(shadeOpts.themeColor, options.shadeThemeColor),
    slottable: shadeOpts.slottable,
  });

  const handleOpts = options.handleOptions ?? {};
  applyOptionalElementOptions(findCanvasHandle(canvas), {
    hidden: pickOption(handleOpts.hidden, options.handleHidden),
    action: getCanvasAction(
      pickOption(handleOpts.action, options.handleAction) ?? options.dragMode,
    ),
    plain: pickOption(handleOpts.plain, options.handlePlain),
    themeColor: pickOption(handleOpts.themeColor, options.handleThemeColor),
    slottable: handleOpts.slottable,
  });
}

function applyGridAndCrosshairOptions(
  selection: CropperSelection,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  const gridOpts = options.gridOptions ?? {};
  applyOptionalElementOptions(selection.querySelector(CROPPER_SELECTORS.GRID), {
    hidden: pickOption(gridOpts.hidden, options.gridHidden),
    rows: pickOption(gridOpts.rows, options.gridRows),
    columns: pickOption(gridOpts.columns, options.gridColumns),
    bordered: pickOption(gridOpts.bordered, options.gridBordered),
    covered: pickOption(gridOpts.covered, options.gridCovered),
    themeColor: pickOption(gridOpts.themeColor, options.gridThemeColor),
    slottable: gridOpts.slottable,
  });

  const crosshairOpts = options.crosshairOptions ?? {};
  applyOptionalElementOptions(selection.querySelector(CROPPER_SELECTORS.CROSSHAIR), {
    hidden: pickOption(crosshairOpts.hidden, options.crosshairHidden),
    centered: pickOption(crosshairOpts.centered, options.crosshairCentered),
    themeColor: pickOption(crosshairOpts.themeColor, options.crosshairThemeColor),
    slottable: crosshairOpts.slottable,
  });
}

function applyHandleChildOptions(
  selection: CropperSelection,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  const moveOpts = options.moveHandleOptions ?? {};
  applyOptionalElementOptions(selection.querySelector(CROPPER_SELECTORS.SELECTION_MOVE_HANDLE), {
    hidden: pickOption(moveOpts.hidden, options.moveHandleHidden),
    action: getSelectionMoveAction(pickOption(moveOpts.action, options.moveHandleAction)),
    plain: moveOpts.plain,
    themeColor: pickOption(moveOpts.themeColor, options.moveHandleThemeColor),
    slottable: moveOpts.slottable,
  });

  const resizeOpts = options.resizeHandleOptions ?? {};
  const resizeHandles = selection.querySelectorAll(
    CROPPER_SELECTORS.RESIZE_HANDLES,
  ) as NodeListOf<Element>;

  for (const handle of Array.from(resizeHandles)) {
    applyOptionalElementOptions(handle, {
      hidden: pickOption(resizeOpts.hidden, options.resizeHandleHidden),
      plain: resizeOpts.plain,
      themeColor: pickOption(resizeOpts.themeColor, options.resizeHandleThemeColor),
      slottable: resizeOpts.slottable,
    });
  }
}

function applySingleSelectionWithChildren(
  selection: CropperSelection,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  applySelectionOptions(selection, options);
  applyGridAndCrosshairOptions(selection, options);
  applyHandleChildOptions(selection, options);
}

function applySelectionsAndChildren(
  canvas: CropperCanvas,
  fallbackSelection: CropperSelection,
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): void {
  const selectionsOptions = options.selectionsOptions;

  if (selectionsOptions && selectionsOptions.length > 0) {
    const selectionElements = Array.from(
      canvas.querySelectorAll(CROPPER_ELEMENT_TAGS.SELECTION),
    ) as CropperSelection[];

    selectionsOptions.forEach((selectionOpts, index) => {
      const targetSelection = selectionElements[index];

      if (targetSelection) {
        applySingleSelectionWithChildren(
          targetSelection,
          resolveSelectionOptions(options, selectionOpts),
        );
      }
    });

    return;
  }

  applySingleSelectionWithChildren(
    fallbackSelection,
    resolveSelectionOptions(options, options.selectionOptions),
  );
}
