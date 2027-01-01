import { ACTION_SCALE, ACTION_SELECT } from "cropperjs";
import type Cropper from "cropperjs";
import type { CropperCanvas, CropperImage, CropperSelection } from "cropperjs";
import type { CropperBlazor as CropperComponentBaseTypes } from "../types/components/cropper-component-base.custom";
import type { CropperBlazor as DataOptionsTypes } from "../types/data/cropper-extended-options";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import { getCropperSelections } from "../commands/cropperViewerInteropCommands";
import { CROPPER_ELEMENT_TAGS } from "../constants/cropperDomConstants";
import {
  CROPPER_ACTIVE_EVENT_KEYS,
  CROPPER_DOM_EVENTS,
  CROPPER_LEGACY_EVENTS,
} from "../constants/cropperEventConstants";
import { ZOOM_RATIO_EPSILON } from "../constants/cropperMathConstants";
import { JS_TYPES } from "../constants/cropperProtocolConstants";
import {
  ensureActionRelatedEvent,
  ensureCanvasSelectAction,
  ensureSelectionActionCoordinates,
  isDisabledInputZoomEvent,
  zoomImageAtEventPivot,
} from "../helpers/cropperCanvasEventGuards";
import { getSyntheticEvent, isZoomableStaticSelectionTarget } from "../helpers/cropperEventHelpers";
import {
  fromCropperZoomScale,
  getElementOffset,
  toCropperZoomScale,
} from "../helpers/cropperMathHelpers";
import {
  captureSelectionActionContext,
  enforceSelectionChangeEventLimits,
  shouldPreventImageChangeLeavingSelections,
  type ActiveSelectionActionContext,
} from "../helpers/cropperSelectionLimits";
import { normalizeCreatedSelections } from "./cropperSelectionLimitsManager";
import type { CropperEventDispatcher } from "./cropperEventDispatcher";
import type {
  CropperEventHandlerRegistration,
  CropperId,
  CropperInstanceParts,
  CropperSelectionActionDetail,
  LegacyCropperInstanceOptions,
  LegacySelectionData,
  SelectionLimits,
  SelectionRect,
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
  hasSelectionLimits?: (id: CropperId) => boolean;
  getEffectiveSelectionLimits?: (
    id: CropperId,
    selectionIndex: number,
    selection?: CropperSelection,
  ) => SelectionLimits | undefined;
  enforceSelectionLimitsByIndex?: (id: CropperId, selectionIndex: number) => void;
  enforceAllSelectionsLimits?: (id: CropperId) => void;
  isSelectionClamping?: (selection: CropperSelection) => boolean;
  applyClampedSelection?: (selection: CropperSelection, rect: SelectionRect) => void;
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

export class CropperDomEventBridge {
  private readonly imageRestrictClampRafIds = new Map<CropperId, number>();
  private readonly suspendedImageRestrictIds = new Set<CropperId>();

  constructor(private readonly deps: CropperDomEventBridgeDeps) {}

  runWithImageRestrictSuspended(id: CropperId, action: () => void): void {
    this.suspendedImageRestrictIds.add(id);
    try {
      action();
    } finally {
      this.suspendedImageRestrictIds.delete(id);
    }
  }

  private isRestrictedToImage(id: CropperId): boolean {
    return Boolean(this.deps.getInstanceOptions(id)?.restrictSelectionToImage);
  }

  private scheduleImageRestrictClamp(id: CropperId): void {
    if (this.imageRestrictClampRafIds.has(id)) {
      return;
    }

    const rafId = requestAnimationFrame(() => {
      this.imageRestrictClampRafIds.delete(id);

      if (this.isRestrictedToImage(id) && this.deps.tryGetCropperParts(id)) {
        this.deps.enforceAllSelectionsLimits?.(id);
      }
    });

    this.imageRestrictClampRafIds.set(id, rafId);
  }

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

    this.attachReadyDispatch(id, instance, image, imageObject, correlationId);

    let actionStartedInSelection = false;
    let activeActionContext: ActiveSelectionActionContext | null = null;
    let preSelectSelections: ReadonlySet<CropperSelection> | null = null;

    addCapture(canvas, CROPPER_DOM_EVENTS.ACTION_START, (event) => {
      const detail = (event as CustomEvent).detail;
      const target = detail?.relatedEvent?.target;
      actionStartedInSelection =
        target instanceof Element && Boolean(target.closest(CROPPER_ELEMENT_TAGS.SELECTION));

      const restrictToImage = this.isRestrictedToImage(id);

      activeActionContext =
        this.deps.hasSelectionLimits?.(id) === false && !restrictToImage
          ? null
          : captureSelectionActionContext(
              detail,
              this.deps.tryGetCropperParts(id),
              actionStartedInSelection,
              restrictToImage,
            );
    });
    add(canvas, CROPPER_DOM_EVENTS.ACTION_START, (event) => {
      if (event.defaultPrevented) {
        activeActionContext = null;
      }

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
      activeActionContext = null;
      preSelectSelections = null;

      if (this.isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.CROP_END)) {
        this.deps.eventDispatcher.onCropEnd(imageObject, event, correlationId);
      }
    });
    addCapture(canvas, CROPPER_DOM_EVENTS.CHANGE, (event) =>
      this.handleCaptureChange(id, event as CustomEvent, activeActionContext),
    );
    addCapture(canvas, CROPPER_DOM_EVENTS.TRANSFORM, (event) => {
      if ((event.target as Element | null)?.localName === CROPPER_ELEMENT_TAGS.IMAGE) {
        activeActionContext = null;

        if (this.isRestrictedToImage(id)) {
          this.scheduleImageRestrictClamp(id);
        }
      }
    });
    addCapture(canvas, CROPPER_DOM_EVENTS.ACTION, (event) => {
      preSelectSelections = this.handleActionCapture(
        id,
        canvas,
        imageObject,
        event as CustomEvent,
        actionStartedInSelection,
        correlationId,
      );
    });
    add(canvas, CROPPER_DOM_EVENTS.ACTION, (event) => {
      const snapshot = preSelectSelections;
      preSelectSelections = null;
      this.handleActionBubble(id, imageObject, event as CustomEvent, correlationId, snapshot);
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
    this.suspendedImageRestrictIds.delete(id);

    const rafId = this.imageRestrictClampRafIds.get(id);

    if (rafId !== undefined) {
      cancelAnimationFrame(rafId);
      this.imageRestrictClampRafIds.delete(id);
    }

    this.deps.eventDispatcher.cancelPendingDispatches(id);
  }

  private attachReadyDispatch(
    id: CropperId,
    instance: Cropper,
    image: CropperImage,
    imageObject: CropperComponentRef,
    correlationId: string | undefined,
  ): void {
    void image
      .$ready()
      .then(() => {
        if (!this.deps.isCurrentInstance(id, instance) || !this.deps.tryGetCropperParts(id)) {
          return;
        }

        if (this.isRestrictedToImage(id)) {
          this.deps.enforceAllSelectionsLimits?.(id);
          this.scheduleImageRestrictClamp(id);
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
  }

  private handleActionCapture(
    id: CropperId,
    canvas: CropperCanvas,
    imageObject: CropperComponentRef,
    event: CustomEvent,
    actionStartedInSelection: boolean,
    correlationId: string | undefined,
  ): ReadonlySet<CropperSelection> | null {
    if (isDisabledInputZoomEvent(this.deps.getInstanceOptions(id), event)) {
      event.preventDefault();
      event.stopImmediatePropagation();
      return null;
    }

    ensureActionRelatedEvent(event);
    ensureCanvasSelectAction(canvas, event, actionStartedInSelection);

    const detail = event.detail as CropperSelectionActionDetail | undefined;
    const action = detail?.action;

    if (action !== ACTION_SELECT && action !== ACTION_SCALE) {
      return null;
    }

    if (action === ACTION_SCALE && isZoomableStaticSelectionTarget(detail?.relatedEvent)) {
      return null;
    }

    const parts = this.deps.tryGetCropperParts(id);

    if (!parts) {
      return null;
    }

    if (action === ACTION_SELECT) {
      return this.capturePreSelectSelections(id, parts, event);
    }

    this.preventLimitedNativeZoom(id, parts, imageObject, event, correlationId);
    return null;
  }

  private handleActionBubble(
    id: CropperId,
    imageObject: CropperComponentRef,
    event: CustomEvent,
    correlationId: string | undefined,
    preSelectSelections: ReadonlySet<CropperSelection> | null,
  ): void {
    const action = (event.detail as CropperSelectionActionDetail | undefined)?.action;

    if (action === ACTION_SELECT) {
      const parts = this.deps.tryGetCropperParts(id);

      if (parts) {
        this.normalizeCreatedMultiSelections(id, parts, preSelectSelections);
        this.keepSelectionsVisibleOnCanvasSelect(id, parts);
        this.replaceSelectionOnCanvasSelect(id, parts, event);
      }
    }

    if (action === ACTION_SCALE) {
      this.dispatchZoomIfActive(id, imageObject, event, correlationId);
    } else if (this.isEventActive(id, CROPPER_ACTIVE_EVENT_KEYS.CROP)) {
      this.deps.eventDispatcher.onCrop(imageObject, event, id, correlationId);
    }
  }

  private handleCaptureChange(
    id: CropperId,
    event: CustomEvent,
    actionContext: ActiveSelectionActionContext | null,
  ): void {
    const parts = this.deps.tryGetCropperParts(id);

    if (!parts) {
      return;
    }

    const restrictToImage = this.isRestrictedToImage(id);

    if ((event.target as Element | null)?.localName === CROPPER_ELEMENT_TAGS.IMAGE) {
      if (
        restrictToImage &&
        !this.suspendedImageRestrictIds.has(id) &&
        !event.defaultPrevented &&
        shouldPreventImageChangeLeavingSelections(parts.canvas, event.detail)
      ) {
        event.preventDefault();
      }

      return;
    }

    this.enforceSelectionLimitsOnChange(id, parts, event, actionContext, restrictToImage);
  }

  private enforceSelectionLimitsOnChange(
    id: CropperId,
    parts: CropperInstanceParts,
    event: CustomEvent,
    actionContext: ActiveSelectionActionContext | null,
    restrictToImage: boolean,
  ): void {
    const getLimits = this.deps.getEffectiveSelectionLimits;
    const applyClamped = this.deps.applyClampedSelection;

    if (
      (this.deps.hasSelectionLimits?.(id) === false && !restrictToImage) ||
      !getLimits ||
      !applyClamped
    ) {
      return;
    }

    const selections = getCropperSelections(parts.instance);
    const selectionIndex = selections.indexOf(event.target as CropperSelection);
    const selection = selectionIndex >= 0 ? selections[selectionIndex] : undefined;

    if (!selection || this.deps.isSelectionClamping?.(selection)) {
      return;
    }

    const limits = getLimits(id, selectionIndex, selection) ?? (restrictToImage ? {} : undefined);

    if (limits) {
      enforceSelectionChangeEventLimits({
        event,
        canvas: parts.canvas,
        image: parts.image,
        selection,
        limits,
        actionContext,
        applyClampedSelection: applyClamped,
        restrictToImage,
      });
    }
  }

  private capturePreSelectSelections(
    id: CropperId,
    parts: CropperInstanceParts,
    event: CustomEvent,
  ): ReadonlySet<CropperSelection> | null {
    if (!parts.selection.multiple) {
      return null;
    }

    const selections = getCropperSelections(parts.instance);
    const maximumCount = this.deps.getInstanceOptions(id)?.selectionMaximumCount;

    if (maximumCount && selections.length >= maximumCount) {
      event.preventDefault();
      event.stopImmediatePropagation();
      return null;
    }

    return new Set(selections);
  }

  private normalizeCreatedMultiSelections(
    id: CropperId,
    parts: CropperInstanceParts,
    preSelectSelections: ReadonlySet<CropperSelection> | null,
  ): void {
    if (!preSelectSelections) {
      return;
    }

    const selections = getCropperSelections(parts.instance);
    const createdSelections = selections.filter((selection) => !preSelectSelections.has(selection));

    if (createdSelections.length === 0) {
      return;
    }

    normalizeCreatedSelections(
      parts,
      selections,
      createdSelections,
      this.deps.getInstanceOptions(id),
    );

    const reordered = getCropperSelections(parts.instance);

    for (const created of createdSelections) {
      this.deps.enforceSelectionLimitsByIndex?.(id, reordered.indexOf(created));
    }
  }

  private keepSelectionsVisibleOnCanvasSelect(id: CropperId, parts: CropperInstanceParts): void {
    if (getCropperSelections(parts.instance).length <= 1) {
      return;
    }

    queueMicrotask(() => {
      const currentParts = this.deps.tryGetCropperParts(id);

      if (currentParts) {
        getCropperSelections(currentParts.instance).forEach((s) =>
          this.deps.ensureVisibleSelection(s),
        );
      }
    });
  }

  private replaceSelectionOnCanvasSelect(
    id: CropperId,
    parts: CropperInstanceParts,
    event: CustomEvent,
  ): void {
    const detail = event.detail as CropperSelectionActionDetail;
    if (
      parts.selection.multiple ||
      (!parts.selection.resizable && parts.selection.width > 0 && parts.selection.height > 0) ||
      detail.startX === null ||
      detail.startY === null ||
      detail.endX === null ||
      detail.endY === null
    ) {
      return;
    }

    ensureSelectionActionCoordinates(detail);
    const { startX, startY, endX, endY } = detail;
    if (startX === undefined || startY === undefined || endX === undefined || endY === undefined) {
      return;
    }

    const moveX = endX - startX;
    const moveY = endY - startY;
    if (moveX === 0 && moveY === 0) {
      return;
    }

    const { canvas, selection } = parts;
    const offset = getElementOffset(canvas);
    const next = this.deps.getLimitedSelection(id, {
      x: Math.min(startX, endX) - offset.left,
      y: Math.min(startY, endY) - offset.top,
      width: Math.abs(moveX),
      height: Math.abs(moveY),
    });

    event.preventDefault();
    selection.$change(next.x, next.y, next.width, next.height, selection.aspectRatio, true);
  }

  private preventLimitedNativeZoom(
    id: CropperId,
    parts: CropperInstanceParts,
    imageObject: CropperComponentRef,
    event: CustomEvent,
    correlationId: string | undefined,
  ): void {
    const { image } = parts;
    const imageRatio = this.deps.getImageZoomRatio(image);

    if (imageRatio === 0) {
      return;
    }

    const scale = event.detail?.scale;
    const requestedRatio =
      event.detail?.ratio ??
      (typeof scale === JS_TYPES.NUMBER ? imageRatio * fromCropperZoomScale(scale) : undefined) ??
      imageRatio;
    const ratio = this.deps.clampZoomRatio(id, requestedRatio);
    const zoomScale = toCropperZoomScale(ratio / imageRatio);

    event.detail.oldRatio ??= imageRatio;
    event.detail.ratio = ratio;
    event.detail.scale = zoomScale;

    if (Math.abs(requestedRatio - ratio) <= ZOOM_RATIO_EPSILON) {
      return;
    }

    event.preventDefault();
    event.stopImmediatePropagation();
    zoomImageAtEventPivot(image, zoomScale, event.detail?.relatedEvent);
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
}
