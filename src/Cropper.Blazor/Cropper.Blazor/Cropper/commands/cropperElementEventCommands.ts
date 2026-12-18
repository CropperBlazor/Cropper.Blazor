import type { CropperElement } from "cropperjs";
import type { SanitizedOriginalEvent } from "../cropperJsInterop.types";
import { CROPPER_DOM_EVENTS, INTEROP_ERROR_MESSAGES } from "../constants/cropperInteropConstants";
import {
  getSanitizedOriginalEvent,
  serializeBaseEvent,
  type SerializedBaseEvent,
} from "../helpers/cropperEventHelpers";
import { safeInvokeDotNetAsync, type DotNetMethodInvoker } from "../helpers/dotNetInteropHelpers";

export type ElementEventReceiver = DotNetMethodInvoker<string>;

interface ElementEventDetail {
  action?: string | null;
  scale?: number | null;
  rotate?: number | null;
  startX?: number | null;
  startY?: number | null;
  endX?: number | null;
  endY?: number | null;
  centerX?: number | null;
  centerY?: number | null;
  relatedEvent?: Event | null;
  originalEvent?: Event | null;
  matrix?: number[] | null;
  oldMatrix?: number[] | null;
  x?: number | null;
  y?: number | null;
  width?: number | null;
  height?: number | null;
}

interface SerializedElementEvent extends SerializedBaseEvent {
  detail: Record<string, unknown>;
  type: string;
}

export function requireElement<T extends Element>(element: T | null | undefined): T {
  if (!element) {
    throw new Error(INTEROP_ERROR_MESSAGES.ELEMENT_NOT_FOUND);
  }

  return element;
}

function serializeTransformDetail(detail: ElementEventDetail | undefined): Record<string, unknown> {
  return {
    matrix: detail?.matrix ?? null,
    oldMatrix: detail?.oldMatrix ?? null,
  };
}

function serializeChangeDetail(detail: ElementEventDetail | undefined): Record<string, unknown> {
  return {
    x: detail?.x ?? null,
    y: detail?.y ?? null,
    width: detail?.width ?? null,
    height: detail?.height ?? null,
  };
}

function serializeActionDetail(detail: ElementEventDetail | undefined): Record<string, unknown> {
  const source = detail ?? {};
  const originalEvent: SanitizedOriginalEvent | null = getSanitizedOriginalEvent(
    source.relatedEvent ?? source.originalEvent,
  );

  return {
    action: source.action ?? null,
    scale: source.scale ?? null,
    rotate: source.rotate ?? null,
    startX: source.startX ?? null,
    startY: source.startY ?? null,
    endX: source.endX ?? null,
    endY: source.endY ?? null,
    centerX: source.centerX ?? null,
    centerY: source.centerY ?? null,
    originalEvent,
  };
}

function serializeElementEventDetail(event: Event): Record<string, unknown> {
  const detail = (event as CustomEvent<ElementEventDetail | undefined>).detail;

  if (event.type === CROPPER_DOM_EVENTS.TRANSFORM) {
    return serializeTransformDetail(detail);
  }

  if (event.type === CROPPER_DOM_EVENTS.CHANGE) {
    return serializeChangeDetail(detail);
  }

  return serializeActionDetail(detail);
}

function serializeElementEvent(event: Event): SerializedElementEvent {
  return {
    ...serializeBaseEvent(event),
    detail: serializeElementEventDetail(event),
    type: event.type,
  };
}

export class CropperElementEventCommands {
  private readonly elementListeners = new WeakMap<Element, Map<string, EventListener>>();

  addStyles(element: CropperElement | null, styles: string): void {
    requireElement(element).$addStyles(styles);
  }

  async nextTick(element: CropperElement | null): Promise<void> {
    await requireElement(element).$nextTick();
  }

  subscribeEvent(
    element: Element | null,
    eventType: string,
    dotNetRef: ElementEventReceiver,
    methodName: string,
  ): void {
    const target = requireElement(element);
    let listeners = this.elementListeners.get(target);

    if (!listeners) {
      listeners = new Map<string, EventListener>();
      this.elementListeners.set(target, listeners);
    }

    const existing = listeners.get(eventType);

    if (existing) {
      target.removeEventListener(eventType, existing);
    }

    const listener: EventListener = (event: Event) => {
      safeInvokeDotNetAsync(dotNetRef, methodName, serializeElementEvent(event));
    };

    target.addEventListener(eventType, listener);
    listeners.set(eventType, listener);
  }

  unsubscribeEvent(element: Element | null, eventType?: string | null): void {
    if (!element) {
      return;
    }

    const listeners = this.elementListeners.get(element);

    if (!listeners) {
      return;
    }

    if (eventType) {
      const listener = listeners.get(eventType);

      if (listener) {
        element.removeEventListener(eventType, listener);
        listeners.delete(eventType);
      }

      if (listeners.size === 0) {
        this.elementListeners.delete(element);
      }

      return;
    }

    for (const [type, listener] of listeners.entries()) {
      element.removeEventListener(type, listener);
    }

    listeners.clear();
    this.elementListeners.delete(element);
  }
}
