import type { CropperBlazor as CroppedCanvasReceiverTypes } from "./types/components/cropped-canvas-receiver.custom";
import type { CropperBlazor as ImageReceiverTypes } from "./types/components/image-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "./types/global/dotnet-global.custom";
import { CropperBlazor as UrlImageHelper } from "./helpers/cropper-url-image-helper";
import type { CropperDataInteropCommands } from "./cropperDataInteropCommands";
import type { CropperSelectionInteropCommands } from "./cropperSelectionInteropCommands";
import type { CropperId, LegacyCroppedCanvasOptions } from "./cropperJsInterop.types";

declare const DotNet: DotNetTypes.Global.DotNetNamespace;

export function getErrorMessage(error: unknown): string {
  return error instanceof Error ? error.message : String(error);
}

export class CropperBackgroundExports {
  constructor(
    private readonly dataCommands: Pick<CropperDataInteropCommands, "getCroppedCanvas">,
    private readonly selectionCommands: Pick<
      CropperSelectionInteropCommands,
      "selectionToCanvas" | "selectionToCanvasByIndex"
    >,
    private readonly replaceImage: (id: CropperId, url: string) => void,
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

        await dotNetCanvasReceiverRef.invokeMethodAsync("ReceiveCanvasReference", jsRef);
      } catch (error) {
        await dotNetCanvasReceiverRef.invokeMethodAsync(
          "HandleCanvasProcessingError",
          getErrorMessage(error),
        );
      }
    }, 0);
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

        await dotNetCanvasReceiverRef.invokeMethodAsync("ReceiveCanvasReference", jsRef);
      } catch (error) {
        await dotNetCanvasReceiverRef.invokeMethodAsync(
          "HandleCanvasProcessingError",
          getErrorMessage(error),
        );
      }
    }, 0);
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
          await dotNetCanvasReceiverRef.invokeMethodAsync(
            "HandleCanvasProcessingError",
            `Selection at index ${index} was not found.`,
          );

          return;
        }

        const jsRef: DotNetTypes.Global.JsObjectReference = DotNet.createJSObjectReference(canvas);

        await dotNetCanvasReceiverRef.invokeMethodAsync("ReceiveCanvasReference", jsRef);
      } catch (error) {
        await dotNetCanvasReceiverRef.invokeMethodAsync(
          "HandleCanvasProcessingError",
          getErrorMessage(error),
        );
      }
    }, 0);
  }

  replaceImageInBackground(
    id: CropperId,
    imageStream: DotNetTypes.Global.DotNetStreamReference,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    maximumReceiveChunkSize?: number,
  ) {
    setTimeout(async () => {
      try {
        const helper = this.getUrlImageHelper();
        const objectUrl: string = await helper.getImageUsingStreaming(imageStream);

        this.replaceImage(id, objectUrl);
        await helper.sendTextToImageReceiver(
          objectUrl,
          dotNetImageReceiverRef,
          maximumReceiveChunkSize,
        );
      } catch (error) {
        await dotNetImageReceiverRef.invokeMethodAsync(
          "HandleImageProcessingError",
          getErrorMessage(error),
        );
      }
    }, 0);
  }

  replaceImageFromInputElementInBackground(
    id: CropperId,
    inputElement: HTMLInputElement | null,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    fileIndex = 0,
    maximumReceiveChunkSize?: number,
  ) {
    setTimeout(async () => {
      try {
        const helper = this.getUrlImageHelper();
        const objectUrl: string = helper.getObjectUrlFromInputElement(inputElement, fileIndex);

        this.replaceImage(id, objectUrl);
        await helper.sendTextToImageReceiver(
          objectUrl,
          dotNetImageReceiverRef,
          maximumReceiveChunkSize,
        );
      } catch (error) {
        await dotNetImageReceiverRef.invokeMethodAsync(
          "HandleImageProcessingError",
          getErrorMessage(error),
        );
      }
    }, 0);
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
    }, 0);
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
        await dotNetImageReceiverRef.invokeMethodAsync(
          "HandleImageProcessingError",
          getErrorMessage(error),
        );
      }
    }, 0);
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
    }, 0);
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
        await dotNetImageReceiverRef.invokeMethodAsync(
          "HandleImageProcessingError",
          getErrorMessage(error),
        );
      }
    }, 0);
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
            await dotNetImageReceiverRef.invokeMethodAsync(
              "HandleImageProcessingError",
              getErrorMessage(error),
            );
          }
        },
        type,
        encoderOptions,
      );
    } catch (error) {
      void dotNetImageReceiverRef.invokeMethodAsync(
        "HandleImageProcessingError",
        getErrorMessage(error),
      );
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
          try {
            if (!(blob instanceof Blob)) {
              throw new TypeError("Failed to create image Blob from canvas.");
            }

            const helper = this.getUrlImageHelper();
            const objectUrl: string = URL.createObjectURL(blob);

            await helper.sendTextToImageReceiver(
              objectUrl,
              dotNetImageReceiverRef,
              maximumReceiveChunkSize,
            );
          } catch (error) {
            await dotNetImageReceiverRef.invokeMethodAsync(
              "HandleImageProcessingError",
              getErrorMessage(error),
            );
          }
        },
        type,
        encoderOptions,
      );
    } catch (error) {
      void dotNetImageReceiverRef.invokeMethodAsync(
        "HandleImageProcessingError",
        getErrorMessage(error),
      );
    }
  }
}
