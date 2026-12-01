import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { CropperBlazor as BlobHelper } from "../../Cropper.Blazor/Cropper/helpers/blob-helper";
import { CropperBlazor as UrlHelper } from "../../Cropper.Blazor/Cropper/helpers/cropper-url-image-helper";
import { CropperBackgroundExports } from "../../Cropper.Blazor/Cropper/services/cropperBackgroundExports";
import { isBlobUrl } from "../../Cropper.Blazor/Cropper/constants/cropperInteropConstants";

describe("Zero-copy, backpressure, cancellation & leak stress tests", () => {
  const activeBlobUrls = new Set<string>();
  let urlCounter = 0;

  beforeEach(() => {
    activeBlobUrls.clear();
    urlCounter = 0;
    URL.createObjectURL = vi.fn(() => {
      const url = `blob:http://localhost/stress-${++urlCounter}`;
      activeBlobUrls.add(url);
      return url;
    });
    URL.revokeObjectURL = vi.fn((url: string) => {
      activeBlobUrls.delete(url);
    });
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it("streams a 4 MiB payload under 30 KB SignalR budget with zero-copy subarray views and exact byte parity", async () => {
    const totalBytes = 4 * 1024 * 1024; // 4 MiB
    const source = new Uint8Array(totalBytes);
    for (let i = 0; i < totalBytes; i += 4096) {
      source[i] = (i >> 12) & 0xff;
    }

    const blob = new Blob([source.buffer]);
    Object.defineProperty(blob, "stream", {
      configurable: true,
      value: () =>
        new ReadableStream<Uint8Array<ArrayBuffer>>({
          start(controller) {
            controller.enqueue(source);
            controller.close();
          },
        }),
    });

    const signalRBudget = 30 * 1024;
    const receivedChunks: Uint8Array[] = [];
    let completed = false;

    const receiver = {
      invokeMethodAsync: vi.fn(async (method: string, arg?: Uint8Array) => {
        if (method === "ReceiveImageChunk" && arg) {
          // Verify zero-copy subarray view shares original ArrayBuffer without copying
          expect(arg.buffer).toBe(source.buffer);
          // Verify serialized Base64 frame + 256 B SignalR envelope reserve fits within 30 KB budget
          const base64Size = Math.ceil(arg.byteLength / 3) * 4;
          expect(base64Size + 256).toBeLessThanOrEqual(signalRBudget);
          receivedChunks.push(arg);
          return true;
        }
        if (method === "CompleteImageTransfer") {
          completed = true;
        }
        return true;
      }),
    };

    const startMs = performance.now();
    await BlobHelper.Helpers.readBlobInChunks(blob, receiver as any, signalRBudget);
    const elapsedMs = performance.now() - startMs;

    expect(completed).toBe(true);
    const totalReceived = receivedChunks.reduce((acc, c) => acc + c.byteLength, 0);
    expect(totalReceived).toBe(totalBytes);
    // 4 MiB / 22,848 B per chunk = 184 frames
    expect(receivedChunks.length).toBe(Math.ceil(totalBytes / 22848));
    expect(elapsedMs).toBeLessThan(5000);
  });

  it("aborts 10 MiB transfer immediately on mid-stream cancellation and cancels underlying reader", async () => {
    const chunkSize = 256 * 1024;
    const totalChunks = 40; // 10 MiB
    let producedChunks = 0;
    let readerCanceled = false;

    const blob = new Blob([]);
    Object.defineProperty(blob, "stream", {
      configurable: true,
      value: () =>
        new ReadableStream<Uint8Array<ArrayBuffer>>({
          pull(controller) {
            if (producedChunks >= totalChunks) {
              controller.close();
              return;
            }
            producedChunks++;
            controller.enqueue(new Uint8Array(chunkSize).fill(producedChunks & 0xff));
          },
          cancel() {
            readerCanceled = true;
          },
        }),
    });

    let receivedFrames = 0;
    const receiver = {
      invokeMethodAsync: vi.fn(async (method: string) => {
        if (method === "ReceiveImageChunk") {
          receivedFrames++;
          // Cancel on 5th frame
          return receivedFrames < 5;
        }
        return true;
      }),
    };

    await BlobHelper.Helpers.readBlobInChunks(blob, receiver as any, 30 * 1024);

    expect(receivedFrames).toBe(5);
    expect(readerCanceled).toBe(true);
    // Producer must stop early rather than reading all 40 chunks (10 MiB)
    expect(producedChunks).toBeLessThan(5);
    expect(receiver.invokeMethodAsync).not.toHaveBeenCalledWith("CompleteImageTransfer");
  });

  it("leaves zero leaked blob URLs across 100 rapid zero-copy exports, cancels, and revocations", async () => {
    vi.useFakeTimers();
    const helper = new UrlHelper.Helpers.CropperUrlImageHelper();
    const mockCanvas = {
      toBlob: vi.fn((cb: (b: Blob | null) => void) => cb(new Blob([new Uint8Array([1, 2, 3])]))),
    } as unknown as HTMLCanvasElement;

    const exportsHelper = new CropperBackgroundExports(
      { getCroppedCanvas: vi.fn(async () => mockCanvas) },
      {
        selectionToCanvas: vi.fn(async () => mockCanvas),
        selectionToCanvasByIndex: vi.fn(async () => mockCanvas),
      },
      vi.fn(),
      vi.fn(async () => undefined),
      () => helper,
    );

    const acceptedUrls: string[] = [];

    for (let i = 0; i < 100; i++) {
      const shouldCancel = i % 3 === 0;
      const receiver = {
        invokeMethodAsync: vi.fn(async (method: string, bytes?: Uint8Array) => {
          if (method === "CompleteImageTransferWithChunk") {
            if (shouldCancel) {
              return false;
            }
            if (bytes) {
              acceptedUrls.push(new TextDecoder().decode(bytes));
            }
            return true;
          }
          return true;
        }),
      };

      exportsHelper.sendSelectionCanvasObjectUrlByIndexInBackground(
        "stress-id",
        0,
        {},
        receiver as any,
        "image/png",
        1,
        30 * 1024,
      );
    }

    await vi.runAllTimersAsync();

    // All canceled exports must already have auto-revoked their orphaned blob URLs
    expect(activeBlobUrls.size).toBe(acceptedUrls.length);
    expect(acceptedUrls.every((u) => isBlobUrl(u))).toBe(true);

    // Revoking all accepted URLs via element & direct calls must leave 0 leaked URLs
    for (let i = 0; i < acceptedUrls.length; i++) {
      if (i % 2 === 0) {
        helper.revokeObjectUrl(acceptedUrls[i]);
      } else {
        helper.revokeObjectUrlFromElement({
          getAttribute: () => acceptedUrls[i],
        } as unknown as Element);
      }
    }

    await vi.runAllTimersAsync();
    expect(activeBlobUrls.size).toBe(0);
  });
});
