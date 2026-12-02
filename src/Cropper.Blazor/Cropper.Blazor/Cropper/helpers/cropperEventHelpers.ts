import { ACTION_NONE, ACTION_SCALE } from "cropperjs";
import {
  CROPPER_DOM_EVENTS,
  CROPPER_LEGACY_EVENTS,
  DEGREES_IN_HALF_CIRCLE,
  MATRIX_2D_INDEX,
} from "../constants/cropperInteropConstants";
import type { CropperBlazor as DataEventTypes } from "../types/data/cropper-event-data";
import type {
  LegacyCroppedCanvasOptions,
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

export function getNumericStyleValue(value: string): number {
  const parsedValue = Number.parseFloat(value);

  return Number.isFinite(parsedValue) ? parsedValue : 0;
}

export function getRotationInDegrees(transform: number[]): number {
  return (
    Math.atan2(transform[MATRIX_2D_INDEX.SKEW_Y], transform[MATRIX_2D_INDEX.SCALE_X]) *
    (DEGREES_IN_HALF_CIRCLE / Math.PI)
  );
}

export function roundNumericProperties<T extends Record<string, unknown>>(data: T): T {
  const mutableData = data as Record<string, unknown>;

  for (const key of Object.keys(mutableData)) {
    if (typeof mutableData[key] === "number") {
      mutableData[key] = Math.round(mutableData[key] as number);
    }
  }

  return data;
}

export function getCropperSelectionCanvasOptions(options: LegacyCroppedCanvasOptions = {}) {
  const width = clamp(options.width ?? undefined, options.minWidth, options.maxWidth);
  const height = clamp(options.height ?? undefined, options.minHeight, options.maxHeight);

  return {
    width,
    height,
    beforeDraw: (context: CanvasRenderingContext2D, canvas: HTMLCanvasElement) => {
      if (options.fillColor) {
        context.fillStyle = options.fillColor;
        context.fillRect(0, 0, canvas.width, canvas.height);
      }

      if (options.imageSmoothingEnabled !== undefined && options.imageSmoothingEnabled !== null) {
        context.imageSmoothingEnabled = options.imageSmoothingEnabled;
      }

      if (options.imageSmoothingQuality) {
        context.imageSmoothingQuality = options.imageSmoothingQuality;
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
    "PointerEvent" in window && originalEvent instanceof PointerEvent ? originalEvent : null;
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

export function getJSEventData(
  instance: Event | CustomEvent,
  correlationId: string | undefined,
  detail?: DataEventTypes.Data.CropperEventDataJS,
): DataEventTypes.Data.CropperJSEventData {
  const legacyEvent = instance as unknown as LegacyEventProperties;

  return {
    isTrusted: instance.isTrusted,
    detail: detail ?? getJSEventDataDetail(instance),
    type: getLegacyEventName(instance),
    eventPhase: instance.eventPhase,
    bubbles: instance.bubbles,
    cancelable: instance.cancelable,
    defaultPrevented: instance.defaultPrevented,
    composed: instance.composed,
    timeStamp: instance.timeStamp,
    returnValue: legacyEvent.returnValue,
    cancelBubble: legacyEvent.cancelBubble,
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
    eventPhase: 0,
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
