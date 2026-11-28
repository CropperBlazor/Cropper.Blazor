import type { CropperBlazor as ImageReceiverTypes } from "../types/components/image-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";

// --------------------------
// Chunked Blob Streaming
// Provides a utility to read a Blob in chunks and stream it to a .NET receiver
// via JS interop. Supports optional maximum chunk size to respect message limits.
// Useful for Blazor interop, SignalR, or other large file transfers.
// --------------------------
export namespace CropperBlazor.Helpers {
  /**
   * Calculates the maximum safe byte chunk length whose worst-case serialized JSON array
   * representation (up to 3 digits per byte + commas + brackets = 4 * n + 1) fits within
   * `maximumReceiveChunkSize`. Useful for Blazor Server SignalR message limits and any
   * chunked JS -> .NET transfer via ImageReceiver.
   */
  export function calculateSmartChunkSize(
    remainingLength: number,
    maximumReceiveChunkSize: number,
  ): number {
    if (maximumReceiveChunkSize <= 0) {
      throw new RangeError("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
    }

    if (remainingLength <= 0) {
      return 0;
    }

    const maxSafeBytes: number = Math.max(Math.floor((maximumReceiveChunkSize - 1) / 4), 1);

    return Math.min(remainingLength, maxSafeBytes);
  }

  /**
   * Sends a Uint8Array payload to an ImageReceiver using zero-copy subarray() slices
   * sized with `calculateSmartChunkSize` when `maximumReceiveChunkSize` is specified.
   */
  export async function sendUint8ArrayChunks(
    bytes: Uint8Array,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    maximumReceiveChunkSize?: number,
  ): Promise<void> {
    if (maximumReceiveChunkSize == null) {
      await dotNetImageReceiverRef.invokeMethodAsync("ReceiveImageChunk", bytes);

      return;
    }

    if (maximumReceiveChunkSize <= 0) {
      throw new RangeError("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
    }

    if (bytes.byteLength === 0) {
      await dotNetImageReceiverRef.invokeMethodAsync("ReceiveImageChunk", bytes);

      return;
    }

    let offset = 0;

    while (offset < bytes.byteLength) {
      const chunkSize: number = calculateSmartChunkSize(
        bytes.byteLength - offset,
        maximumReceiveChunkSize,
      );

      await dotNetImageReceiverRef.invokeMethodAsync(
        "ReceiveImageChunk",
        bytes.subarray(offset, offset + chunkSize),
      );
      offset += chunkSize;
    }
  }

  export async function readBlobInChunks(
    blob: Blob | null,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver> | null,
    maximumReceiveChunkSize?: number,
  ) {
    // Validate blob
    if (!(blob instanceof Blob)) {
      throw new TypeError("blob must be a valid Blob object.");
    }

    // Validate dotNetImageReceiverRef
    if (!dotNetImageReceiverRef || typeof dotNetImageReceiverRef.invokeMethodAsync !== "function") {
      throw new TypeError(
        "dotNetImageReceiverRef must be a valid .NET object reference with an invokeMethodAsync function.",
      );
    }

    // Validate maximumReceiveChunkSize
    if (maximumReceiveChunkSize != null && maximumReceiveChunkSize <= 0) {
      throw new RangeError("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
    }

    // By default, blob.stream() reads the blob using internal chunking (typically 65536 bytes per chunk).
    // To enforce a custom chunk size (for example to stay under Blazor Server's 32 KB SignalR frame limit),
    // we size each chunk using calculateSmartChunkSize and slice with zero-copy subarray() views.
    let reader: ReadableStreamDefaultReader<Uint8Array> | null = null;

    if (maximumReceiveChunkSize == null) {
      reader = blob.stream().getReader();
    } else {
      const blobStream: ReadableStreamDefaultReader<Uint8Array> = blob.stream().getReader();

      const transformedStream = new ReadableStream<Uint8Array>({
        async pull(controller) {
          const { done, value } = await blobStream.read();

          if (done) {
            controller.close();

            return;
          }

          let offset = 0;

          while (offset < value.length) {
            const chunkSize: number = calculateSmartChunkSize(
              value.length - offset,
              maximumReceiveChunkSize,
            );

            controller.enqueue(value.subarray(offset, offset + chunkSize));
            offset += chunkSize;
          }
        },
      });

      reader = transformedStream.getReader();
    }

    try {
      while (true) {
        const { done, value } = await reader.read();
        if (done) break;

        await dotNetImageReceiverRef.invokeMethodAsync("ReceiveImageChunk", value);
      }

      await dotNetImageReceiverRef.invokeMethodAsync("CompleteImageTransfer");
    } catch (error) {
      await dotNetImageReceiverRef.invokeMethodAsync("HandleImageProcessingError", String(error));
    } finally {
      reader.releaseLock();
    }
  }
}
