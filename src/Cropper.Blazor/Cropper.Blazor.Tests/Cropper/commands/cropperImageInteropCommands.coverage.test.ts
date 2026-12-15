import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { CropperImageInteropCommands } from "../../../Cropper.Blazor/Cropper/commands/cropperImageInteropCommands";
import { stubObjectUrls, type ObjectUrlStubHandle } from "../../test-utils/mockBrowserApis";

describe("CropperImageInteropCommands coverage", () => {
  let objectUrls: ObjectUrlStubHandle;

  beforeEach(() => {
    vi.useFakeTimers();
    objectUrls = stubObjectUrls();
  });

  afterEach(() => {
    vi.useRealTimers();
    objectUrls.restore();
    vi.restoreAllMocks();
  });

  it("preserves previous blob URL by default and revokes it only when revokePreviousBlobUrl is true", async () => {
    const imageWithAttr: Record<string, unknown> = {
      src: "blob:http://localhost/old-1",
      getAttribute: () => "blob:http://localhost/old-1",
    };
    const imageWithoutAttr: Record<string, unknown> = {
      src: "BLOB:http://localhost/old-2",
    };

    let currentImage = imageWithAttr;
    const commands = new CropperImageInteropCommands(
      () => ({ image: currentImage }) as any,
      () => undefined,
      vi.fn(),
      () => 1,
      (_id, ratio) => ratio,
      vi.fn(),
      () => new Event("change"),
    );

    // Default revokePreviousBlobUrl = false preserves previous blob URL
    commands.replace("id", "blob:http://localhost/new-1");
    await vi.runAllTimersAsync();
    expect(objectUrls.revokeObjectURL).not.toHaveBeenCalled();

    // Explicit revokePreviousBlobUrl = true with different blob URL revokes old URL
    commands.replace("id", "blob:http://localhost/new-2", true);
    await vi.runAllTimersAsync();
    expect(objectUrls.revokeObjectURL).toHaveBeenCalledWith("blob:http://localhost/old-1");

    // Explicit revokePreviousBlobUrl = true with fallback image.src (no getAttribute)
    currentImage = imageWithoutAttr;
    commands.replace("id", "https://example.com/static.jpg", true);
    await vi.runAllTimersAsync();
    expect(objectUrls.revokeObjectURL).toHaveBeenCalledWith("BLOB:http://localhost/old-2");
  });

  it("forwards optional pivot coordinates on rotate and zoom", () => {
    const rotateSpy = vi.fn();
    const zoomSpy = vi.fn();
    const dispatchEvent = vi.fn();
    const dispatchZoomEvent = vi.fn();
    const commands = new CropperImageInteropCommands(
      () =>
        ({
          canvas: {},
          image: { $rotate: rotateSpy, $zoom: zoomSpy },
          selection: { dispatchEvent },
        }) as any,
      () => undefined,
      vi.fn(),
      () => 1,
      (_id, ratio) => ratio,
      dispatchZoomEvent,
      () => new Event("change"),
    );

    commands.rotate("id", 45);
    expect(rotateSpy).toHaveBeenLastCalledWith("45deg");

    commands.rotate("id", 45, 100, 200);
    expect(rotateSpy).toHaveBeenLastCalledWith("45deg", 100, 200);

    commands.rotate("id", 30, 100, null);
    expect(rotateSpy).toHaveBeenLastCalledWith("30deg", 100, undefined);

    commands.rotate("id", 15, null, 200);
    expect(rotateSpy).toHaveBeenLastCalledWith("15deg", undefined, 200);

    commands.zoom("id", 0.25);
    expect(zoomSpy).toHaveBeenLastCalledWith(0.25);

    commands.zoom("id", 0.25, 80, 90);
    expect(zoomSpy).toHaveBeenLastCalledWith(0.25, 80, 90);

    commands.zoom("id", 0.25, 80, null);
    expect(zoomSpy).toHaveBeenLastCalledWith(0.25, 80, undefined);

    commands.zoom("id", 0.25, null, 90);
    expect(zoomSpy).toHaveBeenLastCalledWith(0.25, undefined, 90);

    expect(dispatchEvent).toHaveBeenCalledTimes(4);
    expect(dispatchZoomEvent).toHaveBeenCalledTimes(4);
  });
});
