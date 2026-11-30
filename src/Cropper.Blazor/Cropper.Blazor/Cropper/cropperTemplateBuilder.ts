import { ACTION_MOVE, ACTION_NONE, ACTION_SELECT, DEFAULT_TEMPLATE } from "cropperjs";
import type { CropperBlazor as DataOptionsTypes } from "./types/data/cropper-extended-options";
import type { NullableNumber } from "./cropperJsInterop.types";

export function getCanvasAction(action: string | null | undefined) {
  if (action === "crop" || action === ACTION_SELECT) {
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

  return options.autoCropArea ?? 0.5;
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
      "hidden",
      options.resizeHandleOptions?.hidden ?? options.resizeHandleHidden ?? false,
    ),
    stringAttribute(
      "theme-color",
      options.resizeHandleOptions?.themeColor ??
        options.resizeHandleThemeColor ??
        "rgba(51, 153, 255, 0.5)",
    ),
    booleanAttribute("slottable", options.resizeHandleOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
}

export function getResizeHandles(options: DataOptionsTypes.Data.CropperExtendedOptions): string {
  if ((options.selectionOptions?.resizable ?? options.cropBoxResizable) === false) {
    return "";
  }

  return ["n", "e", "s", "w", "ne", "nw", "se", "sw"]
    .map(
      (action) =>
        `<cropper-handle action="${action}-resize" ${resizeHandleAttributes(options)}></cropper-handle>`,
    )
    .join("");
}

export function buildCropperTemplate(
  options: DataOptionsTypes.Data.CropperExtendedOptions | null | undefined,
): string {
  if (!options) {
    return DEFAULT_TEMPLATE;
  }

  const canvasAttributes = [
    booleanAttribute("hidden", options.canvasOptions?.hidden ?? options.canvasHidden ?? false),
    booleanAttribute("background", options.canvasOptions?.background ?? options.background ?? true),
    booleanAttribute("disabled", options.canvasOptions?.disabled ?? options.disabled ?? false),
    `scale-step="${options.canvasOptions?.scaleStep ?? options.wheelZoomRatio ?? 0.1}"`,
    stringAttribute("theme-color", options.canvasOptions?.themeColor ?? options.canvasThemeColor),
    booleanAttribute("slottable", options.canvasOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const imageAttributes = [
    booleanAttribute("hidden", options.imageOptions?.hidden ?? options.imageHidden ?? false),
    booleanAttribute("rotatable", options.imageOptions?.rotatable ?? options.rotatable ?? true),
    booleanAttribute("scalable", options.imageOptions?.scalable ?? options.scalable ?? true),
    booleanAttribute("skewable", options.imageOptions?.skewable ?? options.skewable ?? true),
    booleanAttribute("translatable", options.imageOptions?.translatable ?? options.movable ?? true),
    stringAttribute("initial-fit", options.imageOptions?.initialFit ?? options.imageInitialFit),
    stringAttribute("max-fit", options.imageOptions?.maxFit ?? options.imageMaxFit),
    stringAttribute("min-fit", options.imageOptions?.minFit ?? options.imageMinFit),
    stringAttribute("max-inset", options.imageOptions?.maxInset ?? options.imageMaxInset),
    stringAttribute("min-inset", options.imageOptions?.minInset ?? options.imageMinInset),
    booleanAttribute(
      "zoom-around-center",
      options.imageOptions?.zoomAroundCenter ?? options.imageZoomAroundCenter ?? false,
    ),
    stringAttribute("alt", options.imageOptions?.alt ?? options.imageAlt),
    booleanAttribute("slottable", options.imageOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const shadeAttributes = [
    booleanAttribute("hidden", options.shadeOptions?.hidden ?? options.shadeHidden ?? true),
    numberAttribute("x", options.shadeOptions?.x),
    numberAttribute("y", options.shadeOptions?.y),
    numberAttribute("width", options.shadeOptions?.width),
    numberAttribute("height", options.shadeOptions?.height),
    stringAttribute(
      "border-radius",
      options.shadeOptions?.borderRadius ?? options.shadeBorderRadius,
    ),
    stringAttribute("theme-color", options.shadeOptions?.themeColor ?? options.shadeThemeColor),
    booleanAttribute("slottable", options.shadeOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const handleAttributes = [
    `action="${getCanvasAction(options.handleOptions?.action ?? options.handleAction ?? options.dragMode)}"`,
    booleanAttribute("hidden", options.handleOptions?.hidden ?? options.handleHidden ?? false),
    booleanAttribute("plain", options.handleOptions?.plain ?? options.handlePlain ?? true),
    stringAttribute(
      "theme-color",
      options.handleOptions?.themeColor ?? options.handleThemeColor ?? "rgba(51, 153, 255, 0.5)",
    ),
    booleanAttribute("slottable", options.handleOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const selectionAttributes = [
    `id="cropper-selection-${options.correlationId ?? crypto.randomUUID()}"`,
    booleanAttribute(
      "hidden",
      options.selectionOptions?.hidden ?? options.selectionHidden ?? options.autoCrop === false,
    ),
    numberAttribute("x", options.selectionOptions?.x),
    numberAttribute("y", options.selectionOptions?.y),
    numberAttribute("width", options.selectionOptions?.width),
    numberAttribute("height", options.selectionOptions?.height),
    `initial-coverage="${options.selectionOptions?.initialCoverage ?? getInitialCoverage(options)}"`,
    numberAttribute("aspect-ratio", options.selectionOptions?.aspectRatio ?? options.aspectRatio),
    stringAttribute(
      "border-radius",
      options.selectionOptions?.borderRadius ?? options.selectionBorderRadius,
    ),
    numberAttribute(
      "initial-aspect-ratio",
      options.selectionOptions?.initialAspectRatio ?? options.initialAspectRatio,
    ),
    booleanAttribute(
      "dynamic",
      options.selectionOptions?.dynamic ?? options.selectionDynamic ?? false,
    ),
    booleanAttribute(
      "linked",
      options.selectionOptions?.linked ?? options.selectionLinked ?? false,
    ),
    stringAttribute("max-inset", options.selectionOptions?.maxInset ?? options.selectionMaxInset),
    stringAttribute("min-inset", options.selectionOptions?.minInset ?? options.selectionMinInset),
    booleanAttribute(
      "movable",
      options.selectionOptions?.movable ?? options.cropBoxMovable ?? true,
    ),
    booleanAttribute(
      "resizable",
      options.selectionOptions?.resizable ?? options.cropBoxResizable ?? true,
    ),
    booleanAttribute(
      "resize-around-center",
      options.selectionOptions?.resizeAroundCenter ?? options.selectionResizeAroundCenter ?? false,
    ),
    booleanAttribute("zoomable", options.selectionOptions?.zoomable ?? options.zoomable ?? false),
    booleanAttribute(
      "zoom-around-center",
      options.selectionOptions?.zoomAroundCenter ?? options.selectionZoomAroundCenter ?? false,
    ),
    booleanAttribute(
      "multiple",
      options.selectionOptions?.multiple ?? options.selectionMultiple ?? false,
    ),
    booleanAttribute("keyboard", options.selectionOptions?.keyboard ?? options.keyboard ?? false),
    booleanAttribute("outlined", options.selectionOptions?.outlined ?? options.outlined ?? false),
    booleanAttribute(
      "precise",
      options.selectionOptions?.precise ?? options.selectionPrecise ?? false,
    ),
    booleanAttribute("slottable", options.selectionOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const gridAttributes = [
    'role="grid"',
    booleanAttribute("hidden", options.gridOptions?.hidden ?? options.gridHidden ?? false),
    `rows="${options.gridOptions?.rows ?? options.gridRows ?? 3}"`,
    `columns="${options.gridOptions?.columns ?? options.gridColumns ?? 3}"`,
    booleanAttribute("bordered", options.gridOptions?.bordered ?? options.gridBordered ?? true),
    booleanAttribute("covered", options.gridOptions?.covered ?? options.gridCovered ?? true),
    stringAttribute("theme-color", options.gridOptions?.themeColor ?? options.gridThemeColor),
    booleanAttribute("slottable", options.gridOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const crosshairAttributes = [
    booleanAttribute(
      "hidden",
      options.crosshairOptions?.hidden ?? options.crosshairHidden ?? false,
    ),
    booleanAttribute(
      "centered",
      options.crosshairOptions?.centered ?? options.crosshairCentered ?? true,
    ),
    stringAttribute(
      "theme-color",
      options.crosshairOptions?.themeColor ?? options.crosshairThemeColor,
    ),
    booleanAttribute("slottable", options.crosshairOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");
  const moveHandleAttributes = [
    `action="${getSelectionMoveAction(options.moveHandleOptions?.action ?? options.moveHandleAction)}"`,
    booleanAttribute(
      "hidden",
      options.moveHandleOptions?.hidden ?? options.moveHandleHidden ?? false,
    ),
    stringAttribute(
      "theme-color",
      options.moveHandleOptions?.themeColor ??
        options.moveHandleThemeColor ??
        "rgba(255, 255, 255, 0.35)",
    ),
    booleanAttribute("slottable", options.moveHandleOptions?.slottable ?? false),
  ]
    .filter(Boolean)
    .join(" ");

  return (
    `<cropper-canvas ${canvasAttributes}>` +
    `<cropper-image ${imageAttributes}></cropper-image>` +
    `${(options.modal ?? true) ? `<cropper-shade ${shadeAttributes}></cropper-shade>` : ""}` +
    `<cropper-handle ${handleAttributes}></cropper-handle>` +
    `<cropper-selection ${selectionAttributes}>` +
    `${(options.guides ?? true) ? `<cropper-grid ${gridAttributes}></cropper-grid>` : ""}` +
    `${(options.center ?? true) ? `<cropper-crosshair ${crosshairAttributes}></cropper-crosshair>` : ""}` +
    `${(options.highlight ?? true) ? `<cropper-handle ${moveHandleAttributes}></cropper-handle>` : ""}` +
    `${getResizeHandles(options)}` +
    "</cropper-selection>" +
    "</cropper-canvas>"
  );
}
