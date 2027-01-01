import type { CropperImage } from "cropperjs";
import type { CropperBlazor as CropperComponentBaseTypes } from "../types/components/cropper-component-base.custom";
import type { CropperBlazor as DataEventTypes } from "../types/data/cropper-event-data";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import type { CropperId, CropperInstanceParts } from "../cropperJsInterop.types";
import { CROPPER_EVENT_METHODS, CROPPER_LEGACY_EVENTS } from "../constants/cropperEventConstants";
import { IDENTITY_SCALE, ZOOM_RATIO_EPSILON } from "../constants/cropperMathConstants";
import { JS_TYPES } from "../constants/cropperProtocolConstants";
import {
  getJSEventData,
  getSanitizedOriginalEvent,
  getSyntheticJSEventData,
  isZoomableStaticSelectionTarget,
} from "../helpers/cropperEventHelpers";
import {
  fromCropperZoomScale,
  isPositiveFiniteNumber,
  toCropperZoomScale,
} from "../helpers/cropperMathHelpers";
import { safeInvokeDotNetAsync } from "../helpers/dotNetInteropHelpers";

type CropperComponentRef =
  DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>;

interface PendingDispatchArgs {
  imageObject: CropperComponentRef;
  event: Event;
  correlationId: string | undefined;
}

interface ThrottledDispatchState {
  framePending: boolean;
  rafId: number | null;
  pendingArgs: PendingDispatchArgs | null;
}

interface CropDataSnapshot {
  x: number;
  y: number;
  width: number;
  height: number;
  rotate: number;
  scaleX: number;
  scaleY: number;
}

interface CropDispatchState extends ThrottledDispatchState {
  lastData: CropDataSnapshot | null;
}

function isSameCropData(previous: CropDataSnapshot | null, next: CropDataSnapshot): boolean {
  return (
    previous !== null &&
    previous.x === next.x &&
    previous.y === next.y &&
    previous.width === next.width &&
    previous.height === next.height &&
    previous.rotate === next.rotate &&
    previous.scaleX === next.scaleX &&
    previous.scaleY === next.scaleY
  );
}

export interface CropperEventDispatcherDeps {
  hasInstance: (id: CropperId) => boolean;
  tryGetCropperParts: (id: CropperId) => CropperInstanceParts | undefined;
  getData: (id: CropperId, rounded?: boolean) => CropDataSnapshot;
  getZoomEventRatios: (id: CropperId) => { oldRatio: number; ratio: number } | undefined;
  getImageZoomRatio: (image: CropperImage) => number;
  clampZoomRatio: (id: CropperId, ratio: number) => number;
}

export class CropperEventDispatcher {
  private readonly cropDispatchState = new Map<CropperId, CropDispatchState>();
  private readonly moveDispatchState = new Map<CropperId, ThrottledDispatchState>();

  constructor(private readonly deps: CropperEventDispatcherDeps) {}

  onReady(imageObject: CropperComponentRef, id: string | undefined): void {
    safeInvokeDotNetAsync(
      imageObject,
      CROPPER_EVENT_METHODS.READY,
      getSyntheticJSEventData(CROPPER_LEGACY_EVENTS.READY, id),
    );
  }

  onCropStart(imageObject: CropperComponentRef, e: Event, id: string | undefined): void {
    safeInvokeDotNetAsync(imageObject, CROPPER_EVENT_METHODS.START, getJSEventData(e, id));
  }

  onCropMove(
    imageObject: CropperComponentRef,
    e: Event,
    id: string | undefined,
    correlationId: string | undefined = id,
  ): void {
    this.dispatchThrottled(
      this.moveDispatchState,
      () => ({ framePending: false, rafId: null, pendingArgs: null }),
      { imageObject, event: e, correlationId },
      id,
      (args) => {
        safeInvokeDotNetAsync(
          args.imageObject,
          CROPPER_EVENT_METHODS.MOVE,
          getJSEventData(args.event, args.correlationId),
        );
      },
    );
  }

  onCropEnd(imageObject: CropperComponentRef, e: Event, id: string | undefined): void {
    safeInvokeDotNetAsync(imageObject, CROPPER_EVENT_METHODS.END, getJSEventData(e, id));
  }

  onCrop(
    imageObject: CropperComponentRef,
    e: Event,
    id: string | undefined,
    correlationId: string | undefined = id,
  ): void {
    this.dispatchThrottled(
      this.cropDispatchState,
      () => ({ framePending: false, rafId: null, lastData: null, pendingArgs: null }),
      { imageObject, event: e, correlationId },
      id,
      (args, state) => {
        this.dispatchCropNow(args.imageObject, args.event, id, state, args.correlationId);
      },
      (state) => {
        state.lastData = null;
      },
    );
  }

  private dispatchThrottled<TState extends ThrottledDispatchState>(
    stateMap: Map<CropperId, TState>,
    createState: () => TState,
    args: PendingDispatchArgs,
    id: string | undefined,
    dispatchNow: (dispatchArgs: PendingDispatchArgs, state?: TState) => void,
    resetFrameState?: (state: TState) => void,
  ): void {
    if (!id || typeof requestAnimationFrame !== JS_TYPES.FUNCTION) {
      dispatchNow(args);
      return;
    }

    let state = stateMap.get(id);

    if (!state) {
      state = createState();
      stateMap.set(id, state);
    }

    if (!state.framePending) {
      state.framePending = true;
      resetFrameState?.(state);
      dispatchNow(args, state);
      state.rafId = requestAnimationFrame(() => {
        state.framePending = false;
        state.rafId = null;
        const pending = state.pendingArgs;
        state.pendingArgs = null;

        if (pending && this.deps.hasInstance(id)) {
          dispatchNow(pending, state);
        }

        resetFrameState?.(state);
      });
    } else {
      state.pendingArgs = args;
    }
  }

