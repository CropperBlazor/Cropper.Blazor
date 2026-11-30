import type { CropperBlazor as ImageReceiverTypes } from "../types/components/image-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";

// --------------------------
// Chunked Blob Streaming
// Provides a utility to read a Blob in chunks and stream it to a .NET receiver
// via JS interop. Supports optional maximum chunk size to respect message limits.
// Useful for Blazor interop, SignalR, or other large file transfers.
// --------------------------
export namespace CropperBlazor.Helpers {
  const INVALID_CHUNK_SIZE_MESSAGE =
    "maximumReceiveChunkSize must be greater than 0 bytes when specified.";
  const SIGNALR_BASE64_ENVELOPE_RESERVE_BYTES = 256;

  function assertValidMaximumReceiveChunkSize(maximumReceiveChunkSize: number): void {
    if (!Number.isFinite(maximumReceiveChunkSize) || maximumReceiveChunkSize <= 0) {
      throw new RangeError(INVALID_CHUNK_SIZE_MESSAGE);
    }
  }

  /**
   * Calculates the maximum safe raw byte chunk length whose Base64-encoded SignalR message
   * (`4 * ceil(n / 3)` plus SignalR JSON envelope overhead) fits within `maximumReceiveChunkSize`.
   * On Blazor Server (.NET 6+), `Uint8Array` -> `byte[]` interop transfers via Base64; rounding
   * down to 3-byte boundaries avoids padding waste and maximizes throughput within hub limits.
   */
  export function calculateSmartChunkSize(
    remainingLength: number,
    maximumReceiveChunkSize: number,
  ): number {
    assertValidMaximumReceiveChunkSize(maximumReceiveChunkSize);

    if (!Number.isFinite(remainingLength) || remainingLength <= 0) {
      return 0;
    }

    const envelopeReserve: number = Math.min(
      SIGNALR_BASE64_ENVELOPE_RESERVE_BYTES,
      Math.floor(maximumReceiveChunkSize / 8),
    );
    const base64Budget: number = maximumReceiveChunkSize - envelopeReserve;
    const maxSafeBytes: number = Math.max(Math.floor(base64Budget / 4) * 3, 1);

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

    assertValidMaximumReceiveChunkSize(maximumReceiveChunkSize);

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
    if (maximumReceiveChunkSize != null) {
      assertValidMaximumReceiveChunkSize(maximumReceiveChunkSize);
    }

    // Read directly from blob.stream() (single reader, zero wrapper ReadableStream overhead)
    // and slice chunks with zero-copy subarray() views when maximumReceiveChunkSize is specified.
    const reader: ReadableStreamDefaultReader<Uint8Array> = blob.stream().getReader();

    try {
      while (true) {
        const { done, value } = await reader.read();
        if (done) break;

        await sendUint8ArrayChunks(value, dotNetImageReceiverRef, maximumReceiveChunkSize);
      }

      await dotNetImageReceiverRef.invokeMethodAsync("CompleteImageTransfer");
    } catch (error) {
      await dotNetImageReceiverRef.invokeMethodAsync("HandleImageProcessingError", String(error));
    } finally {
      reader.releaseLock();
    }
  }
}
