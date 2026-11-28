import type { CropperBlazor as ImageReceiverTypes } from "../types/components/image-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import { CropperBlazor as BlobHelper } from "./blob-helper";

export namespace CropperBlazor.Helpers {
  export class CropperUrlImageHelper {
    async getImageUsingStreaming(
      imageStream: DotNetTypes.Global.DotNetStreamReference,
    ): Promise<string> {
      if (typeof imageStream.stream === "function") {
        const readableStream: ReadableStream<Uint8Array> = await imageStream.stream();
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

    getObjectUrlFromInputElement(inputElement: HTMLInputElement | null, fileIndex = 0): string {
      if (!inputElement || !inputElement.files) {
        throw new Error("A valid file input element with selected files is required.");
      }

      if (fileIndex < 0 || fileIndex >= inputElement.files.length) {
        throw new RangeError(
          `File index ${fileIndex} is out of range for selected files count ${inputElement.files.length}.`,
        );
      }

      const file: File | null = inputElement.files[fileIndex];

      if (!file) {
        throw new Error(`No file was found at index ${fileIndex}.`);
      }

      return URL.createObjectURL(file);
    }

    async sendTextToImageReceiver(
      text: string,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      maximumReceiveChunkSize?: number,
    ): Promise<void> {
      const encoded: Uint8Array = new TextEncoder().encode(text);

      await BlobHelper.Helpers.sendUint8ArrayChunks(
        encoded,
        dotNetImageReceiverRef,
        maximumReceiveChunkSize,
      );
      await dotNetImageReceiverRef.invokeMethodAsync("CompleteImageTransfer");
    }

    getImageUsingStreamingInBackground(
      imageStream: DotNetTypes.Global.DotNetStreamReference,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      maximumReceiveChunkSize?: number,
    ): void {
      setTimeout(async () => {
        try {
          const objectUrl: string = await this.getImageUsingStreaming(imageStream);

          await this.sendTextToImageReceiver(
            objectUrl,
            dotNetImageReceiverRef,
            maximumReceiveChunkSize,
          );
        } catch (error) {
          const message = error instanceof Error ? error.message : String(error);

          await dotNetImageReceiverRef.invokeMethodAsync("HandleImageProcessingError", message);
        }
      }, 0);
    }

    getImageFromInputElementInBackground(
      inputElement: HTMLInputElement | null,
      dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
      fileIndex = 0,
      maximumReceiveChunkSize?: number,
    ): void {
      setTimeout(async () => {
        try {
          const objectUrl: string = this.getObjectUrlFromInputElement(inputElement, fileIndex);

          await this.sendTextToImageReceiver(
            objectUrl,
            dotNetImageReceiverRef,
            maximumReceiveChunkSize,
          );
        } catch (error) {
          const message = error instanceof Error ? error.message : String(error);

          await dotNetImageReceiverRef.invokeMethodAsync("HandleImageProcessingError", message);
        }
      }, 0);
    }

    revokeObjectUrl(url: string | null | undefined): void {
      if (!url || !url.startsWith("blob:")) {
        return;
      }

      setTimeout(() => {
        URL.revokeObjectURL(url);
      }, 0);
    }

    revokeObjectUrlFromElement(element: Element | null | undefined): void {
      if (!element) {
        return;
      }

      const src: string | null | undefined =
        element.getAttribute?.("src") ?? (element as HTMLImageElement).src;

      this.revokeObjectUrl(src);
    }
  }
}
