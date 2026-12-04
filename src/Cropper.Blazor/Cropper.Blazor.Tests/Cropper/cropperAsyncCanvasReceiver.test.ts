import { describe, expect, it, vi } from "vitest";
import { CropperDataInteropCommands } from "../../Cropper.Blazor/Cropper/commands/cropperDataInteropCommands";
import { CropperSelectionInteropCommands } from "../../Cropper.Blazor/Cropper/commands/cropperSelectionInteropCommands";
import { createMockCanvas } from "../../Cropper.Blazor/test-utils/mockBrowserApis";
import { createMockCropperSelection } from "../../Cropper.Blazor/test-utils/mockCropperJs";

describe("async CroppedCanvasReceiver interop commands", () => {
  it("generates selection canvas without calling synchronous toDataURL", async () => {
    const mockCanvas = createMockCanvas();
    const toDataUrlSpy = vi.spyOn(mockCanvas, "toDataURL");
    const selection = createMockCropperSelection({
      x: 10,
      y: 20,
      width: 120,
      height: 80,
      hidden: false,
      $toCanvas: vi.fn(async () => mockCanvas),
    });

    const commands = new CropperSelectionInteropCommands(
      () => ({ selection }) as any,
      () => [selection as any],
      (_id, next) => ({
        x: next.x ?? 0,
        y: next.y ?? 0,
        width: next.width ?? 0,
        height: next.height ?? 0,
      }),
      () => undefined,
      () => ({ beforeDraw: () => undefined }),
    );

    const canvas = await commands.selectionToCanvas("id", { maxWidth: 640, maxHeight: 360 });

    expect(canvas).toBe(mockCanvas);
    expect(selection.$toCanvas).toHaveBeenCalledOnce();
    expect(toDataUrlSpy).not.toHaveBeenCalled();
  });

  it("generates cropped canvas asynchronously without synchronous toDataURL", async () => {
    const mockCanvas = createMockCanvas();
    const toDataUrlSpy = vi.spyOn(mockCanvas, "toDataURL");
    const selection = createMockCropperSelection({
      x: 0,
      y: 0,
      width: 200,
      height: 100,
      hidden: false,
      $toCanvas: vi.fn(async () => mockCanvas),
    });

    const commands = new CropperDataInteropCommands(
      () => ({ selection }) as any,
      (_id, next) => ({
        x: next.x ?? 0,
        y: next.y ?? 0,
        width: next.width ?? 0,
        height: next.height ?? 0,
      }),
      () => undefined,
      (data) => data,
      () => 0,
      () => ({ beforeDraw: () => undefined }),
    );

    const canvas = await commands.getCroppedCanvas("id", { maxWidth: 4096, maxHeight: 4096 });

    expect(canvas).toBe(mockCanvas);
    expect(selection.$toCanvas).toHaveBeenCalledOnce();
    expect(toDataUrlSpy).not.toHaveBeenCalled();
  });
});
