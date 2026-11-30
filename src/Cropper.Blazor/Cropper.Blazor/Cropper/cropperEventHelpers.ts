import { ACTION_NONE, ACTION_SCALE } from "cropperjs";
import type { CropperBlazor as DataEventTypes } from "./types/data/cropper-event-data";
import type {
  LegacyCroppedCanvasOptions,
  NullableNumber,
  SanitizedOriginalEvent,
} from "./cropperJsInterop.types";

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
  return Math.atan2(transform[1], transform[0]) * (180 / Math.PI);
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
    case "actionstart":
      return "cropstart";
    case "actionmove":
      return "cropmove";
    case "actionend":
      return "cropend";
    case "action":
      return (instance as CustomEvent).detail?.action === "scale" ? "zoom" : "crop";
    case "change":
      return "crop";
    default:
      return instance.type;
  }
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
    button: mouseEvent?.button,
    buttons: mouseEvent?.buttons,
    clientX: mouseEvent?.clientX,
    clientY: mouseEvent?.clientY,
    deltaX: wheelEvent?.deltaX,
    deltaY: wheelEvent?.deltaY,
    pageX: mouseEvent?.pageX,
    pageY: mouseEvent?.pageY,
    pointerType: pointerEvent?.pointerType,
    shiftKey: mouseEvent?.shiftKey,
    type: originalEvent.type,
  };
}

export function getJSEventDataDetail(
  instance: Event | CustomEvent,
): DataEventTypes.Data.CropperEventDataJS {
  const customEvent = instance as CustomEvent;
  const originalEvent = customEvent.detail?.relatedEvent ?? customEvent.detail?.originalEvent;

  if (customEvent.detail?.action === ACTION_SCALE) {
    return {
      oldRatio: customEvent.detail?.oldRatio ?? customEvent.detail?.ratio ?? 0,
      ratio: customEvent.detail?.ratio ?? customEvent.detail?.scale ?? 0,
      originalEvent: getSanitizedOriginalEvent(originalEvent),
    };
  }

  return {
    action: customEvent.detail?.action ?? ACTION_NONE,
    originalEvent: getSanitizedOriginalEvent(originalEvent),
  };
}

export function getJSEventData(
  instance: Event | CustomEvent,
  correlationId: string | undefined,
  detail?: DataEventTypes.Data.CropperEventDataJS,
): DataEventTypes.Data.CropperJSEventData {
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
    returnValue: instance.returnValue,
    cancelBubble: instance.cancelBubble,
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
