import { ACTION_MOVE, ACTION_NONE, ACTION_SELECT, DEFAULT_TEMPLATE } from "cropperjs";
import {
  CROPPER_ATTRIBUTES,
  CROPPER_DEFAULTS,
  CROPPER_ELEMENT_TAGS,
  DEFAULT_GRID_COLUMNS,
  DEFAULT_GRID_ROWS,
  DEFAULT_INITIAL_COVERAGE,
  DEFAULT_SCALE_STEP,
  RESIZE_HANDLE_DIRECTIONS,
  VALID_CROPPER_ACTIONS,
} from "../constants/cropperInteropConstants";
import type { CropperBlazor as DataOptionsTypes } from "../types/data/cropper-extended-options";
import type { NullableNumber } from "../cropperJsInterop.types";

export function getCanvasAction(action: string | null | undefined) {
  if (action === CROPPER_DEFAULTS.LEGACY_CROP_ACTION) {
    return ACTION_SELECT;
  }

  if (action && VALID_CROPPER_ACTIONS.has(action)) {
    return action;
  }

  return ACTION_NONE;
}

export function getSelectionMoveAction(action: string | null | undefined) {
  if (action === ACTION_NONE || action === ACTION_MOVE) {
    return action;
  }

  return ACTION_SELECT;
}

export function getInitialCoverage(options: DataOptionsTypes.Data.CropperExtendedOptions): number {
  if (options.autoCrop === false) {
    return 0;
  }

  return options.autoCropArea ?? DEFAULT_INITIAL_COVERAGE;
}

export function booleanAttribute(name: string, value: boolean): string {
  return value ? name : "";
}

export function numberAttribute(name: string, value: NullableNumber): string {
  return value === undefined || value === null ? "" : `${name}="${value}"`;
}

export function escapeAttribute(value: string): string {
  return value
    .replace(/&/g, "&amp;")
    .replace(/"/g, "&quot;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;");
}

export function stringAttribute(name: string, value: string | null | undefined): string {
  return value === undefined || value === null || value === ""
    ? ""
    : `${name}="${escapeAttribute(value)}"`;
}

export function resizeHandleAttributes(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): string {
  return [
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      options.resizeHandleOptions?.hidden ?? options.resizeHandleHidden ?? false,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      options.resizeHandleOptions?.themeColor ??
        options.resizeHandleThemeColor ??
        CROPPER_DEFAULTS.HANDLE_THEME_COLOR,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE,
      options.resizeHandleOptions?.shadowRootMode,
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, options.resizeHandleOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
}

export function getResizeHandles(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  if ((options.selectionOptions?.resizable ?? options.cropBoxResizable) === false) {
    return "";
  }

  return RESIZE_HANDLE_DIRECTIONS.map(
    (direction) =>
      `<${CROPPER_ELEMENT_TAGS.HANDLE} ${CROPPER_ATTRIBUTES.ACTION}="${direction}${CROPPER_DEFAULTS.RESIZE_HANDLE_SUFFIX}" ${resizeHandleAttributes(options)}></${CROPPER_ELEMENT_TAGS.HANDLE}>`,
  ).join("");
}

function joinAttributes(attributes: string[]): string {
  return attributes.filter(Boolean).join(" ");
}

function pickValue<T>(
  primary: T | null | undefined,
  secondary: T | null | undefined,
  fallback: T,
): T {
  return primary ?? secondary ?? fallback;
}

function buildCanvasAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  const opts = options.canvasOptions ?? {};
  return joinAttributes([
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      pickValue(opts.hidden, options.canvasHidden, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.BACKGROUND,
      pickValue(opts.background, options.background, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.DISABLED,
      pickValue(opts.disabled, options.disabled, false),
    ),
    `${CROPPER_ATTRIBUTES.SCALE_STEP}="${pickValue(opts.scaleStep, options.wheelZoomRatio, DEFAULT_SCALE_STEP)}"`,
    stringAttribute(CROPPER_ATTRIBUTES.THEME_COLOR, opts.themeColor ?? options.canvasThemeColor),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts.slottable ?? false),
  ]);
}

function buildImageTransformAttributes(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): string[] {
  const opts = options.imageOptions ?? {};
  return [
    booleanAttribute(CROPPER_ATTRIBUTES.HIDDEN, pickValue(opts.hidden, options.imageHidden, false)),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ROTATABLE,
      pickValue(opts.rotatable, options.rotatable, true),
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.SCALABLE, pickValue(opts.scalable, options.scalable, true)),
    booleanAttribute(CROPPER_ATTRIBUTES.SKEWABLE, pickValue(opts.skewable, options.skewable, true)),
    booleanAttribute(
      CROPPER_ATTRIBUTES.TRANSLATABLE,
      pickValue(opts.translatable, options.movable, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ZOOM_AROUND_CENTER,
      pickValue(opts.zoomAroundCenter, options.imageZoomAroundCenter, false),
    ),
  ];
}

function buildImageNativeAttributes(
  opts: DataOptionsTypes.Data.CropperExtendedOptions["imageOptions"],
): string[] {
  return [
    stringAttribute(CROPPER_ATTRIBUTES.CROSSORIGIN, opts?.crossOrigin),
    stringAttribute(CROPPER_ATTRIBUTES.LOADING, opts?.loading),
    stringAttribute(CROPPER_ATTRIBUTES.DECODING, opts?.decoding),
    stringAttribute(CROPPER_ATTRIBUTES.ELEMENT_TIMING, opts?.elementtiming),
    stringAttribute(CROPPER_ATTRIBUTES.FETCHPRIORITY, opts?.fetchPriority),
    stringAttribute(CROPPER_ATTRIBUTES.REFERRERPOLICY, opts?.referrerPolicy),
    stringAttribute(CROPPER_ATTRIBUTES.SRCSET, opts?.srcSet),
    stringAttribute(CROPPER_ATTRIBUTES.SIZES, opts?.sizes),
    stringAttribute(CROPPER_ATTRIBUTES.THEME_COLOR, opts?.themeColor),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts?.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts?.slottable ?? false),
  ];
}

function buildImageAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  const opts = options.imageOptions;
  return joinAttributes([
    ...buildImageTransformAttributes(options),
    stringAttribute(CROPPER_ATTRIBUTES.INITIAL_CENTER_SIZE, opts?.initialCenterSize),
    stringAttribute(CROPPER_ATTRIBUTES.INITIAL_FIT, opts?.initialFit ?? options.imageInitialFit),
    stringAttribute(CROPPER_ATTRIBUTES.MAX_FIT, opts?.maxFit ?? options.imageMaxFit),
    stringAttribute(CROPPER_ATTRIBUTES.MIN_FIT, opts?.minFit ?? options.imageMinFit),
    stringAttribute(CROPPER_ATTRIBUTES.MAX_INSET, opts?.maxInset ?? options.imageMaxInset),
    stringAttribute(CROPPER_ATTRIBUTES.MIN_INSET, opts?.minInset ?? options.imageMinInset),
    stringAttribute(CROPPER_ATTRIBUTES.ALT, opts?.alt ?? options.imageAlt),
    ...buildImageNativeAttributes(opts),
  ]);
}

function buildShadeAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  const opts = options.shadeOptions;
  return joinAttributes([
    booleanAttribute(CROPPER_ATTRIBUTES.HIDDEN, opts?.hidden ?? options.shadeHidden ?? true),
    numberAttribute(CROPPER_ATTRIBUTES.X, opts?.x),
    numberAttribute(CROPPER_ATTRIBUTES.Y, opts?.y),
    numberAttribute(CROPPER_ATTRIBUTES.WIDTH, opts?.width),
    numberAttribute(CROPPER_ATTRIBUTES.HEIGHT, opts?.height),
    stringAttribute(
      CROPPER_ATTRIBUTES.BORDER_RADIUS,
      opts?.borderRadius ?? options.shadeBorderRadius,
    ),
    stringAttribute(CROPPER_ATTRIBUTES.THEME_COLOR, opts?.themeColor ?? options.shadeThemeColor),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts?.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts?.slottable ?? false),
  ]);
}

function buildHandleAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  const opts = options.handleOptions ?? {};
  const action = getCanvasAction(opts.action ?? options.handleAction ?? options.dragMode);
  const themeColor = pickValue(
    opts.themeColor,
    options.handleThemeColor,
    CROPPER_DEFAULTS.HANDLE_THEME_COLOR,
  );
  return joinAttributes([
    `${CROPPER_ATTRIBUTES.ACTION}="${action}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      pickValue(opts.hidden, options.handleHidden, false),
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.PLAIN, pickValue(opts.plain, options.handlePlain, true)),
    stringAttribute(CROPPER_ATTRIBUTES.THEME_COLOR, themeColor),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts.slottable ?? false),
  ]);
}

function buildSelectionGeometryAttributes(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): string[] {
  const opts = options.selectionOptions;
  return [
    `${CROPPER_ATTRIBUTES.ID}="${CROPPER_DEFAULTS.SELECTION_ID_PREFIX}${options.correlationId ?? crypto.randomUUID()}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      opts?.hidden ?? options.selectionHidden ?? options.autoCrop === false,
    ),
    numberAttribute(CROPPER_ATTRIBUTES.X, opts?.x),
    numberAttribute(CROPPER_ATTRIBUTES.Y, opts?.y),
    numberAttribute(CROPPER_ATTRIBUTES.WIDTH, opts?.width),
    numberAttribute(CROPPER_ATTRIBUTES.HEIGHT, opts?.height),
    `${CROPPER_ATTRIBUTES.INITIAL_COVERAGE}="${opts?.initialCoverage ?? getInitialCoverage(options)}"`,
  ];
}

function buildSelectionSizingAttributes(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): string[] {
  const opts = options.selectionOptions;
  return [
    numberAttribute(CROPPER_ATTRIBUTES.ASPECT_RATIO, opts?.aspectRatio ?? options.aspectRatio),
    stringAttribute(
      CROPPER_ATTRIBUTES.BORDER_RADIUS,
      opts?.borderRadius ?? options.selectionBorderRadius,
    ),
    numberAttribute(
      CROPPER_ATTRIBUTES.INITIAL_ASPECT_RATIO,
      opts?.initialAspectRatio ?? options.initialAspectRatio,
    ),
    stringAttribute(CROPPER_ATTRIBUTES.MAX_INSET, opts?.maxInset ?? options.selectionMaxInset),
    stringAttribute(CROPPER_ATTRIBUTES.MIN_INSET, opts?.minInset ?? options.selectionMinInset),
  ];
}

