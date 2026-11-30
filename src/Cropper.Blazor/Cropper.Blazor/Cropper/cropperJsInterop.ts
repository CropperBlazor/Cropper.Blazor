import Cropper, {
  ACTION_MOVE,
  ACTION_SCALE,
  ACTION_SELECT,
  createCropper,
  CropperCanvas,
  CropperImage,
  CropperOptions,
  CropperSelection,
  CropperViewer,
  CROPPER_SELECTION,
} from "cropperjs";
import type { CropperBlazor as CropperComponentBaseTypes } from "./types/components/cropper-component-base.custom";
import type { CropperBlazor as CroppedCanvasReceiverTypes } from "./types/components/cropped-canvas-receiver.custom";
import type { CropperBlazor as ImageReceiverTypes } from "./types/components/image-receiver.custom";
import type { CropperBlazor as DataEventTypes } from "./types/data/cropper-event-data";
import type { CropperBlazor as DataOptionsTypes } from "./types/data/cropper-extended-options";
import type { CropperBlazor as DotNetTypes } from "./types/global/dotnet-global.custom";
import { CropperBlazor as BlobHelper } from "./helpers/blob-helper";
import { CropperBlazor as UrlImageHelper } from "./helpers/cropper-url-image-helper";
import { CropperBackgroundExports } from "./cropperBackgroundExports";
import { CropperCanvasInteropCommands } from "./cropperCanvasInteropCommands";
import { CropperDataInteropCommands } from "./cropperDataInteropCommands";
import {
  clamp,
  getCropperSelectionCanvasOptions,
  getJSEventData,
  getJSEventDataDetail,
  getRotationInDegrees,
  getSyntheticEvent,
  getSyntheticJSEventData,
  roundNumericProperties,
} from "./cropperEventHelpers";
import { CropperImageInteropCommands } from "./cropperImageInteropCommands";
import { CropperSelectionInteropCommands } from "./cropperSelectionInteropCommands";
import {
  buildCropperTemplate,
  getCanvasAction,
  getInitialCoverage,
  getSelectionMoveAction,
} from "./cropperTemplateBuilder";
import { CropperViewerInteropCommands } from "./cropperViewerInteropCommands";
import type {
  CropperId,
  CropperInstanceParts,
  CropperRuntimeState,
  CropperSelectionActionDetail,
  CropperSelectionShape,
  CropperWithSelections,
  LegacyCanvasData,
  LegacyCroppedCanvasOptions,
  LegacyCropBoxData,
  LegacyCropperData,
  LegacySelectionData,
  NullableNumber,
} from "./cropperJsInterop.types";

declare global {
  interface Window {
    cropper: CropperDecorator;
    cropperUrlImageHelper: UrlImageHelper.Helpers.CropperUrlImageHelper;
  }
}

export class CropperDecorator {
  private readonly state: CropperRuntimeState = {
    instances: {},
    eventHandlers: {},
    instanceOptions: {},
    viewers: new WeakMap<HTMLElement, CropperViewer>(),
    zoomLimits: {},
    zoomEventRatios: {},
  };
  private readonly cropDispatchState: Record<
    CropperId,
    {
      framePending: boolean;
      rafId: number | null;
      lastSignature: string | null;
      pendingArgs: {
        imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>;
        event: Event;
        correlationId: string | undefined;
      } | null;
    }
  > = {};
  private readonly moveDispatchState: Record<
    CropperId,
    {
      framePending: boolean;
      rafId: number | null;
      pendingArgs: {
        imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>;
        event: Event;
        correlationId: string | undefined;
      } | null;
    }
  > = {};
  private readonly canvasCommands = new CropperCanvasInteropCommands(
    (id) => this.getCropperParts(id),
    (action) => getCanvasAction(action),
  );
  private readonly imageCommands = new CropperImageInteropCommands(
    (id) => this.getCropperParts(id),
    (id) => this.state.instanceOptions[id],
    (id, value) => {
      this.state.zoomLimits[id] = value;
    },
    (image) => this.getImageZoomRatio(image),
    (id, ratio) => this.clampZoomRatio(id, ratio),
    (id, canvas, oldRatio, ratio) => this.dispatchZoomEvent(id, canvas, oldRatio, ratio),
    (type) => getSyntheticEvent(type),
  );
  private readonly selectionCommands = new CropperSelectionInteropCommands(
    (id) => this.getCropperParts(id),
    (id) => this.getSelections(this.getCropperParts(id).instance),
    (id, selection) => this.getLimitedSelection(id, selection),
    (selection) => this.ensureVisibleSelection(selection),
    (options) => getCropperSelectionCanvasOptions(options),
  );
  private readonly dataCommands = new CropperDataInteropCommands(
    (id) => this.getCropperParts(id),
    (id, selection) => this.getLimitedSelection(id, selection),
    (selection) => this.ensureVisibleSelection(selection),
    (data) => roundNumericProperties(data),
    (transform) => getRotationInDegrees(transform),
    (options) => getCropperSelectionCanvasOptions(options),
  );
  private readonly viewerCommands = new CropperViewerInteropCommands(
    (id) => this.tryGetCropperParts(id),
    this.state.viewers,
  );
  private readonly backgroundExports = new CropperBackgroundExports(
    this.dataCommands,
    this.selectionCommands,
    (id, url) => this.replace(id, url),
    (blob, receiver, maxChunkSize) => this.readBlobInChunks(blob, receiver, maxChunkSize),
  );

