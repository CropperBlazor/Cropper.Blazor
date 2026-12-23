import { ACTION_MOVE, ACTION_NONE, ACTION_SELECT, DEFAULT_TEMPLATE } from "cropperjs";
import {
  BOOLEAN_FALSE_VALUE,
  CROPPER_ATTRIBUTES,
  CROPPER_DEFAULTS,
  CROPPER_ELEMENT_TAGS,
  DEFAULT_GRID_COLUMNS,
  DEFAULT_GRID_ROWS,
  DEFAULT_INITIAL_COVERAGE,
  DEFAULT_SCALE_STEP,
  NO_INITIAL_COVERAGE,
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
  if (action && VALID_CROPPER_ACTIONS.has(action)) {
    return action;
  }

  return ACTION_MOVE;
}

export function getInitialCoverage(options: DataOptionsTypes.Data.CropperExtendedOptions): number {
  if (options.autoCrop === false) {
    return NO_INITIAL_COVERAGE;
  }

  return options.autoCropArea ?? DEFAULT_INITIAL_COVERAGE;
}

export function booleanAttribute(name: string, value: boolean): string {
  return value ? name : "";
}

export function slottableAttribute(value: boolean | null | undefined): string {
  return value === false ? `${CROPPER_ATTRIBUTES.SLOTTABLE}="${BOOLEAN_FALSE_VALUE}"` : "";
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
  const opts = options.resizeHandleOptions;
  return [
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      pickOptionOrDefault(opts?.hidden, options.resizeHandleHidden, false),
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.PLAIN, Boolean(opts?.plain)),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      pickOptionOrDefault(
        opts?.themeColor,
        options.resizeHandleThemeColor,
        CROPPER_DEFAULTS.HANDLE_THEME_COLOR,
      ),
    ),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts?.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
}