function buildSelectionInteractionAttributes(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): string[] {
  const opts = options.selectionOptions ?? {};
  return [
    booleanAttribute(
      CROPPER_ATTRIBUTES.MOVABLE,
      pickValue(opts.movable, options.cropBoxMovable, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.RESIZABLE,
      pickValue(opts.resizable, options.cropBoxResizable, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.RESIZE_AROUND_CENTER,
      pickValue(opts.resizeAroundCenter, options.selectionResizeAroundCenter, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ZOOMABLE,
      pickValue(opts.zoomable, options.zoomable, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ZOOM_AROUND_CENTER,
      pickValue(opts.zoomAroundCenter, options.selectionZoomAroundCenter, false),
    ),
  ];
}

function buildSelectionFlagAttributes(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): string[] {
  const opts = options.selectionOptions ?? {};
  return [
    booleanAttribute(
      CROPPER_ATTRIBUTES.DYNAMIC,
      pickValue(opts.dynamic, options.selectionDynamic, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.LINKED,
      pickValue(opts.linked, options.selectionLinked, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.MULTIPLE,
      pickValue(opts.multiple, options.selectionMultiple, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.KEYBOARD,
      pickValue(opts.keyboard, options.keyboard, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.OUTLINED,
      pickValue(opts.outlined, options.outlined, false),
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.ACTIVE, opts.active ?? false),
    booleanAttribute(
      CROPPER_ATTRIBUTES.PRECISE,
      pickValue(opts.precise, options.selectionPrecise, false),
    ),
    stringAttribute(CROPPER_ATTRIBUTES.THEME_COLOR, opts.themeColor),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts.slottable ?? false),
  ];
}

function buildSelectionAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  return joinAttributes([
    ...buildSelectionGeometryAttributes(options),
    ...buildSelectionSizingAttributes(options),
    ...buildSelectionInteractionAttributes(options),
    ...buildSelectionFlagAttributes(options),
  ]);
}

function buildGridAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  const opts = options.gridOptions ?? {};
  return joinAttributes([
    `${CROPPER_ATTRIBUTES.ROLE}="${CROPPER_DEFAULTS.GRID_ROLE}"`,
    booleanAttribute(CROPPER_ATTRIBUTES.HIDDEN, pickValue(opts.hidden, options.gridHidden, false)),
    `${CROPPER_ATTRIBUTES.ROWS}="${pickValue(opts.rows, options.gridRows, DEFAULT_GRID_ROWS)}"`,
    `${CROPPER_ATTRIBUTES.COLUMNS}="${pickValue(opts.columns, options.gridColumns, DEFAULT_GRID_COLUMNS)}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.BORDERED,
      pickValue(opts.bordered, options.gridBordered, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.COVERED,
      pickValue(opts.covered, options.gridCovered, true),
    ),
    stringAttribute(CROPPER_ATTRIBUTES.THEME_COLOR, opts.themeColor ?? options.gridThemeColor),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts.slottable ?? false),
  ]);
}

function buildCrosshairAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  const opts = options.crosshairOptions;
  return joinAttributes([
    booleanAttribute(CROPPER_ATTRIBUTES.HIDDEN, opts?.hidden ?? options.crosshairHidden ?? false),
    booleanAttribute(
      CROPPER_ATTRIBUTES.CENTERED,
      opts?.centered ?? options.crosshairCentered ?? true,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      opts?.themeColor ?? options.crosshairThemeColor,
    ),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts?.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts?.slottable ?? false),
  ]);
}

function buildMoveHandleAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  const opts = options.moveHandleOptions;
  return joinAttributes([
    `${CROPPER_ATTRIBUTES.ACTION}="${getSelectionMoveAction(opts?.action ?? options.moveHandleAction)}"`,
    booleanAttribute(CROPPER_ATTRIBUTES.HIDDEN, opts?.hidden ?? options.moveHandleHidden ?? false),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      opts?.themeColor ?? options.moveHandleThemeColor ?? CROPPER_DEFAULTS.MOVE_HANDLE_THEME_COLOR,
    ),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts?.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts?.slottable ?? false),
  ]);
}

export function buildCropperTemplate(
  options: DataOptionsTypes.Data.CropperExtendedOptions | null | undefined,
): string {
  if (!options) {
    return DEFAULT_TEMPLATE;
  }

  return (
    `<${CROPPER_ELEMENT_TAGS.CANVAS} ${buildCanvasAttributes(options)}>` +
    `<${CROPPER_ELEMENT_TAGS.IMAGE} ${buildImageAttributes(options)}></${CROPPER_ELEMENT_TAGS.IMAGE}>` +
    `${(options.modal ?? true) ? `<${CROPPER_ELEMENT_TAGS.SHADE} ${buildShadeAttributes(options)}></${CROPPER_ELEMENT_TAGS.SHADE}>` : ""}` +
    `<${CROPPER_ELEMENT_TAGS.HANDLE} ${buildHandleAttributes(options)}></${CROPPER_ELEMENT_TAGS.HANDLE}>` +
    `<${CROPPER_ELEMENT_TAGS.SELECTION} ${buildSelectionAttributes(options)}>` +
    `${(options.guides ?? true) ? `<${CROPPER_ELEMENT_TAGS.GRID} ${buildGridAttributes(options)}></${CROPPER_ELEMENT_TAGS.GRID}>` : ""}` +
    `${(options.center ?? true) ? `<${CROPPER_ELEMENT_TAGS.CROSSHAIR} ${buildCrosshairAttributes(options)}></${CROPPER_ELEMENT_TAGS.CROSSHAIR}>` : ""}` +
    `${(options.highlight ?? true) ? `<${CROPPER_ELEMENT_TAGS.HANDLE} ${buildMoveHandleAttributes(options)}></${CROPPER_ELEMENT_TAGS.HANDLE}>` : ""}` +
    `${getResizeHandles(options)}` +
    `</${CROPPER_ELEMENT_TAGS.SELECTION}>` +
    `</${CROPPER_ELEMENT_TAGS.CANVAS}>`
  );
}
