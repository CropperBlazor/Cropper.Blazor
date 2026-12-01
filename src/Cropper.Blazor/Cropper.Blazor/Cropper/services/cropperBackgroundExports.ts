import type { CropperBlazor as CroppedCanvasReceiverTypes } from "../types/components/cropped-canvas-receiver.custom";
import type { CropperBlazor as ImageReceiverTypes } from "../types/components/image-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import { CropperBlazor as UrlImageHelper } from "../helpers/cropper-url-image-helper";
import type { CropperDataInteropCommands } from "../commands/cropperDataInteropCommands";
import type { CropperSelectionInteropCommands } from "../commands/cropperSelectionInteropCommands";
import type { CropperId, LegacyCroppedCanvasOptions } from "../cropperJsInterop.types";
import {
  BACKGROUND_TASK_DELAY_MS,
  CANVAS_RECEIVER_METHODS,
  DEFAULT_FILE_INDEX,
  IMAGE_RECEIVER_METHODS,
  INTEROP_ERROR_MESSAGES,
} from "../constants/cropperInteropConstants";

declare const DotNet: DotNetTypes.Global.DotNetNamespace;

export function getErrorMessage(error: unknown): string {
  return error instanceof Error ? error.message : String(error);
}

async function safeInvokeError<T, K extends keyof T & string>(
  receiverRef: DotNetTypes.Global.DotNetObjectReference<T>,
  methodName: K,
  error: unknown,
): Promise<void> {
  try {
    await receiverRef.invokeMethodAsync(methodName, getErrorMessage(error));
  } catch {
    // Receiver may already be disposed or the Blazor circuit disconnected.
  }
}

