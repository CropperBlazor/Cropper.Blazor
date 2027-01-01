import { ACTION_MOVE, ACTION_NONE, ACTION_SELECT } from "cropperjs";
import {
  BOOLEAN_FALSE_VALUE,
  CROPPER_ATTRIBUTES,
  CROPPER_DEFAULTS,
  VALID_CROPPER_ACTIONS,
} from "../constants/cropperDomConstants";
import { DEFAULT_INITIAL_COVERAGE, NO_INITIAL_COVERAGE } from "../constants/cropperMathConstants";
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

export function joinAttributes(attributes: string[]): string {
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