  clear(id: CropperId) {
    const { selection } = this.getCropperParts(id);

    selection.$clear();

    selection.dispatchEvent(getSyntheticEvent("change"));
  }

  crop(id: CropperId) {
    const { selection } = this.getCropperParts(id);

    this.ensureVisibleSelection(selection);

    selection.dispatchEvent(getSyntheticEvent("change"));
  }

  destroy(id: CropperId) {
    const instance: Cropper = this.state.instances[id];

    if (instance) {
      this.unregisterEvents(id);
      instance.destroy();

      delete this.state.instances[id];
      delete this.state.instanceOptions[id];
      delete this.state.zoomLimits[id];
      delete this.state.zoomEventRatios[id];
    }
  }

  disable(id: CropperId) {
    this.canvasCommands.disable(id);
  }

  enable(id: CropperId) {
    this.canvasCommands.enable(id);
  }

  getCanvasData(id: CropperId) {
    return this.dataCommands.getCanvasData(id);
  }

  getContainerData(id: CropperId) {
    return this.dataCommands.getContainerData(id);
  }

  getCropBoxData(id: CropperId) {
    return this.dataCommands.getCropBoxData(id);
  }

  async getCroppedCanvasInBackground(
    id: CropperId,
    options: LegacyCroppedCanvasOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    return this.backgroundExports.getCroppedCanvasInBackground(
      id,
      options,
      dotNetCanvasReceiverRef,
    );
  }

  getData(id: CropperId, rounded?: boolean) {
    return this.dataCommands.getData(id, rounded);
  }

  getImageData(id: CropperId) {
    return this.dataCommands.getImageData(id);
  }

  move(id: CropperId, offsetX: number, offsetY?: number) {
    return this.imageCommands.move(id, offsetX, offsetY);
  }

  moveTo(id: CropperId, x: number, y?: number) {
    return this.imageCommands.moveTo(id, x, y);
  }

  center(id: CropperId, size: string) {
    return this.imageCommands.center(id, size);
  }

  replace(id: CropperId, url: string) {
    this.imageCommands.replace(id, url);
  }

  reset(id: CropperId) {
    const { image, selection } = this.getCropperParts(id);

    image.$resetTransform();
    selection.$reset();
  }

  resetSelection(id: CropperId) {
    return this.selectionCommands.resetSelection(id);
  }

  centerSelection(id: CropperId) {
    return this.selectionCommands.centerSelection(id);
  }

  clearSelection(id: CropperId) {
    this.selectionCommands.clearSelection(id);
  }

  moveSelectionTo(id: CropperId, x: number, y: number) {
    return this.selectionCommands.moveSelectionTo(id, x, y);
  }

  changeSelection(
    id: CropperId,
    x: number,
    y: number,
    width: number,
    height: number,
    aspectRatio?: NullableNumber,
  ) {
    return this.selectionCommands.changeSelection(id, x, y, width, height, aspectRatio);
  }

  changeSelectionByIndex(
    id: CropperId,
    index: number,
    x: number,
    y: number,
    width: number,
    height: number,
    aspectRatio?: NullableNumber,
  ) {
    return this.selectionCommands.changeSelectionByIndex(
      id,
      index,
      x,
      y,
      width,
      height,
      aspectRatio,
    );
  }

  createSelection(id: CropperId, x: number, y: number, width: number, height: number) {
    this.selectionCommands.createSelection(id, x, y, width, height);
  }

  removeSelectionByIndex(id: CropperId, index: number) {
    this.selectionCommands.removeSelectionByIndex(id, index);
  }

  setSelectionShapeByIndex(id: CropperId, index: number, shape: CropperSelectionShape) {
    this.selectionCommands.setSelectionShapeByIndex(id, index, shape);
  }

  replaceImageInBackground(
    id: CropperId,
    imageStream: DotNetTypes.Global.DotNetStreamReference,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    maximumReceiveChunkSize?: number,
  ) {
    this.backgroundExports.replaceImageInBackground(
      id,
      imageStream,
      dotNetImageReceiverRef,
      maximumReceiveChunkSize,
    );
  }

  replaceImageFromInputElementInBackground(
    id: CropperId,
    inputElement: HTMLInputElement | null,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    fileIndex = 0,
    maximumReceiveChunkSize?: number,
  ) {
    this.backgroundExports.replaceImageFromInputElementInBackground(
      id,
      inputElement,
      dotNetImageReceiverRef,
      fileIndex,
      maximumReceiveChunkSize,
    );
  }

