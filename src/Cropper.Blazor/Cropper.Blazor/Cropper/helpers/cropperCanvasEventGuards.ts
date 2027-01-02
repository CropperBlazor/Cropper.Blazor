import { ACTION_MOVE, ACTION_SCALE, ACTION_SELECT, ACTION_TRANSFORM } from "cropperjs";
import type { CropperCanvas, CropperImage } from "cropperjs";
import {
  CROPPER_ATTRIBUTES,
  CROPPER_ELEMENT_TAGS,
  DOM_PROPERTY_NAMES,
} from "../constants/cropperDomConstants";
import { CROPPER_DOM_EVENTS, CROPPER_INPUT_TYPES } from "../constants/cropperEventConstants";
import { CENTER_DIVISOR } from "../constants/cropperMathConstants";
import { JS_TYPES } from "../constants/cropperProtocolConstants";
import { findCanvasHandle } from "./cropperEventHelpers";
import type {
  CropperSelectionActionDetail,
  LegacyCropperInstanceOptions,
} from "../cropperJsInterop.types";

export function ensureMouseEventTarget(event: Event, target: Element): Event {
  if (event.target instanceof Element) {
    return event;
  }

  Object.defineProperty(event, DOM_PROPERTY_NAMES.TARGET, {
    configurable: true,
    value: target,
  });

  return event;
}

export function getSyntheticMouseEvent(
  type: string,
  target: Element,
  eventInit: MouseEventInit,
): MouseEvent {
  const event = new MouseEvent(type, eventInit);

  return ensureMouseEventTarget(event, target) as MouseEvent;
}

export function zoomImageAtEventPivot(
  image: CropperImage,
  zoomScale: number,
  relatedEvent: Event | null | undefined,
): void {
  const pointerEvent = relatedEvent as Partial<MouseEvent> | null | undefined;

  if (
    !image.zoomAroundCenter &&
    typeof pointerEvent?.clientX === JS_TYPES.NUMBER &&
    typeof pointerEvent?.clientY === JS_TYPES.NUMBER
  ) {
    const bounds = image.getBoundingClientRect();
    const { clientX, clientY } = pointerEvent as MouseEvent;
    image.$zoom(zoomScale, clientX - bounds.left, clientY - bounds.top);
    return;
  }

  image.$zoom(zoomScale);
}

export function ensureSelectionActionCoordinates(detail: CropperSelectionActionDetail): void {
  if (
    detail.startX !== undefined &&
    detail.startY !== undefined &&
    detail.endX !== undefined &&
    detail.endY !== undefined
  ) {
    return;
  }

  if (!(detail.relatedEvent instanceof MouseEvent)) {
    return;
  }

  detail.endX ??= detail.relatedEvent.pageX;
  detail.endY ??= detail.relatedEvent.pageY;

  if (detail.startX === undefined || detail.startY === undefined) {
    detail.startX = detail.endX;
    detail.startY = detail.endY;
  }
}

export function ensureActionRelatedEvent(event: CustomEvent): void {
  if (!event.detail) {
    return;
  }

  const target = event.target instanceof Element ? event.target : document.body;

  if (event.detail.relatedEvent) {
    event.detail.relatedEvent = ensureMouseEventTarget(event.detail.relatedEvent, target);
    return;
  }

  let clientX: number | null | undefined = event.detail.startX ?? event.detail.endX;
  let clientY: number | null | undefined = event.detail.startY ?? event.detail.endY;

  if (clientX == null || clientY == null) {
    const bounds = target.getBoundingClientRect();
    clientX ??= bounds.left + bounds.width / CENTER_DIVISOR;
    clientY ??= bounds.top + bounds.height / CENTER_DIVISOR;
  }

  event.detail.relatedEvent = getSyntheticMouseEvent(CROPPER_DOM_EVENTS.POINTER_MOVE, target, {
    bubbles: true,
    cancelable: true,
    clientX,
    clientY,
    shiftKey: false,
  });
}

export function isCanvasSelectAction(canvas: CropperCanvas): boolean {
  const handle = findCanvasHandle(canvas);

  return handle?.getAttribute(CROPPER_ATTRIBUTES.ACTION) === ACTION_SELECT;
}

export function isDisabledInputZoomEvent(
  options: LegacyCropperInstanceOptions | undefined,
  event: CustomEvent,
): boolean {
  const detail = event.detail as
    | {
        action?: string;
        programmatic?: boolean;
        relatedEvent?: Event | null;
      }
    | undefined;

  if (
    detail?.programmatic ||
    (detail?.action !== ACTION_SCALE && detail?.action !== ACTION_TRANSFORM)
  ) {
    return false;
  }

  const relatedEvent = detail.relatedEvent;

  if (!options || !relatedEvent) {
    return false;
  }

  const isWheelDisabled = !options.zoomOnWheel && relatedEvent.type === CROPPER_DOM_EVENTS.WHEEL;
  const isTouchEvent =
    relatedEvent.type.startsWith(CROPPER_INPUT_TYPES.TOUCH) ||
    (relatedEvent as PointerEvent).pointerType === CROPPER_INPUT_TYPES.TOUCH;

  return isWheelDisabled || (!options.zoomOnTouch && isTouchEvent);
}

export function ensureCanvasSelectAction(
  canvas: CropperCanvas,
  event: CustomEvent,
  actionStartedInSelection: boolean,
): void {
  const relatedTarget = event.detail?.relatedEvent?.target;

  if (
    event.detail?.action !== ACTION_MOVE ||
    actionStartedInSelection ||
    !isCanvasSelectAction(canvas) ||
    (relatedTarget instanceof Element &&
      Boolean(relatedTarget.closest(CROPPER_ELEMENT_TAGS.SELECTION)))
  ) {
    return;
  }

  event.detail.action = ACTION_SELECT;
}
