import { ACTION_NONE, ACTION_SCALE, OBJECT_FIT_CONTAIN, OBJECT_FIT_COVER } from "cropperjs";
import type { CropperCanvas, CropperHandle, CropperImage, CropperSelection } from "cropperjs";
import {
  CANVAS_ORIGIN,
  CENTER_DIVISOR,
  CROPPER_DOM_EVENTS,
  CROPPER_ELEMENT_TAGS,
  CROPPER_LEGACY_EVENTS,
  CROPPER_SELECTORS,
  DEFAULT_ROTATION_ANGLE,
  DEGREES_IN_HALF_CIRCLE,
  DOM_PROPERTY_NAMES,
  EVENT_PHASE_NONE,
  FULL_CIRCLE_RADIANS,
  IDENTITY_SCALE,
  JS_TYPES,
  MATRIX_2D_INDEX,
  MIN_PIXEL_DIMENSION,
  RADIAN_START,
} from "../constants/cropperInteropConstants";
import type { CropperBlazor as DataEventTypes } from "../types/data/cropper-event-data";
import type {
  CroppedCanvasExportOptions,
  NullableNumber,
  SanitizedOriginalEvent,
} from "../cropperJsInterop.types";

export function clamp(
  value: number | undefined,
  min?: NullableNumber,
  max?: NullableNumber,
): number | undefined {
  if (value === undefined) {
    return value;
  }
  let result = value;
  if (min !== undefined && min !== null) {
    result = Math.max(result, min);
  }
  if (max !== undefined && max !== null) {
    result = Math.min(result, max);
  }
  return result;
}

export function invokeWithOptionalPivot<TValue, TResult>(
  fn: (value: TValue, x?: number, y?: number) => TResult,
  value: TValue,
  x?: NullableNumber,
  y?: NullableNumber,
): TResult {
  const hasPivot = (x !== undefined && x !== null) || (y !== undefined && y !== null);
  return hasPivot ? fn(value, x ?? undefined, y ?? undefined) : fn(value);
}

export function invokeWithOptionalSecondArg<TFirst, TResult>(
  fn: (first: TFirst, second?: number) => TResult,
  first: TFirst,
  second?: NullableNumber,
): TResult {
  return second === undefined || second === null ? fn(first) : fn(first, second);
}

export function applyRotationScaleTransform(
  image: CropperImage,
  transform: number[],
  degrees: number,
  scaleX: number,
  scaleY: number,
) {
  const radians = (degrees * Math.PI) / DEGREES_IN_HALF_CIRCLE;
  return image.$setTransform(
    Math.cos(radians) * scaleX,
    Math.sin(radians) * scaleX,
    -Math.sin(radians) * scaleY,
    Math.cos(radians) * scaleY,
    transform[MATRIX_2D_INDEX.TRANSLATE_X],
    transform[MATRIX_2D_INDEX.TRANSLATE_Y],
  );
}

export function getElementOffset(element: Element): { left: number; top: number } {
  const bounds = element.getBoundingClientRect();

  return {
    left: bounds.left + window.scrollX,
    top: bounds.top + window.scrollY,
  };
}

export function getNumericStyleValue(value: string): number {
  const parsedValue = Number.parseFloat(value);

  return Number.isFinite(parsedValue) ? parsedValue : 0;
}

export function getRotationInDegrees(transform: number[]): number {
  const degrees =
    Math.atan2(-transform[MATRIX_2D_INDEX.SKEW_X], transform[MATRIX_2D_INDEX.SCALE_Y]) *
    (DEGREES_IN_HALF_CIRCLE / Math.PI);

  return degrees === 0 ? 0 : degrees;
}

export function extractTransformScales(transform: number[]): { scaleX: number; scaleY: number } {
  const a = transform[MATRIX_2D_INDEX.SCALE_X];
  const b = transform[MATRIX_2D_INDEX.SKEW_Y];
  const c = transform[MATRIX_2D_INDEX.SKEW_X];
  const d = transform[MATRIX_2D_INDEX.SCALE_Y];
  const rawScaleX = Math.hypot(a, b) || IDENTITY_SCALE;
  const scaleX = a * d - b * c < 0 ? -rawScaleX : rawScaleX;
  const scaleY = Math.hypot(c, d) || IDENTITY_SCALE;

  return { scaleX, scaleY };
}

export function roundNumericProperties<T extends Record<string, unknown>>(data: T): T {
  const mutableData = data as Record<string, unknown>;

  for (const key of Object.keys(mutableData)) {
    if (typeof mutableData[key] === JS_TYPES.NUMBER) {
      mutableData[key] = Math.round(mutableData[key] as number);
    }
  }

  return data;
}