  getSelectionCount(id: CropperId) {
    return this.selectionCommands.getSelectionCount(id);
  }

  getSelectionsData(id: CropperId) {
    return this.selectionCommands.getSelectionsData(id);
  }

  async getSelectionCanvasInBackground(
    id: CropperId,
    options: LegacyCroppedCanvasOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    return this.backgroundExports.getSelectionCanvasInBackground(
      id,
      options,
      dotNetCanvasReceiverRef,
    );
  }

  async getSelectionCanvasByIndexInBackground(
    id: CropperId,
    index: number,
    options: LegacyCroppedCanvasOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    return this.backgroundExports.getSelectionCanvasByIndexInBackground(
      id,
      index,
      options,
      dotNetCanvasReceiverRef,
    );
  }

  initializeViewer(
    id: CropperId,
    viewerElement: HTMLElement | null,
    selectionIndexOrViewerElementId?: number | string,
    viewerElementId?: string,
  ) {
    this.viewerCommands.initializeViewer(
      id,
      viewerElement,
      selectionIndexOrViewerElementId,
      viewerElementId,
    );
  }

  rotate(id: CropperId, degree: number) {
    return this.imageCommands.rotate(id, degree);
  }

  rotateTo(id: CropperId, degree: number) {
    return this.imageCommands.rotateTo(id, degree);
  }

  scale(id: CropperId, x: number, y?: number) {
    return this.imageCommands.scale(id, x, y);
  }

  scaleX(id: CropperId, x: number) {
    return this.imageCommands.scaleX(id, x);
  }

  scaleY(id: CropperId, y: number) {
    return this.imageCommands.scaleY(id, y);
  }

  setAspectRatio(id: CropperId, ratio: number) {
    this.dataCommands.setAspectRatio(id, ratio);
  }

  setCanvasData(id: CropperId, data: LegacyCanvasData) {
    return this.dataCommands.setCanvasData(id, data);
  }

  setCropBoxData(id: CropperId, data: LegacyCropBoxData) {
    return this.dataCommands.setCropBoxData(id, data);
  }

  setData(id: CropperId, data: LegacyCropperData) {
    this.dataCommands.setData(id, data);
  }

  setDragMode(id: CropperId, mode: string) {
    this.canvasCommands.setDragMode(id, mode);
  }

  zoom(id: CropperId, ratio: number) {
    return this.imageCommands.zoom(id, ratio);
  }

  zoomTo(id: CropperId, ratio: number, pivotX: number, pivotY: number) {
    return this.imageCommands.zoomTo(id, ratio, pivotX, pivotY);
  }

  setZoomLimits(id: CropperId, minRatio?: NullableNumber, maxRatio?: NullableNumber) {
    this.imageCommands.setZoomLimits(id, minRatio, maxRatio);
  }

  setSelectionShape(id: CropperId, shape: CropperSelectionShape) {
    this.selectionCommands.setSelectionShape(id, shape);
  }

  get cropperInstances() {
    return this.state.instances;
  }

  private clampZoomRatio(id: CropperId, ratio: number) {
    const limits = this.state.zoomLimits[id];

    return (
      clamp(ratio, limits?.minRatio, limits?.maxRatio) ??
      /* istanbul ignore next -- clamp only returns undefined when the caller passes undefined; zoom callers always pass a number. */ ratio
    );
  }

  private dispatchZoomEvent(id: CropperId, canvas: CropperCanvas, oldRatio: number, ratio: number) {
    this.state.zoomEventRatios[id] = { oldRatio, ratio };
    const bounds = canvas.getBoundingClientRect();
    const relatedEvent = this.getSyntheticMouseEvent("wheel", canvas, {
      bubbles: true,
      cancelable: true,
      clientX: bounds.left + bounds.width / 2,
      clientY: bounds.top + bounds.height / 2,
      shiftKey: false,
    });

    canvas.dispatchEvent(
      new CustomEvent("action", {
        bubbles: true,
        cancelable: true,
        detail: {
          action: ACTION_SCALE,
          oldRatio,
          ratio,
          relatedEvent,
        },
      }),
    );
  }

  private getImageZoomRatio(image: CropperImage) {
    const transform = image.$getTransform();

    return Math.hypot(transform[0], transform[1]) || 1;
  }

  // --------------------------
  // Event serialization helpers
  // --------------------------

  getJSEventData(
    instance: Event | CustomEvent,
    correlationId: string | undefined,
    detail?: DataEventTypes.Data.CropperEventDataJS,
  ): DataEventTypes.Data.CropperJSEventData {
    return getJSEventData(instance, correlationId, detail);
  }

  getJSEventDataDetail(instance: Event | CustomEvent): DataEventTypes.Data.CropperEventDataJS {
    return getJSEventDataDetail(instance);
  }

  onReady(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    id: string | undefined,
  ) {
    imageObject.invokeMethodAsync("IsReady", getSyntheticJSEventData("ready", id));
  }

