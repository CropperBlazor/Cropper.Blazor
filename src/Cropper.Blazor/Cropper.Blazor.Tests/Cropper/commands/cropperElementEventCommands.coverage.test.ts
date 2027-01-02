import { afterEach, describe, expect, it, vi } from "vitest";
import {
  CropperElementEventCommands,
  requireElement,
} from "../../../Cropper.Blazor/Cropper/commands/cropperElementEventCommands";
import { INTEROP_ERROR_MESSAGES } from "../../../Cropper.Blazor/Cropper/constants/cropperProtocolConstants";
import { stubAnimationFrame } from "../../test-utils/mockBrowserApis";

describe("CropperElementEventCommands coverage", () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });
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
    const raf = stubAnimationFrame();
    try {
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
      raf.flushAll();
      element.dispatchEvent(new CustomEvent("action"));
      raf.flushAll();

      element.dispatchEvent(
        new CustomEvent("transform", {
          detail: { matrix: [1, 0, 0, 1, 10, 20], oldMatrix: [1, 0, 0, 1, 0, 0] },
        }),
      );
      raf.flushAll();
      element.dispatchEvent(new CustomEvent("transform"));
      raf.flushAll();

      element.dispatchEvent(
        new CustomEvent("change", {
          detail: { x: 1, y: 2, width: 30, height: 40 },
        }),
      );
      raf.flushAll();
      element.dispatchEvent(new CustomEvent("change"));
      raf.flushAll();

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
      raf.flushAll();
      expect(receiver.invokeMethodAsync).not.toHaveBeenCalled();

      // Unsubscribe all remaining events
      commands.unsubscribeEvent(element);
      element.dispatchEvent(new CustomEvent("transform"));
      raf.flushAll();
      expect(receiver.invokeMethodAsync).not.toHaveBeenCalled();

      // Unsubscribe last single event deletes WeakMap entry
      commands.subscribeEvent(element, "change", receiver, "HandleChangeAsync");
      commands.unsubscribeEvent(element, "change");
      commands.unsubscribeEvent(element, "change");
    } finally {
      raf.restore();
    }
  });

  it("coalesces rapid continuous events per frame, keeps actionstart/actionend immediate, and cancels pending rAF on unsubscribe", () => {
    const raf = stubAnimationFrame();
    try {
      const commands = new CropperElementEventCommands();
      const element = document.createElement("div");
      const receiver = {
        invokeMethodAsync: vi.fn().mockResolvedValue(undefined),
      };

      commands.subscribeEvent(element, "actionstart", receiver, "HandleStart");
      commands.subscribeEvent(element, "actionend", receiver, "HandleEnd");
      commands.subscribeEvent(element, "actionmove", receiver, "HandleMove");
      commands.subscribeEvent(element, "transform", receiver, "HandleTransform");
      commands.subscribeEvent(element, "change", receiver, "HandleChange");

      // Discrete lifecycle events invoke immediately without waiting for rAF
      element.dispatchEvent(new CustomEvent("actionstart", { detail: { action: "move" } }));
      element.dispatchEvent(new CustomEvent("actionend", { detail: { action: "move" } }));
      expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(2);
      expect(receiver.invokeMethodAsync).toHaveBeenNthCalledWith(
        1,
        "HandleStart",
        expect.objectContaining({ type: "actionstart" }),
      );
      expect(receiver.invokeMethodAsync).toHaveBeenNthCalledWith(
        2,
        "HandleEnd",
        expect.objectContaining({ type: "actionend" }),
      );
      receiver.invokeMethodAsync.mockClear();

      // Multiple rapid continuous events in one frame coalesce to a single latest invokeMethodAsync
      element.dispatchEvent(new CustomEvent("actionmove", { detail: { endX: 10 } }));
      element.dispatchEvent(new CustomEvent("actionmove", { detail: { endX: 50 } }));
      element.dispatchEvent(
        new CustomEvent("transform", { detail: { matrix: [1, 0, 0, 1, 1, 1] } }),
      );
      element.dispatchEvent(
        new CustomEvent("transform", { detail: { matrix: [1, 0, 0, 1, 9, 9] } }),
      );
      element.dispatchEvent(new CustomEvent("change", { detail: { x: 1, y: 2, width: 3, height: 4 } }));
      element.dispatchEvent(new CustomEvent("change", { detail: { x: 10, y: 20, width: 30, height: 40 } }));

      expect(receiver.invokeMethodAsync).not.toHaveBeenCalled();
      expect(raf.pendingCount()).toBe(3);

      raf.flushAll();

      expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(3);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleMove",
        expect.objectContaining({ detail: expect.objectContaining({ endX: 50 }) }),
      );
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleTransform",
        expect.objectContaining({ detail: expect.objectContaining({ matrix: [1, 0, 0, 1, 9, 9] }) }),
      );
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleChange",
        expect.objectContaining({ detail: { x: 10, y: 20, width: 30, height: 40 } }),
      );
      receiver.invokeMethodAsync.mockClear();

      // Re-subscribing cancels pending rAF for the previous subscription
      element.dispatchEvent(new CustomEvent("change", { detail: { x: 99 } }));
      expect(raf.pendingCount()).toBe(1);
      commands.subscribeEvent(element, "change", receiver, "HandleChangeReplaced");
      expect(raf.cancelAnimationFrame).toHaveBeenCalled();
      raf.flushAll();
      expect(receiver.invokeMethodAsync).not.toHaveBeenCalled();

      // Single-event unsubscribe cancels pending rAF
      element.dispatchEvent(new CustomEvent("change", { detail: { x: 77 } }));
      expect(raf.pendingCount()).toBe(1);
      commands.unsubscribeEvent(element, "change");
      raf.flushAll();
      expect(receiver.invokeMethodAsync).not.toHaveBeenCalled();

      // All-events unsubscribe cancels pending rAF
      element.dispatchEvent(new CustomEvent("transform", { detail: { matrix: [1, 0, 0, 1, 5, 5] } }));
      expect(raf.pendingCount()).toBe(1);
      commands.unsubscribeEvent(element);
      raf.flushAll();
      expect(receiver.invokeMethodAsync).not.toHaveBeenCalled();
    } finally {
      raf.restore();
    }
  });

  it("dispatches continuous events immediately when requestAnimationFrame is unavailable", () => {
    const previousRaf = globalThis.requestAnimationFrame;
    (globalThis as { requestAnimationFrame?: typeof requestAnimationFrame }).requestAnimationFrame =
      undefined;

    try {
      const commands = new CropperElementEventCommands();
      const element = document.createElement("div");
      const receiver = {
        invokeMethodAsync: vi.fn().mockResolvedValue(undefined),
      };

      commands.subscribeEvent(element, "change", receiver, "HandleChange");
      element.dispatchEvent(new CustomEvent("change", { detail: { x: 5, y: 6, width: 7, height: 8 } }));

      expect(receiver.invokeMethodAsync).toHaveBeenCalledTimes(1);
      expect(receiver.invokeMethodAsync).toHaveBeenCalledWith(
        "HandleChange",
        expect.objectContaining({ detail: { x: 5, y: 6, width: 7, height: 8 } }),
      );
    } finally {
      globalThis.requestAnimationFrame = previousRaf;
    }
  });
});
