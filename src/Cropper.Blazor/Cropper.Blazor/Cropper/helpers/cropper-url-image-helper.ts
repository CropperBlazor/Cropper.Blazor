import type { CropperBlazor as ImageReceiverTypes } from "../types/components/image-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import {
  BACKGROUND_TASK_DELAY_MS,
  CROPPER_ATTRIBUTES,
  DEFAULT_FILE_INDEX,
  IMAGE_RECEIVER_METHODS,
  INTEROP_ERROR_MESSAGES,
  isBlobUrl,
} from "../constants/cropperInteropConstants";
import { CropperBlazor as BlobHelper } from "./blob-helper";

export namespace CropperBlazor.Helpers {
  async function safeNotifyUrlImageError(
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    error: unknown,
  ): Promise<void> {
    try {
      const message = error instanceof Error ? error.message : String(error);

      await dotNetImageReceiverRef.invokeMethodAsync(IMAGE_RECEIVER_METHODS.HANDLE_ERROR, message);
    } catch {
      // Receiver may already be disposed or the Blazor circuit disconnected.
    }
  }

  export class CropperUrlImageHelper {
    async getImageUsingStreaming(
      imageStream: DotNetTypes.Global.DotNetStreamReference,
    ): Promise<string> {
      if (typeof imageStream.stream === "function") {
        const readableStream: ReadableStream<Uint8Array> = await imageStream.stream();

        if (typeof Response === "function") {
          const blob: Blob = await new Response(readableStream).blob();

          return URL.createObjectURL(blob);
        }

        const reader: ReadableStreamDefaultReader<Uint8Array> = readableStream.getReader();
        const chunks: Uint8Array<ArrayBuffer>[] = [];

        try {
          while (true) {
            const { done, value } = await reader.read();

            if (done) {
              break;
            }

            if (value && value.byteLength > 0) {
              chunks.push(
                new Uint8Array(value.buffer as ArrayBuffer, value.byteOffset, value.byteLength),
              );
            }
          }
        } finally {
          reader.releaseLock();
        }

        const blob: Blob = new Blob(chunks);

        return URL.createObjectURL(blob);
      }

      const buf: ArrayBuffer = await imageStream.arrayBuffer();
      const blob: Blob = new Blob([buf]);

      return URL.createObjectURL(blob);
    }

    private getFileFromInputElement(
      inputElement: HTMLInputElement | null,
      fileIndex: number,
    ): File {
      if (!inputElement || !inputElement.files) {
        throw new Error(INTEROP_ERROR_MESSAGES.INVALID_INPUT_ELEMENT);
      }

      if (fileIndex < 0 || fileIndex >= inputElement.files.length) {
        throw new RangeError(
          INTEROP_ERROR_MESSAGES.fileIndexOutOfRange(fileIndex, inputElement.files.length),
        );
      }

      const file: File | null = inputElement.files[fileIndex];

      if (!file) {
        throw new Error(INTEROP_ERROR_MESSAGES.fileNotFoundAtIndex(fileIndex));
      }

      return file;
    }

    getObjectUrlFromInputElement(
      inputElement: HTMLInputElement | null,
      fileIndex = DEFAULT_FILE_INDEX,
    ): string {
      return URL.createObjectURL(this.getFileFromInputElement(inputElement, fileIndex));
    }

    async sendTextToImageReceiver(
      text: string,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      maximumReceiveChunkSize?: number,
    ): Promise<boolean> {
      const encoded: Uint8Array = new TextEncoder().encode(text);

      return await BlobHelper.Helpers.sendSingleChunkAndComplete(
        encoded,
        dotNetImageReceiverRef,
        maximumReceiveChunkSize,
      );
    }

    getImageUsingStreamingInBackground(
      imageStream: DotNetTypes.Global.DotNetStreamReference,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      maximumReceiveChunkSize?: number,
    ): void {
      setTimeout(async () => {
        let createdObjectUrl: string | null = null;

        try {
          createdObjectUrl = await this.getImageUsingStreaming(imageStream);

          const accepted = await this.sendTextToImageReceiver(
            createdObjectUrl,
            dotNetImageReceiverRef,
            maximumReceiveChunkSize,
          );

          if (!accepted) {
            this.revokeObjectUrl(createdObjectUrl);
          }
        } catch (error) {
          if (createdObjectUrl) {
            this.revokeObjectUrl(createdObjectUrl);
          }

          await safeNotifyUrlImageError(dotNetImageReceiverRef, error);
        }
      }, BACKGROUND_TASK_DELAY_MS);
    }

    getImageFromInputElementInBackground(
      inputElement: HTMLInputElement | null,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      fileIndex = DEFAULT_FILE_INDEX,
      maximumReceiveChunkSize?: number,
    ): void {
      setTimeout(async () => {
        let createdObjectUrl: string | null = null;

        try {
          createdObjectUrl = this.getObjectUrlFromInputElement(inputElement, fileIndex);

          const accepted = await this.sendTextToImageReceiver(
            createdObjectUrl,
            dotNetImageReceiverRef,
            maximumReceiveChunkSize,
          );

          if (!accepted) {
            this.revokeObjectUrl(createdObjectUrl);
          }
        } catch (error) {
          if (createdObjectUrl) {
            this.revokeObjectUrl(createdObjectUrl);
          }

          await safeNotifyUrlImageError(dotNetImageReceiverRef, error);
        }
      }, BACKGROUND_TASK_DELAY_MS);
    }

    readInputFileInChunks(
      inputElement: HTMLInputElement | null,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      fileIndex = DEFAULT_FILE_INDEX,
      maximumReceiveChunkSize?: number,
    ): void {
      setTimeout(async () => {
        try {
          const file: File = this.getFileFromInputElement(inputElement, fileIndex);

          await BlobHelper.Helpers.readBlobInChunks(
            file,
            dotNetImageReceiverRef,
            maximumReceiveChunkSize,
          );
        } catch (error) {
          await safeNotifyUrlImageError(dotNetImageReceiverRef, error);
        }
      }, BACKGROUND_TASK_DELAY_MS);
    }

    revokeObjectUrl(url: string | null | undefined): void {
      if (!isBlobUrl(url)) {
        return;
      }

      setTimeout(() => {
        URL.revokeObjectURL(url);
      }, BACKGROUND_TASK_DELAY_MS);
    }

    revokeObjectUrlFromElement(element: Element | null | undefined): void {
      if (!element) {
        return;
      }

      const src: string | null | undefined =
        element.getAttribute?.(CROPPER_ATTRIBUTES.SRC) ?? (element as HTMLImageElement).src;

      if (!isBlobUrl(src)) {
        return;
      }

      this.revokeObjectUrl(src);
    }
  }
}
