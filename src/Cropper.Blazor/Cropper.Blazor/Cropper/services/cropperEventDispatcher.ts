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
import { getJSEventData, getSyntheticJSEventData } from "../helpers/cropperEventHelpers";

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
  getCropperParts: (id: CropperId) => CropperInstanceParts;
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
  private readonly cropDispatchState: Record<CropperId, CropDispatchState> = {};
  private readonly moveDispatchState: Record<CropperId, MoveDispatchState> = {};

  constructor(private readonly deps: CropperEventDispatcherDeps) {}

  onReady(imageObject: CropperComponentRef, id: string | undefined): void {
    imageObject.invokeMethodAsync(
      CROPPER_EVENT_METHODS.READY,
      getSyntheticJSEventData(CROPPER_LEGACY_EVENTS.READY, id),
    );
  }

  onCropStart(imageObject: CropperComponentRef, e: Event, id: string | undefined): void {
    imageObject.invokeMethodAsync(CROPPER_EVENT_METHODS.START, getJSEventData(e, id));
  }

  onCropMove(imageObject: CropperComponentRef, e: Event, id: string | undefined): void {
    if (!id || typeof requestAnimationFrame !== "function") {
      imageObject.invokeMethodAsync(CROPPER_EVENT_METHODS.MOVE, getJSEventData(e, id));
      return;
    }

    const state = (this.moveDispatchState[id] ??= {
      framePending: false,
      rafId: null,
      pendingArgs: null,
    });

    if (!state.framePending) {
      state.framePending = true;
      imageObject.invokeMethodAsync(CROPPER_EVENT_METHODS.MOVE, getJSEventData(e, id));
      state.rafId = requestAnimationFrame(() => {
        state.framePending = false;
        state.rafId = null;
        const pending = state.pendingArgs;
        state.pendingArgs = null;

        if (pending && this.deps.hasInstance(id)) {
          pending.imageObject.invokeMethodAsync(
            CROPPER_EVENT_METHODS.MOVE,
            getJSEventData(pending.event, pending.correlationId),
          );
        }
      });
    } else {
      state.pendingArgs = { imageObject, event: e, correlationId: id };
    }
  }

  onCropEnd(imageObject: CropperComponentRef, e: Event, id: string | undefined): void {
    imageObject.invokeMethodAsync(CROPPER_EVENT_METHODS.END, getJSEventData(e, id));
  }

  onCrop(imageObject: CropperComponentRef, e: Event, id: string | undefined): void {
    if (!id || typeof requestAnimationFrame !== "function") {
      this.dispatchCropNow(imageObject, e, id);
      return;
    }

    const state = (this.cropDispatchState[id] ??= {
      framePending: false,
      rafId: null,
      lastSignature: null,
      pendingArgs: null,
    });

    if (!state.framePending) {
      state.framePending = true;
      state.lastSignature = null;
      this.dispatchCropNow(imageObject, e, id, state);
      state.rafId = requestAnimationFrame(() => {
        state.framePending = false;
        state.rafId = null;
        const pending = state.pendingArgs;
        state.pendingArgs = null;

        if (pending && this.deps.hasInstance(id)) {
          this.dispatchCropNow(pending.imageObject, pending.event, pending.correlationId, state);
        }

        state.lastSignature = null;
      });
    } else {
      state.pendingArgs = { imageObject, event: e, correlationId: id };
    }
  }

  dispatchCropNow(
    imageObject: CropperComponentRef,
    e: Event,
    id: string | undefined,
    state?: { lastSignature: string | null },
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
    imageObject.invokeMethodAsync(CROPPER_EVENT_METHODS.CROP, getJSEventData(e, id, detail));
  }

  onZoom(imageObject: CropperComponentRef, e: Event, id: string | undefined): void {
    const detail = (e as CustomEvent).detail;
    const image = id ? this.deps.getCropperParts(id).image : undefined;
    const cachedRatios = id ? this.deps.getZoomEventRatios(id) : undefined;
    const imageRatio = image ? this.deps.getImageZoomRatio(image) : undefined;
    const { oldRatio, requestedRatio } = CropperEventDispatcher.resolveZoomRatios(
      detail,
      imageRatio,
      cachedRatios,
    );
    const ratio = id ? this.deps.clampZoomRatio(id, requestedRatio) : requestedRatio;

    CropperEventDispatcher.applyZoomRatioAdjustment(
      e,
      id,
      image,
      imageRatio,
      requestedRatio,
      ratio,
    );

    imageObject.invokeMethodAsync(
      CROPPER_EVENT_METHODS.ZOOM,
      getJSEventData(e, id, {
        oldRatio,
        ratio,
        originalEvent: detail?.relatedEvent ?? detail?.originalEvent ?? null,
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
      scale !== undefined && imageRatio !== undefined ? imageRatio / (1 + scale) : undefined;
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
    const scaledRatio = scale !== undefined ? oldRatio * (1 + scale) : undefined;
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
  ): void {
    if (!image || !imageRatio) {
      return;
    }

    if (id && Math.abs(requestedRatio - ratio) > ZOOM_RATIO_EPSILON) {
      e.preventDefault();
      e.stopImmediatePropagation();
      image.$zoom(ratio / imageRatio - 1);
    } else if (Math.abs(imageRatio - ratio) > ZOOM_RATIO_EPSILON) {
      image.$zoom(ratio / imageRatio - 1);
    }
  }

  cancelPendingDispatches(id: CropperId): void {
    const cropState = this.cropDispatchState[id];
    if (
      cropState?.rafId !== null &&
      cropState?.rafId !== undefined &&
      typeof cancelAnimationFrame === "function"
    ) {
      cancelAnimationFrame(cropState.rafId);
    }
    delete this.cropDispatchState[id];

    const moveState = this.moveDispatchState[id];
    if (
      moveState?.rafId !== null &&
      moveState?.rafId !== undefined &&
      typeof cancelAnimationFrame === "function"
    ) {
      cancelAnimationFrame(moveState.rafId);
    }
    delete this.moveDispatchState[id];
  }
}
