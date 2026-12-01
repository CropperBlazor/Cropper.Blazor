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
} from "../constants/cropperInteropConstants";
import type { CropperBlazor as DataOptionsTypes } from "../types/data/cropper-extended-options";
import type { NullableNumber } from "../cropperJsInterop.types";

export function getCanvasAction(action: string | null | undefined) {
  if (action === CROPPER_DEFAULTS.LEGACY_CROP_ACTION || action === ACTION_SELECT) {
    return ACTION_SELECT;
  }

  if (action === ACTION_MOVE) {
    return ACTION_MOVE;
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

export function buildCropperTemplate(
  options: DataOptionsTypes.Data.CropperExtendedOptions | null | undefined,
): string {
  if (!options) {
    return DEFAULT_TEMPLATE;
  }

  const canvasAttributes = [
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      options.canvasOptions?.hidden ?? options.canvasHidden ?? false,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.BACKGROUND,
      options.canvasOptions?.background ?? options.background ?? true,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.DISABLED,
      options.canvasOptions?.disabled ?? options.disabled ?? false,
    ),
    `${CROPPER_ATTRIBUTES.SCALE_STEP}="${options.canvasOptions?.scaleStep ?? options.wheelZoomRatio ?? DEFAULT_SCALE_STEP}"`,
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      options.canvasOptions?.themeColor ?? options.canvasThemeColor,
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, options.canvasOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const imageAttributes = [
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      options.imageOptions?.hidden ?? options.imageHidden ?? false,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ROTATABLE,
      options.imageOptions?.rotatable ?? options.rotatable ?? true,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.SCALABLE,
      options.imageOptions?.scalable ?? options.scalable ?? true,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.SKEWABLE,
      options.imageOptions?.skewable ?? options.skewable ?? true,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.TRANSLATABLE,
      options.imageOptions?.translatable ?? options.movable ?? true,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.INITIAL_FIT,
      options.imageOptions?.initialFit ?? options.imageInitialFit,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.MAX_FIT,
      options.imageOptions?.maxFit ?? options.imageMaxFit,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.MIN_FIT,
      options.imageOptions?.minFit ?? options.imageMinFit,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.MAX_INSET,
      options.imageOptions?.maxInset ?? options.imageMaxInset,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.MIN_INSET,
      options.imageOptions?.minInset ?? options.imageMinInset,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ZOOM_AROUND_CENTER,
      options.imageOptions?.zoomAroundCenter ?? options.imageZoomAroundCenter ?? false,
    ),
    stringAttribute(CROPPER_ATTRIBUTES.ALT, options.imageOptions?.alt ?? options.imageAlt),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, options.imageOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const shadeAttributes = [
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      options.shadeOptions?.hidden ?? options.shadeHidden ?? true,
    ),
    numberAttribute(CROPPER_ATTRIBUTES.X, options.shadeOptions?.x),
    numberAttribute(CROPPER_ATTRIBUTES.Y, options.shadeOptions?.y),
    numberAttribute(CROPPER_ATTRIBUTES.WIDTH, options.shadeOptions?.width),
    numberAttribute(CROPPER_ATTRIBUTES.HEIGHT, options.shadeOptions?.height),
    stringAttribute(
      CROPPER_ATTRIBUTES.BORDER_RADIUS,
      options.shadeOptions?.borderRadius ?? options.shadeBorderRadius,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      options.shadeOptions?.themeColor ?? options.shadeThemeColor,
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, options.shadeOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const handleAttributes = [
    `${CROPPER_ATTRIBUTES.ACTION}="${getCanvasAction(options.handleOptions?.action ?? options.handleAction ?? options.dragMode)}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      options.handleOptions?.hidden ?? options.handleHidden ?? false,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.PLAIN,
      options.handleOptions?.plain ?? options.handlePlain ?? true,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      options.handleOptions?.themeColor ??
        options.handleThemeColor ??
        CROPPER_DEFAULTS.HANDLE_THEME_COLOR,
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, options.handleOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const selectionAttributes = [
    `${CROPPER_ATTRIBUTES.ID}="${CROPPER_DEFAULTS.SELECTION_ID_PREFIX}${options.correlationId ?? crypto.randomUUID()}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      options.selectionOptions?.hidden ?? options.selectionHidden ?? options.autoCrop === false,
    ),
    numberAttribute(CROPPER_ATTRIBUTES.X, options.selectionOptions?.x),
    numberAttribute(CROPPER_ATTRIBUTES.Y, options.selectionOptions?.y),
    numberAttribute(CROPPER_ATTRIBUTES.WIDTH, options.selectionOptions?.width),
    numberAttribute(CROPPER_ATTRIBUTES.HEIGHT, options.selectionOptions?.height),
    `${CROPPER_ATTRIBUTES.INITIAL_COVERAGE}="${options.selectionOptions?.initialCoverage ?? getInitialCoverage(options)}"`,
    numberAttribute(
      CROPPER_ATTRIBUTES.ASPECT_RATIO,
      options.selectionOptions?.aspectRatio ?? options.aspectRatio,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.BORDER_RADIUS,
      options.selectionOptions?.borderRadius ?? options.selectionBorderRadius,
    ),
    numberAttribute(
      CROPPER_ATTRIBUTES.INITIAL_ASPECT_RATIO,
      options.selectionOptions?.initialAspectRatio ?? options.initialAspectRatio,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.DYNAMIC,
      options.selectionOptions?.dynamic ?? options.selectionDynamic ?? false,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.LINKED,
      options.selectionOptions?.linked ?? options.selectionLinked ?? false,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.MAX_INSET,
      options.selectionOptions?.maxInset ?? options.selectionMaxInset,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.MIN_INSET,
      options.selectionOptions?.minInset ?? options.selectionMinInset,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.MOVABLE,
      options.selectionOptions?.movable ?? options.cropBoxMovable ?? true,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.RESIZABLE,
      options.selectionOptions?.resizable ?? options.cropBoxResizable ?? true,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.RESIZE_AROUND_CENTER,
      options.selectionOptions?.resizeAroundCenter ?? options.selectionResizeAroundCenter ?? false,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ZOOMABLE,
      options.selectionOptions?.zoomable ?? options.zoomable ?? false,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.ZOOM_AROUND_CENTER,
      options.selectionOptions?.zoomAroundCenter ?? options.selectionZoomAroundCenter ?? false,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.MULTIPLE,
      options.selectionOptions?.multiple ?? options.selectionMultiple ?? false,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.KEYBOARD,
      options.selectionOptions?.keyboard ?? options.keyboard ?? false,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.OUTLINED,
      options.selectionOptions?.outlined ?? options.outlined ?? false,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.PRECISE,
      options.selectionOptions?.precise ?? options.selectionPrecise ?? false,
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, options.selectionOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const gridAttributes = [
    `${CROPPER_ATTRIBUTES.ROLE}="${CROPPER_DEFAULTS.GRID_ROLE}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      options.gridOptions?.hidden ?? options.gridHidden ?? false,
    ),
    `${CROPPER_ATTRIBUTES.ROWS}="${options.gridOptions?.rows ?? options.gridRows ?? DEFAULT_GRID_ROWS}"`,
    `${CROPPER_ATTRIBUTES.COLUMNS}="${options.gridOptions?.columns ?? options.gridColumns ?? DEFAULT_GRID_COLUMNS}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.BORDERED,
      options.gridOptions?.bordered ?? options.gridBordered ?? true,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.COVERED,
      options.gridOptions?.covered ?? options.gridCovered ?? true,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      options.gridOptions?.themeColor ?? options.gridThemeColor,
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, options.gridOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const crosshairAttributes = [
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      options.crosshairOptions?.hidden ?? options.crosshairHidden ?? false,
    ),
    booleanAttribute(
      CROPPER_ATTRIBUTES.CENTERED,
      options.crosshairOptions?.centered ?? options.crosshairCentered ?? true,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      options.crosshairOptions?.themeColor ?? options.crosshairThemeColor,
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, options.crosshairOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const moveHandleAttributes = [
    `${CROPPER_ATTRIBUTES.ACTION}="${getSelectionMoveAction(options.moveHandleOptions?.action ?? options.moveHandleAction)}"`,
    booleanAttribute(
      CROPPER_ATTRIBUTES.HIDDEN,
      options.moveHandleOptions?.hidden ?? options.moveHandleHidden ?? false,
    ),
    stringAttribute(
      CROPPER_ATTRIBUTES.THEME_COLOR,
      options.moveHandleOptions?.themeColor ??
        options.moveHandleThemeColor ??
        CROPPER_DEFAULTS.MOVE_HANDLE_THEME_COLOR,
    ),
    booleanAttribute(CROPPER_ATTRIBUTES.SLOTTABLE, options.moveHandleOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");

  return (
    `<${CROPPER_ELEMENT_TAGS.CANVAS} ${canvasAttributes}>` +
    `<${CROPPER_ELEMENT_TAGS.IMAGE} ${imageAttributes}></${CROPPER_ELEMENT_TAGS.IMAGE}>` +
    `${(options.modal ?? true) ? `<${CROPPER_ELEMENT_TAGS.SHADE} ${shadeAttributes}></${CROPPER_ELEMENT_TAGS.SHADE}>` : ""}` +
    `<${CROPPER_ELEMENT_TAGS.HANDLE} ${handleAttributes}></${CROPPER_ELEMENT_TAGS.HANDLE}>` +
    `<${CROPPER_ELEMENT_TAGS.SELECTION} ${selectionAttributes}>` +
    `${(options.guides ?? true) ? `<${CROPPER_ELEMENT_TAGS.GRID} ${gridAttributes}></${CROPPER_ELEMENT_TAGS.GRID}>` : ""}` +
    `${(options.center ?? true) ? `<${CROPPER_ELEMENT_TAGS.CROSSHAIR} ${crosshairAttributes}></${CROPPER_ELEMENT_TAGS.CROSSHAIR}>` : ""}` +
    `${(options.highlight ?? true) ? `<${CROPPER_ELEMENT_TAGS.HANDLE} ${moveHandleAttributes}></${CROPPER_ELEMENT_TAGS.HANDLE}>` : ""}` +
    `${getResizeHandles(options)}` +
    `</${CROPPER_ELEMENT_TAGS.SELECTION}>` +
    `</${CROPPER_ELEMENT_TAGS.CANVAS}>`
  );
}
