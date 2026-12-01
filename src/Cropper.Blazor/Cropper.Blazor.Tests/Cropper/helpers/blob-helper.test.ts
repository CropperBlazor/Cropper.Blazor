import { beforeEach, describe, it, expect, vi } from "vitest";
import { CropperBlazor } from "../../../Cropper.Blazor/Cropper/helpers/blob-helper";

class MockDotNetImageReceiver {
  readonly invokeMethodAsync = vi.fn<(method: string, ...args: unknown[]) => Promise<void>>(
    async () => undefined,
  );
}

describe("readBlobInChunks", () => {
  beforeEach(() => {
    Object.defineProperty(Blob.prototype, "stream", {
      configurable: true,
      value: function stream(this: Blob) {
        const blob = this;

        return new ReadableStream<Uint8Array>({
          async start(controller) {
            const text = await new Response(blob).text();
            const bytes = new TextEncoder().encode(text);

            controller.enqueue(bytes);
            controller.close();
          },
        });
      },
    });
  });

  it("throws when blob is null", async () => {
    const receiver = new MockDotNetImageReceiver();

    await expect(CropperBlazor.Helpers.readBlobInChunks(null, receiver as any)).rejects.toThrow(
      "blob must be a valid Blob object.",
    );
  });

  it("throws when receiver is null", async () => {
    const blob = new Blob([new Uint8Array([1])]);

    await expect(CropperBlazor.Helpers.readBlobInChunks(blob, null)).rejects.toThrow(
      "dotNetImageReceiverRef must be a valid .NET object reference with an invokeMethodAsync function.",
    );
  });

  it("throws when maximum receive chunk size is not positive", async () => {
    const blob = new Blob([new Uint8Array([1])]);
    const receiver = new MockDotNetImageReceiver();

    await expect(CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, 0)).rejects.toThrow(
      "maximumReceiveChunkSize must be greater than 0 bytes when specified.",
    );
  });

  it("streams blob with default chunking", async () => {
    const blob = new Blob([new Uint8Array([1, 2, 3])]);
    const receiver = new MockDotNetImageReceiver();

    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any);

    expect(receiver.invokeMethodAsync.mock.calls[0][0]).toBe("ReceiveImageChunk");
    expect((receiver.invokeMethodAsync.mock.calls[0][1] as Uint8Array).constructor.name).toBe("Uint8Array");
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");
  });

  it("streams blob with custom maximum chunk size", async () => {
    const blob = new Blob([new Uint8Array([1, 2, 3, 4, 5, 6])]);
    const receiver = new MockDotNetImageReceiver();

    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, 8);

    const chunkCalls = receiver.invokeMethodAsync.mock.calls.filter(([method]) => method === "ReceiveImageChunk");
    expect(chunkCalls.length).toBeGreaterThan(1);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");
  });

  it("reports processing errors to the receiver", async () => {
    const blob = new Blob([new Uint8Array([1, 2, 3])]);
    const receiver = new MockDotNetImageReceiver();
    receiver.invokeMethodAsync.mockImplementationOnce(async () => {
      throw new Error("receiver failed");
    }).mockImplementationOnce(async () => undefined);

    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any);

    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      expect.stringContaining("receiver failed"),
    );
  });

  it("swallows receiver error reporting failures to avoid unhandled rejections on disposed circuits", async () => {
    const blob = new Blob([new Uint8Array([1, 2, 3])]);
    const receiver = new MockDotNetImageReceiver();
    receiver.invokeMethodAsync.mockImplementation(async () => {
      throw new Error("receiver failed");
    });

    await expect(
      CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any),
    ).resolves.toBeUndefined();
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "receiver failed",
    );
  });

  it.each([
    { label: "smaller than default SignalR limit (26.8 KB @ 30 KB limit)", sizeBytes: 27443, limitBytes: 30 * 1024 },
    { label: "smaller than increased SignalR limit (26.8 KB @ 128 KB limit)", sizeBytes: 27443, limitBytes: 128 * 1024 },
    { label: "medium image over default SignalR limit (202 KB @ 30 KB limit)", sizeBytes: 207053, limitBytes: 30 * 1024 },
    { label: "large image over default SignalR limit (1.37 MB @ 30 KB limit)", sizeBytes: 1407898, limitBytes: 30 * 1024 },
    { label: "multi-MB image with increased limit (4 MB @ 512 KB limit)", sizeBytes: 4 * 1024 * 1024, limitBytes: 512 * 1024 },
  ])("losslessly streams $label with zero-copy subarray slices and bounded frame sizes", async ({ sizeBytes, limitBytes }) => {
    const source = new Uint8Array(sizeBytes);
    for (let i = 0; i < sizeBytes; i++) {
      source[i] = (i * 31 + 17) & 0xff;
    }

    const blob = new Blob([source]);
    Object.defineProperty(blob, "stream", {
      configurable: true,
      value: () =>
        new ReadableStream<Uint8Array<ArrayBuffer>>({
          start(controller) {
            // Simulate browser 64 KB internal ReadableStream chunks
            const streamChunkSize = 65536;
            for (let offset = 0; offset < source.byteLength; offset += streamChunkSize) {
              controller.enqueue(source.subarray(offset, Math.min(offset + streamChunkSize, source.byteLength)));
            }
            controller.close();
          },
        }),
    });

    const receivedChunks: Uint8Array[] = [];
    const receiver = {
      invokeMethodAsync: vi.fn(async (method: string, arg?: unknown) => {
        if (method === "ReceiveImageChunk" && arg instanceof Uint8Array) {
          receivedChunks.push(arg);
        }
      }),
    };

    const startTime = performance.now();
    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, limitBytes);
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
  });

  it("rejects NaN and Infinity for maximumReceiveChunkSize", async () => {
    const blob = new Blob([new Uint8Array([1, 2, 3])]);
    const receiver = new MockDotNetImageReceiver();

    await expect(
      CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, Number.NaN),
    ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
    await expect(
      CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, Number.POSITIVE_INFINITY),
    ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
  });
});
