import type { CropperBlazor as CroppedCanvasReceiverTypes } from "../types/components/cropped-canvas-receiver.custom";
import type { CropperBlazor as ImageReceiverTypes } from "../types/components/image-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import { CropperBlazor as UrlImageHelper } from "../helpers/cropper-url-image-helper";
import type { CropperDataInteropCommands } from "../commands/cropperDataInteropCommands";
import type { CropperSelectionInteropCommands } from "../commands/cropperSelectionInteropCommands";
import type { CropperId, CroppedCanvasExportOptions } from "../cropperJsInterop.types";
import {
  CANVAS_RECEIVER_METHODS,
  DEFAULT_FILE_INDEX,
  IMAGE_RECEIVER_METHODS,
  INTEROP_ERROR_MESSAGES,
} from "../constants/cropperProtocolConstants";
import { safeInvokeError, scheduleMacrotask } from "../helpers/dotNetInteropHelpers";

declare const DotNet: DotNetTypes.Global.DotNetNamespace;

export class CropperBackgroundExports {
  constructor(
    private readonly dataCommands: Pick<
      CropperDataInteropCommands,
      "getCanvas" | "getCroppedCanvas"
    >,
    private readonly selectionCommands: Pick<
      CropperSelectionInteropCommands,
      "selectionToCanvas" | "selectionToCanvasByIndex"
    >,
    private readonly replaceImage: (
      id: CropperId,
      url: string,
      revokePreviousBlobUrl?: boolean,
    ) => void,
    private readonly readBlobInChunks: (
      blob: Blob | null,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      maximumReceiveChunkSize?: number,
    ) => Promise<void>,
    private readonly getUrlImageHelper: () => UrlImageHelper.Helpers.CropperUrlImageHelper = () =>
      window.cropperUrlImageHelper ?? new UrlImageHelper.Helpers.CropperUrlImageHelper(),
  ) {}

  getCanvasInBackground(
    id: CropperId,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    this.scheduleCanvasReferenceExport(
      () => this.dataCommands.getCanvas(id, options),
      dotNetCanvasReceiverRef,
    );
  }

  getCroppedCanvasInBackground(
    id: CropperId,
    options: CroppedCanvasExportOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    this.scheduleCanvasReferenceExport(
      () => this.dataCommands.getCroppedCanvas(id, options),
      dotNetCanvasReceiverRef,
    );
  }

  getSelectionCanvasInBackground(
    id: CropperId,
    options: CroppedCanvasExportOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    this.scheduleCanvasReferenceExport(
      () => this.selectionCommands.selectionToCanvas(id, options),
      dotNetCanvasReceiverRef,
    );
  }

  getSelectionCanvasByIndexInBackground(
    id: CropperId,
    index: number,
    options: CroppedCanvasExportOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    this.scheduleCanvasReferenceExport(
      () => this.resolveSelectionCanvasByIndex(id, index, options),
      dotNetCanvasReceiverRef,
    );
  }