export interface CropperCanvasDimensionSource {
  image?: {
    $getTransform?: () => number[];
  };
  selection?: {
    width: number;
    height: number;
  };
}

export function isFiniteNumber(value: NullableNumber | undefined): value is number {
  return typeof value === JS_TYPES.NUMBER && Number.isFinite(value);
}

export function isPositiveFiniteNumber(value: NullableNumber | undefined): value is number {
  return isFiniteNumber(value) && value > 0;
}

export function applySelectionAspectRatio(
  selection: CropperSelection,
  aspectRatio: number,
): number {
  const normalizedRatio = isPositiveFiniteNumber(aspectRatio) ? aspectRatio : Number.NaN;

  selection.aspectRatio = normalizedRatio;

  if (Number.isNaN(normalizedRatio)) {
    selection.initialAspectRatio = Number.NaN;
  }

  return normalizedRatio;
}

export function fromCropperZoomScale(scale: number): number {
  return scale < 0 ? 1 / (1 - scale) : 1 + scale;
}

export function toCropperZoomScale(factor: number): number {
  return factor >= 1 ? factor - 1 : 1 - 1 / factor;
}

export function isZoomableStaticSelectionTarget(relatedEvent: Event | null | undefined): boolean {
  if (!(relatedEvent?.target instanceof Element)) {
    return false;
  }

  const selection = relatedEvent.target.closest(
    CROPPER_ELEMENT_TAGS.SELECTION,
  ) as CropperSelection | null;

  return Boolean(selection && selection.zoomable && !selection.dynamic);
}

export function findCanvasHandle(canvas: CropperCanvas): CropperHandle | null {
  return (
    canvas.querySelector<CropperHandle>(CROPPER_SELECTORS.CANVAS_DIRECT_HANDLE) ??
    canvas.querySelector<CropperHandle>(CROPPER_SELECTORS.PLAIN_HANDLE)
  );
}

export function getAdjustedSizes(
  aspectRatio: number,
  width: NullableNumber | undefined,
  height: NullableNumber | undefined,
  mode: typeof OBJECT_FIT_CONTAIN | typeof OBJECT_FIT_COVER,
): { width: number; height: number } {
  const hasWidth = isPositiveFiniteNumber(width);
  const hasHeight = isPositiveFiniteNumber(height);
  if (hasWidth && hasHeight) {
    const adjustedWidth = height * aspectRatio;
    const adjustByWidth =
      mode === OBJECT_FIT_CONTAIN ? adjustedWidth > width : adjustedWidth < width;
    return adjustByWidth
      ? { width, height: width / aspectRatio }
      : { width: adjustedWidth, height };
  }
  if (hasWidth) {
    return { width, height: width / aspectRatio };
  }
  return { width: (height as number) * aspectRatio, height: height as number };
}

function clampProportionalBounds(
  width: number,
  height: number,
  aspectRatio: number,
  options: CroppedCanvasExportOptions,
): { width: number; height: number } {
  let nextWidth = width;
  let nextHeight = height;
  if (isPositiveFiniteNumber(options.minWidth) || isPositiveFiniteNumber(options.minHeight)) {
    const minSizes = getAdjustedSizes(
      aspectRatio,
      options.minWidth,
      options.minHeight,
      OBJECT_FIT_COVER,
    );
    nextWidth = Math.max(minSizes.width, nextWidth);
    nextHeight = Math.max(minSizes.height, nextHeight);
  }
  if (isPositiveFiniteNumber(options.maxWidth) || isPositiveFiniteNumber(options.maxHeight)) {
    const maxSizes = getAdjustedSizes(
      aspectRatio,
      options.maxWidth,
      options.maxHeight,
      OBJECT_FIT_CONTAIN,
    );
    nextWidth = Math.min(maxSizes.width, nextWidth);
    nextHeight = Math.min(maxSizes.height, nextHeight);
  }
  return {
    width: Math.max(MIN_PIXEL_DIMENSION, Math.round(nextWidth)),
    height: Math.max(MIN_PIXEL_DIMENSION, Math.round(nextHeight)),
  };
}

