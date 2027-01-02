import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { BLOB_URL_PREFIX } from "../../../Cropper.Blazor/Cropper/constants/cropperProtocolConstants";
import { isBlobUrl } from "../../../Cropper.Blazor/Cropper/helpers/cropper-url-image-helper";
import { getErrorMessage } from "../../../Cropper.Blazor/Cropper/helpers/dotNetInteropHelpers";
import { CropperBackgroundExports } from "../../../Cropper.Blazor/Cropper/services/cropperBackgroundExports";
import {
  createMockCanvas,
  stubObjectUrls,
  type ObjectUrlStubHandle,
} from "../../test-utils/mockBrowserApis";
import {
  createMockCanvasReceiver,
  createMockImageReceiver,
  createMockStreamReference,
  installMockDotNetGlobal,
  type MockDotNetGlobalHandle,
} from "../../test-utils/mockDotNet";

describe("CropperBackgroundExports coverage", () => {
  let dotNetGlobal: MockDotNetGlobalHandle;
  let objectUrls: ObjectUrlStubHandle;

  beforeEach(() => {
    vi.useFakeTimers();
    dotNetGlobal = installMockDotNetGlobal();
    objectUrls = stubObjectUrls("blob:canvas");
  });

  afterEach(() => {
    vi.useRealTimers();
    objectUrls.restore();
    dotNetGlobal.restore();
    vi.restoreAllMocks();
  });

  function createHarness() {
    const mockCanvas = createMockCanvas({ blob: new Blob([new Uint8Array([1, 2])]) });
    const throwingCanvas = createMockCanvas({ throwOnToBlob: new Error("toBlob sync error") });
    const nullBlobCanvas = createMockCanvas({ blob: null });

    const dataCommands = {
      getCanvas: vi.fn(async () => mockCanvas),
      getCroppedCanvas: vi.fn(async () => mockCanvas),
    };
    const selectionCommands = {
      selectionToCanvas: vi.fn(async () => mockCanvas),
      selectionToCanvasByIndex: vi.fn(async (_id: string, index: number) =>
        index === 0 ? mockCanvas : null,
      ),
    };
    const replaceFn = vi.fn();
    const readBlob = vi.fn(async () => undefined);
    const urlHelper = {
      getImageUsingStreaming: vi.fn(async () => "blob:streamed"),
      getObjectUrlFromInputElement: vi.fn(() => "blob:input"),
      sendTextToImageReceiver: vi.fn(async () => true),
      revokeObjectUrl: vi.fn(),
    };

    const exportsHelper = new CropperBackgroundExports(
      dataCommands,
      selectionCommands,
      replaceFn,
      readBlob,
      () => urlHelper as any,
    );

    return {
      mockCanvas,
      throwingCanvas,
      nullBlobCanvas,
      dataCommands,
      selectionCommands,
      replaceFn,
      readBlob,
      urlHelper,
      exportsHelper,
    };
  }

  it("extracts error messages and validates blob URL prefixes", () => {
    expect(getErrorMessage(new Error("boom"))).toBe("boom");
    expect(getErrorMessage("raw")).toBe("raw");
    expect(BLOB_URL_PREFIX).toBe("blob:");
    expect(isBlobUrl("blob:abc")).toBe(true);
    expect(isBlobUrl("BLOB:abc")).toBe(true);
    expect(isBlobUrl("https://example.com")).toBe(false);
    expect(isBlobUrl(null)).toBe(false);
    expect(isBlobUrl(undefined)).toBe(false);
  });

  it("reports missing default window.cropperUrlImageHelper gracefully", async () => {
    const { dataCommands, selectionCommands, replaceFn, readBlob } = createHarness();
    const defaultGetterExports = new CropperBackgroundExports(
      dataCommands,
      selectionCommands,
      replaceFn,
      readBlob,
    );

    const prevWindowHelper = window.cropperUrlImageHelper;
    (window as unknown as Record<string, unknown>).cropperUrlImageHelper = undefined;
    try {
      const receiver = createMockImageReceiver(async () => undefined);
      defaultGetterExports.replaceImageFromInputElementInBackground("id", null, receiver);
      await vi.runAllTimersAsync();

      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleImageProcessingError",
        expect.any(String),
      );
    } finally {
      window.cropperUrlImageHelper = prevWindowHelper;
    }
  });

  it("delivers cropped and selection canvases in background and handles error/disposed paths", async () => {
    const { dataCommands, selectionCommands, exportsHelper } = createHarness();
    const canvasReceiver = createMockCanvasReceiver();

    await exportsHelper.getCanvasInBackground("id", {}, canvasReceiver);
    await exportsHelper.getCroppedCanvasInBackground("id", {}, canvasReceiver);
    await exportsHelper.getSelectionCanvasInBackground("id", {}, canvasReceiver);
    await exportsHelper.getSelectionCanvasByIndexInBackground("id", 0, {}, canvasReceiver);
    await exportsHelper.getSelectionCanvasByIndexInBackground("id", 5, {}, canvasReceiver);
    await vi.runAllTimersAsync();

    expect(canvasReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleCanvasProcessingError",
      "Selection at index 5 was not found.",
    );

    dataCommands.getCanvas.mockRejectedValueOnce(new Error("canvas fail"));
    dataCommands.getCroppedCanvas.mockRejectedValueOnce(new Error("crop fail"));
    selectionCommands.selectionToCanvas.mockRejectedValueOnce(new Error("sel fail"));
    selectionCommands.selectionToCanvasByIndex.mockRejectedValueOnce(new Error("idx fail"));

    const disposedCanvasReceiver = createMockCanvasReceiver(async () => {
      throw new Error("disposed");
    });

    await exportsHelper.getCanvasInBackground("id", {}, canvasReceiver);
    await exportsHelper.getCroppedCanvasInBackground("id", {}, disposedCanvasReceiver);
    await exportsHelper.getSelectionCanvasInBackground("id", {}, canvasReceiver);
    await exportsHelper.getSelectionCanvasByIndexInBackground("id", 0, {}, canvasReceiver);
    await vi.runAllTimersAsync();

    expect(canvasReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleCanvasProcessingError",
      "canvas fail",
    );

    expect(canvasReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleCanvasProcessingError",
      "sel fail",
    );
    expect(canvasReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleCanvasProcessingError",
      "idx fail",
    );
  });

  it("disposes created JSObjectReference when ReceiveCanvasReference throws", async () => {
    const { exportsHelper } = createHarness();
    const failingReceiver = createMockCanvasReceiver(async (methodName) => {
      if (methodName === "ReceiveCanvasReference") {
        throw new Error("receiver disposed");
      }

      return undefined;
    });

    exportsHelper.getCroppedCanvasInBackground("id", {}, failingReceiver);
    await vi.runAllTimersAsync();

    expect(dotNetGlobal.disposeJSObjectReference).toHaveBeenCalledTimes(1);
    expect(dotNetGlobal.disposeJSObjectReference).toHaveBeenCalledWith(
      expect.objectContaining({ __jsObjectId: 1 }),
    );
    expect(failingReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleCanvasProcessingError",
      "receiver disposed",
    );

    // Also cover environments where DotNet.disposeJSObjectReference is absent
    const dotNetRecord = (globalThis as unknown as Record<string, Record<string, unknown>>).DotNet;
    dotNetRecord.disposeJSObjectReference = undefined;

    exportsHelper.getCroppedCanvasInBackground("id", {}, failingReceiver);
    await vi.runAllTimersAsync();

    expect(dotNetGlobal.disposeJSObjectReference).toHaveBeenCalledTimes(1);
  });

  it("streams images, replaces from stream/input, and exports selection object URLs", async () => {
    const { mockCanvas, replaceFn, exportsHelper } = createHarness();
    const imgReceiver = createMockImageReceiver();
    const streamRef = createMockStreamReference();
    const input = {} as HTMLInputElement;

    exportsHelper.replaceImageInBackground("id", streamRef, imgReceiver, undefined, true);
    exportsHelper.replaceImageFromInputElementInBackground(
      "id",
      input,
      imgReceiver,
      0,
      undefined,
      true,
    );
    exportsHelper.sendCanvasInChunks(mockCanvas, imgReceiver);
    exportsHelper.sendImageInChunks("id", {}, imgReceiver);
    exportsHelper.sendCanvasObjectUrlInBackground(mockCanvas, imgReceiver);
    exportsHelper.sendFullCanvasObjectUrlInBackground("id", {}, imgReceiver);
    exportsHelper.sendCroppedCanvasObjectUrlInBackground("id", {}, imgReceiver);
    exportsHelper.sendSelectionCanvasObjectUrlInBackground("id", {}, imgReceiver);
    exportsHelper.sendSelectionCanvasObjectUrlByIndexInBackground("id", 0, {}, imgReceiver);
    exportsHelper.sendSelectionCanvasObjectUrlByIndexInBackground("id", 9, {}, imgReceiver);
    exportsHelper.exportCanvasChunksInBackground(
      async () => mockCanvas,
      imgReceiver,
      "image/png",
      1,
      4096,
    );
    exportsHelper.exportCanvasChunksInBackground(
      async () => {
        throw new Error("chunk export fail");
      },
      imgReceiver,
    );
    await vi.runAllTimersAsync();

    expect(replaceFn).toHaveBeenCalledWith("id", "blob:streamed", true);
    expect(replaceFn).toHaveBeenCalledWith("id", "blob:input", true);
    expect(imgReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "Selection at index 9 was not found.",
    );
    expect(imgReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "chunk export fail",
    );
  });

  it("revokes orphaned blob URLs when replace fails, transfer cancels, or send rejects", async () => {
    const { mockCanvas, replaceFn, urlHelper, exportsHelper } = createHarness();
    const imgReceiver = createMockImageReceiver();
    const streamRef = createMockStreamReference();
    const input = {} as HTMLInputElement;

    replaceFn.mockImplementationOnce(() => {
      throw new Error("replace stream failed");
    });
    exportsHelper.replaceImageInBackground("id", streamRef, imgReceiver);

    urlHelper.getImageUsingStreaming.mockImplementationOnce(() => {
      throw new Error("sync stream helper failed");
    });
    exportsHelper.replaceImageInBackground("id", streamRef, imgReceiver);

    replaceFn.mockImplementationOnce(() => {
      throw new Error("replace input failed");
    });
    exportsHelper.replaceImageFromInputElementInBackground("id", input, imgReceiver);

    urlHelper.sendTextToImageReceiver.mockResolvedValueOnce(false);
    exportsHelper.sendCanvasObjectUrlInBackground(mockCanvas, imgReceiver);

    urlHelper.sendTextToImageReceiver.mockRejectedValueOnce(new Error("url send failed"));
    exportsHelper.sendCanvasObjectUrlInBackground(mockCanvas, imgReceiver);
    await vi.runAllTimersAsync();

    expect(urlHelper.revokeObjectUrl).toHaveBeenCalledWith("blob:streamed");
    expect(urlHelper.revokeObjectUrl).toHaveBeenCalledWith("blob:input");
    expect(urlHelper.revokeObjectUrl).toHaveBeenCalledWith("blob:canvas");
  });

  it("reports background export and chunking errors to ImageReceiver", async () => {
    const {
      mockCanvas,
      throwingCanvas,
      nullBlobCanvas,
      dataCommands,
      selectionCommands,
      readBlob,
      urlHelper,
      exportsHelper,
    } = createHarness();
    const imgReceiver = createMockImageReceiver();
    const streamRef = createMockStreamReference();

    urlHelper.getImageUsingStreaming.mockRejectedValueOnce(new Error("stream err"));
    exportsHelper.replaceImageInBackground("id", streamRef, imgReceiver);

    readBlob.mockRejectedValueOnce(new Error("chunk err"));
    exportsHelper.sendCanvasInChunks(mockCanvas, imgReceiver);
    exportsHelper.sendCanvasInChunks(throwingCanvas, imgReceiver);

    dataCommands.getCroppedCanvas.mockRejectedValueOnce(new Error("sendImg err"));
    exportsHelper.sendImageInChunks("id", {}, imgReceiver);

    exportsHelper.sendCanvasObjectUrlInBackground(nullBlobCanvas, imgReceiver);
    exportsHelper.sendCanvasObjectUrlInBackground(throwingCanvas, imgReceiver);

    dataCommands.getCanvas.mockRejectedValueOnce(new Error("fullCanvasUrl err"));
    exportsHelper.sendFullCanvasObjectUrlInBackground("id", {}, imgReceiver);

    dataCommands.getCroppedCanvas.mockRejectedValueOnce(new Error("sendUrl err"));
    exportsHelper.sendCroppedCanvasObjectUrlInBackground("id", {}, imgReceiver);

    selectionCommands.selectionToCanvas.mockRejectedValueOnce(new Error("selUrl err"));
    exportsHelper.sendSelectionCanvasObjectUrlInBackground("id", {}, imgReceiver);

    selectionCommands.selectionToCanvasByIndex.mockRejectedValueOnce(new Error("selIdxUrl err"));
    exportsHelper.sendSelectionCanvasObjectUrlByIndexInBackground("id", 0, {}, imgReceiver);
    await vi.runAllTimersAsync();

    expect(imgReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "Failed to create image Blob from canvas.",
    );
    expect(imgReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "toBlob sync error",
    );
  });
});