  onCropStart(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    e: Event,
    id: string | undefined,
  ) {
    imageObject.invokeMethodAsync("CropperIsStarted", this.getJSEventData(e, id));
  }

  onCropMove(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    e: Event,
    id: string | undefined,
  ) {
    if (!id || typeof requestAnimationFrame !== "function") {
      imageObject.invokeMethodAsync("CropperIsMoved", this.getJSEventData(e, id));
      return;
    }

    const state = (this.moveDispatchState[id] ??= {
      framePending: false,
      rafId: null,
      pendingArgs: null,
    });

    if (!state.framePending) {
      state.framePending = true;
      imageObject.invokeMethodAsync("CropperIsMoved", this.getJSEventData(e, id));
      state.rafId = requestAnimationFrame(() => {
        state.framePending = false;
        state.rafId = null;
        const pending = state.pendingArgs;
        state.pendingArgs = null;

        if (pending && this.state.instances[id]) {
          pending.imageObject.invokeMethodAsync(
            "CropperIsMoved",
            this.getJSEventData(pending.event, pending.correlationId),
          );
        }
      });
    } else {
      state.pendingArgs = { imageObject, event: e, correlationId: id };
    }
  }

  onCropEnd(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    e: Event,
    id: string | undefined,
  ) {
    imageObject.invokeMethodAsync("CropperIsEnded", this.getJSEventData(e, id));
  }

