import { ACTION_NONE, ACTION_SCALE } from "cropperjs";
import type { CropperCanvas, CropperHandle, CropperSelection } from "cropperjs";
import {
  CROPPER_ELEMENT_TAGS,
  CROPPER_SELECTORS,
  DOM_PROPERTY_NAMES,
} from "../constants/cropperDomConstants";
import {
  CROPPER_DOM_EVENTS,
  CROPPER_LEGACY_EVENTS,
  EVENT_PHASE_NONE,
} from "../constants/cropperEventConstants";
import type { CropperBlazor as DataEventTypes } from "../types/data/cropper-event-data";
import type { SanitizedOriginalEvent } from "../cropperJsInterop.types";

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
