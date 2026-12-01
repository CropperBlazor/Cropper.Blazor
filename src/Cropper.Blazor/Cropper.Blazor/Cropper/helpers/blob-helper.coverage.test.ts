import { describe, expect, it, vi } from "vitest";
import { CropperBlazor } from "./blob-helper";

class MockDotNetImageReceiver {
  readonly invokeMethodAsync = vi.fn<(method: string, arg?: unknown) => Promise<boolean | void>>(
    async () => undefined,
  );
}

class StreamableBlob extends Blob {
  constructor(private readonly content: Uint8Array<ArrayBuffer>) {
    super([content.buffer]);
  }

  stream(): ReadableStream<Uint8Array<ArrayBuffer>> {
    const content = this.content;

    return new ReadableStream<Uint8Array<ArrayBuffer>>({
      start(controller) {
        controller.enqueue(content);
        controller.close();
      },
    });
  }
}

describe("readBlobInChunks coverage", () => {
  it("calculates smart chunk sizes safely for serialized message limits", () => {
    expect(() => CropperBlazor.Helpers.calculateSmartChunkSize(10, 0)).toThrow(
      "maximumReceiveChunkSize must be greater than 0 bytes when specified.",
    );
    expect(() => CropperBlazor.Helpers.calculateSmartChunkSize(10, -5)).toThrow(
      "maximumReceiveChunkSize must be greater than 0 bytes when specified.",
    );
    expect(() => CropperBlazor.Helpers.calculateSmartChunkSize(10, Number.NaN)).toThrow(
      "maximumReceiveChunkSize must be greater than 0 bytes when specified.",
    );
    expect(() =>
      CropperBlazor.Helpers.calculateSmartChunkSize(10, Number.POSITIVE_INFINITY),
    ).toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
    expect(CropperBlazor.Helpers.calculateSmartChunkSize(0, 100)).toBe(0);
    expect(CropperBlazor.Helpers.calculateSmartChunkSize(-1, 100)).toBe(0);
    expect(CropperBlazor.Helpers.calculateSmartChunkSize(Number.NaN, 100)).toBe(0);
    expect(CropperBlazor.Helpers.calculateSmartChunkSize(6, 4)).toBe(3);
    expect(CropperBlazor.Helpers.calculateSmartChunkSize(6, 3)).toBe(1);
    expect(CropperBlazor.Helpers.calculateSmartChunkSize(4000, 4000)).toBe(2808);
    expect(CropperBlazor.Helpers.calculateSmartChunkSize(65536, 30720)).toBe(22848);
    expect(CropperBlazor.Helpers.calculateSmartChunkSize(65536, 32768)).toBe(24384);
    expect(CropperBlazor.Helpers.calculateSmartChunkSize(2, 100)).toBe(2);
  });

  it("streams Uint8Array payloads using smart chunk sizing and respects cancellation", async () => {
    const receiver = new MockDotNetImageReceiver();

    await expect(
      CropperBlazor.Helpers.sendUint8ArrayChunks(new Uint8Array([1, 2]), receiver as any, 0),
    ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
    await expect(
      CropperBlazor.Helpers.sendUint8ArrayChunks(
        new Uint8Array([1, 2]),
        receiver as any,
        Number.NaN,
      ),
    ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");

    expect(
      await CropperBlazor.Helpers.sendUint8ArrayChunks(new Uint8Array([]), receiver as any, 32),
    ).toBe(true);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "ReceiveImageChunk",
      new Uint8Array([]),
    );

    receiver.invokeMethodAsync.mockClear();
    expect(
      await CropperBlazor.Helpers.sendUint8ArrayChunks(new Uint8Array([1, 2, 3]), receiver as any),
    ).toBe(true);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);

    receiver.invokeMethodAsync.mockClear();
    expect(
      await CropperBlazor.Helpers.sendUint8ArrayChunks(
        new Uint8Array([1, 2, 3, 4, 5, 6]),
        receiver as any,
        8,
      ),
    ).toBe(true);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(2);

    // Cancellation mid-stream stops remaining chunks immediately
    receiver.invokeMethodAsync.mockReset();
    receiver.invokeMethodAsync.mockResolvedValueOnce(false);
    expect(
      await CropperBlazor.Helpers.sendUint8ArrayChunks(
        new Uint8Array([1, 2, 3, 4, 5, 6]),
        receiver as any,
        8,
      ),
    ).toBe(false);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);

    // Cancellation on unchunked send
    receiver.invokeMethodAsync.mockReset();
    receiver.invokeMethodAsync.mockResolvedValueOnce(false);
    expect(
      await CropperBlazor.Helpers.sendUint8ArrayChunks(new Uint8Array([1, 2]), receiver as any),
    ).toBe(false);
  });

  it("delivers single-chunk payloads in 1 RTT and falls back to multi-chunk cleanly", async () => {
    const receiver = new MockDotNetImageReceiver();

    await expect(
      CropperBlazor.Helpers.sendSingleChunkAndComplete(new Uint8Array([1]), receiver as any, 0),
    ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");

    // Single-RTT path (no limit)
    expect(
      await CropperBlazor.Helpers.sendSingleChunkAndComplete(
        new Uint8Array([1, 2, 3]),
        receiver as any,
      ),
    ).toBe(true);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "CompleteImageTransferWithChunk",
      new Uint8Array([1, 2, 3]),
    );

    // Single-RTT path canceled
    receiver.invokeMethodAsync.mockReset();
    receiver.invokeMethodAsync.mockResolvedValueOnce(false);
    expect(
      await CropperBlazor.Helpers.sendSingleChunkAndComplete(
        new Uint8Array([1, 2, 3]),
        receiver as any,
        1024,
      ),
    ).toBe(false);

    // Multi-chunk fallback path
    receiver.invokeMethodAsync.mockReset();
    receiver.invokeMethodAsync.mockResolvedValue(true);
    expect(
      await CropperBlazor.Helpers.sendSingleChunkAndComplete(
        new Uint8Array([1, 2, 3, 4, 5, 6]),
        receiver as any,
        8,
      ),
    ).toBe(true);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");

    // Multi-chunk fallback canceled mid-stream
    receiver.invokeMethodAsync.mockReset();
    receiver.invokeMethodAsync.mockResolvedValueOnce(false);
    expect(
      await CropperBlazor.Helpers.sendSingleChunkAndComplete(
        new Uint8Array([1, 2, 3, 4, 5, 6]),
        receiver as any,
        8,
      ),
    ).toBe(false);
    expect(receiver.invokeMethodAsync).not.toHaveBeenCalledWith("CompleteImageTransfer");
  });

  it("throws for invalid arguments", async () => {
    const blob = new StreamableBlob(new Uint8Array([1]));
    const receiver = new MockDotNetImageReceiver();

    await expect(CropperBlazor.Helpers.readBlobInChunks(null, receiver as any)).rejects.toThrow(
      "blob must be a valid Blob object.",
    );
    await expect(CropperBlazor.Helpers.readBlobInChunks(blob, null)).rejects.toThrow(
      "dotNetImageReceiverRef must be a valid .NET object reference with an invokeMethodAsync function.",
    );
    await expect(CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, 0)).rejects.toThrow(
      "maximumReceiveChunkSize must be greater than 0 bytes when specified.",
    );
    await expect(
      CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, Number.NaN),
    ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
    await expect(
      CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, Number.POSITIVE_INFINITY),
    ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
  });

  it("streams blob with default chunking", async () => {
    const blob = new StreamableBlob(new Uint8Array([1, 2, 3]));
    const receiver = new MockDotNetImageReceiver();

    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any);

    const [methodName, chunk] = receiver.invokeMethodAsync.mock.calls[0];

    expect(methodName).toBe("ReceiveImageChunk");
    expect(chunk?.constructor.name).toBe("Uint8Array");
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");
  });

  it("cancels underlying blob reader immediately when receiver signals cancellation", async () => {
    let readerCanceled = false;
    let readerReleased = false;
    const underlyingStream = new ReadableStream<Uint8Array<ArrayBuffer>>({
      start(controller) {
        controller.enqueue(new Uint8Array(64).fill(9));
        controller.enqueue(new Uint8Array(64).fill(8));
        controller.close();
      },
      cancel() {
        readerCanceled = true;
      },
    });
    const originalGetReader = underlyingStream.getReader.bind(underlyingStream);
    underlyingStream.getReader = ((...args: Parameters<typeof originalGetReader>) => {
      const reader = originalGetReader(...args);
      const originalReleaseLock = reader.releaseLock.bind(reader);
      reader.releaseLock = () => {
        readerReleased = true;
        originalReleaseLock();
      };
      return reader;
    }) as typeof underlyingStream.getReader;

    const blob = new Blob([new Uint8Array(128)]);
    blob.stream = () => underlyingStream;

    const receiver = new MockDotNetImageReceiver();
    receiver.invokeMethodAsync.mockResolvedValueOnce(false);

    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, 32);

    expect(readerCanceled).toBe(true);
    expect(readerReleased).toBe(true);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);
    expect(receiver.invokeMethodAsync).not.toHaveBeenCalledWith("CompleteImageTransfer");
  });

  it("streams blob with custom maximum chunk size", async () => {
    const blob = new StreamableBlob(new Uint8Array([1, 2, 3, 4, 5, 6]));
    const receiver = new MockDotNetImageReceiver();

    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, 8);

    const chunkCalls = receiver.invokeMethodAsync.mock.calls.filter(
      ([method]) => method === "ReceiveImageChunk",
    );
    expect(chunkCalls.length).toBeGreaterThan(1);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");
  });

  it("streams blob with a custom chunk size above the reduction threshold", async () => {
    const blob = new StreamableBlob(new Uint8Array(1200).fill(1));
    const receiver = new MockDotNetImageReceiver();

    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, 4000);

    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");
  });

  it("streams blob without entering custom chunk reduction", async () => {
    const blob = new StreamableBlob(new Uint8Array([1, 2]));
    const receiver = new MockDotNetImageReceiver();

    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, 100);

    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");
  });

  it("reports Error and non-Error processing failures and safely ignores disposed receivers", async () => {
    const blob = new StreamableBlob(new Uint8Array([1, 2, 3]));
    const receiver = new MockDotNetImageReceiver();
    receiver.invokeMethodAsync
      .mockImplementationOnce(async () => {
        throw new Error("receiver failed");
      })
      .mockImplementationOnce(async () => undefined);

    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any);

    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "receiver failed",
    );

    // Non-Error rejection + disposed receiver throwing inside HandleImageProcessingError
    const disposedReceiver = new MockDotNetImageReceiver();
    disposedReceiver.invokeMethodAsync
      .mockImplementationOnce(async () => {
        throw "raw string error";
      })
      .mockImplementationOnce(async () => {
        throw new Error("circuit disconnected");
      });

    await expect(
      CropperBlazor.Helpers.readBlobInChunks(blob, disposedReceiver as any),
    ).resolves.toBeUndefined();
    expect(disposedReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "raw string error",
    );
  });

  it("releases underlying blob stream reader lock on mid-transfer error with custom chunk size", async () => {
    let released = false;
    const content = new Uint8Array(2048).fill(7);
    const underlyingStream = new ReadableStream<Uint8Array<ArrayBuffer>>({
      start(controller) {
        controller.enqueue(content);
        controller.close();
      },
    });
    const originalGetReader = underlyingStream.getReader.bind(underlyingStream);
    underlyingStream.getReader = ((...args: Parameters<typeof originalGetReader>) => {
      const reader = originalGetReader(...args);
      const originalReleaseLock = reader.releaseLock.bind(reader);
      reader.releaseLock = () => {
        released = true;
        originalReleaseLock();
      };
      return reader;
    }) as typeof underlyingStream.getReader;

    const blob = new Blob([content]);
    blob.stream = () => underlyingStream;

    const receiver = new MockDotNetImageReceiver();
    receiver.invokeMethodAsync
      .mockImplementationOnce(async () => undefined)
      .mockImplementationOnce(async () => {
        throw new Error("signalr frame failure");
      })
      .mockImplementationOnce(async () => undefined);

    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, 256);

    expect(released).toBe(true);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "signalr frame failure",
    );
  });

  it("streams empty blobs cleanly without emitting empty chunks", async () => {
    const blob = new Blob([]);
    blob.stream = () =>
      new ReadableStream<Uint8Array<ArrayBuffer>>({
        start(controller) {
          controller.close();
        },
      });
    const receiver = new MockDotNetImageReceiver();

    await CropperBlazor.Helpers.readBlobInChunks(blob, receiver as any, 30720);

    expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");
  });
});
