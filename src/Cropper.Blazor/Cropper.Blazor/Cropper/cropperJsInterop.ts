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
import { CropperCanvasInteropCommands } from "./commands/cropperCanvasInteropCommands";
import { CropperDataInteropCommands } from "./commands/cropperDataInteropCommands";
import { CropperImageInteropCommands } from "./commands/cropperImageInteropCommands";
import { CropperSelectionInteropCommands } from "./commands/cropperSelectionInteropCommands";
import {
  CropperViewerInteropCommands,
  getCropperSelections,
} from "./commands/cropperViewerInteropCommands";
import {
  CENTER_DIVISOR,
  CROPPER_ATTRIBUTES,
  CROPPER_DOM_EVENTS,
  CROPPER_LEGACY_EVENTS,
  CROPPER_SELECTORS,
  DEFAULT_FILE_INDEX,
  INTEROP_ERROR_MESSAGES,
  MATRIX_2D_INDEX,
  ZOOM_RATIO_EPSILON,
} from "./constants/cropperInteropConstants";
import {
  clamp,
  getCropperSelectionCanvasOptions,
  getJSEventData,
  getJSEventDataDetail,
  getRotationInDegrees,
  getSyntheticEvent,
  roundNumericProperties,
} from "./helpers/cropperEventHelpers";
import { buildCropperTemplate, getCanvasAction } from "./helpers/cropperTemplateBuilder";
import { CropperBackgroundExports } from "./services/cropperBackgroundExports";
import { CropperEventDispatcher } from "./services/cropperEventDispatcher";
import { applyCropperOptions, getPreviewElements } from "./services/cropperOptionsApplier";
import type {
  CropperId,
  CropperInstanceParts,
  CropperRuntimeState,
  CropperSelectionActionDetail,
  CropperSelectionShape,
  CropperViewerOptions,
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
  private readonly eventDispatcher = new CropperEventDispatcher({
    hasInstance: (id) => Boolean(this.state.instances[id]),
    getCropperParts: (id) => this.getCropperParts(id),
    getData: (id, rounded) => this.getData(id, rounded),
    getZoomEventRatios: (id) => this.state.zoomEventRatios[id],
    getImageZoomRatio: (image) => CropperDecorator.getImageZoomRatio(image),
    clampZoomRatio: (id, ratio) => this.clampZoomRatio(id, ratio),
  });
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
    (image) => CropperDecorator.getImageZoomRatio(image),
    (id, ratio) => this.clampZoomRatio(id, ratio),
    (id, canvas, oldRatio, ratio) => this.dispatchZoomEvent(id, canvas, oldRatio, ratio),
    (type) => getSyntheticEvent(type),
  );
  private readonly selectionCommands = new CropperSelectionInteropCommands(
    (id) => this.getCropperParts(id),
    (id) => getCropperSelections(this.getCropperParts(id).instance),
    (id, selection) => this.getLimitedSelection(id, selection),
    (selection) => CropperDecorator.ensureVisibleSelection(selection),
    (options, source) => getCropperSelectionCanvasOptions(options, source),
  );
  private readonly dataCommands = new CropperDataInteropCommands(
    (id) => this.getCropperParts(id),
    (id, selection) => this.getLimitedSelection(id, selection),
    (selection) => CropperDecorator.ensureVisibleSelection(selection),
    (data) => roundNumericProperties(data),
    (transform) => getRotationInDegrees(transform),
    (options, source) => getCropperSelectionCanvasOptions(options, source),
  );
  private readonly viewerCommands = new CropperViewerInteropCommands(
    (id) => this.tryGetCropperParts(id),
    this.state.viewers,
  );
  private readonly backgroundExports = new CropperBackgroundExports(
    this.dataCommands,
    this.selectionCommands,
    (id, url, revokePreviousBlobUrl) => this.replace(id, url, revokePreviousBlobUrl),
    (blob, receiver, maxChunkSize) => this.readBlobInChunks(blob, receiver, maxChunkSize),
  );

  clear(id: CropperId) {
    const { selection } = this.getCropperParts(id);

    selection.$clear();

    selection.dispatchEvent(getSyntheticEvent(CROPPER_DOM_EVENTS.CHANGE));
  }

  crop(id: CropperId) {
    const { selection } = this.getCropperParts(id);

    CropperDecorator.ensureVisibleSelection(selection);

    selection.dispatchEvent(getSyntheticEvent(CROPPER_DOM_EVENTS.CHANGE));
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

  async getCanvasInBackground(
    id: CropperId,
    options: LegacyCroppedCanvasOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    return this.backgroundExports.getCanvasInBackground(id, options, dotNetCanvasReceiverRef);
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

  replace(id: CropperId, url: string, revokePreviousBlobUrl = false) {
    this.imageCommands.replace(id, url, revokePreviousBlobUrl);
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

  renderSelection(id: CropperId) {
    return this.selectionCommands.renderSelection(id);
  }

  moveSelection(id: CropperId, x: number, y?: NullableNumber) {
    return this.selectionCommands.moveSelection(id, x, y);
  }

  moveSelectionTo(id: CropperId, x: number, y: number) {
    return this.selectionCommands.moveSelectionTo(id, x, y);
  }

  resizeSelection(
    id: CropperId,
    action: string,
    offsetX?: NullableNumber,
    offsetY?: NullableNumber,
    aspectRatio?: NullableNumber,
  ) {
    return this.selectionCommands.resizeSelection(id, action, offsetX, offsetY, aspectRatio);
  }

  zoomSelection(id: CropperId, scale: number, x?: NullableNumber, y?: NullableNumber) {
    return this.selectionCommands.zoomSelection(id, scale, x, y);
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
    revokePreviousBlobUrl = false,
  ) {
    this.backgroundExports.replaceImageInBackground(
      id,
      imageStream,
      dotNetImageReceiverRef,
      maximumReceiveChunkSize,
      revokePreviousBlobUrl,
    );
  }

  replaceImageFromInputElementInBackground(
    id: CropperId,
    inputElement: HTMLInputElement | null,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    fileIndex = DEFAULT_FILE_INDEX,
    maximumReceiveChunkSize?: number,
    revokePreviousBlobUrl = false,
  ) {
    this.backgroundExports.replaceImageFromInputElementInBackground(
      id,
      inputElement,
      dotNetImageReceiverRef,
      fileIndex,
      maximumReceiveChunkSize,
      revokePreviousBlobUrl,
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
    selectionIndexOrViewerElementId?: number | string | null,
    viewerElementIdOrOptions?: string | CropperViewerOptions | null,
    viewerOptions?: CropperViewerOptions | null,
  ) {
    this.viewerCommands.initializeViewer(
      id,
      viewerElement,
      selectionIndexOrViewerElementId,
      viewerElementIdOrOptions,
      viewerOptions,
    );
  }

  rotate(id: CropperId, degree: number, x?: NullableNumber, y?: NullableNumber) {
    return this.imageCommands.rotate(id, degree, x, y);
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

  setAction(id: CropperId, action: string) {
    this.canvasCommands.setAction(id, action);
  }

  setDragMode(id: CropperId, mode: string) {
    this.canvasCommands.setDragMode(id, mode);
  }

  changeShade(
    id: CropperId,
    x: number,
    y: number,
    width?: NullableNumber,
    height?: NullableNumber,
  ) {
    this.canvasCommands.changeShade(id, x, y, width, height);
  }

  resetShade(id: CropperId) {
    this.canvasCommands.resetShade(id);
  }

  renderShade(id: CropperId) {
    this.canvasCommands.renderShade(id);
  }

  skew(id: CropperId, x: number, y?: NullableNumber) {
    return this.imageCommands.skew(id, x, y);
  }

  translate(id: CropperId, x: number, y?: NullableNumber) {
    return this.imageCommands.translate(id, x, y);
  }

  transform(id: CropperId, a: number, b: number, c: number, d: number, e: number, f: number) {
    return this.imageCommands.transform(id, a, b, c, d, e, f);
  }

  setTransform(id: CropperId, matrix: number[]) {
    return this.imageCommands.setTransform(id, matrix);
  }

  getTransform(id: CropperId): number[] {
    return this.imageCommands.getTransform(id);
  }

  resetTransform(id: CropperId) {
    return this.imageCommands.resetTransform(id);
  }

  zoom(id: CropperId, ratio: number, x?: NullableNumber, y?: NullableNumber) {
    return this.imageCommands.zoom(id, ratio, x, y);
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
    const relatedEvent = CropperDecorator.getSyntheticMouseEvent(CROPPER_DOM_EVENTS.WHEEL, canvas, {
      bubbles: true,
      cancelable: true,
      clientX: bounds.left + bounds.width / CENTER_DIVISOR,
      clientY: bounds.top + bounds.height / CENTER_DIVISOR,
      shiftKey: false,
    });

    canvas.dispatchEvent(
      new CustomEvent(CROPPER_DOM_EVENTS.ACTION, {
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

  private static getImageZoomRatio(image: CropperImage) {
    const transform = image.$getTransform();

    return Math.hypot(transform[MATRIX_2D_INDEX.SCALE_X], transform[MATRIX_2D_INDEX.SKEW_Y]) || 1;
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
    this.eventDispatcher.onReady(imageObject, id);
  }

  onCropStart(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    e: Event,
    id: string | undefined,
  ) {
    this.eventDispatcher.onCropStart(imageObject, e, id);
  }

  onCropMove(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    e: Event,
    id: string | undefined,
  ) {
    this.eventDispatcher.onCropMove(imageObject, e, id);
  }

  onCropEnd(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    e: Event,
    id: string | undefined,
  ) {
    this.eventDispatcher.onCropEnd(imageObject, e, id);
  }

  onCrop(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    e: Event,
    id: string | undefined,
  ) {
    this.eventDispatcher.onCrop(imageObject, e, id);
  }

  onZoom(
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    e: Event,
    id: string | undefined,
  ) {
    this.eventDispatcher.onZoom(imageObject, e, id);
  }

  initCropper(
    id: CropperId,
    image: HTMLImageElement | HTMLCanvasElement,
    optionsImage: DataOptionsTypes.Data.CropperExtendedOptions,
    imageObject?: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
  ) {
    if (!image) throw new Error(INTEROP_ERROR_MESSAGES.NULL_IMAGE_PARAMETER);
    if (!optionsImage) throw new Error(INTEROP_ERROR_MESSAGES.NULL_OPTIONS_PARAMETER);
    optionsImage.correlationId = id;
    const container = image.parentElement ?? undefined;
    const options: CropperOptions = {
      container,
      template: optionsImage.template || buildCropperTemplate(optionsImage),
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
        throw new TypeError(INTEROP_ERROR_MESSAGES.unsupportedElementType(image));
      }
    } catch (error) {
      console.error(error);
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

  sendSelectionCanvasObjectUrlInBackground(
    cropperComponentId: CropperId,
    options: LegacyCroppedCanvasOptions,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.backgroundExports.sendSelectionCanvasObjectUrlInBackground(
      cropperComponentId,
      options,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  sendSelectionCanvasObjectUrlByIndexInBackground(
    cropperComponentId: CropperId,
    index: number,
    options: LegacyCroppedCanvasOptions,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.backgroundExports.sendSelectionCanvasObjectUrlByIndexInBackground(
      cropperComponentId,
      index,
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
      throw new Error(INTEROP_ERROR_MESSAGES.cropperNotFound(id));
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
    const selection = CropperDecorator.getActiveSelection(instance);

    if (!canvas || !image || !selection) {
      return undefined;
    }

    return { instance, canvas, image, selection };
  }

  private static getActiveSelection(instance: Cropper): CropperSelection | null {
    const selections = getCropperSelections(instance);

    return selections.find((selection) => selection.active) ?? instance.getCropperSelection();
  }

  private static getSelectionFromEvent(event: Event): CropperSelection | null {
    const target = event.target;

    return target instanceof Element && target.localName === CROPPER_SELECTION
      ? (target as CropperSelection)
      : null;
  }

  private applyOptions(id: CropperId, options: DataOptionsTypes.Data.CropperExtendedOptions) {
    applyCropperOptions(id, options, {
      getCropperParts: (cropperId) => this.getCropperParts(cropperId),
      setInstanceOptions: (cropperId, instanceOptions) => {
        this.state.instanceOptions[cropperId] = instanceOptions;
      },
      setData: (cropperId, data) => this.setData(cropperId, data),
      initializeViewer: (cropperId, element) => this.initializeViewer(cropperId, element),
    });
  }

  private static getElementOffset(element: Element) {
    const bounds = element.getBoundingClientRect();

    return {
      left: bounds.left + window.scrollX,
      top: bounds.top + window.scrollY,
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
      if (!this.state.instances[id]) {
        return;
      }

      this.onReady(imageObject, correlationId);
      this.eventDispatcher.dispatchCropNow(
        imageObject,
        getSyntheticEvent(CROPPER_LEGACY_EVENTS.CROP),
        correlationId,
      );
    });
    add(canvas, CROPPER_DOM_EVENTS.ACTION_START, (event) =>
      this.onCropStart(imageObject, event, correlationId),
    );
    add(canvas, CROPPER_DOM_EVENTS.ACTION_MOVE, (event) =>
      this.onCropMove(imageObject, event, correlationId),
    );
    add(canvas, CROPPER_DOM_EVENTS.ACTION_END, (event) =>
      this.onCropEnd(imageObject, event, correlationId),
    );
    addCapture(canvas, CROPPER_DOM_EVENTS.ACTION, (event) =>
      CropperDecorator.ensureActionRelatedEvent(event as CustomEvent),
    );
    addCapture(canvas, CROPPER_DOM_EVENTS.ACTION, (event) =>
      this.preventSelectionAboveMaximum(id, event as CustomEvent),
    );
    addCapture(canvas, CROPPER_DOM_EVENTS.ACTION, (event) =>
      CropperDecorator.ensureCanvasSelectAction(canvas, event as CustomEvent),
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
        this.onZoom(imageObject, event, correlationId);
      } else {
        this.onCrop(imageObject, event, correlationId);
      }
    });
    add(canvas, CROPPER_DOM_EVENTS.CHANGE, (event) =>
      this.onCrop(imageObject, event, correlationId),
    );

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

    if (!maximumCount || getCropperSelections(instance).length < maximumCount) {
      return;
    }

    event.preventDefault();
    event.stopImmediatePropagation();
  }

  private keepSelectionsVisibleOnCanvasSelect(id: CropperId, event: CustomEvent) {
    if ((event.detail as CropperSelectionActionDetail | undefined)?.action !== ACTION_SELECT) {
      return;
    }

    const selections = getCropperSelections(this.getCropperParts(id).instance);

    if (selections.length <= 1) {
      return;
    }

    queueMicrotask(() => {
      getCropperSelections(this.getCropperParts(id).instance).forEach((selection) =>
        CropperDecorator.ensureVisibleSelection(selection),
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

    CropperDecorator.ensureSelectionActionCoordinates(detail);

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

    const offset = CropperDecorator.getElementOffset(canvas);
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

  private static ensureSelectionActionCoordinates(detail: CropperSelectionActionDetail) {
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

  private static ensureActionRelatedEvent(event: CustomEvent) {
    if (!event.detail) {
      return;
    }

    const target = event.target instanceof Element ? event.target : document.body;

    if (event.detail.relatedEvent) {
      event.detail.relatedEvent = CropperDecorator.ensureMouseEventTarget(
        event.detail.relatedEvent,
        target,
      );
      return;
    }

    const bounds = target.getBoundingClientRect();

    event.detail.relatedEvent = CropperDecorator.getSyntheticMouseEvent(
      CROPPER_DOM_EVENTS.POINTER_MOVE,
      target,
      {
        bubbles: true,
        cancelable: true,
        clientX:
          event.detail.startX ?? event.detail.endX ?? bounds.left + bounds.width / CENTER_DIVISOR,
        clientY:
          event.detail.startY ?? event.detail.endY ?? bounds.top + bounds.height / CENTER_DIVISOR,
        shiftKey: false,
      },
    );
  }

  private static ensureCanvasSelectAction(canvas: CropperCanvas, event: CustomEvent) {
    if (event.detail?.action !== ACTION_MOVE || !CropperDecorator.isCanvasSelectAction(canvas)) {
      return;
    }

    event.detail.action = ACTION_SELECT;
  }

  private static isCanvasSelectAction(canvas: CropperCanvas) {
    const handle = canvas.querySelector(CROPPER_SELECTORS.PLAIN_HANDLE) as Element | null;

    return handle?.getAttribute(CROPPER_ATTRIBUTES.ACTION) === ACTION_SELECT;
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
    const imageRatio = CropperDecorator.getImageZoomRatio(image);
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

    if (Math.abs(requestedRatio - ratio) <= ZOOM_RATIO_EPSILON) {
      return;
    }

    event.preventDefault();
    event.stopImmediatePropagation();
    image.$zoom(ratio / imageRatio - 1);
    this.onZoom(imageObject, event, correlationId);
  }

  private static getSyntheticMouseEvent(
    type: string,
    target: Element,
    eventInit: MouseEventInit,
  ): MouseEvent {
    const event = new MouseEvent(type, eventInit);

    return CropperDecorator.ensureMouseEventTarget(event, target) as MouseEvent;
  }

  private static ensureMouseEventTarget(event: Event, target: Element): Event {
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
    this.eventDispatcher.cancelPendingDispatches(id);
  }

  private getPreviewElements(
    preview: DataOptionsTypes.Data.CropperExtendedOptions["preview"],
  ): Element[] {
    return getPreviewElements(preview);
  }

  private getLimitedSelection(_id: CropperId, selection: LegacySelectionData) {
    return {
      x: selection.x ?? selection.left ?? 0,
      y: selection.y ?? selection.top ?? 0,
      width: selection.width ?? 0,
      height: selection.height ?? 0,
    };
  }

  private static ensureVisibleSelection(selection: CropperSelection) {
    if (!selection.hidden && selection.width > 0 && selection.height > 0) {
      return;
    }

    selection.hidden = false;
    selection.$reset();
  }
}

window.cropper = new CropperDecorator();
window.cropperUrlImageHelper = new UrlImageHelper.Helpers.CropperUrlImageHelper();