  onCrop(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    e: Event,
    id: string | undefined,
  ) {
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

        if (pending && this.state.instances[id]) {
          this.dispatchCropNow(pending.imageObject, pending.event, pending.correlationId, state);
        }

        state.lastSignature = null;
      });
    } else {
      state.pendingArgs = { imageObject, event: e, correlationId: id };
    }
  }

  private dispatchCropNow(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    e: Event,
    id: string | undefined,
    state?: { lastSignature: string | null },
  ) {
    const rawDetail = this.getData(id ?? "", false);
    const signature = `${rawDetail.x}|${rawDetail.y}|${rawDetail.width}|${rawDetail.height}|${rawDetail.rotate}|${rawDetail.scaleX}|${rawDetail.scaleY}`;

    if (state && state.lastSignature === signature) {
      return;
    }

    if (state) {
      state.lastSignature = signature;
    }

    const detail = rawDetail as unknown as DataEventTypes.Data.CropperEventDataJS;
    imageObject.invokeMethodAsync("CropperIsCroped", this.getJSEventData(e, id, detail));
  }

  onZoom(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    e: Event,
    id: string | undefined,
  ) {
    const customEvent = e as CustomEvent;
    const image = id ? this.getCropperParts(id).image : undefined;
    const cachedRatios = id ? this.state.zoomEventRatios[id] : undefined;
    const imageRatio = image ? this.getImageZoomRatio(image) : undefined;
    const scale = customEvent.detail?.scale;
    const oldRatio =
      customEvent.detail?.oldRatio ??
      (scale !== undefined && imageRatio !== undefined ? imageRatio / (1 + scale) : undefined) ??
      customEvent.detail?.ratio ??
      cachedRatios?.oldRatio ??
      imageRatio ??
      0;
    const requestedRatio =
      customEvent.detail?.ratio ??
      (scale !== undefined ? oldRatio * (1 + scale) : undefined) ??
      cachedRatios?.ratio ??
      imageRatio ??
      0;
    const ratio = id ? this.clampZoomRatio(id, requestedRatio) : requestedRatio;

    if (id && image && imageRatio && Math.abs(requestedRatio - ratio) > 0.0001) {
      e.preventDefault();
      e.stopImmediatePropagation();
      image.$zoom(ratio / imageRatio - 1);
    } else if (image && imageRatio && Math.abs(imageRatio - ratio) > 0.0001) {
      image.$zoom(ratio / imageRatio - 1);
    }

    imageObject.invokeMethodAsync(
      "CropperIsZoomed",
      this.getJSEventData(e, id, {
        oldRatio,
        ratio,
        originalEvent:
          customEvent.detail?.relatedEvent ?? customEvent.detail?.originalEvent ?? null,
      }),
    );
  }

  initCropper(
    id: CropperId,
    image: HTMLImageElement | HTMLCanvasElement,
    optionsImage: DataOptionsTypes.Data.CropperExtendedOptions,
    imageObject?: any,
  ) {
    if (!image) throw new Error("Parameter 'image' must not be null");
    if (!optionsImage) throw new Error("Parameter 'optionsImage' must not be null");
    optionsImage.correlationId = id;
    const container = image.parentElement ?? undefined;
    const options: CropperOptions = {
      container,
      template: buildCropperTemplate(optionsImage),
    };
    const correlationId: string | undefined = optionsImage.correlationId;

    try {
      if (image instanceof HTMLImageElement || image instanceof HTMLCanvasElement) {
        this.destroy(id);

        const cropper: Cropper = createCropper(image, options);
        this.state.instances[id] = cropper;
        this.applyOptions(id, optionsImage);

        if (imageObject) {
          this.registerEvents(id, imageObject, correlationId);
        }
      } else {
        throw new TypeError(
          `Unsupported element type for Cropper: ${Object.prototype.toString.call(image)}`,
        );
      }
    } catch (error) {
      console.log(error);
    }
  }

  // --------------------------
  // Chunked Blob Streaming
  // --------------------------

  async readBlobInChunks(
    blob: Blob | null,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    maximumReceiveChunkSize?: number,
  ) {
    await BlobHelper.Helpers.readBlobInChunks(
      blob,
      dotNetImageReceiverRef,
      maximumReceiveChunkSize,
    );
  }

  sendCanvasInChunks(
    canvas: HTMLCanvasElement,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.backgroundExports.sendCanvasInChunks(
      canvas,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  sendImageInChunks(
    cropperComponentId: CropperId,
    options: LegacyCroppedCanvasOptions,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.backgroundExports.sendImageInChunks(
      cropperComponentId,
      options,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  sendCanvasObjectUrlInBackground(
    canvas: HTMLCanvasElement,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.backgroundExports.sendCanvasObjectUrlInBackground(
      canvas,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  sendCroppedCanvasObjectUrlInBackground(
    cropperComponentId: CropperId,
    options: LegacyCroppedCanvasOptions,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.backgroundExports.sendCroppedCanvasObjectUrlInBackground(
      cropperComponentId,
      options,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  private getCropperParts(id: CropperId): CropperInstanceParts {
    const parts = this.tryGetCropperParts(id);

    if (!parts) {
      throw new Error(`Cropper instance '${id}' was not found.`);
    }

    return parts;
  }

  private tryGetCropperParts(id: CropperId): CropperInstanceParts | undefined {
    const instance = this.state.instances[id];

    if (!instance) {
      return undefined;
    }

    const canvas = instance.getCropperCanvas();
    const image = instance.getCropperImage();
    const selection = this.getActiveSelection(instance);

    if (!canvas || !image || !selection) {
      return undefined;
    }

    return { instance, canvas, image, selection };
  }

  private getActiveSelection(instance: Cropper): CropperSelection | null {
    const selections = this.getSelections(instance);

    return selections.find((selection) => selection.active) ?? instance.getCropperSelection();
  }

  private getSelections(instance: Cropper): CropperSelection[] {
    return Array.from((instance as CropperWithSelections).getCropperSelections?.() ?? []);
  }

  private getSelectionFromEvent(event: Event): CropperSelection | null {
    const target = event.target;

    return target instanceof Element && target.localName === CROPPER_SELECTION
      ? (target as CropperSelection)
      : null;
  }

  private applyOptions(id: CropperId, options: DataOptionsTypes.Data.CropperExtendedOptions) {
    const { canvas, image, selection } = this.getCropperParts(id);

    this.state.instanceOptions[id] = {
      selectionMaximumCount: options.selectionMaximumCount,
      zoomOnTouch: options.zoomOnTouch ?? true,
      zoomOnWheel: options.zoomOnWheel ?? true,
    };

    canvas.background = options.canvasOptions?.background ?? options.background ?? true;
    canvas.hidden = options.canvasOptions?.hidden ?? options.canvasHidden ?? false;
    canvas.themeColor = options.canvasOptions?.themeColor ?? options.canvasThemeColor ?? "#39f";
    this.applyOptionalElementOptions(canvas, {
      slottable: options.canvasOptions?.slottable,
    });
    canvas.scaleStep = options.canvasOptions?.scaleStep ?? options.wheelZoomRatio ?? 0.1;
    canvas.disabled = options.canvasOptions?.disabled ?? options.disabled ?? false;
    image.hidden = options.imageOptions?.hidden ?? options.imageHidden ?? false;
    image.translatable = options.imageOptions?.translatable ?? options.movable ?? true;
    image.rotatable = options.imageOptions?.rotatable ?? options.rotatable ?? true;
    image.scalable = options.imageOptions?.scalable ?? options.scalable ?? true;
    image.skewable = options.imageOptions?.skewable ?? options.skewable ?? true;
    image.initialFit = options.imageOptions?.initialFit ?? options.imageInitialFit ?? "contain";
    image.zoomAroundCenter =
      options.imageOptions?.zoomAroundCenter ?? options.imageZoomAroundCenter ?? false;
    this.applyOptionalElementOptions(image, {
      maxFit: options.imageOptions?.maxFit ?? options.imageMaxFit,
      minFit: options.imageOptions?.minFit ?? options.imageMinFit,
      maxInset: options.imageOptions?.maxInset ?? options.imageMaxInset,
      minInset: options.imageOptions?.minInset ?? options.imageMinInset,
      slottable: options.imageOptions?.slottable,
    });

    const imageAlt = options.imageOptions?.alt ?? options.imageAlt;

    if (imageAlt !== undefined && imageAlt !== null) {
      image.alt = imageAlt;
    }

    selection.initialCoverage =
      options.selectionOptions?.initialCoverage ?? getInitialCoverage(options);
    selection.aspectRatio = options.selectionOptions?.aspectRatio ?? options.aspectRatio ?? NaN;
    selection.initialAspectRatio =
      options.selectionOptions?.initialAspectRatio ?? options.initialAspectRatio ?? NaN;
    this.applyOptionalElementOptions(selection, {
      x: options.selectionOptions?.x,
      y: options.selectionOptions?.y,
      width: options.selectionOptions?.width,
      height: options.selectionOptions?.height,
      borderRadius: options.selectionOptions?.borderRadius ?? options.selectionBorderRadius,
      maxInset: options.selectionOptions?.maxInset ?? options.selectionMaxInset,
      minInset: options.selectionOptions?.minInset ?? options.selectionMinInset,
      slottable: options.selectionOptions?.slottable,
    });
    selection.movable = options.selectionOptions?.movable ?? options.cropBoxMovable ?? true;
    selection.resizable = options.selectionOptions?.resizable ?? options.cropBoxResizable ?? true;
    selection.resizeAroundCenter =
      options.selectionOptions?.resizeAroundCenter ?? options.selectionResizeAroundCenter ?? false;
    selection.zoomable = options.selectionOptions?.zoomable ?? options.zoomable ?? false;
    selection.zoomAroundCenter =
      options.selectionOptions?.zoomAroundCenter ?? options.selectionZoomAroundCenter ?? false;
    selection.keyboard = options.selectionOptions?.keyboard ?? options.keyboard ?? false;
    selection.outlined = options.selectionOptions?.outlined ?? options.outlined ?? false;
    selection.hidden =
      options.selectionOptions?.hidden ?? options.selectionHidden ?? options.autoCrop === false;
    selection.dynamic = options.selectionOptions?.dynamic ?? options.selectionDynamic ?? false;
    selection.linked = options.selectionOptions?.linked ?? options.selectionLinked ?? false;
    selection.multiple = options.selectionOptions?.multiple ?? options.selectionMultiple ?? false;
    selection.precise = options.selectionOptions?.precise ?? options.selectionPrecise ?? false;

    this.applyOptionalElementOptions(canvas.querySelector("cropper-shade"), {
      hidden: options.shadeOptions?.hidden ?? options.shadeHidden,
      x: options.shadeOptions?.x,
      y: options.shadeOptions?.y,
      width: options.shadeOptions?.width,
      height: options.shadeOptions?.height,
      borderRadius: options.shadeOptions?.borderRadius ?? options.shadeBorderRadius,
      themeColor: options.shadeOptions?.themeColor ?? options.shadeThemeColor,
      slottable: options.shadeOptions?.slottable,
    });
    this.applyOptionalElementOptions(canvas.querySelector("cropper-handle[plain]"), {
      hidden: options.handleOptions?.hidden ?? options.handleHidden,
      action: getCanvasAction(
        options.handleOptions?.action ?? options.handleAction ?? options.dragMode,
      ),
      plain: options.handleOptions?.plain ?? options.handlePlain,
      themeColor: options.handleOptions?.themeColor ?? options.handleThemeColor,
      slottable: options.handleOptions?.slottable,
    });
    this.applyOptionalElementOptions(selection.querySelector("cropper-grid"), {
      hidden: options.gridOptions?.hidden ?? options.gridHidden,
      rows: options.gridOptions?.rows ?? options.gridRows,
      columns: options.gridOptions?.columns ?? options.gridColumns,
      bordered: options.gridOptions?.bordered ?? options.gridBordered,
      covered: options.gridOptions?.covered ?? options.gridCovered,
      themeColor: options.gridOptions?.themeColor ?? options.gridThemeColor,
      slottable: options.gridOptions?.slottable,
    });
    this.applyOptionalElementOptions(selection.querySelector("cropper-crosshair"), {
      hidden: options.crosshairOptions?.hidden ?? options.crosshairHidden,
      centered: options.crosshairOptions?.centered ?? options.crosshairCentered,
      themeColor: options.crosshairOptions?.themeColor ?? options.crosshairThemeColor,
      slottable: options.crosshairOptions?.slottable,
    });
    this.applyOptionalElementOptions(selection.querySelector("cropper-handle[action='move']"), {
      hidden: options.moveHandleOptions?.hidden ?? options.moveHandleHidden,
      action: getSelectionMoveAction(options.moveHandleOptions?.action ?? options.moveHandleAction),
      themeColor: options.moveHandleOptions?.themeColor ?? options.moveHandleThemeColor,
      slottable: options.moveHandleOptions?.slottable,
    });

    const resizeHandles = selection.querySelectorAll(
      "cropper-handle[action$='-resize']",
    ) as NodeListOf<Element>;

    for (const handle of Array.from(resizeHandles)) {
      this.applyOptionalElementOptions(handle, {
        hidden: options.resizeHandleOptions?.hidden ?? options.resizeHandleHidden,
        themeColor: options.resizeHandleOptions?.themeColor ?? options.resizeHandleThemeColor,
        slottable: options.resizeHandleOptions?.slottable,
      });
    }

    if (options.minCanvasWidth) {
      canvas.style.minWidth = `${options.minCanvasWidth}px`;
    }

    if (options.minCanvasHeight) {
      canvas.style.minHeight = `${options.minCanvasHeight}px`;
    }

    if (options.minCropBoxWidth) {
      selection.style.minWidth = `${options.minCropBoxWidth}px`;
    }

    if (options.minCropBoxHeight) {
      selection.style.minHeight = `${options.minCropBoxHeight}px`;
    }

    if (options.setDataOptions) {
      this.setData(id, options.setDataOptions);
    }

    this.initializePreviewElements(id, options.preview);
  }

  private applyOptionalElementOptions(element: Element | null, options: Record<string, unknown>) {
    if (!element) {
      return;
    }

    const target = element as unknown as Record<string, unknown>;

    for (const key of Object.keys(options)) {
      const value = options[key];

      if (value !== undefined && value !== null) {
        target[key] = value;
      }
    }
  }

  private getElementOffset(element: Element) {
    const bounds = element.getBoundingClientRect();

    return {
      left: bounds.left + window.pageXOffset,
      top: bounds.top + window.pageYOffset,
    };
  }

  private registerEvents(
    id: CropperId,
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    correlationId: string | undefined,
  ) {
    const { canvas, image } = this.getCropperParts(id);
    const handlers: Array<{
      element: EventTarget;
      type: string;
      listener: EventListener;
      capture?: boolean;
    }> = [];
    const add = (element: EventTarget, type: string, listener: EventListener) => {
      element.addEventListener(type, listener);
      handlers.push({ element, type, listener, capture: false });
    };
    const addCapture = (element: EventTarget, type: string, listener: EventListener) => {
      element.addEventListener(type, listener, true);
      handlers.push({ element, type, listener, capture: true });
    };

    image.$ready(() => {
      this.onReady(imageObject, correlationId);
      this.dispatchCropNow(imageObject, getSyntheticEvent("crop"), correlationId);
    });
    add(canvas, "actionstart", (event) => this.onCropStart(imageObject, event, correlationId));
    add(canvas, "actionmove", (event) => this.onCropMove(imageObject, event, correlationId));
    add(canvas, "actionend", (event) => this.onCropEnd(imageObject, event, correlationId));
    addCapture(canvas, "action", (event) => this.ensureActionRelatedEvent(event as CustomEvent));
    addCapture(canvas, "action", (event) =>
      this.preventSelectionAboveMaximum(id, event as CustomEvent),
    );
    addCapture(canvas, "action", (event) =>
      this.ensureCanvasSelectAction(canvas, event as CustomEvent),
    );
    addCapture(canvas, "action", (event) =>
      this.preventLimitedNativeZoom(id, imageObject, event as CustomEvent, correlationId),
    );
    add(canvas, "action", (event) =>
      this.keepSelectionsVisibleOnCanvasSelect(id, event as CustomEvent),
    );
    add(canvas, "action", (event) => this.replaceSelectionOnCanvasSelect(id, event as CustomEvent));
    add(canvas, "action", (event) => {
      const customEvent = event as CustomEvent;

      if (customEvent.detail?.action === ACTION_SCALE) {
        this.onZoom(imageObject, event, correlationId);
      } else {
        this.onCrop(imageObject, event, correlationId);
      }
    });
    add(canvas, "change", (event) => this.onCrop(imageObject, event, correlationId));

    this.state.eventHandlers[id] = handlers;
  }

  private preventSelectionAboveMaximum(id: CropperId, event: CustomEvent) {
    const detail = event.detail as CropperSelectionActionDetail | undefined;

    if (detail?.action !== ACTION_SELECT) {
      return;
    }

    const { instance, selection } = this.getCropperParts(id);

    if (!selection.multiple) {
      return;
    }

    const maximumCount = this.state.instanceOptions[id]?.selectionMaximumCount;

    if (!maximumCount || this.getSelections(instance).length < maximumCount) {
      return;
    }

    event.preventDefault();
    event.stopImmediatePropagation();
  }

  private keepSelectionsVisibleOnCanvasSelect(id: CropperId, event: CustomEvent) {
    if ((event.detail as CropperSelectionActionDetail | undefined)?.action !== ACTION_SELECT) {
      return;
    }

    const selections = this.getSelections(this.getCropperParts(id).instance);

    if (selections.length <= 1) {
      return;
    }

    queueMicrotask(() => {
      this.getSelections(this.getCropperParts(id).instance).forEach((selection) =>
        this.ensureVisibleSelection(selection),
      );
    });
  }

  private replaceSelectionOnCanvasSelect(id: CropperId, event: CustomEvent) {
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

    this.ensureSelectionActionCoordinates(detail);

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

    const { canvas, selection } = this.getCropperParts(id);

    if (selection.multiple) {
      return;
    }

    const offset = this.getElementOffset(canvas);
    const nextSelection = this.getLimitedSelection(id, {
      x: detail.startX - offset.left,
      y: detail.startY - offset.top,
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

  private ensureSelectionActionCoordinates(detail: CropperSelectionActionDetail) {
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

  private ensureActionRelatedEvent(event: CustomEvent) {
    if (!event.detail) {
      return;
    }

    const target = event.target instanceof Element ? event.target : document.body;

    if (event.detail.relatedEvent) {
      event.detail.relatedEvent = this.ensureMouseEventTarget(event.detail.relatedEvent, target);
      return;
    }

    const bounds = target.getBoundingClientRect();

    event.detail.relatedEvent = this.getSyntheticMouseEvent("pointermove", target, {
      bubbles: true,
      cancelable: true,
      clientX: event.detail.startX ?? event.detail.endX ?? bounds.left + bounds.width / 2,
      clientY: event.detail.startY ?? event.detail.endY ?? bounds.top + bounds.height / 2,
      shiftKey: false,
    });
  }

  private ensureCanvasSelectAction(canvas: CropperCanvas, event: CustomEvent) {
    if (event.detail?.action !== ACTION_MOVE || !this.isCanvasSelectAction(canvas)) {
      return;
    }

    event.detail.action = ACTION_SELECT;
  }

  private isCanvasSelectAction(canvas: CropperCanvas) {
    const handle = canvas.querySelector("cropper-handle[plain]") as Element | null;

    return handle?.getAttribute("action") === ACTION_SELECT;
  }

  private preventLimitedNativeZoom(
    id: CropperId,
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    event: CustomEvent,
    correlationId: string | undefined,
  ) {
    if (event.detail?.action !== ACTION_SCALE) {
      return;
    }

    const { image } = this.getCropperParts(id);
    const imageRatio = this.getImageZoomRatio(image);
    const scale = event.detail?.scale;
    const requestedRatio =
      event.detail?.ratio ??
      (typeof scale === "number" ? imageRatio * (1 + scale) : undefined) ??
      imageRatio;
    const ratio = this.clampZoomRatio(id, requestedRatio);

    if (imageRatio === 0) {
      return;
    }

    event.detail.oldRatio ??= imageRatio;
    event.detail.ratio = ratio;
    event.detail.scale = ratio / imageRatio - 1;

    if (Math.abs(requestedRatio - ratio) <= 0.0001) {
      return;
    }

    event.preventDefault();
    event.stopImmediatePropagation();
    image.$zoom(ratio / imageRatio - 1);
    this.onZoom(imageObject, event, correlationId);
  }

  private getSyntheticMouseEvent(
    type: string,
    target: Element,
    eventInit: MouseEventInit,
  ): MouseEvent {
    const event = new MouseEvent(type, eventInit);

    return this.ensureMouseEventTarget(event, target) as MouseEvent;
  }

  private ensureMouseEventTarget(event: Event, target: Element): Event {
    if (event.target instanceof Element) {
      return event;
    }

    Object.defineProperty(event, "target", {
      configurable: true,
      value: target,
    });

    return event;
  }

  private unregisterEvents(id: CropperId) {
    const handlers = this.state.eventHandlers[id] ?? [];

    for (const handler of handlers) {
      handler.element.removeEventListener(handler.type, handler.listener, handler.capture);
    }

    delete this.state.eventHandlers[id];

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

  private initializePreviewElements(
    id: CropperId,
    preview: DataOptionsTypes.Data.CropperExtendedOptions["preview"],
  ) {
    if (!preview) {
      return;
    }

    const elements = this.getPreviewElements(preview);

    for (const element of elements) {
      this.initializeViewer(id, element as HTMLElement);
    }
  }

  private getPreviewElements(
    preview: DataOptionsTypes.Data.CropperExtendedOptions["preview"],
  ): Element[] {
    if (!preview) {
      return [];
    }

    if (typeof preview === "string") {
      return Array.from(document.querySelectorAll(preview));
    }

    if (preview instanceof Element) {
      return [preview];
    }

    return Array.from(preview as ArrayLike<Element>);
  }

  private getLimitedSelection(_id: CropperId, selection: LegacySelectionData) {
    return {
      x: selection.x ?? selection.left ?? 0,
      y: selection.y ?? selection.top ?? 0,
      width: selection.width ?? 0,
      height: selection.height ?? 0,
    };
  }

  private ensureVisibleSelection(selection: CropperSelection) {
    if (!selection.hidden && selection.width > 0 && selection.height > 0) {
      return;
    }

    selection.hidden = false;
    selection.$reset();
  }
}

window.cropper = new CropperDecorator();
window.cropperUrlImageHelper = new UrlImageHelper.Helpers.CropperUrlImageHelper();
