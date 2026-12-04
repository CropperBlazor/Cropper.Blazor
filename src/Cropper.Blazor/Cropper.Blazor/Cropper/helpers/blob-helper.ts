import type { CropperBlazor as ImageReceiverTypes } from "../types/components/image-receiver.custom";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import {
  BASE64_GROUP_BYTES,
  BASE64_GROUP_CHARS,
  IMAGE_RECEIVER_METHODS,
  INTEROP_ERROR_MESSAGES,
  MIN_SMART_CHUNK_BYTES,
  SIGNALR_BASE64_ENVELOPE_RESERVE_BYTES,
  SIGNALR_ENVELOPE_DIVISOR,
} from "../constants/cropperInteropConstants";

// --------------------------
// Chunked Blob Streaming
// Provides a utility to read a Blob in chunks and stream it to a .NET receiver
// via JS interop. Supports optional maximum chunk size to respect message limits,
// end-to-end cancellation, and single-RTT delivery for small payloads.
// --------------------------
export namespace CropperBlazor.Helpers {
  function assertValidMaximumReceiveChunkSize(maximumReceiveChunkSize: number): void {
    if (!Number.isFinite(maximumReceiveChunkSize) || maximumReceiveChunkSize <= 0) {
      throw new RangeError(INTEROP_ERROR_MESSAGES.INVALID_CHUNK_SIZE);
    }
  }

  async function safeNotifyImageError(
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    error: unknown,
  ): Promise<void> {
    try {
      await dotNetImageReceiverRef.invokeMethodAsync(
        IMAGE_RECEIVER_METHODS.HANDLE_ERROR,
        error instanceof Error ? error.message : String(error),
      );
    } catch {
      // Receiver may already be disposed or the Blazor circuit disconnected.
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
      Math.floor(maximumReceiveChunkSize / SIGNALR_ENVELOPE_DIVISOR),
    );
    const base64Budget: number = maximumReceiveChunkSize - envelopeReserve;
    const maxSafeBytes: number = Math.max(
      Math.floor(base64Budget / BASE64_GROUP_CHARS) * BASE64_GROUP_BYTES,
      MIN_SMART_CHUNK_BYTES,
    );

    return Math.min(remainingLength, maxSafeBytes);
  }

  /**
   * Sends a Uint8Array payload to an ImageReceiver using zero-copy subarray() slices
   * sized with `calculateSmartChunkSize` when `maximumReceiveChunkSize` is specified.
   * Returns `false` if the receiver signals cancellation or disposal.
   */
  export async function sendUint8ArrayChunks(
    bytes: Uint8Array,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    maximumReceiveChunkSize?: number,
  ): Promise<boolean> {
    if (maximumReceiveChunkSize == null) {
      const accepted = await dotNetImageReceiverRef.invokeMethodAsync(
        IMAGE_RECEIVER_METHODS.RECEIVE_CHUNK,
        bytes,
      );

      return accepted !== false;
    }

    assertValidMaximumReceiveChunkSize(maximumReceiveChunkSize);

    if (bytes.byteLength === 0) {
      const accepted = await dotNetImageReceiverRef.invokeMethodAsync(
        IMAGE_RECEIVER_METHODS.RECEIVE_CHUNK,
        bytes,
      );

      return accepted !== false;
    }

    let offset = 0;

    while (offset < bytes.byteLength) {
      const chunkSize: number = calculateSmartChunkSize(
        bytes.byteLength - offset,
        maximumReceiveChunkSize,
      );

      const accepted = await dotNetImageReceiverRef.invokeMethodAsync(
        IMAGE_RECEIVER_METHODS.RECEIVE_CHUNK,
        bytes.subarray(offset, offset + chunkSize),
      );

      if (accepted === false) {
        return false;
      }

      offset += chunkSize;
    }

    return true;
  }

  /**
   * Delivers a complete Uint8Array payload to an ImageReceiver and completes the transfer.
   * Uses a single JS-to-.NET round-trip (`CompleteImageTransferWithChunk`) when the payload fits
   * within one chunk, falling back to chunked streaming + `CompleteImageTransfer` otherwise.
   * Returns `false` if the receiver was canceled or disposed before completion.
   */
  export async function sendSingleChunkAndComplete(
    bytes: Uint8Array,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver>,
    maximumReceiveChunkSize?: number,
  ): Promise<boolean> {
    if (maximumReceiveChunkSize != null) {
      assertValidMaximumReceiveChunkSize(maximumReceiveChunkSize);
    }

    const fitsInSingleChunk: boolean =
      maximumReceiveChunkSize == null ||
      bytes.byteLength <= calculateSmartChunkSize(bytes.byteLength, maximumReceiveChunkSize);

    if (fitsInSingleChunk) {
      const accepted = await dotNetImageReceiverRef.invokeMethodAsync(
        IMAGE_RECEIVER_METHODS.COMPLETE_TRANSFER_WITH_CHUNK,
        bytes,
      );

      return accepted !== false;
    }

    const shouldContinue = await sendUint8ArrayChunks(
      bytes,
      dotNetImageReceiverRef,
      maximumReceiveChunkSize,
    );

    if (!shouldContinue) {
      return false;
    }

    await dotNetImageReceiverRef.invokeMethodAsync(IMAGE_RECEIVER_METHODS.COMPLETE_TRANSFER);

    return true;
  }

  export async function readBlobInChunks(
    blob: Blob | null,
    dotNetImageReceiverRef: DotNetTypes.Global.DotNetObjectReference<ImageReceiverTypes.Components.ImageReceiver> | null,
    maximumReceiveChunkSize?: number,
  ) {
    // Validate blob
    if (!(blob instanceof Blob)) {
      throw new TypeError(INTEROP_ERROR_MESSAGES.INVALID_BLOB);
    }

    // Validate dotNetImageReceiverRef
    if (!dotNetImageReceiverRef || typeof dotNetImageReceiverRef.invokeMethodAsync !== "function") {
      throw new TypeError(INTEROP_ERROR_MESSAGES.INVALID_RECEIVER);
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

        const shouldContinue = await sendUint8ArrayChunks(
          value,
          dotNetImageReceiverRef,
          maximumReceiveChunkSize,
        );

        if (!shouldContinue) {
          await reader.cancel();

          return;
        }
      }

      await dotNetImageReceiverRef.invokeMethodAsync(IMAGE_RECEIVER_METHODS.COMPLETE_TRANSFER);
    } catch (error) {
      await safeNotifyImageError(dotNetImageReceiverRef, error);
    } finally {
      reader.releaseLock();
    }
  }
}
