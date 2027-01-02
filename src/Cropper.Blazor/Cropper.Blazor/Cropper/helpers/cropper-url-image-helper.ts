import type { CropperBlazor as ImageReceiverTypes } from "../types/components/image-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import { CROPPER_ATTRIBUTES } from "../constants/cropperDomConstants";
import {
  BLOB_URL_PREFIX,
  DEFAULT_FILE_INDEX,
  IMAGE_RECEIVER_METHODS,
  INTEROP_ERROR_MESSAGES,
  JS_TYPES,
} from "../constants/cropperProtocolConstants";
import { CropperBlazor as BlobHelper } from "./blob-helper";
import { safeInvokeError, scheduleMacrotask } from "./dotNetInteropHelpers";

const TEXT_ENCODER = new TextEncoder();

export function isBlobUrl(url: string | null | undefined): url is string {
  return (
    typeof url === JS_TYPES.STRING &&
    (url as string).slice(0, BLOB_URL_PREFIX.length).toLowerCase() === BLOB_URL_PREFIX
  );
}

export namespace CropperBlazor.Helpers {
  export class CropperUrlImageHelper {
    async getImageUsingStreaming(
      imageStream: DotNetTypes.Global.DotNetStreamReference,
    ): Promise<string> {
      if (typeof imageStream.stream === JS_TYPES.FUNCTION) {
        const readableStream: ReadableStream<Uint8Array> = await (
          imageStream as Required<DotNetTypes.Global.DotNetStreamReference>
        ).stream();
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

        return URL.createObjectURL(new Blob(chunks));
      }

      const buf: ArrayBuffer = await imageStream.arrayBuffer();

      return URL.createObjectURL(new Blob([buf]));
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
      const encoded: Uint8Array = TEXT_ENCODER.encode(text);

      return await BlobHelper.Helpers.sendSingleChunkAndComplete(
        encoded,
        dotNetImageReceiverRef,
        maximumReceiveChunkSize,
      );
    }

    private streamObjectUrlInBackground(
      resolveObjectUrl: () => Promise<string> | string,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      maximumReceiveChunkSize?: number,
    ): void {
      scheduleMacrotask(async () => {
        let createdObjectUrl: string | null = null;

        try {
          createdObjectUrl = await resolveObjectUrl();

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

          await safeInvokeError(dotNetImageReceiverRef, IMAGE_RECEIVER_METHODS.HANDLE_ERROR, error);
        }
      });
    }

    getImageUsingStreamingInBackground(
      imageStream: DotNetTypes.Global.DotNetStreamReference,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      maximumReceiveChunkSize?: number,
    ): void {
      // Invoke synchronously inside an async wrapper so imageStream.stream() is claimed
      // on the current JS interop frame and synchronous throws become a rejected Promise.
      const startStreaming = async (): Promise<string> => this.getImageUsingStreaming(imageStream);
      const pendingObjectUrl: Promise<string> = startStreaming();
      pendingObjectUrl.catch(() => undefined);

      this.streamObjectUrlInBackground(
        () => pendingObjectUrl,
        dotNetImageReceiverRef,
        maximumReceiveChunkSize,
      );
    }

    getImageFromInputElementInBackground(
      inputElement: HTMLInputElement | null,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      fileIndex = DEFAULT_FILE_INDEX,
      maximumReceiveChunkSize?: number,
    ): void {
      this.streamObjectUrlInBackground(
        () => this.getObjectUrlFromInputElement(inputElement, fileIndex),
        dotNetImageReceiverRef,
        maximumReceiveChunkSize,
      );
    }

    readInputFileInChunks(
      inputElement: HTMLInputElement | null,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      fileIndex = DEFAULT_FILE_INDEX,
      maximumReceiveChunkSize?: number,
    ): void {
      scheduleMacrotask(async () => {
        try {
          const file: File = this.getFileFromInputElement(inputElement, fileIndex);

          await BlobHelper.Helpers.readBlobInChunks(
            file,
            dotNetImageReceiverRef,
            maximumReceiveChunkSize,
          );
        } catch (error) {
          await safeInvokeError(dotNetImageReceiverRef, IMAGE_RECEIVER_METHODS.HANDLE_ERROR, error);
        }
      });
    }

    revokeObjectUrl(url: string | null | undefined): void {
      if (!isBlobUrl(url)) {
        return;
      }

      scheduleMacrotask(() => {
        URL.revokeObjectURL(url);
      });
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
