import type { CropperImage } from "cropperjs";
import type { CropperBlazor as CropperComponentBaseTypes } from "../types/components/cropper-component-base.custom";
import type { CropperBlazor as DataEventTypes } from "../types/data/cropper-event-data";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import type { CropperId, CropperInstanceParts } from "../cropperJsInterop.types";
import {
  CROPPER_EVENT_METHODS,
  CROPPER_LEGACY_EVENTS,
  ZOOM_RATIO_EPSILON,
} from "../constants/cropperInteropConstants";
import {
  fromCropperZoomScale,
  getJSEventData,
  getSanitizedOriginalEvent,
  getSyntheticJSEventData,
  isZoomableStaticSelectionTarget,
  toCropperZoomScale,
} from "../helpers/cropperEventHelpers";
import { safeInvokeDotNetAsync } from "../helpers/dotNetInteropHelpers";

type CropperComponentRef =
  DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>;

interface PendingDispatchArgs {
  imageObject: CropperComponentRef;
  event: Event;
  correlationId: string | undefined;
}

interface CropDispatchState {
  framePending: boolean;
  rafId: number | null;
  lastSignature: string | null;
  pendingArgs: PendingDispatchArgs | null;
}

interface MoveDispatchState {
  framePending: boolean;
  rafId: number | null;
  pendingArgs: PendingDispatchArgs | null;
}

export interface CropperEventDispatcherDeps {
  hasInstance: (id: CropperId) => boolean;
  tryGetCropperParts: (id: CropperId) => CropperInstanceParts | undefined;
  getData: (
    id: CropperId,
    rounded?: boolean,
  ) => {
    x: number;
    y: number;
    width: number;
    height: number;
    rotate: number;
    scaleX: number;
    scaleY: number;
  };
  getZoomEventRatios: (id: CropperId) => { oldRatio: number; ratio: number } | undefined;
  getImageZoomRatio: (image: CropperImage) => number;
  clampZoomRatio: (id: CropperId, ratio: number) => number;
}

export class CropperEventDispatcher {
  private readonly cropDispatchState = new Map<CropperId, CropDispatchState>();
  private readonly moveDispatchState = new Map<CropperId, MoveDispatchState>();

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
    if (!id || typeof requestAnimationFrame !== "function") {
      safeInvokeDotNetAsync(
        imageObject,
        CROPPER_EVENT_METHODS.MOVE,
        getJSEventData(e, correlationId),
      );
      return;
    }

    let state = this.moveDispatchState.get(id);

    if (!state) {
      state = {
        framePending: false,
        rafId: null,
        pendingArgs: null,
      };
      this.moveDispatchState.set(id, state);
    }

    if (!state.framePending) {
      state.framePending = true;
      safeInvokeDotNetAsync(
        imageObject,
        CROPPER_EVENT_METHODS.MOVE,
        getJSEventData(e, correlationId),
      );
      state.rafId = requestAnimationFrame(() => {
        state.framePending = false;
        state.rafId = null;
        const pending = state.pendingArgs;
        state.pendingArgs = null;

        if (pending && this.deps.hasInstance(id)) {
          safeInvokeDotNetAsync(
            pending.imageObject,
            CROPPER_EVENT_METHODS.MOVE,
            getJSEventData(pending.event, pending.correlationId),
          );
        }
      });
    } else {
      state.pendingArgs = { imageObject, event: e, correlationId };
    }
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
    if (!id || typeof requestAnimationFrame !== "function") {
      this.dispatchCropNow(imageObject, e, id, undefined, correlationId);
      return;
    }

    let state = this.cropDispatchState.get(id);

    if (!state) {
      state = {
        framePending: false,
        rafId: null,
        lastSignature: null,
        pendingArgs: null,
      };
      this.cropDispatchState.set(id, state);
    }

    if (!state.framePending) {
      state.framePending = true;
      state.lastSignature = null;
      this.dispatchCropNow(imageObject, e, id, state, correlationId);
      state.rafId = requestAnimationFrame(() => {
        state.framePending = false;
        state.rafId = null;
        const pending = state.pendingArgs;
        state.pendingArgs = null;

        if (pending && this.deps.hasInstance(id)) {
          this.dispatchCropNow(
            pending.imageObject,
            pending.event,
            id,
            state,
            pending.correlationId,
          );
        }

        state.lastSignature = null;
      });
    } else {
      state.pendingArgs = { imageObject, event: e, correlationId };
    }
  }

  dispatchCropNow(
    imageObject: CropperComponentRef,
    e: Event,
    id: string | undefined,
    state?: { lastSignature: string | null },
    correlationId: string | undefined = id,
  ): void {
    const rawDetail = this.deps.getData(id ?? "", false);
    const signature = `${rawDetail.x}|${rawDetail.y}|${rawDetail.width}|${rawDetail.height}|${rawDetail.rotate}|${rawDetail.scaleX}|${rawDetail.scaleY}`;

    if (state && state.lastSignature === signature) {
      return;
    }

    if (state) {
      state.lastSignature = signature;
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
        oldRatio,
        ratio,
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
      0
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
    return detail?.ratio ?? scaledRatio ?? cachedRatios?.ratio ?? imageRatio ?? 0;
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
      image.$zoom(toCropperZoomScale(ratio / imageRatio));
    } else if (Math.abs(imageRatio - ratio) > ZOOM_RATIO_EPSILON) {
      image.$zoom(toCropperZoomScale(ratio / imageRatio));
    }
  }

  cancelPendingDispatches(id: CropperId): void {
    const cropState = this.cropDispatchState.get(id);
    if (
      cropState?.rafId !== null &&
      cropState?.rafId !== undefined &&
      typeof cancelAnimationFrame === "function"
    ) {
      cancelAnimationFrame(cropState.rafId);
    }
    this.cropDispatchState.delete(id);

    const moveState = this.moveDispatchState.get(id);
    if (
      moveState?.rafId !== null &&
      moveState?.rafId !== undefined &&
      typeof cancelAnimationFrame === "function"
    ) {
      cancelAnimationFrame(moveState.rafId);
    }
    this.moveDispatchState.delete(id);
  }
}
