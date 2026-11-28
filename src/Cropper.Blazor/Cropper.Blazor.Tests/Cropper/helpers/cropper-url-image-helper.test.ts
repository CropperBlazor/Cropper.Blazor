import { describe, it, expect, vi, beforeEach, afterEach } from "vitest";
import { CropperBlazor } from "../../../Cropper.Blazor/Cropper/helpers/cropper-url-image-helper";

// Minimal mock of DotNetStreamReference
class MockDotNetStreamReference {
  constructor(private data: ArrayBuffer) {}

  async arrayBuffer(): Promise<ArrayBuffer> {
    return this.data;
  }

  async stream(): Promise<ReadableStream<Uint8Array>> {
    const bytes = new Uint8Array(this.data);
    return new ReadableStream<Uint8Array>({
      start(controller) {
        controller.enqueue(bytes);
        controller.close();
      },
    });
  }
}

describe("CropperUrlImageHelper", () => {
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

  it("should create object URL from streamed image", async () => {
    const buffer = new Uint8Array([1, 2, 3]).buffer;
    const stream = new MockDotNetStreamReference(buffer) as any;

    const result = await new CropperBlazor.Helpers.CropperUrlImageHelper().getImageUsingStreaming(
      stream,
    );

    expect(result).toBe(mockObjectUrl);
    expect(URL.createObjectURL).toHaveBeenCalledOnce();
    expect(URL.createObjectURL).toHaveBeenCalledWith(expect.any(Blob));
  });

  it("should create zero-copy object URL from input element in background via ImageReceiver", async () => {
    vi.useFakeTimers();
    const file = new File(["img"], "pic.png", { type: "image/png" });
    const input = { files: [file] } as unknown as HTMLInputElement;
    const receiver = { invokeMethodAsync: vi.fn(async () => undefined) };

    new CropperBlazor.Helpers.CropperUrlImageHelper().getImageFromInputElementInBackground(
      input,
      receiver as any,
    );

    await vi.runAllTimersAsync();

    expect(URL.createObjectURL).toHaveBeenCalledWith(file);
    expect(receiver.invokeMethodAsync).toHaveBeenNthCalledWith(
      1,
      "ReceiveImageChunk",
      new TextEncoder().encode(mockObjectUrl),
    );
    expect(receiver.invokeMethodAsync).toHaveBeenNthCalledWith(2, "CompleteImageTransfer");
  });

  it("should revoke blob object URL asynchronously and skip non-blob URLs", async () => {
    vi.useFakeTimers();
    const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();

    helper.revokeObjectUrl("images/static.jpg");
    await vi.runAllTimersAsync();
    expect(URL.revokeObjectURL).not.toHaveBeenCalled();

    helper.revokeObjectUrl(mockObjectUrl);
    await vi.runAllTimersAsync();

    expect(URL.revokeObjectURL).toHaveBeenCalledOnce();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);
  });

  it("should revoke blob object URL directly from DOM element", async () => {
    vi.useFakeTimers();
    const helper = new CropperBlazor.Helpers.CropperUrlImageHelper();

    helper.revokeObjectUrlFromElement({
      getAttribute: () => mockObjectUrl,
    } as unknown as Element);
    await vi.runAllTimersAsync();

    expect(URL.revokeObjectURL).toHaveBeenCalledOnce();
    expect(URL.revokeObjectURL).toHaveBeenCalledWith(mockObjectUrl);
  });
});
