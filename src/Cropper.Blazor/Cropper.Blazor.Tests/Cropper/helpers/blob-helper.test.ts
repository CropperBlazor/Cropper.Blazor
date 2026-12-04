import { describe, expect, it } from "vitest";
import { CropperBlazor } from "../../../Cropper.Blazor/Cropper/helpers/blob-helper";
import { createMockImageReceiver } from "../../../Cropper.Blazor/test-utils/mockDotNet";
import { createStreamableBlob } from "../../../Cropper.Blazor/test-utils/mockStreams";

describe("readBlobInChunks lossless multi-size streaming stress tests", () => {
  it.each([
    {
      label: "smaller than default SignalR limit (26.8 KB @ 30 KB limit)",
      sizeBytes: 27443,
      limitBytes: 30 * 1024,
    },
    {
      label: "smaller than increased SignalR limit (26.8 KB @ 128 KB limit)",
      sizeBytes: 27443,
      limitBytes: 128 * 1024,
    },
    {
      label: "medium image over default SignalR limit (202 KB @ 30 KB limit)",
      sizeBytes: 207053,
      limitBytes: 30 * 1024,
    },
    {
      label: "large image over default SignalR limit (1.37 MB @ 30 KB limit)",
      sizeBytes: 1407898,
      limitBytes: 30 * 1024,
    },
    {
      label: "multi-MB image with increased limit (4 MB @ 512 KB limit)",
      sizeBytes: 4 * 1024 * 1024,
      limitBytes: 512 * 1024,
    },
  ])(
    "losslessly streams $label with zero-copy subarray slices and bounded frame sizes",
    async ({ sizeBytes, limitBytes }) => {
      const source = new Uint8Array(sizeBytes);
      for (let i = 0; i < sizeBytes; i++) {
        source[i] = (i * 31 + 17) & 0xff;
      }

      // Simulate browser 64 KB internal ReadableStream chunks without mutating Blob.prototype
      const blob = createStreamableBlob(source, { chunkSize: 65536 });

      const receivedChunks: Uint8Array[] = [];
      const receiver = createMockImageReceiver(async (method, arg) => {
        if (method === "ReceiveImageChunk" && arg instanceof Uint8Array) {
          receivedChunks.push(arg);
        }

        return true;
      });

      const startTime = performance.now();
      await CropperBlazor.Helpers.readBlobInChunks(blob, receiver, limitBytes);
      const elapsedMs = performance.now() - startTime;

      const envelopeReserve = Math.min(256, Math.floor(limitBytes / 8));
      const maxSafeBytes = Math.max(Math.floor((limitBytes - envelopeReserve) / 4) * 3, 1);
      const expectedChunks = Math.ceil(sizeBytes / maxSafeBytes);

      expect(receivedChunks.length).toBeGreaterThanOrEqual(expectedChunks);
      expect(elapsedMs).toBeLessThan(2000);

      let totalBytes = 0;
      for (const chunk of receivedChunks) {
        expect(chunk.byteLength).toBeGreaterThan(0);
        expect(chunk.byteLength).toBeLessThanOrEqual(maxSafeBytes);
        // Verify Base64-encoded SignalR message (4 * ceil(n / 3) + envelope) never exceeds SignalR limit
        const base64Size = Math.ceil(chunk.byteLength / 3) * 4;
        expect(base64Size + envelopeReserve).toBeLessThanOrEqual(limitBytes);
        // Zero-copy subarray shares source ArrayBuffer
        expect(chunk.buffer).toBe(source.buffer);
        totalBytes += chunk.byteLength;
      }

      expect(totalBytes).toBe(sizeBytes);

      // Byte-for-byte integrity verification (O(n) typed-array scan instead of deep-equality diffing)
      const reassembled = new Uint8Array(totalBytes);
      let writeOffset = 0;
      for (const chunk of receivedChunks) {
        reassembled.set(chunk, writeOffset);
        writeOffset += chunk.byteLength;
      }

      let mismatchIndex = -1;
      for (let i = 0; i < sizeBytes; i++) {
        if (reassembled[i] !== source[i]) {
          mismatchIndex = i;
          break;
        }
      }

      expect(mismatchIndex).toBe(-1);
      expect(receiver.invokeMethodAsync).toHaveBeenLastCalledWith("CompleteImageTransfer");
    },
  );
});
