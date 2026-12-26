import { ACTION_MOVE, ACTION_SCALE, ACTION_SELECT, ACTION_TRANSFORM } from "cropperjs";
import type Cropper from "cropperjs";
import type { CropperCanvas, CropperImage, CropperSelection } from "cropperjs";
import type { CropperBlazor as CropperComponentBaseTypes } from "../types/components/cropper-component-base.custom";
import type { CropperBlazor as DataOptionsTypes } from "../types/data/cropper-extended-options";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import { getCropperSelections } from "../commands/cropperViewerInteropCommands";
import {
  CENTER_DIVISOR,
  CROPPER_ACTIVE_EVENT_KEYS,
  CROPPER_ATTRIBUTES,
  CROPPER_DOM_EVENTS,
  CROPPER_ELEMENT_TAGS,
  CROPPER_INPUT_TYPES,
  CROPPER_LEGACY_EVENTS,
  DOM_PROPERTY_NAMES,
  JS_TYPES,
  ZOOM_RATIO_EPSILON,
} from "../constants/cropperInteropConstants";
import {
  findCanvasHandle,
  fromCropperZoomScale,
  getElementOffset,
  getSyntheticEvent,
  isZoomableStaticSelectionTarget,
  toCropperZoomScale,
} from "../helpers/cropperEventHelpers";
import type { CropperEventDispatcher } from "./cropperEventDispatcher";
import type {
  CropperEventHandlerRegistration,
  CropperId,
  CropperInstanceParts,
  CropperSelectionActionDetail,
  LegacyCropperInstanceOptions,
  LegacySelectionData,
} from "../cropperJsInterop.types";

type CropperComponentRef =
  DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>;

export interface CropperDomEventBridgeDeps {
  eventHandlers: Map<CropperId, CropperEventHandlerRegistration[]>;
  isCurrentInstance: (id: CropperId, instance: Cropper) => boolean;
  getCropperParts: (id: CropperId) => CropperInstanceParts;
  tryGetCropperParts: (id: CropperId) => CropperInstanceParts | undefined;
  getInstanceOptions: (id: CropperId) => LegacyCropperInstanceOptions | undefined;
  getLimitedSelection: (
    id: CropperId,
    selection: LegacySelectionData,
  ) => { x: number; y: number; width: number; height: number };
  ensureVisibleSelection: (selection: CropperSelection) => void;
  getImageZoomRatio: (image: CropperImage) => number;
  clampZoomRatio: (id: CropperId, ratio: number) => number;
  eventDispatcher: Pick<
    CropperEventDispatcher,
    | "onReady"
    | "onCropStart"
    | "onCropMove"
    | "onCropEnd"
    | "onCrop"
    | "onZoom"
    | "dispatchCropNow"
    | "cancelPendingDispatches"
  >;
}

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

export class CropperDomEventBridge {
  constructor(private readonly deps: CropperDomEventBridgeDeps) {}