  replaceImageInBackground(
    id: CropperId,
    imageStream: DotNetTypes.Global.DotNetStreamReference,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    maximumReceiveChunkSize?: number,
    revokePreviousBlobUrl = false,
  ) {
    // Claim the DotNetStreamReference handle synchronously during the JS interop call;
    // the async wrapper turns any synchronous throw into a rejected Promise cleanly.
    const startStreaming = async (): Promise<string> =>
      this.getUrlImageHelper().getImageUsingStreaming(imageStream);
    const pendingObjectUrl: Promise<string> = startStreaming();
    pendingObjectUrl.catch(() => undefined);

    this.scheduleBackgroundImageReplace(
      id,
      () => pendingObjectUrl,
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
    this.scheduleBackgroundImageReplace(
      id,
      (helper) => helper.getObjectUrlFromInputElement(inputElement, fileIndex),
      dotNetImageReceiverRef,
      maximumReceiveChunkSize,
      revokePreviousBlobUrl,
    );
  }

  sendCanvasInChunks(
    canvas: HTMLCanvasElement,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    scheduleMacrotask(() => {
      this.streamCanvasChunks(
        canvas,
        dotNetImageReceiverRef,
        type,
        encoderOptions,
        maximumReceiveChunkSize,
      );
    });
  }

  sendImageInChunks(
    cropperComponentId: CropperId,
    options: CroppedCanvasExportOptions,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.scheduleCanvasChunksExport(
      () => this.dataCommands.getCroppedCanvas(cropperComponentId, options),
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
    scheduleMacrotask(() => {
      this.streamCanvasAsObjectUrl(
        canvas,
        dotNetImageReceiverRef,
        type,
        encoderOptions,
        maximumReceiveChunkSize,
      );
    });
  }

  sendFullCanvasObjectUrlInBackground(
    cropperComponentId: CropperId,
    options: CroppedCanvasExportOptions | null | undefined,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.scheduleCanvasObjectUrlExport(
      () => this.dataCommands.getCanvas(cropperComponentId, options),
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
    this.scheduleCanvasObjectUrlExport(
      () => this.dataCommands.getCroppedCanvas(cropperComponentId, options),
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
    this.scheduleCanvasObjectUrlExport(
      () => this.selectionCommands.selectionToCanvas(cropperComponentId, options),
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
    this.scheduleCanvasObjectUrlExport(
      () => this.resolveSelectionCanvasByIndex(cropperComponentId, index, options),
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  exportCanvasReferenceInBackground(
    resolveCanvas: () => Promise<HTMLCanvasElement>,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    this.scheduleCanvasReferenceExport(resolveCanvas, dotNetCanvasReceiverRef);
  }

  exportCanvasObjectUrlInBackground(
    resolveCanvas: () => Promise<HTMLCanvasElement>,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.scheduleCanvasObjectUrlExport(
      resolveCanvas,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  exportCanvasChunksInBackground(
    resolveCanvas: () => Promise<HTMLCanvasElement>,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.scheduleCanvasChunksExport(
      resolveCanvas,
      dotNetImageReceiverRef,
      type,
      encoderOptions,
      maximumReceiveChunkSize,
    );
  }

  private scheduleCanvasChunksExport(
    resolveCanvas: () => Promise<HTMLCanvasElement>,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    scheduleMacrotask(async () => {
      try {
        const canvas = await resolveCanvas();

        this.streamCanvasChunks(
          canvas,
          dotNetImageReceiverRef,
          type,
          encoderOptions,
          maximumReceiveChunkSize,
        );
      } catch (error) {
        await safeInvokeError(dotNetImageReceiverRef, IMAGE_RECEIVER_METHODS.HANDLE_ERROR, error);
      }
    });
  }

  private async resolveSelectionCanvasByIndex(
    id: CropperId,
    index: number,
    options: CroppedCanvasExportOptions,
  ): Promise<HTMLCanvasElement> {
    const canvas = await this.selectionCommands.selectionToCanvasByIndex(id, index, options);

    if (!canvas) {
      throw new Error(INTEROP_ERROR_MESSAGES.selectionNotFound(index));
    }

    return canvas;
  }

  private scheduleCanvasReferenceExport(
    resolveCanvas: () => Promise<HTMLCanvasElement>,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    scheduleMacrotask(async () => {
      let jsRef: DotNetTypes.Global.JsObjectReference | undefined;

      try {
        const canvas: HTMLCanvasElement = await resolveCanvas();
        jsRef = DotNet.createJSObjectReference(canvas);

        await dotNetCanvasReceiverRef.invokeMethodAsync(
          CANVAS_RECEIVER_METHODS.RECEIVE_CANVAS,
          jsRef,
        );
      } catch (error) {
        if (jsRef) {
          DotNet.disposeJSObjectReference?.(jsRef);
        }

        await safeInvokeError(dotNetCanvasReceiverRef, CANVAS_RECEIVER_METHODS.HANDLE_ERROR, error);
      }
    });
  }

  private scheduleBackgroundImageReplace(
    id: CropperId,
    resolveObjectUrl: (
      helper: UrlImageHelper.Helpers.CropperUrlImageHelper,
    ) => Promise<string> | string,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    maximumReceiveChunkSize: number | undefined,
    revokePreviousBlobUrl: boolean,
  ) {
    scheduleMacrotask(async () => {
      const helper = this.getUrlImageHelper();
      let createdObjectUrl: string | null = null;
      let boundToImage = false;

      try {
        createdObjectUrl = await resolveObjectUrl(helper);

        this.replaceImage(id, createdObjectUrl, revokePreviousBlobUrl);
        boundToImage = true;

        await helper.sendTextToImageReceiver(
          createdObjectUrl,
          dotNetImageReceiverRef,
          maximumReceiveChunkSize,
        );
      } catch (error) {
        if (createdObjectUrl && !boundToImage) {
          helper.revokeObjectUrl(createdObjectUrl);
        }

        await safeInvokeError(dotNetImageReceiverRef, IMAGE_RECEIVER_METHODS.HANDLE_ERROR, error);
      }
    });
  }

  private scheduleCanvasObjectUrlExport(
    resolveCanvas: () => Promise<HTMLCanvasElement>,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    scheduleMacrotask(async () => {
      try {
        const canvas = await resolveCanvas();

        this.streamCanvasAsObjectUrl(
          canvas,
          dotNetImageReceiverRef,
          type,
          encoderOptions,
          maximumReceiveChunkSize,
        );
      } catch (error) {
        await safeInvokeError(dotNetImageReceiverRef, IMAGE_RECEIVER_METHODS.HANDLE_ERROR, error);
      }
    });
  }

  private exportCanvasBlob(
    canvas: HTMLCanvasElement,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    onBlob: (blob: Blob | null) => Promise<void>,
    type?: string,
    encoderOptions?: number,
  ) {
    try {
      canvas.toBlob(
        (blob: Blob | null) => {
          void onBlob(blob);
        },
        type,
        encoderOptions,
      );
    } catch (error) {
      void safeInvokeError(dotNetImageReceiverRef, IMAGE_RECEIVER_METHODS.HANDLE_ERROR, error);
    }
  }

  private streamCanvasChunks(
    canvas: HTMLCanvasElement,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.exportCanvasBlob(
      canvas,
      dotNetImageReceiverRef,
      (blob) => this.handleCanvasChunksBlob(blob, dotNetImageReceiverRef, maximumReceiveChunkSize),
      type,
      encoderOptions,
    );
  }

  private async handleCanvasChunksBlob(
    blob: Blob | null,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    maximumReceiveChunkSize?: number,
  ): Promise<void> {
    try {
      await this.readBlobInChunks(blob, dotNetImageReceiverRef, maximumReceiveChunkSize);
    } catch (error) {
      await safeInvokeError(dotNetImageReceiverRef, IMAGE_RECEIVER_METHODS.HANDLE_ERROR, error);
    }
  }

  private streamCanvasAsObjectUrl(
    canvas: HTMLCanvasElement,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    this.exportCanvasBlob(
      canvas,
      dotNetImageReceiverRef,
      (blob) =>
        this.handleCanvasObjectUrlBlob(blob, dotNetImageReceiverRef, maximumReceiveChunkSize),
      type,
      encoderOptions,
    );
  }

  private async handleCanvasObjectUrlBlob(
    blob: Blob | null,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    maximumReceiveChunkSize?: number,
  ): Promise<void> {
    const helper = this.getUrlImageHelper();
    let createdObjectUrl: string | null = null;

    try {
      if (!(blob instanceof Blob)) {
        throw new TypeError(INTEROP_ERROR_MESSAGES.CANVAS_BLOB_FAILED);
      }

      createdObjectUrl = URL.createObjectURL(blob);

      const accepted = await helper.sendTextToImageReceiver(
        createdObjectUrl,
        dotNetImageReceiverRef,
        maximumReceiveChunkSize,
      );

      if (!accepted) {
        helper.revokeObjectUrl(createdObjectUrl);
      }
    } catch (error) {
      if (createdObjectUrl) {
        helper.revokeObjectUrl(createdObjectUrl);
      }

      await safeInvokeError(dotNetImageReceiverRef, IMAGE_RECEIVER_METHODS.HANDLE_ERROR, error);
    }
  }
}
