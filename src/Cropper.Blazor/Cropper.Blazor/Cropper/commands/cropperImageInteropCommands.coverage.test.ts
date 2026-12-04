import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { CropperImageInteropCommands } from "./cropperImageInteropCommands";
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
});
