import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { CropperBlazor } from "./cropper-url-image-helper";

class MockArrayBufferStreamReference {
  constructor(private readonly data: ArrayBuffer) {}

  async arrayBuffer(): Promise<ArrayBuffer> {
    return this.data;
  }
}

class MockReadableStreamReference {
  constructor(private readonly chunks: Uint8Array[]) {}

  async arrayBuffer(): Promise<ArrayBuffer> {
    return new ArrayBuffer(0);
  }

  async stream(): Promise<ReadableStream<Uint8Array>> {
    const chunks = this.chunks;
    return new ReadableStream<Uint8Array>({
      start(controller) {
        for (const chunk of chunks) {
          controller.enqueue(chunk);
        }
        controller.close();
      },
    });
  }
}

describe("CropperUrlImageHelper coverage", () => {
  const mockObjectUrl = "blob:http://localhost/mock-url";

  beforeEach(() => {
    URL.createObjectURL = vi.fn();
    URL.revokeObjectURL = vi.fn();

    vi.spyOn(URL, "createObjectURL").mockReturnValue(mockObjectUrl);
    vi.spyOn(URL, "revokeObjectURL").mockImplementation(() => {});
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it("creates object URL from ReadableStream via native Response.blob() and fallback reader", async () => {
    const stream = new MockReadableStreamReference([
      new Uint8Array([1, 2]),
      new Uint8Array([]),
      new Uint8Array([3, 4]),
    ]) as any;

    const nativeResult =
      await new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreaming(stream);
    expect(nativeResult).toBe(mockObjectUrl);
    expect(URL.createObjectURL).toHaveBeenCalledWith(expect.any(Blob));

    // Cover fallback reader loop when global Response is unavailable
    const prevResponse = globalThis.Response;
    (globalThis as unknown as Record<string, unknown>).Response = undefined;
    try {
      const fallbackResult =
        await new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreaming(stream);
      expect(fallbackResult).toBe(mockObjectUrl);
      expect(URL.createObjectURL).toHaveBeenCalledTimes(2);
    } finally {
      (globalThis as unknown as Record<string, unknown>).Response = prevResponse;
    }
  });

  it("falls back to arrayBuffer when DotNetStreamReference lacks stream()", async () => {
    const buffer = new Uint8Array([1, 2, 3]).buffer;
    const stream = new MockArrayBufferStreamReference(buffer) as any;

    const result = await new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreaming(
      stream,
    );

    expect(result).toBe(mockObjectUrl);
    expect(URL.createObjectURL).toHaveBeenCalledOnce();
    expect(URL.createObjectURL).toHaveBeenCalledWith(expect.any(Blob));
  });

  it("creates zero-copy object URL directly from input file element", () => {
    const file = new File(["img"], "sample.png", { type: "image/png" });
    const input = { files: [file] } as unknown as HTMLInputElement;
    const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();

    const result = helper.getObjectUrlFromInputElement(input);

    expect(result).toBe(mockObjectUrl);
    expect(URL.createObjectURL).toHaveBeenCalledWith(file);
  });

  it("validates input element and file index errors", () => {
    const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();

    expect(() => helper.getObjectUrlFromInputElement(null)).toThrow(
      "A valid file input element with selected files is required.",
    );
    expect(() =>
      helper.getObjectUrlFromInputElement({ files: [] } as unknown as HTMLInputElement, 0),
    ).toThrow(RangeError);
    expect(() =>
      helper.getObjectUrlFromInputElement({ files: [undefined] } as unknown as HTMLInputElement, 0),
    ).toThrow("No file was found at index 0.");
  });

  it("streams UTF-8 object URL in background in 1 RTT and revokes orphaned blob on cancel or send error", async () => {
    vi.useFakeTimers();
    const stream = new MockReadableStreamReference([new Uint8Array([4, 5, 6])]) as any;
    const receiver = { invokeMethodAsync: vi.fn(async () => true) };

    new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreamingInBackground(
      stream,
      receiver as any,
    );

    await vi.runAllTimersAsync();

    expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "CompleteImageTransferWithChunk",
      new TextEncoder().encode(mockObjectUrl),
    );

    // Canceled receiver triggers immediate revocation of created blob URL
    const canceledReceiver = { invokeMethodAsync: vi.fn(async () => false) };
    new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreamingInBackground(
      stream,
      canceledReceiver as any,
    );
    await vi.runAllTimersAsync();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);

    // Throwing send revokes created blob URL and swallows disposed error callback failures
    (URL.revokeObjectURL as ReturnType<typeof vi.fn>).mockClear();
    const throwingReceiver = {
      invokeMethodAsync: vi.fn(async () => {
        throw new Error("disconnected");
      }),
    };
    new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreamingInBackground(
      stream,
      throwingReceiver as any,
    );
    await vi.runAllTimersAsync();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);
  });

  it("reports streaming errors in background to ImageReceiver", async () => {
    vi.useFakeTimers();
    const failingStream = {
      arrayBuffer: vi.fn(async () => {
        throw new Error("stream read failed");
      }),
    };
    const receiver = { invokeMethodAsync: vi.fn(async () => undefined) };

    new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreamingInBackground(
      failingStream as any,
      receiver as any,
    );

    await vi.runAllTimersAsync();

    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "stream read failed",
    );
  });

  it("reports non-Error streaming rejections in background to ImageReceiver", async () => {
    vi.useFakeTimers();
    const failingStream = {
      arrayBuffer: vi.fn(async () => {
        throw "raw error";
      }),
    };
    const receiver = { invokeMethodAsync: vi.fn(async () => undefined) };

    new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreamingInBackground(
      failingStream as any,
      receiver as any,
    );

    await vi.runAllTimersAsync();

    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "raw error",
    );
  });

  it("creates zero-copy object URL from input element in 1 RTT and revokes orphan on cancel or failure", async () => {
    vi.useFakeTimers();
    const file = new File(["zero-copy"], "photo.webp", { type: "image/webp" });
    const input = { files: [file] } as unknown as HTMLInputElement;
    const receiver = { invokeMethodAsync: vi.fn(async () => true) };

    new CropperBlazor.Helpers.CropperUrlImageHelper().getImageFromInputElementInBackground(
      input,
      receiver as any,
    );

    await vi.runAllTimersAsync();

    expect(URL.createObjectURL).toHaveBeenCalledWith(file);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "CompleteImageTransferWithChunk",
      new TextEncoder().encode(mockObjectUrl),
    );

    // Canceled receiver revokes orphaned blob URL
    const canceledReceiver = { invokeMethodAsync: vi.fn(async () => false) };
    new CropperBlazor.Helpers.CropperUrlImageHelper().getImageFromInputElementInBackground(
      input,
      canceledReceiver as any,
    );
    await vi.runAllTimersAsync();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);

    // Send failure after URL creation revokes orphaned blob URL
    (URL.revokeObjectURL as ReturnType<typeof vi.fn>).mockClear();
    const throwingReceiver = {
      invokeMethodAsync: vi
        .fn()
        .mockRejectedValueOnce(new Error("send fail"))
        .mockResolvedValueOnce(undefined),
    };
    new CropperBlazor.Helpers.CropperUrlImageHelper().getImageFromInputElementInBackground(
      input,
      throwingReceiver as any,
    );
    await vi.runAllTimersAsync();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);
    expect(throwingReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "send fail",
    );
  });

  it("reports input element errors in background via ImageReceiver", async () => {
    vi.useFakeTimers();
    const receiver = { invokeMethodAsync: vi.fn(async () => undefined) };

    new CropperBlazor.Helpers.CropperUrlImageHelper().getImageFromInputElementInBackground(
      null,
      receiver as any,
    );

    await vi.runAllTimersAsync();

    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "A valid file input element with selected files is required.",
    );

    vi.spyOn(URL, "createObjectURL").mockImplementation(() => {
      throw "non-error url failure";
    });
    const file = new File(["x"], "x.png", { type: "image/png" });
    const receiverNonError = { invokeMethodAsync: vi.fn(async () => undefined) };

    new CropperBlazor.Helpers.CropperUrlImageHelper().getImageFromInputElementInBackground(
      { files: [file] } as unknown as HTMLInputElement,
      receiverNonError as any,
    );

    await vi.runAllTimersAsync();

    expect(receiverNonError.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "non-error url failure",
    );
  });

  it("chunks text sent to ImageReceiver when maximumReceiveChunkSize is smaller than text", async () => {
    const receiver = {
      invokeMethodAsync: vi.fn<(method: string, ...args: unknown[]) => Promise<boolean | void>>(
        async () => true,
      ),
    };

    await new CropperBlazor.Helpers.CropperUrlImageHelper().sendTextToImageReceiver(
      "blob:http://localhost/chunked",
      receiver as any,
      20,
    );

    const chunkCalls = receiver.invokeMethodAsync.mock.calls.filter(
      ([method]) => method === "ReceiveImageChunk",
    );
    expect(chunkCalls.length).toBeGreaterThan(1);
    expect(receiver.invokeMethodAsync).toHaveBeenLastCalledWith("CompleteImageTransfer");
  });

  it("revokes only blob object URLs case-insensitively and ignores non-blob URLs", async () => {
    vi.useFakeTimers();
    const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();

    helper.revokeObjectUrl(null);
    helper.revokeObjectUrl("");
    helper.revokeObjectUrl("images/static.jpg");
    await vi.runAllTimersAsync();
    expect(URL.revokeObjectURL).not.toHaveBeenCalled();

    helper.revokeObjectUrl(mockObjectUrl);
    helper.revokeObjectUrl("BLOB:http://localhost/upper");
    await vi.runAllTimersAsync();

    expect(URL.revokeObjectURL).toHaveBeenCalledTimes(2);
    expect(URL.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);
    expect(URL.revokeObjectURL).toHaveBeenCalledWith("BLOB:http://localhost/upper");
  });

  it("revokes only blob object URLs directly from DOM element without transferring URL string", async () => {
    vi.useFakeTimers();
    const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();

    helper.revokeObjectUrlFromElement(null);
    helper.revokeObjectUrlFromElement({
      getAttribute: () => "images/static.png",
    } as unknown as Element);
    helper.revokeObjectUrlFromElement({
      getAttribute: () => "https://example.com/photo.jpg",
    } as unknown as Element);
    await vi.runAllTimersAsync();
    expect(URL.revokeObjectURL).not.toHaveBeenCalled();

    helper.revokeObjectUrlFromElement({
      getAttribute: () => mockObjectUrl,
    } as unknown as Element);
    await vi.runAllTimersAsync();
    expect(URL.revokeObjectURL).toHaveBeenCalledTimes(1);

    helper.revokeObjectUrlFromElement({
      src: "BLOB:http://localhost/from-prop",
    } as unknown as Element);
    await vi.runAllTimersAsync();
    expect(URL.revokeObjectURL).toHaveBeenCalledTimes(2);
  });

  it("streams input file bytes in chunks and reports invalid input errors", async () => {
    vi.useFakeTimers();
    const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();
    const payload = new Uint8Array([1, 2, 3, 4]);
    const file = new File([payload], "sample.bin", {
      type: "application/octet-stream",
    });
    Object.defineProperty(file, "stream", {
      value: () =>
        new ReadableStream<Uint8Array>({
          start(controller) {
            controller.enqueue(payload);
            controller.close();
          },
        }),
    });
    const receiver = { invokeMethodAsync: vi.fn(async () => true) };

    helper.readInputFileInChunks(
      { files: [file] } as unknown as HTMLInputElement,
      receiver as any,
      0,
      undefined,
    );
    await vi.runAllTimersAsync();

    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("ReceiveImageChunk", payload);
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");

    const errorReceiver = { invokeMethodAsync: vi.fn(async () => undefined) };
    helper.readInputFileInChunks(null, errorReceiver as any);
    await vi.runAllTimersAsync();

    expect(errorReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "A valid file input element with selected files is required.",
    );
  });
});
