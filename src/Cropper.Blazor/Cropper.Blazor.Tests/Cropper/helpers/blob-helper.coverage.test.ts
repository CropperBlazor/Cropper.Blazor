import { describe, expect, it } from "vitest";
import { CropperBlazor } from "../../../Cropper.Blazor/Cropper/helpers/blob-helper";
import { createMockImageReceiver } from "../../test-utils/mockDotNet";
import { createStreamableBlob, createTrackedReadableStream } from "../../test-utils/mockStreams";

describe("blob-helper coverage", () => {
  describe("calculateSmartChunkSize", () => {
    it("rejects non-positive and non-finite maximum chunk sizes", () => {
      for (const invalidSize of [0, -5, Number.NaN, Number.POSITIVE_INFINITY]) {
        expect(() => CropperBlazor.Helpers.calculateSmartChunkSize(10, invalidSize)).toThrow(
          "maximumReceiveChunkSize must be greater than 0 bytes when specified.",
        );
      }
    });

    it("returns safe chunk sizes respecting Base64 expansion and envelope reserve", () => {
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
  });

  describe("sendUint8ArrayChunks", () => {
    it("validates maximumReceiveChunkSize and sends empty, unchunked, and chunked payloads", async () => {
      const receiver = createMockImageReceiver();

      await expect(
        CropperBlazor.Helpers.sendUint8ArrayChunks(new Uint8Array([1, 2]), receiver, 0),
      ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
      await expect(
        CropperBlazor.Helpers.sendUint8ArrayChunks(new Uint8Array([1, 2]), receiver, Number.NaN),
      ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");

      expect(
        await CropperBlazor.Helpers.sendUint8ArrayChunks(new Uint8Array([]), receiver, 32),
      ).toBe(true);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "ReceiveImageChunk",
        new Uint8Array([]),
      );

      receiver.invokeMethodAsync.mockClear();
      expect(
        await CropperBlazor.Helpers.sendUint8ArrayChunks(new Uint8Array([1, 2, 3]), receiver),
      ).toBe(true);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);

      receiver.invokeMethodAsync.mockClear();
      expect(
        await CropperBlazor.Helpers.sendUint8ArrayChunks(
          new Uint8Array([1, 2, 3, 4, 5, 6]),
          receiver,
          8,
        ),
      ).toBe(true);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(2);
    });

    it("stops immediately when receiver cancels mid-stream or on unchunked send", async () => {
      const receiver = createMockImageReceiver();
      receiver.invokeMethodAsync.mockResolvedValueOnce(false);

      expect(
        await CropperBlazor.Helpers.sendUint8ArrayChunks(
          new Uint8Array([1, 2, 3, 4, 5, 6]),
          receiver,
          8,
        ),
      ).toBe(false);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);

      receiver.invokeMethodAsync.mockReset();
      receiver.invokeMethodAsync.mockResolvedValueOnce(false);
      expect(
        await CropperBlazor.Helpers.sendUint8ArrayChunks(new Uint8Array([1, 2]), receiver),
      ).toBe(false);
    });
  });

  describe("sendSingleChunkAndComplete", () => {
    it("delivers single-chunk payloads in 1 RTT and handles cancellation", async () => {
      const receiver = createMockImageReceiver();

      await expect(
        CropperBlazor.Helpers.sendSingleChunkAndComplete(new Uint8Array([1]), receiver, 0),
      ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");

      expect(
        await CropperBlazor.Helpers.sendSingleChunkAndComplete(new Uint8Array([1, 2, 3]), receiver),
      ).toBe(true);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "CompleteImageTransferWithChunk",
        new Uint8Array([1, 2, 3]),
      );

      receiver.invokeMethodAsync.mockReset();
      receiver.invokeMethodAsync.mockResolvedValueOnce(false);
      expect(
        await CropperBlazor.Helpers.sendSingleChunkAndComplete(
          new Uint8Array([1, 2, 3]),
          receiver,
          1024,
        ),
      ).toBe(false);
    });

    it("falls back to multi-chunk transfer and respects mid-stream cancellation", async () => {
      const receiver = createMockImageReceiver();

      expect(
        await CropperBlazor.Helpers.sendSingleChunkAndComplete(
          new Uint8Array([1, 2, 3, 4, 5, 6]),
          receiver,
          8,
        ),
      ).toBe(true);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");

      receiver.invokeMethodAsync.mockReset();
      receiver.invokeMethodAsync.mockResolvedValueOnce(false);
      expect(
        await CropperBlazor.Helpers.sendSingleChunkAndComplete(
          new Uint8Array([1, 2, 3, 4, 5, 6]),
          receiver,
          8,
        ),
      ).toBe(false);
      expect(receiver.invokeMethodAsync).not.toHaveBeenCalledWith("CompleteImageTransfer");
    });
  });

  describe("readBlobInChunks", () => {
    it("throws for invalid blob, receiver, or maximumReceiveChunkSize arguments", async () => {
      const blob = createStreamableBlob(new Uint8Array([1]));
      const receiver = createMockImageReceiver();

      await expect(CropperBlazor.Helpers.readBlobInChunks(null, receiver)).rejects.toThrow(
        "blob must be a valid Blob object.",
      );
      await expect(CropperBlazor.Helpers.readBlobInChunks(blob, null)).rejects.toThrow(
        "dotNetImageReceiverRef must be a valid .NET object reference with an invokeMethodAsync function.",
      );
      await expect(CropperBlazor.Helpers.readBlobInChunks(blob, receiver, 0)).rejects.toThrow(
        "maximumReceiveChunkSize must be greater than 0 bytes when specified.",
      );
      await expect(
        CropperBlazor.Helpers.readBlobInChunks(blob, receiver, Number.NaN),
      ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
      await expect(
        CropperBlazor.Helpers.readBlobInChunks(blob, receiver, Number.POSITIVE_INFINITY),
      ).rejects.toThrow("maximumReceiveChunkSize must be greater than 0 bytes when specified.");
    });

    it("streams blobs with default, custom, above-threshold, and no-reduction chunk sizes", async () => {
      const defaultReceiver = createMockImageReceiver();
      await CropperBlazor.Helpers.readBlobInChunks(
        createStreamableBlob(new Uint8Array([1, 2, 3])),
        defaultReceiver,
      );
      const [methodName, chunk] = defaultReceiver.invokeMethodAsync.mock.calls[0];
      expect(methodName).toBe("ReceiveImageChunk");
      expect(chunk?.constructor.name).toBe("Uint8Array");
      expect(defaultReceiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");

      const customReceiver = createMockImageReceiver();
      await CropperBlazor.Helpers.readBlobInChunks(
        createStreamableBlob(new Uint8Array([1, 2, 3, 4, 5, 6])),
        customReceiver,
        8,
      );
      const chunkCalls = customReceiver.invokeMethodAsync.mock.calls.filter(
        ([method]) => method === "ReceiveImageChunk",
      );
      expect(chunkCalls.length).toBeGreaterThan(1);
      expect(customReceiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");

      const thresholdReceiver = createMockImageReceiver();
      await CropperBlazor.Helpers.readBlobInChunks(
        createStreamableBlob(new Uint8Array(1200).fill(1)),
        thresholdReceiver,
        4000,
      );
      expect(thresholdReceiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");

      const smallReceiver = createMockImageReceiver();
      await CropperBlazor.Helpers.readBlobInChunks(
        createStreamableBlob(new Uint8Array([1, 2])),
        smallReceiver,
        100,
      );
      expect(smallReceiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");
    });

    it("streams empty blobs cleanly without emitting empty chunks", async () => {
      const blob = createStreamableBlob([]);
      const receiver = createMockImageReceiver();

      await CropperBlazor.Helpers.readBlobInChunks(blob, receiver, 30720);

      expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");
    });

    it("cancels and releases underlying blob reader immediately on receiver cancellation", async () => {
      const { blob, state } = createTrackedReadableStream([
        new Uint8Array(64).fill(9),
        new Uint8Array(64).fill(8),
      ]);
      const receiver = createMockImageReceiver();
      receiver.invokeMethodAsync.mockResolvedValueOnce(false);

      await CropperBlazor.Helpers.readBlobInChunks(blob, receiver, 32);

      expect(state.canceled).toBe(true);
      expect(state.released).toBe(true);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);
      expect(receiver.invokeMethodAsync).not.toHaveBeenCalledWith("CompleteImageTransfer");
    });

    it("reports Error and non-Error processing failures and releases reader lock on mid-transfer errors", async () => {
      const blob = createStreamableBlob(new Uint8Array([1, 2, 3]));
      const receiver = createMockImageReceiver();
      receiver.invokeMethodAsync
        .mockImplementationOnce(async () => {
          throw new Error("receiver failed");
        })
        .mockImplementationOnce(async () => undefined);

      await CropperBlazor.Helpers.readBlobInChunks(blob, receiver);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "receiver failed",
      );

      // Non-Error rejection + disposed receiver throwing inside HandleImageProcessingError
      const disposedReceiver = createMockImageReceiver();
      disposedReceiver.invokeMethodAsync
        .mockImplementationOnce(async () => {
          throw "raw string error";
        })
        .mockImplementationOnce(async () => {
          throw new Error("circuit disconnected");
        });

      await expect(
        CropperBlazor.Helpers.readBlobInChunks(blob, disposedReceiver),
      ).resolves.toBeUndefined();
      expect(disposedReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "raw string error",
      );

      // Mid-transfer error with custom chunk size must release reader lock
      const tracked = createTrackedReadableStream([new Uint8Array(2048).fill(7)]);
      const failingReceiver = createMockImageReceiver();
      failingReceiver.invokeMethodAsync
        .mockImplementationOnce(async () => undefined)
        .mockImplementationOnce(async () => {
          throw new Error("signalr frame failure");
        })
        .mockImplementationOnce(async () => undefined);

      await CropperBlazor.Helpers.readBlobInChunks(tracked.blob, failingReceiver, 256);

      expect(tracked.state.released).toBe(true);
      expect(failingReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "signalr frame failure",
      );
    });
  });
});
