import { ACTION_SCALE } from "cropperjs";
import type Cropper from "cropperjs";
import type {
  CropperCanvas,
  CropperElement,
  CropperImage,
  CropperSelection,
  CropperShade,
  CropperViewer,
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
import {
  CropperElementEventCommands,
  type ElementEventReceiver,
} from "./commands/cropperElementEventCommands";
import { CropperElementInteropCommands } from "./commands/cropperElementInteropCommands";
import { CropperImageInteropCommands } from "./commands/cropperImageInteropCommands";
import { CropperSelectionInteropCommands } from "./commands/cropperSelectionInteropCommands";
import {
  CropperViewerInteropCommands,
  getCropperSelections,
} from "./commands/cropperViewerInteropCommands";
import { CROPPER_DOM_EVENTS } from "./constants/cropperEventConstants";
import { CENTER_DIVISOR, IDENTITY_SCALE, MATRIX_2D_INDEX } from "./constants/cropperMathConstants";
import { DEFAULT_FILE_INDEX } from "./constants/cropperProtocolConstants";
import { getCropperSelectionCanvasOptions } from "./helpers/cropperCanvasExportHelpers";
import { getSyntheticMouseEvent } from "./helpers/cropperCanvasEventGuards";
import {
  getJSEventData,
  getJSEventDataDetail,
  getSyntheticSelectionChangeEvent,
} from "./helpers/cropperEventHelpers";
import { getRotationInDegrees, roundNumericProperties } from "./helpers/cropperMathHelpers";
import { getCanvasAction } from "./helpers/cropperOptionResolvers";
import {
  clampZoomRatioWithBounds,
  computeCenteredInitialFitMatrix,
  getImageFitZoomBounds,
} from "./helpers/cropperZoomBounds";
import { CropperBackgroundExports } from "./services/cropperBackgroundExports";
import { CropperDomEventBridge } from "./services/cropperDomEventBridge";
import { CropperEventDispatcher } from "./services/cropperEventDispatcher";
import { CropperInstanceManager } from "./services/cropperInstanceManager";
import { applyCropperOptions } from "./services/cropperOptionsApplier";
import type {
  CropperEventHandlerRegistration,
  CropperId,
  CropperRuntimeState,
  CropperSelectionShape,
  CropperViewerOptions,
  LegacyCanvasData,
  CroppedCanvasExportOptions,
  LegacyCropBoxData,
  LegacyCropperData,
  LegacyCropperInstanceOptions,
  LegacySelectionData,
  NullableNumber,
  SelectionLimits,
  ZoomEventRatio,
  ZoomLimits,
} from "./cropperJsInterop.types";

declare global {
  interface Window {
    cropper: CropperFacade;
    cropperUrlImageHelper: UrlImageHelper.Helpers.CropperUrlImageHelper;
  }
}

export class CropperFacade {
  private readonly state: CropperRuntimeState = {
    instances: new Map<CropperId, Cropper>(),
    eventHandlers: new Map<CropperId, CropperEventHandlerRegistration[]>(),
    instanceOptions: new Map<CropperId, LegacyCropperInstanceOptions>(),
    resizeCleanups: new Map<CropperId, () => void>(),
    viewers: new WeakMap<HTMLElement, CropperViewer>(),
    zoomLimits: new Map<CropperId, ZoomLimits>(),
    zoomEventRatios: new Map<CropperId, ZoomEventRatio>(),
    selectionLimits: new Map<CropperId, SelectionLimits>(),
    selectionIndexLimits: new Map<CropperId, Map<number, SelectionLimits>>(),
  };
  private readonly instanceManager = new CropperInstanceManager({
    state: this.state,
    applyOptions: (id, options) => this.applyOptions(id, options),
    registerEvents: (id, imageObject, correlationId) =>
      this.registerEvents(id, imageObject, correlationId),
    unregisterEvents: (id) => this.domEventBridge.unregisterEvents(id),
    runWithImageRestrictSuspended: (id, action) => {
      this.domEventBridge.runWithImageRestrictSuspended(id, action);
      this.selectionCommands.enforceAllSelectionsLimits(id);
    },
  });
  private readonly eventDispatcher = new CropperEventDispatcher({
    hasInstance: (id) => this.state.instances.has(id),
    tryGetCropperParts: (id) => this.instanceManager.tryGetCropperParts(id),
    getData: (id, rounded) => this.getData(id, rounded),
    getZoomEventRatios: (id) => this.state.zoomEventRatios.get(id),
    getImageZoomRatio: (image) => CropperFacade.getImageZoomRatio(image),
    clampZoomRatio: (id, ratio) => this.clampZoomRatio(id, ratio),
  });
  private readonly domEventBridge = new CropperDomEventBridge({
    eventHandlers: this.state.eventHandlers,
    isCurrentInstance: (id, instance) => this.state.instances.get(id) === instance,
    getCropperParts: (id) => this.instanceManager.getCropperParts(id),
    tryGetCropperParts: (id) => this.instanceManager.tryGetCropperParts(id),
    getInstanceOptions: (id) => this.state.instanceOptions.get(id),
    getLimitedSelection: (id, selection) => this.getLimitedSelection(id, selection),
    ensureVisibleSelection: (selection) => CropperFacade.ensureVisibleSelection(selection),
    getImageZoomRatio: (image) => CropperFacade.getImageZoomRatio(image),
    clampZoomRatio: (id, ratio) => this.clampZoomRatio(id, ratio),
    hasSelectionLimits: (id) => this.selectionCommands.hasSelectionLimits(id),
    getEffectiveSelectionLimits: (id, index, selection) =>
      this.selectionCommands.getEffectiveSelectionLimits(id, index, selection),
    enforceSelectionLimitsByIndex: (id, index) =>
      this.selectionCommands.enforceSelectionLimitsByIndex(id, index),
    enforceAllSelectionsLimits: (id) => this.selectionCommands.enforceAllSelectionsLimits(id),
    isSelectionClamping: (selection) => this.selectionCommands.isSelectionClamping(selection),
    applyClampedSelection: (selection, rect) =>
      this.selectionCommands.applyClampedSelection(selection, rect),
    eventDispatcher: this.eventDispatcher,
  });
  private readonly canvasCommands = new CropperCanvasInteropCommands(
    (id) => this.instanceManager.getCropperParts(id),
    (action) => getCanvasAction(action),
  );
  private readonly imageCommands = new CropperImageInteropCommands(
    (id) => this.instanceManager.getCropperParts(id),
    (id, value) => {
      this.state.zoomLimits.set(id, value);
    },
    (image) => CropperFacade.getImageZoomRatio(image),
    (id, ratio) => this.clampZoomRatio(id, ratio),
    (id, canvas, oldRatio, ratio) => this.dispatchZoomEvent(id, canvas, oldRatio, ratio),
  );
  private readonly selectionCommands = new CropperSelectionInteropCommands(
    (id) => this.instanceManager.getCropperParts(id),
    (id) => getCropperSelections(this.instanceManager.getCropperParts(id).instance),
    (id, selection) => this.getLimitedSelection(id, selection),
    (selection) => CropperFacade.ensureVisibleSelection(selection),
    (options, source) => getCropperSelectionCanvasOptions(options, source),
    this.state.selectionLimits,
    this.state.selectionIndexLimits,
    (id) => Boolean(this.state.instanceOptions.get(id)?.restrictSelectionToImage),
  );
  private readonly dataCommands = new CropperDataInteropCommands(
    (id) => this.instanceManager.getCropperParts(id),
    (id, selection) => this.getLimitedSelection(id, selection),
    (selection) => CropperFacade.ensureVisibleSelection(selection),
    (data) => roundNumericProperties(data),
    (transform) => getRotationInDegrees(transform),
    (options, source) => getCropperSelectionCanvasOptions(options, source),
    (id) => Boolean(this.state.instanceOptions.get(id)?.restrictSelectionToImage),
  );
  private readonly viewerCommands = new CropperViewerInteropCommands(
    (id) => this.instanceManager.tryGetCropperParts(id),
    this.state.viewers,
  );
  private readonly backgroundExports = new CropperBackgroundExports(
    this.dataCommands,
    this.selectionCommands,
    (id, url, revokePreviousBlobUrl) => this.replace(id, url, revokePreviousBlobUrl),
    (blob, receiver, maxChunkSize) => this.readBlobInChunks(blob, receiver, maxChunkSize),
  );
  private readonly elementEventCommands = new CropperElementEventCommands();
  private readonly elementCommands = new CropperElementInteropCommands(this.backgroundExports);

  clear(id: CropperId) {
    const { selection } = this.instanceManager.getCropperParts(id);

    selection.$clear();

    selection.dispatchEvent(getSyntheticSelectionChangeEvent(selection));
  }

  crop(id: CropperId) {
    const { selection } = this.instanceManager.getCropperParts(id);

    CropperFacade.ensureVisibleSelection(selection);

    selection.dispatchEvent(getSyntheticSelectionChangeEvent(selection));
  }

  destroy(id: CropperId) {
    this.instanceManager.destroy(id);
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

  getCanvasInBackground(
    id: CropperId,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    this.backgroundExports.getCanvasInBackground(id, options, dotNetCanvasReceiverRef);
  }

  getCroppedCanvasInBackground(
    id: CropperId,
    options: CroppedCanvasExportOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    this.backgroundExports.getCroppedCanvasInBackground(id, options, dotNetCanvasReceiverRef);
  }

  getData(id: CropperId, rounded?: boolean) {
    return this.dataCommands.getData(id, rounded);
  }

  getImageData(id: CropperId) {
    return this.dataCommands.getImageData(id);
  }

  move(id: CropperId, offsetX: number, offsetY?: NullableNumber) {
    return this.imageCommands.move(id, offsetX, offsetY);
  }

  moveTo(id: CropperId, x: number, y?: NullableNumber) {
    return this.imageCommands.moveTo(id, x, y);
  }

  center(id: CropperId, size?: string | null) {
    return this.imageCommands.center(id, size);
  }

  replace(id: CropperId, url: string, revokePreviousBlobUrl = false) {
    this.imageCommands.replace(id, url, revokePreviousBlobUrl);
  }

  reset(id: CropperId) {
    const { canvas, image, selection } = this.instanceManager.getCropperParts(id);

    this.domEventBridge.runWithImageRestrictSuspended(id, () => {
      const matrix = computeCenteredInitialFitMatrix(canvas, image);

      if (matrix) {
        image.$setTransform(matrix);
      } else {
        image.$resetTransform();
        image.$center(image.initialFit);
      }

      selection.$reset();
    });
    this.selectionCommands.enforceAllSelectionsLimits(id);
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

  moveSelectionTo(id: CropperId, x: number, y?: NullableNumber) {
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
    width?: NullableNumber,
    height?: NullableNumber,
    aspectRatio?: NullableNumber,
  ) {
    return this.selectionCommands.changeSelection(id, x, y, width, height, aspectRatio);
  }

  changeSelectionByIndex(
    id: CropperId,
    index: number,
    x: number,
    y: number,
    width?: NullableNumber,
    height?: NullableNumber,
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

  getSelectionCanvasInBackground(
    id: CropperId,
    options: CroppedCanvasExportOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    this.backgroundExports.getSelectionCanvasInBackground(id, options, dotNetCanvasReceiverRef);
  }

  getSelectionCanvasByIndexInBackground(
    id: CropperId,
    index: number,
    options: CroppedCanvasExportOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    this.backgroundExports.getSelectionCanvasByIndexInBackground(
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

  syncStandaloneViewer(viewerElement: HTMLElement | null): boolean {
    return this.viewerCommands.syncStandaloneViewer(viewerElement);
  }

  unobserveViewerResize(viewerElement: HTMLElement | null): void {
    this.viewerCommands.unobserveViewerResize(viewerElement);
  }

  rotate(id: CropperId, degree: number, x?: NullableNumber, y?: NullableNumber) {
    return this.imageCommands.rotate(id, degree, x, y);
  }

  rotateTo(id: CropperId, degree: number) {
    return this.imageCommands.rotateTo(id, degree);
  }

  scale(id: CropperId, x: number, y?: NullableNumber) {
    return this.imageCommands.scale(id, x, y);
  }

  scaleX(id: CropperId, x: number) {
    return this.imageCommands.scaleX(id, x);
  }

  scaleY(id: CropperId, y: number) {
    return this.imageCommands.scaleY(id, y);
  }

  setAspectRatio(id: CropperId, ratio: number) {
    const instanceOptions = this.state.instanceOptions.get(id);

    if (instanceOptions) {
      instanceOptions.globalAspectRatio = ratio;
    }

    this.dataCommands.setAspectRatio(id, ratio);
    this.selectionCommands.enforceAllSelectionsLimits(id);
  }

  setCanvasData(id: CropperId, data: LegacyCanvasData) {
    return this.dataCommands.setCanvasData(id, data);
  }

  setCropBoxData(id: CropperId, data: LegacyCropBoxData) {
    const result = this.dataCommands.setCropBoxData(id, data);

    this.selectionCommands.enforceAllSelectionsLimits(id);

    return result;
  }

  setData(id: CropperId, data: LegacyCropperData) {
    this.dataCommands.setData(id, data);
    this.selectionCommands.enforceAllSelectionsLimits(id);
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

  zoomSelectionByIndex(
    id: CropperId,
    index: number,
    scale: number,
    x?: NullableNumber,
    y?: NullableNumber,
  ) {
    return this.selectionCommands.zoomSelectionByIndex(id, index, scale, x, y);
  }

  setSelectionAspectRatioByIndex(id: CropperId, index: number, aspectRatio: number) {
    this.selectionCommands.setSelectionAspectRatioByIndex(id, index, aspectRatio);
  }

  setSelectionZoomableByIndex(id: CropperId, index: number, zoomable: boolean) {
    this.selectionCommands.setSelectionZoomableByIndex(id, index, zoomable);
  }

  setSelectionLimits(id: CropperId, limits?: SelectionLimits | null) {
    this.selectionCommands.setSelectionLimits(id, limits);
  }

  setSelectionLimitsByIndex(id: CropperId, index: number, limits?: SelectionLimits | null) {
    this.selectionCommands.setSelectionLimitsByIndex(id, index, limits);
  }

  // --------------------------
  // Standalone element commands & events
  // --------------------------

  elementAddStyles(element: CropperElement | null, styles: string) {
    this.elementEventCommands.addStyles(element, styles);
  }

  elementNextTick(element: CropperElement | null) {
    return this.elementEventCommands.nextTick(element);
  }

  subscribeElementEvent(
    element: Element | null,
    eventType: string,
    dotNetRef: ElementEventReceiver,
    methodName: string,
  ) {
    this.elementEventCommands.subscribeEvent(element, eventType, dotNetRef, methodName);
  }

  unsubscribeElementEvent(element: Element | null, eventType?: string | null) {
    this.elementEventCommands.unsubscribeEvent(element, eventType);
  }

  canvasElementObserveResize(element: CropperCanvas | null) {
    this.elementCommands.canvasObserveResize(element);
  }

  canvasElementUnobserveResize(element: CropperCanvas | null) {
    this.elementCommands.canvasUnobserveResize(element);
  }

  canvasElementSetAction(element: CropperCanvas | null, action: string) {
    this.elementCommands.canvasSetAction(element, action);
  }

  canvasElementToCanvasInBackground(
    element: CropperCanvas | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    this.elementCommands.canvasToCanvasInBackground(element, options, dotNetCanvasReceiverRef);
  }

  canvasElementToObjectUrlInBackground(
    element: CropperCanvas | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.elementCommands.canvasToObjectUrlInBackground(
      element,
      options,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  canvasElementToDataInBackground(
    element: CropperCanvas | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.elementCommands.canvasToDataInBackground(
      element,
      options,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  imageElementReady(element: CropperImage | null) {
    return this.elementCommands.imageReady(element);
  }

  imageElementCenter(element: CropperImage | null, size?: string | null) {
    this.elementCommands.imageCenter(element, size);
  }

  imageElementMove(element: CropperImage | null, offsetX: number, offsetY?: NullableNumber) {
    this.elementCommands.imageMove(element, offsetX, offsetY);
  }

  imageElementMoveTo(element: CropperImage | null, x: number, y?: NullableNumber) {
    this.elementCommands.imageMoveTo(element, x, y);
  }

  imageElementRotate(
    element: CropperImage | null,
    angle: string | number,
    x?: NullableNumber,
    y?: NullableNumber,
  ) {
    this.elementCommands.imageRotate(element, angle, x, y);
  }

  imageElementZoom(
    element: CropperImage | null,
    scale: number,
    x?: NullableNumber,
    y?: NullableNumber,
  ) {
    this.elementCommands.imageZoom(element, scale, x, y);
  }

  imageElementScale(element: CropperImage | null, x: number, y?: NullableNumber) {
    this.elementCommands.imageScale(element, x, y);
  }

  imageElementSkew(element: CropperImage | null, x: number, y?: NullableNumber) {
    this.elementCommands.imageSkew(element, x, y);
  }

  imageElementTranslate(element: CropperImage | null, x: number, y?: NullableNumber) {
    this.elementCommands.imageTranslate(element, x, y);
  }

  imageElementTransform(
    element: CropperImage | null,
    a: number,
    b: number,
    c: number,
    d: number,
    e: number,
    f: number,
  ) {
    this.elementCommands.imageTransform(element, a, b, c, d, e, f);
  }

  imageElementSetTransform(element: CropperImage | null, matrix: number[]) {
    this.elementCommands.imageSetTransform(element, matrix);
  }

  imageElementGetTransform(element: CropperImage | null): number[] {
    return this.elementCommands.imageGetTransform(element);
  }

  imageElementResetTransform(element: CropperImage | null) {
    this.elementCommands.imageResetTransform(element);
  }

  selectionElementCenter(element: CropperSelection | null) {
    this.elementCommands.selectionCenter(element);
  }

  selectionElementMove(element: CropperSelection | null, x: number, y?: NullableNumber) {
    this.elementCommands.selectionMove(element, x, y);
  }

  selectionElementMoveTo(element: CropperSelection | null, x: number, y?: NullableNumber) {
    this.elementCommands.selectionMoveTo(element, x, y);
  }

  selectionElementResize(
    element: CropperSelection | null,
    action: string,
    offsetX?: NullableNumber,
    offsetY?: NullableNumber,
    aspectRatio?: NullableNumber,
  ) {
    this.elementCommands.selectionResize(element, action, offsetX, offsetY, aspectRatio);
  }

  selectionElementZoom(
    element: CropperSelection | null,
    scale: number,
    x?: NullableNumber,
    y?: NullableNumber,
  ) {
    this.elementCommands.selectionZoom(element, scale, x, y);
  }

  selectionElementChange(
    element: CropperSelection | null,
    x: number,
    y: number,
    width?: NullableNumber,
    height?: NullableNumber,
    aspectRatio?: NullableNumber,
  ) {
    this.elementCommands.selectionChange(element, x, y, width, height, aspectRatio);
  }

  selectionElementReset(element: CropperSelection | null) {
    this.elementCommands.selectionReset(element);
  }

  selectionElementClear(element: CropperSelection | null) {
    this.elementCommands.selectionClear(element);
  }

  selectionElementRender(element: CropperSelection | null) {
    this.elementCommands.selectionRender(element);
  }

  selectionElementToCanvasInBackground(
    element: CropperSelection | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    this.elementCommands.selectionToCanvasInBackground(element, options, dotNetCanvasReceiverRef);
  }

  selectionElementToObjectUrlInBackground(
    element: CropperSelection | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.elementCommands.selectionToObjectUrlInBackground(
      element,
      options,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  selectionElementToDataInBackground(
    element: CropperSelection | null,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.elementCommands.selectionToDataInBackground(
      element,
      options,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  shadeElementChange(
    element: CropperShade | null,
    x: number,
    y: number,
    width?: NullableNumber,
    height?: NullableNumber,
  ) {
    this.elementCommands.shadeChange(element, x, y, width, height);
  }

  shadeElementReset(element: CropperShade | null) {
    this.elementCommands.shadeReset(element);
  }

  shadeElementRender(element: CropperShade | null) {
    this.elementCommands.shadeRender(element);
  }

  get cropperInstances() {
    return this.state.instances;
  }

  private clampZoomRatio(id: CropperId, ratio: number) {
    const limits = this.state.zoomLimits.get(id);
    const parts = this.instanceManager.tryGetCropperParts(id);
    const fitBounds = parts ? getImageFitZoomBounds(parts.canvas, parts.image) : undefined;

    return clampZoomRatioWithBounds(ratio, limits, fitBounds);
  }

  private dispatchZoomEvent(id: CropperId, canvas: CropperCanvas, oldRatio: number, ratio: number) {
    this.state.zoomEventRatios.set(id, { oldRatio, ratio });
    const bounds = canvas.getBoundingClientRect();
    const relatedEvent = getSyntheticMouseEvent(CROPPER_DOM_EVENTS.WHEEL, canvas, {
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
          programmatic: true,
          ratio,
          relatedEvent,
        },
      }),
    );
  }

  private static getImageZoomRatio(image: CropperImage) {
    const transform = image.$getTransform();

    return (
      Math.hypot(transform[MATRIX_2D_INDEX.SCALE_X], transform[MATRIX_2D_INDEX.SKEW_Y]) ||
      IDENTITY_SCALE
    );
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
    activeEvents?: DataOptionsTypes.Data.CropperActiveEvents | null,
  ) {
    this.instanceManager.initCropper(id, image, optionsImage, imageObject, activeEvents);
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
    options: CroppedCanvasExportOptions,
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

  sendFullCanvasObjectUrlInBackground(
    cropperComponentId: CropperId,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.backgroundExports.sendFullCanvasObjectUrlInBackground(
      cropperComponentId,
      options,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  sendCroppedCanvasObjectUrlInBackground(
    cropperComponentId: CropperId,
    options: CroppedCanvasExportOptions,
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
    options: CroppedCanvasExportOptions,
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
    options: CroppedCanvasExportOptions,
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

  private applyOptions(id: CropperId, options: DataOptionsTypes.Data.CropperExtendedOptions) {
    applyCropperOptions(id, options, {
      getCropperParts: (cropperId) => this.instanceManager.getCropperParts(cropperId),
      tryGetCropperParts: (cropperId) => this.instanceManager.tryGetCropperParts(cropperId),
      setInstanceOptions: (cropperId, instanceOptions) => {
        this.state.instanceOptions.set(cropperId, instanceOptions);
      },
      setSelectionLimits: (cropperId, limits) => {
        this.setSelectionLimits(cropperId, limits);
      },
      setData: (cropperId, data) => this.setData(cropperId, data),
      initializeViewer: (cropperId, element) => this.initializeViewer(cropperId, element),
    });
  }

  private registerEvents(
    id: CropperId,
    imageObject: DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>,
    correlationId: string | undefined,
  ) {
    this.domEventBridge.registerEvents(id, imageObject, correlationId);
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

window.cropper = new CropperFacade();
window.cropperUrlImageHelper = new UrlImageHelper.Helpers.CropperUrlImageHelper();