function resolveCanvasDimensions(
  options: CroppedCanvasExportOptions,
  source?: CropperCanvasDimensionSource,
): { width?: number; height?: number } {
  const hasExplicitSize =
    isPositiveFiniteNumber(options.width) || isPositiveFiniteNumber(options.height);
  const selection = source?.selection;
  if (!selection || selection.width <= 0 || selection.height <= 0) {
    return {
      width: clamp(
        isPositiveFiniteNumber(options.width) ? options.width : undefined,
        options.minWidth,
        options.maxWidth,
      ),
      height: clamp(
        isPositiveFiniteNumber(options.height) ? options.height : undefined,
        options.minHeight,
        options.maxHeight,
      ),
    };
  }
  const aspectRatio = selection.width / selection.height;
  if (hasExplicitSize) {
    const target = getAdjustedSizes(aspectRatio, options.width, options.height, OBJECT_FIT_CONTAIN);
    return clampProportionalBounds(target.width, target.height, aspectRatio, options);
  }
  const transform = source?.image?.$getTransform?.();
  if (!transform) {
    return { width: undefined, height: undefined };
  }
  const scaleX = Math.hypot(transform[MATRIX_2D_INDEX.SCALE_X], transform[MATRIX_2D_INDEX.SKEW_Y]);
  const scaleY = Math.hypot(transform[MATRIX_2D_INDEX.SKEW_X], transform[MATRIX_2D_INDEX.SCALE_Y]);
  const effectiveScale = Math.min(scaleX, scaleY);
  if (effectiveScale <= 0) {
    return { width: undefined, height: undefined };
  }
  return clampProportionalBounds(
    selection.width / effectiveScale,
    selection.height / effectiveScale,
    aspectRatio,
    options,
  );
}

export function getCropperSelectionCanvasOptions(
  options?: CroppedCanvasExportOptions | null,
  source?: CropperCanvasDimensionSource,
) {
  const safeOptions = options ?? {};
  const { width, height } = resolveCanvasDimensions(safeOptions, source);
  return {
    width,
    height,
    beforeDraw: (context: CanvasRenderingContext2D, canvas: HTMLCanvasElement) => {
      if (safeOptions.rounded) {
        const halfWidth = canvas.width / CENTER_DIVISOR;
        const halfHeight = canvas.height / CENTER_DIVISOR;
        context.beginPath();
        context.ellipse(
          halfWidth,
          halfHeight,
          halfWidth,
          halfHeight,
          DEFAULT_ROTATION_ANGLE,
          RADIAN_START,
          FULL_CIRCLE_RADIANS,
        );
        context.clip();
      }
      if (safeOptions.fillColor) {
        context.fillStyle = safeOptions.fillColor;
        context.fillRect(CANVAS_ORIGIN, CANVAS_ORIGIN, canvas.width, canvas.height);
      }
      if (
        safeOptions.imageSmoothingEnabled !== undefined &&
        safeOptions.imageSmoothingEnabled !== null
      ) {
        context.imageSmoothingEnabled = safeOptions.imageSmoothingEnabled;
      }
      if (safeOptions.imageSmoothingQuality) {
        context.imageSmoothingQuality = safeOptions.imageSmoothingQuality;
      }
    },
  };
}

export function getSyntheticEvent(type: string): Event {
  return new CustomEvent(type, {
    bubbles: true,
    cancelable: true,
    detail: { action: ACTION_NONE },
  });
}

export function getSyntheticSelectionChangeEvent(selection: CropperSelection): CustomEvent {
  return new CustomEvent(CROPPER_DOM_EVENTS.CHANGE, {
    bubbles: true,
    cancelable: true,
    detail: {
      x: selection.x,
      y: selection.y,
      width: selection.width,
      height: selection.height,
    },
  });
}

export function getLegacyEventName(instance: Event | CustomEvent): string {
  switch (instance.type) {
    case CROPPER_DOM_EVENTS.ACTION_START:
      return CROPPER_LEGACY_EVENTS.CROP_START;
    case CROPPER_DOM_EVENTS.ACTION_MOVE:
      return CROPPER_LEGACY_EVENTS.CROP_MOVE;
    case CROPPER_DOM_EVENTS.ACTION_END:
      return CROPPER_LEGACY_EVENTS.CROP_END;
    case CROPPER_DOM_EVENTS.ACTION:
      return (instance as CustomEvent).detail?.action === ACTION_SCALE
        ? CROPPER_LEGACY_EVENTS.ZOOM
        : CROPPER_LEGACY_EVENTS.CROP;
    case CROPPER_DOM_EVENTS.CHANGE:
      return CROPPER_LEGACY_EVENTS.CROP;
    default:
      return instance.type;
  }
}

function getMouseEventFields(mouseEvent: MouseEvent | null) {
  return {
    button: mouseEvent?.button,
    buttons: mouseEvent?.buttons,
    clientX: mouseEvent?.clientX,
    clientY: mouseEvent?.clientY,
    pageX: mouseEvent?.pageX,
    pageY: mouseEvent?.pageY,
    shiftKey: mouseEvent?.shiftKey,
  };
}

