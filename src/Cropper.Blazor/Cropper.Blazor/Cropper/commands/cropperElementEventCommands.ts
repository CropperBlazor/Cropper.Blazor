import type { CropperElement } from "cropperjs";
import type { SanitizedOriginalEvent } from "../cropperJsInterop.types";
import { CROPPER_DOM_EVENTS } from "../constants/cropperEventConstants";
import { INTEROP_ERROR_MESSAGES, JS_TYPES } from "../constants/cropperProtocolConstants";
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

interface ElementEventSubscription {
  listener: EventListener;
  pendingRafId: number | null;
  pendingPayload: SerializedElementEvent | null;
}

const COALESCED_ELEMENT_EVENTS: ReadonlySet<string> = new Set([
  CROPPER_DOM_EVENTS.ACTION_MOVE,
  CROPPER_DOM_EVENTS.ACTION,
  CROPPER_DOM_EVENTS.CHANGE,
  CROPPER_DOM_EVENTS.TRANSFORM,
]);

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
  private readonly elementListeners = new WeakMap<Element, Map<string, ElementEventSubscription>>();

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
      listeners = new Map<string, ElementEventSubscription>();
      this.elementListeners.set(target, listeners);
    }

    const existing = listeners.get(eventType);

    if (existing) {
      CropperElementEventCommands.cancelPendingFrame(existing);
      target.removeEventListener(eventType, existing.listener);
    }

    const shouldCoalesce = COALESCED_ELEMENT_EVENTS.has(eventType);
    const subscription: ElementEventSubscription = {
      listener: (event: Event) => {
        const payload = serializeElementEvent(event);

        if (!shouldCoalesce || typeof requestAnimationFrame !== JS_TYPES.FUNCTION) {
          safeInvokeDotNetAsync(dotNetRef, methodName, payload);
          return;
        }

        subscription.pendingPayload = payload;

        if (subscription.pendingRafId === null) {
          subscription.pendingRafId = requestAnimationFrame(() => {
            const latestPayload = subscription.pendingPayload as SerializedElementEvent;
            subscription.pendingRafId = null;
            subscription.pendingPayload = null;
            safeInvokeDotNetAsync(dotNetRef, methodName, latestPayload);
          });
        }
      },
      pendingRafId: null,
      pendingPayload: null,
    };

    target.addEventListener(eventType, subscription.listener);
    listeners.set(eventType, subscription);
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
      const subscription = listeners.get(eventType);

      if (subscription) {
        CropperElementEventCommands.cancelPendingFrame(subscription);
        element.removeEventListener(eventType, subscription.listener);
        listeners.delete(eventType);
      }

      if (listeners.size === 0) {
        this.elementListeners.delete(element);
      }

      return;
    }

    for (const [type, subscription] of listeners.entries()) {
      CropperElementEventCommands.cancelPendingFrame(subscription);
      element.removeEventListener(type, subscription.listener);
    }

    listeners.clear();
    this.elementListeners.delete(element);
  }

  private static cancelPendingFrame(subscription: ElementEventSubscription): void {
    if (subscription.pendingRafId !== null) {
      cancelAnimationFrame(subscription.pendingRafId);
      subscription.pendingRafId = null;
    }

    subscription.pendingPayload = null;
  }
}
