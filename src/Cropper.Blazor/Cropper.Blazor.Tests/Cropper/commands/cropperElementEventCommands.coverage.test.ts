import { describe, expect, it, vi } from "vitest";
import { CropperElementEventCommands, requireElement } from "../../../Cropper.Blazor/Cropper/commands/cropperElementEventCommands";
import { INTEROP_ERROR_MESSAGES } from "../../../Cropper.Blazor/Cropper/constants/cropperInteropConstants";

describe("CropperElementEventCommands coverage", () => {
  it("throws when target element is null", async () => {
    const commands = new CropperElementEventCommands();

    expect(() => requireElement(null)).toThrow(INTEROP_ERROR_MESSAGES.ELEMENT_NOT_FOUND);
    expect(() => commands.addStyles(null, "a{}")).toThrow(INTEROP_ERROR_MESSAGES.ELEMENT_NOT_FOUND);
    await expect(commands.nextTick(null)).rejects.toThrow(INTEROP_ERROR_MESSAGES.ELEMENT_NOT_FOUND);
    expect(() =>
      commands.subscribeEvent(null, "action", { invokeMethodAsync: vi.fn() }, "Handle"),
    ).toThrow(INTEROP_ERROR_MESSAGES.ELEMENT_NOT_FOUND);
  });

  it("supports addStyles, nextTick, and WeakMap event subscribe/unsubscribe lifecycle", async () => {
    const commands = new CropperElementEventCommands();

    const element = document.createElement("div") as any;
    element.$addStyles = vi.fn();
    element.$nextTick = vi.fn().mockResolvedValue(undefined);

    commands.addStyles(element, ":host { display: block; }");
    expect(element.$addStyles).toHaveBeenCalledWith(":host { display: block; }");

    await commands.nextTick(element);
    expect(element.$nextTick).toHaveBeenCalledTimes(1);

    // Unsubscribe on null or untracked element is a safe no-op
    commands.unsubscribeEvent(null);
    commands.unsubscribeEvent(element);

    const receiver = {
      invokeMethodAsync: vi.fn().mockResolvedValue(undefined),
    };

    // Subscribe action, transform, and change events
    commands.subscribeEvent(element, "action", receiver, "HandleActionAsync");
    // Re-subscribing replaces existing listener cleanly
    commands.subscribeEvent(element, "action", receiver, "HandleActionAsync");
    commands.subscribeEvent(element, "transform", receiver, "HandleTransformAsync");
    commands.subscribeEvent(element, "change", receiver, "HandleChangeAsync");

    element.dispatchEvent(
      new CustomEvent("action", {
        detail: {
          action: "move",
          scale: 0.1,
          rotate: 5,
          startX: 1,
          startY: 2,
          endX: 3,
          endY: 4,
          centerX: 2,
          centerY: 3,
          relatedEvent: new MouseEvent("pointermove", { clientX: 10, clientY: 20 }),
        },
      }),
    );
    element.dispatchEvent(new CustomEvent("action"));

    element.dispatchEvent(
      new CustomEvent("transform", {
        detail: { matrix: [1, 0, 0, 1, 10, 20], oldMatrix: [1, 0, 0, 1, 0, 0] },
      }),
    );
    element.dispatchEvent(new CustomEvent("transform"));

    element.dispatchEvent(
      new CustomEvent("change", {
        detail: { x: 1, y: 2, width: 30, height: 40 },
      }),
    );
    element.dispatchEvent(new CustomEvent("change"));

    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleActionAsync",
      expect.objectContaining({
        type: "action",
        detail: expect.objectContaining({
          action: "move",
          scale: 0.1,
          rotate: 5,
          centerX: 2,
          centerY: 3,
        }),
      }),
    );
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleTransformAsync",
      expect.objectContaining({
        type: "transform",
        detail: { matrix: [1, 0, 0, 1, 10, 20], oldMatrix: [1, 0, 0, 1, 0, 0] },
      }),
    );
    expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
      "HandleChangeAsync",
      expect.objectContaining({
        type: "change",
        detail: { x: 1, y: 2, width: 30, height: 40 },
      }),
    );

    // Rejected invokeMethodAsync is swallowed safely without unhandled rejection
    const failingReceiver = {
      invokeMethodAsync: vi.fn().mockRejectedValue(new Error("circuit disconnected")),
    };
    commands.subscribeEvent(element, "actionend", failingReceiver, "HandleActionEndAsync");
    element.dispatchEvent(
      new CustomEvent("actionend", { detail: { originalEvent: new Event("up") } }),
    );
    await Promise.resolve();

    // Unsubscribe non-existent event name leaves others intact
    commands.unsubscribeEvent(element, "nonexistent");
    // Unsubscribe single event
    commands.unsubscribeEvent(element, "action");
    receiver.invokeMethodAsync.mockClear();
    element.dispatchEvent(new CustomEvent("action"));
    expect(receiver.invokeMethodAsync).not.toHaveBeenCalled();

    // Unsubscribe all remaining events
    commands.unsubscribeEvent(element);
    element.dispatchEvent(new CustomEvent("transform"));
    expect(receiver.invokeMethodAsync).not.toHaveBeenCalled();

    // Unsubscribe last single event deletes WeakMap entry
    commands.subscribeEvent(element, "change", receiver, "HandleChangeAsync");
    commands.unsubscribeEvent(element, "change");
    commands.unsubscribeEvent(element, "change");
  });
});