export function getSanitizedOriginalEvent(
  originalEvent: Event | null | undefined,
): SanitizedOriginalEvent | null {
  if (!originalEvent) {
    return null;
  }

  const mouseEvent = originalEvent instanceof MouseEvent ? originalEvent : null;
  const pointerEvent =
    DOM_PROPERTY_NAMES.POINTER_EVENT in window && originalEvent instanceof PointerEvent
      ? originalEvent
      : null;
  const wheelEvent = originalEvent instanceof WheelEvent ? originalEvent : null;

  return {
    ...getMouseEventFields(mouseEvent),
    deltaX: wheelEvent?.deltaX,
    deltaY: wheelEvent?.deltaY,
    pointerType: pointerEvent?.pointerType,
    type: originalEvent.type,
  };
}

export function getJSEventDataDetail(
  instance: Event | CustomEvent,
): DataEventTypes.Data.CropperEventDataJS {
  const detail = (instance as CustomEvent).detail;
  const originalEvent = detail?.relatedEvent ?? detail?.originalEvent;

  if (detail?.action === ACTION_SCALE) {
    return {
      oldRatio: detail.oldRatio ?? detail.ratio ?? 0,
      ratio: detail.ratio ?? detail.scale ?? 0,
      originalEvent: getSanitizedOriginalEvent(originalEvent),
    };
  }

  return {
    action: detail?.action ?? ACTION_NONE,
    originalEvent: getSanitizedOriginalEvent(originalEvent),
  };
}

interface LegacyEventProperties {
  readonly returnValue: boolean;
  readonly cancelBubble: boolean;
}

export interface SerializedBaseEvent {
  isTrusted: boolean;
  eventPhase: number;
  bubbles: boolean;
  cancelable: boolean;
  defaultPrevented: boolean;
  composed: boolean;
  timeStamp: number;
  returnValue: boolean;
  cancelBubble: boolean;
}

export function serializeBaseEvent(instance: Event | CustomEvent): SerializedBaseEvent {
  const legacyEvent = instance as unknown as LegacyEventProperties;

  return {
    isTrusted: instance.isTrusted,
    eventPhase: instance.eventPhase,
    bubbles: instance.bubbles,
    cancelable: instance.cancelable,
    defaultPrevented: instance.defaultPrevented,
    composed: instance.composed,
    timeStamp: instance.timeStamp,
    returnValue: legacyEvent.returnValue,
    cancelBubble: legacyEvent.cancelBubble,
  };
}

export function getJSEventData(
  instance: Event | CustomEvent,
  correlationId: string | undefined,
  detail?: DataEventTypes.Data.CropperEventDataJS,
): DataEventTypes.Data.CropperJSEventData {
  return {
    ...serializeBaseEvent(instance),
    detail: detail ?? getJSEventDataDetail(instance),
    type: getLegacyEventName(instance),
    correlationId,
  };
}

export function getSyntheticJSEventData(
  type: string,
  correlationId: string | undefined,
): DataEventTypes.Data.CropperJSEventData {
  return {
    isTrusted: true,
    detail: { action: ACTION_NONE, originalEvent: null },
    type,
    eventPhase: EVENT_PHASE_NONE,
    bubbles: false,
    cancelable: false,
    defaultPrevented: false,
    composed: false,
    timeStamp: Date.now(),
    returnValue: true,
    cancelBubble: false,
    correlationId,
  };
}

function hasCanvasDimensionBounds(options?: CroppedCanvasExportOptions | null): boolean {
  if (!options || isPositiveFiniteNumber(options.width) || isPositiveFiniteNumber(options.height)) {
    return false;
  }

  return (
    isPositiveFiniteNumber(options.minWidth) ||
    isPositiveFiniteNumber(options.maxWidth) ||
    isPositiveFiniteNumber(options.minHeight) ||
    isPositiveFiniteNumber(options.maxHeight)
  );
}

export function getCanvasToCanvasOptions(
  canvas: CropperCanvas,
  options?: CroppedCanvasExportOptions | null,
): Record<string, unknown> {
  if (hasCanvasDimensionBounds(options)) {
    const bounds = canvas.getBoundingClientRect();

    if (bounds.width > 0 && bounds.height > 0) {
      return getCropperSelectionCanvasOptions(
        {
          ...options,
          width: bounds.width,
          height: bounds.height,
        },
        { selection: { width: bounds.width, height: bounds.height } },
      );
    }
  }

  return getCropperSelectionCanvasOptions(options);
}