export class CropperBackgroundExports {
  constructor(
    private readonly dataCommands: Pick<CropperDataInteropCommands, "getCroppedCanvas">,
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

  async getCroppedCanvasInBackground(
    id: CropperId,
    options: LegacyCroppedCanvasOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    setTimeout(async () => {
      try {
        const canvas: HTMLCanvasElement = await this.dataCommands.getCroppedCanvas(id, options);
        const jsRef: DotNetTypes.Global.JsObjectReference = DotNet.createJSObjectReference(canvas);

        await dotNetCanvasReceiverRef.invokeMethodAsync(
          CANVAS_RECEIVER_METHODS.RECEIVE_CANVAS,
          jsRef,
        );
      } catch (error) {
        await safeInvokeError(dotNetCanvasReceiverRef, CANVAS_RECEIVER_METHODS.HANDLE_ERROR, error);
      }
    }, BACKGROUND_TASK_DELAY_MS);
  }

  async getSelectionCanvasInBackground(
    id: CropperId,
    options: LegacyCroppedCanvasOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    setTimeout(async () => {
      try {
        const canvas: HTMLCanvasElement = await this.selectionCommands.selectionToCanvas(
          id,
          options,
        );
        const jsRef: DotNetTypes.Global.JsObjectReference = DotNet.createJSObjectReference(canvas);

        await dotNetCanvasReceiverRef.invokeMethodAsync(
          CANVAS_RECEIVER_METHODS.RECEIVE_CANVAS,
          jsRef,
        );
      } catch (error) {
        await safeInvokeError(dotNetCanvasReceiverRef, CANVAS_RECEIVER_METHODS.HANDLE_ERROR, error);
      }
    }, BACKGROUND_TASK_DELAY_MS);
  }

  async getSelectionCanvasByIndexInBackground(
    id: CropperId,
    index: number,
    options: LegacyCroppedCanvasOptions,
    dotNetCanvasReceiverRef: DotNetTypes.Global.DotNetObjectReference<CroppedCanvasReceiverTypes.Components.CroppedCanvasReceiver>,
  ) {
    setTimeout(async () => {
      try {
        const canvas = await this.selectionCommands.selectionToCanvasByIndex(id, index, options);

        if (!canvas) {
          await safeInvokeError(
            dotNetCanvasReceiverRef,
            CANVAS_RECEIVER_METHODS.HANDLE_ERROR,
            INTEROP_ERROR_MESSAGES.selectionNotFound(index),
          );

          return;
        }

        const jsRef: DotNetTypes.Global.JsObjectReference = DotNet.createJSObjectReference(canvas);

        await dotNetCanvasReceiverRef.invokeMethodAsync(
          CANVAS_RECEIVER_METHODS.RECEIVE_CANVAS,
          jsRef,
        );
      } catch (error) {
        await safeInvokeError(dotNetCanvasReceiverRef, CANVAS_RECEIVER_METHODS.HANDLE_ERROR, error);
      }
    }, BACKGROUND_TASK_DELAY_MS);
  }

  replaceImageInBackground(
    id: CropperId,
    imageStream: DotNetTypes.Global.DotNetStreamReference,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    maximumReceiveChunkSize?: number,
    revokePreviousBlobUrl = false,
  ) {
    setTimeout(async () => {
      const helper = this.getUrlImageHelper();
      let createdObjectUrl: string | null = null;
      let boundToImage = false;

      try {
        createdObjectUrl = await helper.getImageUsingStreaming(imageStream);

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
    }, BACKGROUND_TASK_DELAY_MS);
  }

  replaceImageFromInputElementInBackground(
    id: CropperId,
    inputElement: HTMLInputElement | null,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    fileIndex = DEFAULT_FILE_INDEX,
    maximumReceiveChunkSize?: number,
    revokePreviousBlobUrl = false,
  ) {
    setTimeout(async () => {
      const helper = this.getUrlImageHelper();
      let createdObjectUrl: string | null = null;
      let boundToImage = false;

      try {
        createdObjectUrl = helper.getObjectUrlFromInputElement(inputElement, fileIndex);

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
    }, BACKGROUND_TASK_DELAY_MS);
  }

  sendCanvasInChunks(
    canvas: HTMLCanvasElement,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    setTimeout(() => {
      this.streamCanvasChunks(
        canvas,
        dotNetImageReceiverRef,
        type,
        encoderOptions,
        maximumReceiveChunkSize,
      );
    }, BACKGROUND_TASK_DELAY_MS);
  }

  sendImageInChunks(
    cropperComponentId: CropperId,
    options: LegacyCroppedCanvasOptions,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    setTimeout(async () => {
      try {
        const canvas = await this.dataCommands.getCroppedCanvas(cropperComponentId, options);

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
    }, BACKGROUND_TASK_DELAY_MS);
  }

  sendCanvasObjectUrlInBackground(
    canvas: HTMLCanvasElement,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    setTimeout(() => {
      this.streamCanvasAsObjectUrl(
        canvas,
        dotNetImageReceiverRef,
        type,
        encoderOptions,
        maximumReceiveChunkSize,
      );
    }, BACKGROUND_TASK_DELAY_MS);
  }

  sendCroppedCanvasObjectUrlInBackground(
    cropperComponentId: CropperId,
    options: LegacyCroppedCanvasOptions,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    setTimeout(async () => {
      try {
        const canvas = await this.dataCommands.getCroppedCanvas(cropperComponentId, options);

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
    }, BACKGROUND_TASK_DELAY_MS);
  }

  sendSelectionCanvasObjectUrlInBackground(
    cropperComponentId: CropperId,
    options: LegacyCroppedCanvasOptions,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    setTimeout(async () => {
      try {
        const canvas = await this.selectionCommands.selectionToCanvas(cropperComponentId, options);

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
    }, BACKGROUND_TASK_DELAY_MS);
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
    setTimeout(async () => {
      try {
        const canvas = await this.selectionCommands.selectionToCanvasByIndex(
          cropperComponentId,
          index,
          options,
        );

        if (!canvas) {
          await safeInvokeError(
            dotNetImageReceiverRef,
            IMAGE_RECEIVER_METHODS.HANDLE_ERROR,
            INTEROP_ERROR_MESSAGES.selectionNotFound(index),
          );

          return;
        }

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
    }, BACKGROUND_TASK_DELAY_MS);
  }

  private streamCanvasChunks(
    canvas: HTMLCanvasElement,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    try {
      canvas.toBlob(
        async (blob: Blob | null) => {
          try {
            await this.readBlobInChunks(blob, dotNetImageReceiverRef, maximumReceiveChunkSize);
          } catch (error) {
            await safeInvokeError(
              dotNetImageReceiverRef,
              IMAGE_RECEIVER_METHODS.HANDLE_ERROR,
              error,
            );
          }
        },
        type,
        encoderOptions,
      );
    } catch (error) {
      void safeInvokeError(dotNetImageReceiverRef, IMAGE_RECEIVER_METHODS.HANDLE_ERROR, error);
    }
  }

  private streamCanvasAsObjectUrl(
    canvas: HTMLCanvasElement,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    type?: string,
    encoderOptions?: number,
    maximumReceiveChunkSize?: number,
  ) {
    try {
      canvas.toBlob(
        async (blob: Blob | null) => {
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

            await safeInvokeError(
              dotNetImageReceiverRef,
              IMAGE_RECEIVER_METHODS.HANDLE_ERROR,
              error,
            );
          }
        },
        type,
        encoderOptions,
      );
    } catch (error) {
      void safeInvokeError(dotNetImageReceiverRef, IMAGE_RECEIVER_METHODS.HANDLE_ERROR, error);
    }
  }
}
