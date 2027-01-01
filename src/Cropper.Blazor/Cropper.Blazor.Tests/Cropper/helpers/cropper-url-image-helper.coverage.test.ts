import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { CropperBlazor } from "../../../Cropper.Blazor/Cropper/helpers/cropper-url-image-helper";
import { stubObjectUrls, type ObjectUrlStubHandle } from "../../test-utils/mockBrowserApis";
import { createMockImageReceiver, createMockStreamReference } from "../../test-utils/mockDotNet";
import { createStreamableFile } from "../../test-utils/mockStreams";

describe("CropperUrlImageHelper coverage", () => {
  const mockObjectUrl = "blob:http://localhost/mock-url";
  let objectUrls: ObjectUrlStubHandle;

  beforeEach(() => {
    objectUrls = stubObjectUrls(mockObjectUrl);
  });

  afterEach(() => {
    vi.useRealTimers();
    objectUrls.restore();
    vi.restoreAllMocks();
  });

  // --- getImageUsingStreaming ---
    it("creates object URL from ReadableStream via native Response.blob() and fallback reader", async () => {
      const stream = createMockStreamReference([
        new Uint8Array([1, 2]),
        new Uint8Array([]),
        new Uint8Array([3, 4]),
      ]);

      const nativeResult =
        await new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreaming(stream);
      expect(nativeResult).toBe(mockObjectUrl);
      expect(objectUrls.createObjectURL).toHaveBeenCalledWith(expect.any(Blob));

      // Cover fallback reader loop when global Response is unavailable
      const globalRecord = globalThis as unknown as Record<string, unknown>;
      const prevResponse = globalRecord.Response;
      globalRecord.Response = undefined;
      try {
        const fallbackResult =
          await new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreaming(stream);
        expect(fallbackResult).toBe(mockObjectUrl);
        expect(objectUrls.createObjectURL).toHaveBeenCalledTimes(2);
      } finally {
        globalRecord.Response = prevResponse;
      }
    });

    it("falls back to arrayBuffer when DotNetStreamReference lacks stream()", async () => {
      const stream = createMockStreamReference(new Uint8Array([1, 2, 3]).buffer, {
        includeStream: false,
      });

      const result = await new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreaming(
        stream,
      );

      expect(result).toBe(mockObjectUrl);
      expect(objectUrls.createObjectURL).toHaveBeenCalledOnce();
      expect(objectUrls.createObjectURL).toHaveBeenCalledWith(expect.any(Blob));
    });

  // --- getObjectUrlFromInputElement ---
    it("creates zero-copy object URL directly from input file element", () => {
      const file = new File(["img"], "sample.png", { type: "image/png" });
      const input = { files: [file] } as unknown as HTMLInputElement;
      const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();

      const result = helper.getObjectUrlFromInputElement(input);

      expect(result).toBe(mockObjectUrl);
      expect(objectUrls.createObjectURL).toHaveBeenCalledWith(file);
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
        helper.getObjectUrlFromInputElement(
          { files: [undefined] } as unknown as HTMLInputElement,
          0,
        ),
      ).toThrow("No file was found at index 0.");
    });

  // --- background streaming & input transfers ---
    it("streams UTF-8 object URL in 1 RTT and revokes orphaned blob on cancel or send error", async () => {
      vi.useFakeTimers();
      const stream = createMockStreamReference([new Uint8Array([4, 5, 6])]);
      const receiver = createMockImageReceiver();

      new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreamingInBackground(
        stream,
        receiver,
      );
      await vi.runAllTimersAsync();

      expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "CompleteImageTransferWithChunk",
        new TextEncoder().encode(mockObjectUrl),
      );

      // Canceled receiver triggers immediate revocation of created blob URL
      const canceledReceiver = createMockImageReceiver(async () => false);
      new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreamingInBackground(
        stream,
        canceledReceiver,
      );
      await vi.runAllTimersAsync();
      expect(objectUrls.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);

      // Throwing send revokes created blob URL and swallows disposed error callback failures
      objectUrls.revokeObjectURL.mockClear();
      const throwingReceiver = createMockImageReceiver(async () => {
        throw new Error("disconnected");
      });
      new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreamingInBackground(
        stream,
        throwingReceiver,
      );
      await vi.runAllTimersAsync();
      expect(objectUrls.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);
    });

    it("reports Error and non-Error streaming rejections in background to ImageReceiver", async () => {
      vi.useFakeTimers();
      const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();

      const errorReceiver = createMockImageReceiver(async () => undefined);
      helper.getImageUsingStreamingInBackground(
        createMockStreamReference(new ArrayBuffer(0), {
          includeStream: false,
          failWith: new Error("stream read failed"),
        }),
        errorReceiver,
      );
      await vi.runAllTimersAsync();
      expect(errorReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "stream read failed",
      );

      const rawErrorReceiver = createMockImageReceiver(async () => undefined);
      helper.getImageUsingStreamingInBackground(
        createMockStreamReference(new ArrayBuffer(0), {
          includeStream: false,
          failWith: "raw error",
        }),
        rawErrorReceiver,
      );
      await vi.runAllTimersAsync();
      expect(rawErrorReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "raw error",
      );

      const syncErrorReceiver = createMockImageReceiver(async () => undefined);
      vi.spyOn(helper, "getImageUsingStreaming").mockImplementationOnce(() => {
        throw new Error("sync stream open failed");
      });
      helper.getImageUsingStreamingInBackground(
        createMockStreamReference(new ArrayBuffer(0)),
        syncErrorReceiver,
      );
      await vi.runAllTimersAsync();
      expect(syncErrorReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "sync stream open failed",
      );
    });

    it("creates zero-copy object URL from input element in 1 RTT and revokes orphan on cancel or failure", async () => {
      vi.useFakeTimers();
      const file = new File(["zero-copy"], "photo.webp", { type: "image/webp" });
      const input = { files: [file] } as unknown as HTMLInputElement;
      const receiver = createMockImageReceiver();

      new CropperBlazor.Helpers.CropperUrlImageHelper().getImageFromInputElementInBackground(
        input,
        receiver,
      );
      await vi.runAllTimersAsync();

      expect(objectUrls.createObjectURL).toHaveBeenCalledWith(file);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "CompleteImageTransferWithChunk",
        new TextEncoder().encode(mockObjectUrl),
      );

      // Canceled receiver revokes orphaned blob URL
      const canceledReceiver = createMockImageReceiver(async () => false);
      new CropperBlazor.Helpers.CropperUrlImageHelper().getImageFromInputElementInBackground(
        input,
        canceledReceiver,
      );
      await vi.runAllTimersAsync();
      expect(objectUrls.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);

      // Send failure after URL creation revokes orphaned blob URL
      objectUrls.revokeObjectURL.mockClear();
      const throwingReceiver = createMockImageReceiver();
      throwingReceiver.invokeMethodAsync
        .mockRejectedValueOnce(new Error("send fail"))
        .mockResolvedValueOnce(undefined);
      new CropperBlazor.Helpers.CropperUrlImageHelper().getImageFromInputElementInBackground(
        input,
        throwingReceiver,
      );
      await vi.runAllTimersAsync();
      expect(objectUrls.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);
      expect(throwingReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "send fail",
      );
    });

    it("reports Error and non-Error input element failures in background via ImageReceiver", async () => {
      vi.useFakeTimers();
      const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();
      const receiver = createMockImageReceiver(async () => undefined);

      helper.getImageFromInputElementInBackground(null, receiver);
      await vi.runAllTimersAsync();
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "A valid file input element with selected files is required.",
      );

      objectUrls.createObjectURL.mockImplementation(() => {
        throw "non-error url failure";
      });
      const file = new File(["x"], "x.png", { type: "image/png" });
      const receiverNonError = createMockImageReceiver(async () => undefined);

      helper.getImageFromInputElementInBackground(
        { files: [file] } as unknown as HTMLInputElement,
        receiverNonError,
      );
      await vi.runAllTimersAsync();
      expect(receiverNonError.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "non-error url failure",
      );
    });

    it("chunks text sent to ImageReceiver when maximumReceiveChunkSize is smaller than text", async () => {
      const receiver = createMockImageReceiver();

      await new CropperBlazor.Helpers.CropperUrlImageHelper().sendTextToImageReceiver(
        "blob:http://localhost/chunked",
        receiver,
        20,
      );

      const chunkCalls = receiver.invokeMethodAsync.mock.calls.filter(
        ([method]) => method === "ReceiveImageChunk",
      );
      expect(chunkCalls.length).toBeGreaterThan(1);
      expect(receiver.invokeMethodAsync).toHaveBeenLastCalledWith("CompleteImageTransfer");
    });

    it("streams input file bytes in chunks and reports invalid input errors", async () => {
      vi.useFakeTimers();
      const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();
      const payload = new Uint8Array([1, 2, 3, 4]);
      const file = createStreamableFile(payload);
      const receiver = createMockImageReceiver();

      helper.readInputFileInChunks(
        { files: [file] } as unknown as HTMLInputElement,
        receiver,
        0,
        undefined,
      );
      await vi.runAllTimersAsync();

      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("ReceiveImageChunk", payload);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith("CompleteImageTransfer");

      const errorReceiver = createMockImageReceiver(async () => undefined);
      helper.readInputFileInChunks(null, errorReceiver);
      await vi.runAllTimersAsync();

      expect(errorReceiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        "A valid file input element with selected files is required.",
      );
    });

  // --- object URL revocation ---
    it("revokes only blob object URLs case-insensitively and ignores non-blob URLs", async () => {
      vi.useFakeTimers();
      const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();

      helper.revokeObjectUrl(null);
      helper.revokeObjectUrl("");
      helper.revokeObjectUrl("images/static.jpg");
      await vi.runAllTimersAsync();
      expect(objectUrls.revokeObjectURL).not.toHaveBeenCalled();

      helper.revokeObjectUrl(mockObjectUrl);
      helper.revokeObjectUrl("BLOB:http://localhost/upper");
      await vi.runAllTimersAsync();

      expect(objectUrls.revokeObjectURL).toHaveBeenCalledTimes(2);
      expect(objectUrls.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);
      expect(objectUrls.revokeObjectURL).toHaveBeenCalledWith("BLOB:http://localhost/upper");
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
      expect(objectUrls.revokeObjectURL).not.toHaveBeenCalled();

      helper.revokeObjectUrlFromElement({
        getAttribute: () => mockObjectUrl,
      } as unknown as Element);
      await vi.runAllTimersAsync();
      expect(objectUrls.revokeObjectURL).toHaveBeenCalledTimes(1);

      helper.revokeObjectUrlFromElement({
        src: "BLOB:http://localhost/from-prop",
      } as unknown as Element);
      await vi.runAllTimersAsync();
      expect(objectUrls.revokeObjectURL).toHaveBeenCalledTimes(2);
    });
});
