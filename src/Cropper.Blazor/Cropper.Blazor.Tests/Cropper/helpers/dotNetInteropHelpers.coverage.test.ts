import { describe, expect, it, vi } from "vitest";
import { getErrorMessage, safeInvokeDotNetAsync, safeInvokeError } from "../../../Cropper.Blazor/Cropper/helpers/dotNetInteropHelpers";
import { createMockImageReceiver } from "../../test-utils/mockDotNet";

describe("dotNetInteropHelpers coverage", () => {
  it("extracts messages from Error instances and arbitrary values", () => {
    expect(getErrorMessage(new Error("boom"))).toBe("boom");
    expect(getErrorMessage("raw-error")).toBe("raw-error");
    expect(getErrorMessage(404)).toBe("404");
  });

  it("invokes error callbacks safely and swallows disconnected receiver errors", async () => {
    const okReceiver = createMockImageReceiver();
    await safeInvokeError(okReceiver, "HandleImageProcessingError", new Error("failed"));
    expect(okReceiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleImageProcessingError",
      "failed",
    );

    const brokenReceiver = createMockImageReceiver(async () => {
      throw new Error("circuit disconnected");
    });
    await expect(
      safeInvokeError(brokenReceiver, "HandleImageProcessingError", "raw"),
    ).resolves.toBeUndefined();
  });

  it("invokes dotNet methods asynchronously without leaking unhandled rejections", async () => {
    const okReceiver = {
      invokeMethodAsync: vi.fn().mockResolvedValue("ok"),
    };
    safeInvokeDotNetAsync(okReceiver, "OnEvent", { id: 1 });
    expect(okReceiver.invokeMethodAsync).toHaveBeenCalledWith("OnEvent", { id: 1 });

    const brokenReceiver = {
      invokeMethodAsync: vi.fn().mockRejectedValue(new Error("disposed")),
    };
    safeInvokeDotNetAsync(brokenReceiver, "OnEvent", { id: 2 });
    await Promise.resolve();
    expect(brokenReceiver.invokeMethodAsync).toHaveBeenCalledWith("OnEvent", { id: 2 });
  });
});