  dispatchCropNow(
    imageObject: CropperComponentRef,
    e: Event,
    id: string | undefined,
    state?: { lastData: CropDataSnapshot | null },
    correlationId: string | undefined = id,
  ): void {
    const rawDetail = this.deps.getData(id ?? "", false);

    if (state && isSameCropData(state.lastData, rawDetail)) {
      return;
    }

    if (state) {
      state.lastData = rawDetail;
    }

    const detail = rawDetail as unknown as DataEventTypes.Data.CropperEventDataJS;
    safeInvokeDotNetAsync(
      imageObject,
      CROPPER_EVENT_METHODS.CROP,
      getJSEventData(e, correlationId, detail),
    );
  }

  onZoom(
    imageObject: CropperComponentRef,
    e: Event,
    id: string | undefined,
    correlationId: string | undefined = id,
  ): void {
    const detail = (e as CustomEvent).detail;
    const parts = id ? this.deps.tryGetCropperParts(id) : undefined;

    if (id && !parts) {
      return;
    }

    const image = parts?.image;
    const cachedRatios = id ? this.deps.getZoomEventRatios(id) : undefined;
    const imageRatio = image ? this.deps.getImageZoomRatio(image) : undefined;
    const { oldRatio, requestedRatio } = CropperEventDispatcher.resolveZoomRatios(
      detail,
      imageRatio,
      cachedRatios,
    );
    const ratio = id ? this.deps.clampZoomRatio(id, requestedRatio) : requestedRatio;
    const originalEvent = detail?.relatedEvent ?? detail?.originalEvent;

    CropperEventDispatcher.applyZoomRatioAdjustment(
      e,
      id,
      image,
      imageRatio,
      requestedRatio,
      ratio,
      originalEvent,
    );

    safeInvokeDotNetAsync(
      imageObject,
      CROPPER_EVENT_METHODS.ZOOM,
      getJSEventData(e, correlationId, {
        oldRatio: isPositiveFiniteNumber(oldRatio) ? oldRatio : IDENTITY_SCALE,
        ratio: isPositiveFiniteNumber(ratio) ? ratio : IDENTITY_SCALE,
        originalEvent: getSanitizedOriginalEvent(originalEvent),
      }),
    );
  }

  private static resolveOldZoomRatio(
    detail: { oldRatio?: number; ratio?: number; scale?: number } | null | undefined,
    imageRatio: number | undefined,
    cachedRatios: { oldRatio: number; ratio: number } | undefined,
  ): number {
    const scale = detail?.scale;
    const derivedOldRatio =
      scale !== undefined && imageRatio !== undefined
        ? imageRatio / fromCropperZoomScale(scale)
        : undefined;

    return (
      detail?.oldRatio ??
      derivedOldRatio ??
      detail?.ratio ??
      cachedRatios?.oldRatio ??
      imageRatio ??
      IDENTITY_SCALE
    );
  }

  private static resolveRequestedZoomRatio(
    detail: { ratio?: number; scale?: number } | null | undefined,
    oldRatio: number,
    imageRatio: number | undefined,
    cachedRatios: { oldRatio: number; ratio: number } | undefined,
  ): number {
    const scale = detail?.scale;
    const scaledRatio = scale !== undefined ? oldRatio * fromCropperZoomScale(scale) : undefined;

    return detail?.ratio ?? scaledRatio ?? cachedRatios?.ratio ?? imageRatio ?? IDENTITY_SCALE;
  }

  private static resolveZoomRatios(
    detail: { oldRatio?: number; ratio?: number; scale?: number } | null | undefined,
    imageRatio: number | undefined,
    cachedRatios: { oldRatio: number; ratio: number } | undefined,
  ): { oldRatio: number; requestedRatio: number } {
    const oldRatio = CropperEventDispatcher.resolveOldZoomRatio(detail, imageRatio, cachedRatios);
    const requestedRatio = CropperEventDispatcher.resolveRequestedZoomRatio(
      detail,
      oldRatio,
      imageRatio,
      cachedRatios,
    );

    return { oldRatio, requestedRatio };
  }

  private static applyZoomRatioAdjustment(
    e: Event,
    id: string | undefined,
    image: CropperImage | null | undefined,
    imageRatio: number | undefined,
    requestedRatio: number,
    ratio: number,
    originalEvent: Event | null | undefined,
  ): void {
    if (!image || !imageRatio || isZoomableStaticSelectionTarget(originalEvent)) {
      return;
    }

    if (id && Math.abs(requestedRatio - ratio) > ZOOM_RATIO_EPSILON) {
      e.preventDefault();
      e.stopImmediatePropagation();
    }

    if (Math.abs(imageRatio - ratio) > ZOOM_RATIO_EPSILON) {
      image.$zoom(toCropperZoomScale(ratio / imageRatio));
    }
  }

  private cancelPendingMap(stateMap: Map<CropperId, ThrottledDispatchState>, id: CropperId): void {
    const state = stateMap.get(id);

    if (
      state?.rafId !== null &&
      state?.rafId !== undefined &&
      typeof cancelAnimationFrame === JS_TYPES.FUNCTION
    ) {
      cancelAnimationFrame(state.rafId);
    }

    stateMap.delete(id);
  }

  cancelPendingDispatches(id: CropperId): void {
    this.cancelPendingMap(this.cropDispatchState, id);
    this.cancelPendingMap(this.moveDispatchState, id);
  }
}