  registerEvents(
    id: CropperId,
    imageObject: CropperComponentRef,
    correlationId: string | undefined,
  ): void {
    this.unregisterEvents(id);

    const { instance, canvas, image } = this.deps.getCropperParts(id);
    const handlers: CropperEventHandlerRegistration[] = [];
    const add = (element: EventTarget, type: string, listener: EventListener) => {
      element.addEventListener(type, listener);
      handlers.push({ element, type, listener, capture: false });
    };
    const addCapture = (element: EventTarget, type: string, listener: EventListener) => {
      element.addEventListener(type, listener, true);
      handlers.push({ element, type, listener, capture: true });
    };

    void image
      .$ready()
      .then(() => {
        if (!this.deps.isCurrentInstance(id, instance) || !this.deps.tryGetCropperParts(id)) {
          return;
        }

        if (this.isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.READY)) {
          this.deps.eventDispatcher.onReady(imageObject, correlationId);
        }

        if (this.isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.CROP)) {
          this.deps.eventDispatcher.dispatchCropNow(
            imageObject,
            getSyntheticEvent(CROPPER_LEGACY_EVENTS.CROP),
            id,
            undefined,
            correlationId,
          );
        }
      })
      .catch(() => {});
    let actionStartedInSelection = false;
    addCapture(canvas, CROPPER_DOM_EVENTS.ACTION_START, (event) => {
      const target = (event as CustomEvent).detail?.relatedEvent?.target;
      actionStartedInSelection =
        target instanceof Element && Boolean(target.closest(CROPPER_ELEMENT_TAGS.SELECTION));
    });
    add(canvas, CROPPER_DOM_EVENTS.ACTION_START, (event) => {
      if (this.isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.CROP_START)) {
        this.deps.eventDispatcher.onCropStart(imageObject, event, correlationId);
      }
    });
    add(canvas, CROPPER_DOM_EVENTS.ACTION_MOVE, (event) => {
      if (this.isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.CROP_MOVE)) {
        this.deps.eventDispatcher.onCropMove(imageObject, event, id, correlationId);
      }
    });
    add(canvas, CROPPER_DOM_EVENTS.ACTION_END, (event) => {
      actionStartedInSelection = false;

      if (this.isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.CROP_END)) {
        this.deps.eventDispatcher.onCropEnd(imageObject, event, correlationId);
      }
    });
    addCapture(canvas, CROPPER_DOM_EVENTS.ACTION, (event) =>
      this.preventDisabledInputZoom(id, event as CustomEvent),
    );
    addCapture(canvas, CROPPER_DOM_EVENTS.ACTION, (event) =>
      CropperDomEventBridge.ensureActionRelatedEvent(event as CustomEvent),
    );
    addCapture(canvas, CROPPER_DOM_EVENTS.ACTION, (event) =>
      CropperDomEventBridge.ensureCanvasSelectAction(
        canvas,
        event as CustomEvent,
        actionStartedInSelection,
      ),
    );
    addCapture(canvas, CROPPER_DOM_EVENTS.ACTION, (event) =>
      this.preventSelectionAboveMaximum(id, event as CustomEvent),
    );
    addCapture(canvas, CROPPER_DOM_EVENTS.ACTION, (event) =>
      this.preventLimitedNativeZoom(id, imageObject, event as CustomEvent, correlationId),
    );
    add(canvas, CROPPER_DOM_EVENTS.ACTION, (event) =>
      this.keepSelectionsVisibleOnCanvasSelect(id, event as CustomEvent),
    );
    add(canvas, CROPPER_DOM_EVENTS.ACTION, (event) =>
      this.replaceSelectionOnCanvasSelect(id, event as CustomEvent),
    );
    add(canvas, CROPPER_DOM_EVENTS.ACTION, (event) => {
      const customEvent = event as CustomEvent;

      if (customEvent.detail?.action === ACTION_SCALE) {
        this.dispatchZoomIfActive(id, imageObject, event, correlationId);
      } else if (this.isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.CROP)) {
        this.deps.eventDispatcher.onCrop(imageObject, event, id, correlationId);
      }
    });
    add(canvas, CROPPER_DOM_EVENTS.CHANGE, (event) => {
      if (this.isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.CROP)) {
        this.deps.eventDispatcher.onCrop(imageObject, event, id, correlationId);
      }
    });

    this.deps.eventHandlers.set(id, handlers);
  }

  unregisterEvents(id: CropperId): void {
    const handlers = this.deps.eventHandlers.get(id) ?? [];

    for (const handler of handlers) {
      handler.element.removeEventListener(handler.type, handler.listener, handler.capture);
    }

    this.deps.eventHandlers.delete(id);
    this.deps.eventDispatcher.cancelPendingDispatches(id);
  }

  private preventSelectionAboveMaximum(id: CropperId, event: CustomEvent): void {
    const detail = event.detail as CropperSelectionActionDetail | undefined;

    if (detail?.action !== ACTION_SELECT) {
      return;
    }

    const parts = this.deps.tryGetCropperParts(id);

    if (!parts || !parts.selection.multiple) {
      return;
    }

    const maximumCount = this.deps.getInstanceOptions(id)?.selectionMaximumCount;

    if (!maximumCount || getCropperSelections(parts.instance).length < maximumCount) {
      return;
    }

    event.preventDefault();
    event.stopImmediatePropagation();
  }

  private keepSelectionsVisibleOnCanvasSelect(id: CropperId, event: CustomEvent): void {
    if ((event.detail as CropperSelectionActionDetail | undefined)?.action !== ACTION_SELECT) {
      return;
    }

    const parts = this.deps.tryGetCropperParts(id);

    if (!parts) {
      return;
    }

    const selections = getCropperSelections(parts.instance);

    if (selections.length <= 1) {
      return;
    }

    queueMicrotask(() => {
      const currentParts = this.deps.tryGetCropperParts(id);

      if (!currentParts) {
        return;
      }

      getCropperSelections(currentParts.instance).forEach((selection) =>
        this.deps.ensureVisibleSelection(selection),
      );
    });
  }

  private replaceSelectionOnCanvasSelect(id: CropperId, event: CustomEvent): void {
    const detail = event.detail as CropperSelectionActionDetail;

    if (
      detail?.action !== ACTION_SELECT ||
      detail.startX === null ||
      detail.startY === null ||
      detail.endX === null ||
      detail.endY === null
    ) {
      return;
    }

    CropperDomEventBridge.ensureSelectionActionCoordinates(detail);

    if (
      detail.startX === undefined ||
      detail.startY === undefined ||
      detail.endX === undefined ||
      detail.endY === undefined
    ) {
      return;
    }

    const moveX = detail.endX - detail.startX;
    const moveY = detail.endY - detail.startY;

    if (moveX === 0 && moveY === 0) {
      return;
    }

    const parts = this.deps.tryGetCropperParts(id);

    if (!parts || parts.selection.multiple) {
      return;
    }

    const { canvas, selection } = parts;

    const offset = getElementOffset(canvas);
    const nextSelection = this.deps.getLimitedSelection(id, {
      x: Math.min(detail.startX, detail.endX) - offset.left,
      y: Math.min(detail.startY, detail.endY) - offset.top,
      width: Math.abs(moveX),
      height: Math.abs(moveY),
    });

    event.preventDefault();
    selection.$change(
      nextSelection.x,
      nextSelection.y,
      nextSelection.width,
      nextSelection.height,
      selection.aspectRatio,
      true,
    );
  }

  private preventDisabledInputZoom(id: CropperId, event: CustomEvent): void {
    const detail = event.detail as { action?: string; relatedEvent?: Event | null } | undefined;

    if (detail?.action !== ACTION_SCALE && detail?.action !== ACTION_TRANSFORM) {
      return;
    }

    const options = this.deps.getInstanceOptions(id);
    const relatedEvent = detail.relatedEvent;

    if (!options || !relatedEvent) {
      return;
    }

    const isWheelDisabled = !options.zoomOnWheel && relatedEvent.type === CROPPER_DOM_EVENTS.WHEEL;
    const isTouchEvent =
      relatedEvent.type.startsWith(CROPPER_INPUT_TYPES.TOUCH) ||
      (relatedEvent as PointerEvent).pointerType === CROPPER_INPUT_TYPES.TOUCH;
    const isTouchDisabled = !options.zoomOnTouch && isTouchEvent;

    if (isWheelDisabled || isTouchDisabled) {
      event.preventDefault();
      event.stopImmediatePropagation();
    }
  }

  private preventLimitedNativeZoom(
    id: CropperId,
    imageObject: CropperComponentRef,
    event: CustomEvent,
    correlationId: string | undefined,
  ): void {
    if (
      event.detail?.action !== ACTION_SCALE ||
      isZoomableStaticSelectionTarget(event.detail?.relatedEvent)
    ) {
      return;
    }

    const parts = this.deps.tryGetCropperParts(id);

    if (!parts) {
      return;
    }

    const { image } = parts;
    const imageRatio = this.deps.getImageZoomRatio(image);
    const scale = event.detail?.scale;
    const requestedRatio =
      event.detail?.ratio ??
      (typeof scale === JS_TYPES.NUMBER ? imageRatio * fromCropperZoomScale(scale) : undefined) ??
      imageRatio;
    const ratio = this.deps.clampZoomRatio(id, requestedRatio);

    if (imageRatio === 0) {
      return;
    }

    const zoomScale = toCropperZoomScale(ratio / imageRatio);

    event.detail.oldRatio ??= imageRatio;
    event.detail.ratio = ratio;
    event.detail.scale = zoomScale;

    if (Math.abs(requestedRatio - ratio) <= ZOOM_RATIO_EPSILON) {
      return;
    }

    event.preventDefault();
    event.stopImmediatePropagation();
    CropperDomEventBridge.zoomImageAtEventPivot(image, zoomScale, event.detail?.relatedEvent);
    event.detail.ratio = this.deps.getImageZoomRatio(image);
    this.dispatchZoomIfActive(id, imageObject, event, correlationId);
  }

  private dispatchZoomIfActive(
    id: CropperId,
    imageObject: CropperComponentRef,
    event: Event,
    correlationId: string | undefined,
  ): void {
    if (this.isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.ZOOM)) {
      this.deps.eventDispatcher.onZoom(imageObject, event, id, correlationId);
    }
  }

  private isEventActive(
    id: CropperId,
    eventName: keyof DataOptionsTypes.Data.CropperActiveEvents,
  ): boolean {
    return this.deps.getInstanceOptions(id)?.activeEvents?.[eventName] !== false;
  }

  private static zoomImageAtEventPivot(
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

  private static ensureSelectionActionCoordinates(detail: CropperSelectionActionDetail): void {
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

  private static ensureActionRelatedEvent(event: CustomEvent): void {
    if (!event.detail) {
      return;
    }

    const target = event.target instanceof Element ? event.target : document.body;

    if (event.detail.relatedEvent) {
      event.detail.relatedEvent = ensureMouseEventTarget(event.detail.relatedEvent, target);
      return;
    }

    const bounds = target.getBoundingClientRect();

    event.detail.relatedEvent = getSyntheticMouseEvent(CROPPER_DOM_EVENTS.POINTER_MOVE, target, {
      bubbles: true,
      cancelable: true,
      clientX:
        event.detail.startX ?? event.detail.endX ?? bounds.left + bounds.width / CENTER_DIVISOR,
      clientY:
        event.detail.startY ?? event.detail.endY ?? bounds.top + bounds.height / CENTER_DIVISOR,
      shiftKey: false,
    });
  }

  private static ensureCanvasSelectAction(
    canvas: CropperCanvas,
    event: CustomEvent,
    actionStartedInSelection: boolean,
  ): void {
    const relatedTarget = event.detail?.relatedEvent?.target;

    if (
      event.detail?.action !== ACTION_MOVE ||
      actionStartedInSelection ||
      !CropperDomEventBridge.isCanvasSelectAction(canvas) ||
      (relatedTarget instanceof Element &&
        Boolean(relatedTarget.closest(CROPPER_ELEMENT_TAGS.SELECTION)))
    ) {
      return;
    }

    event.detail.action = ACTION_SELECT;
  }

  private static isCanvasSelectAction(canvas: CropperCanvas): boolean {
    const handle = findCanvasHandle(canvas);

    return handle?.getAttribute(CROPPER_ATTRIBUTES.ACTION) === ACTION_SELECT;
  }
}