export function getResizeHandles(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  if (pickOption(options.selectionOptions?.resizable, options.cropBoxResizable) === false) {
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

export function pickOption<T>(
  primary: T | null | undefined,
  secondary: T | null | undefined,
): T | null | undefined {
  return primary ?? secondary;
}

export function pickOptionOrDefault<T>(
  primary: T | null | undefined,
  secondary: T | null | undefined,
  fallback: T,
): T {
  return pickOption(primary, secondary) ?? fallback;
}

function buildCanvasAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  const opts = options.canvasOptions ?? {};
  return joinAttributes([
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      pickOptionOrDefault(opts.hidden, options.canvasHidden, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.BACKGROUND,
      pickOptionOrDefault(opts.background, options.background, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.DISABLED,
      pickOptionOrDefault(opts.disabled, options.disabled, false),
    ),
    `${CROPPER_ATTRIBUTES.SCALE_STEP}="${pickOptionOrDefault(opts.scaleStep, options.wheelZoomRatio, DEFAULT_SCALE_STEP)}"`,
    stringAttribute(CROPPER_ATTRIBUTES.THEME_COLOR, opts.themeColor ?? options.canvasThemeColor),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts.shadowRootMode),
    slottableAttribute(opts.slottable),
  ]);
}

function buildImageTransformAttributes(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): string[] {
  const opts = options.imageOptions ?? {};
  return [
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      pickOptionOrDefault(opts.hidden, options.imageHidden, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ROTATABLE,
      pickOptionOrDefault(opts.rotatable, options.rotatable, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.SCALABLE,
      pickOptionOrDefault(opts.scalable, options.scalable, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.SKEWABLE,
      pickOptionOrDefault(opts.skewable, options.skewable, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.TRANSLATABLE,
      pickOptionOrDefault(opts.translatable, options.movable, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ZOOM_AROUND_CENTER,
      pickOptionOrDefault(opts.zoomAroundCenter, options.imageZoomAroundCenter, false),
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
  const themeColor = pickOptionOrDefault(
    opts.themeColor,
    options.handleThemeColor,
    CROPPER_DEFAULTS.HANDLE_THEME_COLOR,
  );
  return joinAttributes([
    `${CROPPER_ATTRIBUTES.ACTION}="${action}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      pickOptionOrDefault(opts.hidden, options.handleHidden, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.PLAIN,
      pickOptionOrDefault(opts.plain, options.handlePlain, true),
    ),
    stringAttribute(CROPPER_ATTRIBUTES.THEME_COLOR, themeColor),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts.slottable ?? false),
  ]);
}

export function resolveSelectionOptions(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
  selectionOpts: DataOptionsTypes.Data.CropperExtendedOptions["selectionOptions"],
): DataOptionsTypes.Data.CropperExtendedOptions {
  if (!selectionOpts) {
    return options;
  }

  return {
    ...options,
    selectionOptions: selectionOpts,
    gridOptions: selectionOpts.gridOptions ?? options.gridOptions,
    crosshairOptions: selectionOpts.crosshairOptions ?? options.crosshairOptions,
    moveHandleOptions: selectionOpts.moveHandleOptions ?? options.moveHandleOptions,
    resizeHandleOptions: selectionOpts.resizeHandleOptions ?? options.resizeHandleOptions,
  };
}

function buildSelectionGeometryAttributes(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
  selectionId: string,
): string[] {
  const opts = options.selectionOptions;
  return [
    `${CROPPER_ATTRIBUTES.ID}="${selectionId}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      pickOptionOrDefault(opts?.hidden, options.selectionHidden, options.autoCrop === false),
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
    numberAttribute(
      CROPPER_ATTRIBUTES.ASPECT_RATIO,
      pickOption(opts?.aspectRatio, options.aspectRatio),
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.BORDER_RADIUS,
      pickOption(opts?.borderRadius, options.selectionBorderRadius),
    ),
    numberAttribute(
      CROPPER_ATTRIBUTES.INITIAL_ASPECT_RATIO,
      pickOption(opts?.initialAspectRatio, options.initialAspectRatio),
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.MAX_INSET,
      pickOption(opts?.maxInset, options.selectionMaxInset),
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.MIN_INSET,
      pickOption(opts?.minInset, options.selectionMinInset),
    ),
  ];
}

function buildSelectionInteractionAttributes(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
): string[] {
  const opts = options.selectionOptions ?? {};
  return [
    booleanAttribute(
      CROPPER_ATTRIBUTES.MOVABLE,
      pickOptionOrDefault(opts.movable, options.cropBoxMovable, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.RESIZABLE,
      pickOptionOrDefault(opts.resizable, options.cropBoxResizable, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.RESIZE_AROUND_CENTER,
      pickOptionOrDefault(opts.resizeAroundCenter, options.selectionResizeAroundCenter, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ZOOMABLE,
      pickOptionOrDefault(opts.zoomable, options.zoomable, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ZOOM_AROUND_CENTER,
      pickOptionOrDefault(opts.zoomAroundCenter, options.selectionZoomAroundCenter, false),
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
      pickOptionOrDefault(opts.dynamic, options.selectionDynamic, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.LINKED,
      pickOptionOrDefault(opts.linked, options.selectionLinked, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.MULTIPLE,
      pickOptionOrDefault(opts.multiple, options.selectionMultiple, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.KEYBOARD,
      pickOptionOrDefault(opts.keyboard, options.keyboard, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.OUTLINED,
      pickOptionOrDefault(opts.outlined, options.outlined, false),
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.ACTIVE, opts.active ?? false),
    booleanAttribute(
      CROPPER_ATTRIBUTES.PRECISE,
      pickOptionOrDefault(opts.precise, options.selectionPrecise, false),
    ),
    stringAttribute(CROPPER_ATTRIBUTES.THEME_COLOR, opts.themeColor),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts.shadowRootMode),
    slottableAttribute(opts.slottable),
  ];
}

function buildSelectionAttributes(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
  selectionId: string,
): string {
  return joinAttributes([
    ...buildSelectionGeometryAttributes(options, selectionId),
    ...buildSelectionSizingAttributes(options),
    ...buildSelectionInteractionAttributes(options),
    ...buildSelectionFlagAttributes(options),
  ]);
}

function buildGridAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  const opts = options.gridOptions ?? {};
  return joinAttributes([
    `${CROPPER_ATTRIBUTES.ROLE}="${CROPPER_DEFAULTS.GRID_ROLE}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      pickOptionOrDefault(opts.hidden, options.gridHidden, false),
    ),
    `${CROPPER_ATTRIBUTES.ROWS}="${pickOptionOrDefault(opts.rows, options.gridRows, DEFAULT_GRID_ROWS)}"`,
    `${CROPPER_ATTRIBUTES.COLUMNS}="${pickOptionOrDefault(opts.columns, options.gridColumns, DEFAULT_GRID_COLUMNS)}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.BORDERED,
      pickOptionOrDefault(opts.bordered, options.gridBordered, true),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.COVERED,
      pickOptionOrDefault(opts.covered, options.gridCovered, true),
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      pickOption(opts.themeColor, options.gridThemeColor),
    ),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts.slottable ?? false),
  ]);
}

function buildCrosshairAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  const opts = options.crosshairOptions;
  return joinAttributes([
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      pickOptionOrDefault(opts?.hidden, options.crosshairHidden, false),
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.CENTERED,
      pickOptionOrDefault(opts?.centered, options.crosshairCentered, true),
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      pickOption(opts?.themeColor, options.crosshairThemeColor),
    ),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts?.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts?.slottable ?? false),
  ]);
}

function buildMoveHandleAttributes(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  const opts = options.moveHandleOptions;
  return joinAttributes([
    `${CROPPER_ATTRIBUTES.ACTION}="${getSelectionMoveAction(pickOption(opts?.action, options.moveHandleAction))}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      pickOptionOrDefault(opts?.hidden, options.moveHandleHidden, false),
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.PLAIN, Boolean(opts?.plain)),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      pickOptionOrDefault(
        opts?.themeColor,
        options.moveHandleThemeColor,
        CROPPER_DEFAULTS.MOVE_HANDLE_THEME_COLOR,
      ),
    ),
    stringAttribute(CROPPER_ATTRIBUTES.SHADOW_ROOT_MODE, opts?.shadowRootMode),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, opts?.slottable ?? false),
  ]);
}

function buildSelectionMarkup(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
  selectionId: string,
): string {
  return (
    `<${CROPPER_ELEMENT_TAGS.SELECTION} ${buildSelectionAttributes(options, selectionId)}>` +
    `${(options.guides ?? true) ? `<${CROPPER_ELEMENT_TAGS.GRID} ${buildGridAttributes(options)}></${CROPPER_ELEMENT_TAGS.GRID}>` : ""}` +
    `${(options.center ?? true) ? `<${CROPPER_ELEMENT_TAGS.CROSSHAIR} ${buildCrosshairAttributes(options)}></${CROPPER_ELEMENT_TAGS.CROSSHAIR}>` : ""}` +
    `${(options.highlight ?? true) ? `<${CROPPER_ELEMENT_TAGS.HANDLE} ${buildMoveHandleAttributes(options)}></${CROPPER_ELEMENT_TAGS.HANDLE}>` : ""}` +
    `${getResizeHandles(options)}` +
    `</${CROPPER_ELEMENT_TAGS.SELECTION}>`
  );
}

function buildSelectionsMarkup(
  options: DataOptionsTypes.Data.CropperExtendedOptions,
  instanceId?: string,
): string {
  const baseId = instanceId ?? options.correlationId ?? crypto.randomUUID();
  const selectionsOptions = options.selectionsOptions;

  if (selectionsOptions && selectionsOptions.length > 0) {
    return selectionsOptions
      .map((selectionOpts, index) => {
        const selectionId =
          index === 0
            ? `${CROPPER_DEFAULTS.SELECTION_ID_PREFIX}${baseId}`
            : `${CROPPER_DEFAULTS.SELECTION_ID_PREFIX}${baseId}-${index}`;

        return buildSelectionMarkup(resolveSelectionOptions(options, selectionOpts), selectionId);
      })
      .join("");
  }

  return buildSelectionMarkup(
    resolveSelectionOptions(options, options.selectionOptions),
    `${CROPPER_DEFAULTS.SELECTION_ID_PREFIX}${baseId}`,
  );
}

export function buildCropperTemplate(
  options: DataOptionsTypes.Data.CropperExtendedOptions | null | undefined,
  instanceId?: string,
): string {
  if (!options) {
    return DEFAULT_TEMPLATE;
  }

  return (
    `<${CROPPER_ELEMENT_TAGS.CANVAS} ${buildCanvasAttributes(options)}>` +
    `<${CROPPER_ELEMENT_TAGS.IMAGE} ${buildImageAttributes(options)}></${CROPPER_ELEMENT_TAGS.IMAGE}>` +
    `${(options.modal ?? true) ? `<${CROPPER_ELEMENT_TAGS.SHADE} ${buildShadeAttributes(options)}></${CROPPER_ELEMENT_TAGS.SHADE}>` : ""}` +
    `<${CROPPER_ELEMENT_TAGS.HANDLE} ${buildHandleAttributes(options)}></${CROPPER_ELEMENT_TAGS.HANDLE}>` +
    `${buildSelectionsMarkup(options, instanceId)}` +
    `</${CROPPER_ELEMENT_TAGS.CANVAS}>`
  );
}
