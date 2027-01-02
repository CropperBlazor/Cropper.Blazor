import { describe, expect, it, vi } from "vitest";
import { CropperViewerInteropCommands } from "../../Cropper.Blazor/Cropper/commands/cropperViewerInteropCommands";
import type { CropperInstanceParts } from "../../Cropper.Blazor/Cropper/cropperJsInterop.types";
import { stubAnimationFrame, stubResizeObserver } from "../test-utils/mockBrowserApis";
import {
  createMockCropperSelection,
  type MockCropperViewer,
} from "../test-utils/mockCropperJs";

describe("cropper viewer interop behavior", () => {
  function createSelection(id = "selection-1") {
    const selection = createMockCropperSelection({
      x: 0,
      y: 0,
      width: 100,
      height: 100,
    });
    selection.id = id;
    return selection;
  }

  function createSelectionWithoutId() {
    return createSelection("");
  }

  it("reuses existing viewer instead of replacing it", () => {
    const host = document.createElement("div");
    const selection = createSelection();
    const commands = new CropperViewerInteropCommands(
      () => ({ selection }) as any,
      new WeakMap(),
    );

    commands.initializeViewer("cropper-id", host);
    const firstViewer = host.querySelector("cropper-viewer") as MockCropperViewer;
    firstViewer.$selection = selection;

    commands.initializeViewer("cropper-id", host);
    const secondViewer = host.querySelector("cropper-viewer");

    expect(firstViewer).toBeTruthy();
    expect(secondViewer).toBe(firstViewer);
    expect(host.querySelectorAll("cropper-viewer")).toHaveLength(1);
    expect(secondViewer?.getAttribute("selection")).toBe("#selection-1");
  });

  it("remounts viewer when cropper-selection node is replaced with a new node sharing the same id", () => {
    const host = document.createElement("div");
    let selection = createSelection("selection-1");
    const commands = new CropperViewerInteropCommands(
      () => ({ selection }) as unknown as CropperInstanceParts,
      new WeakMap(),
    );

    commands.initializeViewer("cropper-id", host);
    const firstViewer = host.querySelector("cropper-viewer") as MockCropperViewer;
    firstViewer.$selection = selection;

    selection = createSelection("selection-1");
    commands.initializeViewer("cropper-id", host);
    const secondViewer = host.querySelector("cropper-viewer");

    expect(secondViewer).toBeTruthy();
    expect(secondViewer).not.toBe(firstViewer);
    expect(host.querySelectorAll("cropper-viewer")).toHaveLength(1);
    expect(secondViewer?.getAttribute("selection")).toBe("#selection-1");
  });

  it("keeps existing viewer when cropper parts are temporarily unavailable", () => {
    const host = document.createElement("div");
    const selection = createSelection();
    let hasParts = true;
    const commands = new CropperViewerInteropCommands(
      () => (hasParts ? ({ selection } as any) : undefined),
      new WeakMap(),
    );

    commands.initializeViewer("cropper-id", host);
    const viewer = host.querySelector("cropper-viewer");

    hasParts = false;
    commands.initializeViewer("cropper-id", host);

    expect(host.querySelector("cropper-viewer")).toBe(viewer);
  });

  it("replaces viewer when the active selection changes", () => {
    const host = document.createElement("div");
    let selection = createSelection("selection-1");
    const commands = new CropperViewerInteropCommands(
      () => ({ selection }) as any,
      new WeakMap(),
    );

    commands.initializeViewer("cropper-id", host);
    const firstViewer = host.querySelector("cropper-viewer");

    selection = createSelection("selection-2");
    commands.initializeViewer("cropper-id", host);
    const secondViewer = host.querySelector("cropper-viewer");

    expect(secondViewer).toBeTruthy();
    expect(secondViewer).not.toBe(firstViewer);
    expect(host.querySelectorAll("cropper-viewer")).toHaveLength(1);
    expect(secondViewer?.getAttribute("selection")).toBe("#selection-2");
  });

  it("binds viewer to selection index", () => {
    const host = document.createElement("div");
    const selections = [createSelection("selection-1"), createSelection("selection-2")];
    const commands = new CropperViewerInteropCommands(
      () =>
        ({
          instance: {
            getCropperSelections: () => selections,
          },
          selection: selections[0],
        }) as any,
      new WeakMap(),
    );

    commands.initializeViewer("cropper-id", host, 1);

    expect(host.querySelector("cropper-viewer")?.getAttribute("selection")).toBe(
      "#cropper-selection-cropper-id-1",
    );
    expect(selections[1].id).toBe("cropper-selection-cropper-id-1");
  });

  it("rebases inactive indexed selections away from the active fallback id", () => {
    const activeHost = document.createElement("div");
    const secondHost = document.createElement("div");
    const selections = [
      createSelection("cropper-selection-cropper-id"),
      createSelection("cropper-selection-cropper-id"),
    ];
    selections[0].active = true;
    selections[1].active = false;
    const commands = new CropperViewerInteropCommands(
      () =>
        ({
          instance: {
            getCropperSelections: () => selections,
          },
          selection: selections[0],
        }) as any,
      new WeakMap(),
    );

    commands.initializeViewer("cropper-id", activeHost);
    commands.initializeViewer("cropper-id", secondHost, 1);

    expect(activeHost.querySelector("cropper-viewer")?.getAttribute("selection")).toBe(
      "#cropper-selection-cropper-id",
    );
    expect(secondHost.querySelector("cropper-viewer")?.getAttribute("selection")).toBe(
      "#cropper-selection-cropper-id-1",
    );
    expect(selections[0].id).toBe("cropper-selection-cropper-id");
    expect(selections[1].id).toBe("cropper-selection-cropper-id-1");
  });

  it("assigns unique fallback selection ids for indexed viewers", () => {
    const firstHost = document.createElement("div");
    const secondHost = document.createElement("div");
    const selections = [createSelectionWithoutId(), createSelectionWithoutId()];
    const commands = new CropperViewerInteropCommands(
      () =>
        ({
          instance: {
            getCropperSelections: () => selections,
          },
          selection: selections[0],
        }) as any,
      new WeakMap(),
    );

    commands.initializeViewer("cropper-id", firstHost, 0);
    commands.initializeViewer("cropper-id", secondHost, 1);

    expect(firstHost.querySelector("cropper-viewer")?.getAttribute("selection")).toBe(
      "#cropper-selection-cropper-id-0",
    );
    expect(secondHost.querySelector("cropper-viewer")?.getAttribute("selection")).toBe(
      "#cropper-selection-cropper-id-1",
    );
    expect(selections[0].id).toBe("cropper-selection-cropper-id-0");
    expect(selections[1].id).toBe("cropper-selection-cropper-id-1");
  });

  it("uses active fallback id for first indexed viewer when only one selection exists", () => {
    const liveHost = document.createElement("div");
    const firstCardHost = document.createElement("div");
    const selections = [createSelectionWithoutId()];
    selections[0].active = true;
    const commands = new CropperViewerInteropCommands(
      () =>
        ({
          instance: {
            getCropperSelections: () => selections,
          },
          selection: selections[0],
        }) as any,
      new WeakMap(),
    );

    commands.initializeViewer("cropper-id", liveHost);
    commands.initializeViewer("cropper-id", firstCardHost, 0);

    expect(liveHost.querySelector("cropper-viewer")?.getAttribute("selection")).toBe(
      "#cropper-selection-cropper-id",
    );
    expect(firstCardHost.querySelector("cropper-viewer")?.getAttribute("selection")).toBe(
      "#cropper-selection-cropper-id",
    );
    expect(selections[0].id).toBe("cropper-selection-cropper-id");
  });

  it("re-renders reused viewer with current selection data", () => {
    const host = document.createElement("div");
    const selection = createSelection();
    const commands = new CropperViewerInteropCommands(
      () => ({ selection }) as any,
      new WeakMap(),
    );

    commands.initializeViewer("cropper-id", host);
    const viewer = host.querySelector("cropper-viewer") as MockCropperViewer;
    viewer.$selection = selection;
    viewer.$render = vi.fn((renderedSelection) => {
      viewer.renderedSelection = renderedSelection;
    });
    selection.x = 24;
    selection.y = 32;
    selection.width = 160;
    selection.height = 90;

    commands.initializeViewer("cropper-id", host);

    expect(host.querySelector("cropper-viewer")).toBe(viewer);
    expect(viewer.renderedSelection).toBe(selection);
  });

  it("clears stale inline resize styles when bound viewer resize option changes", () => {
    const host = document.createElement("div");
    const selection = createSelection();
    const commands = new CropperViewerInteropCommands(
      () => ({ selection }) as any,
      new WeakMap(),
    );

    commands.initializeViewer("cropper-id", host, null, { resize: "both" });
    const viewer = host.querySelector("cropper-viewer") as MockCropperViewer;
    const renderSpy = vi.fn();
    viewer.$selection = selection;
    viewer.$render = renderSpy;
    viewer.style.width = "168px";
    viewer.style.height = "168px";

    commands.initializeViewer("cropper-id", host, null, { resize: "vertical" });

    expect(viewer.getAttribute("resize")).toBe("vertical");
    expect(viewer.style.width).toBe("");
    expect(viewer.style.height).toBe("168px");
    expect(renderSpy).toHaveBeenCalledWith(selection);
  });

  it("removes previously set viewer attributes when options properties are undefined and leaves them untouched when options is null", () => {
    const host = document.createElement("div");
    const selection = createSelection();
    const commands = new CropperViewerInteropCommands(
      () => ({ selection }) as any,
      new WeakMap(),
    );

    commands.initializeViewer("cropper-id", host, null, {
      resize: "both",
      slottable: true,
      themeColor: "#39f",
      hidden: true,
    });
    const viewer = host.querySelector("cropper-viewer") as MockCropperViewer;
    viewer.$selection = selection;

    expect(viewer.getAttribute("resize")).toBe("both");
    expect(viewer.getAttribute("slottable")).toBe("true");
    expect(viewer.getAttribute("theme-color")).toBe("#39f");
    expect(viewer.hasAttribute("hidden")).toBe(true);

    // Passing null options object leaves existing attributes untouched
    commands.initializeViewer("cropper-id", host, null, null);
    expect(viewer.getAttribute("resize")).toBe("both");
    expect(viewer.getAttribute("slottable")).toBe("true");
    expect(viewer.getAttribute("theme-color")).toBe("#39f");
    expect(viewer.hasAttribute("hidden")).toBe(true);

    // Passing empty options object (undefined properties from C# WhenWritingNull) clears attributes
    commands.initializeViewer("cropper-id", host, null, {});
    expect(viewer.getAttribute("resize")).toBe("vertical");
    expect(viewer.hasAttribute("slottable")).toBe(false);
    expect(viewer.hasAttribute("theme-color")).toBe(false);
    expect(viewer.hasAttribute("hidden")).toBe(false);
  });

  it("syncs standalone cropper-viewer by reconnecting when unbound and re-rendering when bound", () => {
    const commands = new CropperViewerInteropCommands(() => undefined, new WeakMap());

    // Guard branches: null element, missing selection attribute, invalid CSS selector, missing target
    expect(commands.syncStandaloneViewer(null)).toBe(false);

    const viewerWithoutSelection = document.createElement("cropper-viewer");
    expect(commands.syncStandaloneViewer(viewerWithoutSelection)).toBe(false);

    const viewerWithInvalidSelector = document.createElement("cropper-viewer");
    viewerWithInvalidSelector.setAttribute("selection", "###invalid");
    expect(commands.syncStandaloneViewer(viewerWithInvalidSelector)).toBe(false);

    const viewerWithMissingTarget = document.createElement("cropper-viewer");
    viewerWithMissingTarget.setAttribute("selection", "#does-not-exist");
    viewerWithMissingTarget.appendChild(document.createElement("span"));
    const viewersMap = new WeakMap();
    viewersMap.set(viewerWithMissingTarget, viewerWithMissingTarget as any);
    const commandsWithMap = new CropperViewerInteropCommands(() => undefined, viewersMap);
    expect(commandsWithMap.syncStandaloneViewer(viewerWithMissingTarget)).toBe(false);
    expect(viewerWithMissingTarget.childNodes.length).toBe(0);
    expect(viewersMap.has(viewerWithMissingTarget)).toBe(false);

    // Target selection in DOM
    const targetSelection = createSelection("standalone-sync-selection");
    document.body.appendChild(targetSelection);

    // Detached viewer (no parentNode) when unbound
    const detachedViewer = document.createElement("cropper-viewer") as MockCropperViewer;
    detachedViewer.setAttribute("selection", "#standalone-sync-selection");
    expect(commands.syncStandaloneViewer(detachedViewer)).toBe(false);

    // Attached unbound viewer -> removed and reinserted before nextSibling
    const container = document.createElement("div");
    const viewer = document.createElement("cropper-viewer") as MockCropperViewer;
    const sibling = document.createElement("span");
    viewer.setAttribute("selection", "#standalone-sync-selection");
    container.appendChild(viewer);
    container.appendChild(sibling);
    const removeSpy = vi.spyOn(container, "removeChild");
    const insertSpy = vi.spyOn(container, "insertBefore");

    expect(commands.syncStandaloneViewer(viewer)).toBe(true);

    expect(removeSpy).toHaveBeenCalledWith(viewer);
    expect(insertSpy).toHaveBeenCalledWith(viewer, sibling);
    expect(container.firstChild).toBe(viewer);
    expect(viewer.nextSibling).toBe(sibling);

    // Already bound viewer -> clears stale resize inline styles and calls $render(targetSelection)
    removeSpy.mockClear();
    insertSpy.mockClear();
    const renderSpy = vi.fn();
    (
      viewer as unknown as {
        $selection: unknown;
        $sourceImage: unknown;
        $render: typeof renderSpy;
      }
    ).$selection = targetSelection;
    (viewer as unknown as { $sourceImage: unknown }).$sourceImage =
      document.createElement("cropper-image");
    (viewer as unknown as { $render: typeof renderSpy }).$render = renderSpy;

    // No resize attribute -> defaults to "vertical" (clears stale inline width, keeps height)
    viewer.style.width = "168px";
    viewer.style.height = "168px";
    expect(commands.syncStandaloneViewer(viewer)).toBe(true);
    expect(viewer.style.width).toBe("");
    expect(viewer.style.height).toBe("168px");

    // resize="both" -> preserves both inline dimensions
    viewer.setAttribute("resize", "both");
    viewer.style.width = "168px";
    viewer.style.height = "168px";
    expect(commands.syncStandaloneViewer(viewer)).toBe(true);
    expect(viewer.style.width).toBe("168px");
    expect(viewer.style.height).toBe("168px");

    // resize="vertical" -> clears stale inline width
    viewer.setAttribute("resize", "vertical");
    viewer.style.width = "168px";
    viewer.style.height = "168px";
    expect(commands.syncStandaloneViewer(viewer)).toBe(true);
    expect(viewer.style.width).toBe("");
    expect(viewer.style.height).toBe("168px");

    // resize="horizontal" without CSS height (clientHeight === 0) -> restores previous inline height to avoid 0x0 collapse
    viewer.setAttribute("resize", "horizontal");
    viewer.style.width = "168px";
    viewer.style.height = "168px";
    expect(commands.syncStandaloneViewer(viewer)).toBe(true);
    expect(viewer.style.width).toBe("168px");
    expect(viewer.style.height).toBe("168px");

    // resize="horizontal" with CSS height (clientHeight > 0) -> clears stale inline height
    Object.defineProperty(viewer, "clientHeight", { value: 120, configurable: true });
    viewer.style.width = "168px";
    viewer.style.height = "168px";
    expect(commands.syncStandaloneViewer(viewer)).toBe(true);
    expect(viewer.style.width).toBe("168px");
    expect(viewer.style.height).toBe("");

    // resize="none" with CSS height -> clears both stale inline dimensions
    viewer.setAttribute("resize", "none");
    viewer.style.width = "168px";
    viewer.style.height = "168px";
    expect(commands.syncStandaloneViewer(viewer)).toBe(true);
    expect(viewer.style.width).toBe("");
    expect(viewer.style.height).toBe("");

    expect(removeSpy).not.toHaveBeenCalled();
    expect(insertSpy).not.toHaveBeenCalled();
    expect(renderSpy).toHaveBeenCalledTimes(6);
    expect(renderSpy).toHaveBeenLastCalledWith(targetSelection);

    // Nested <cropper-viewer> without selection attribute (or whitespace) resolves ancestor <cropper-selection>
    const nestedViewer = document.createElement("cropper-viewer") as MockCropperViewer;
    const nestedRenderSpy = vi.fn();
    targetSelection.appendChild(nestedViewer);
    (nestedViewer as unknown as { $selection: unknown; $sourceImage: unknown; $render: typeof nestedRenderSpy }).$selection =
      targetSelection;
    (nestedViewer as unknown as { $sourceImage: unknown }).$sourceImage =
      document.createElement("cropper-image");
    (nestedViewer as unknown as { $render: typeof nestedRenderSpy }).$render = nestedRenderSpy;

    expect(commands.syncStandaloneViewer(nestedViewer)).toBe(true);
    expect(nestedRenderSpy).toHaveBeenCalledWith(targetSelection);

    nestedViewer.setAttribute("selection", "   ");
    expect(commands.syncStandaloneViewer(nestedViewer)).toBe(true);
    expect(nestedRenderSpy).toHaveBeenCalledTimes(2);

    targetSelection.remove();
  });

  it("re-renders cropper-viewer on ResizeObserver changes via rAF and disconnects when detached or replaced", () => {
    const resizeObserver = stubResizeObserver();
    const raf = stubAnimationFrame();

    try {
      const targetSelection = createSelection("viewer-resize-sel");
      document.body.appendChild(targetSelection);

      const viewer = document.createElement("cropper-viewer") as MockCropperViewer;
      viewer.setAttribute("selection", "#viewer-resize-sel");
      document.body.appendChild(viewer);

      const renderSpy = vi.fn();
      (viewer as unknown as { $selection: unknown; $sourceImage: unknown; $render: typeof renderSpy }).$selection =
        targetSelection;
      (viewer as unknown as { $sourceImage: unknown }).$sourceImage =
        document.createElement("cropper-image");
      (viewer as unknown as { $render: typeof renderSpy }).$render = renderSpy;

      let width = 200;
      let height = 100;
      Object.defineProperty(viewer, "clientWidth", { configurable: true, get: () => width });
      Object.defineProperty(viewer, "clientHeight", { configurable: true, get: () => height });

      const commands = new CropperViewerInteropCommands(() => undefined, new WeakMap());
      expect(commands.syncStandaloneViewer(viewer)).toBe(true);
      expect(resizeObserver.observe).toHaveBeenCalledWith(viewer);

      // Re-syncing an already observed viewer does not attach a duplicate observer
      expect(commands.syncStandaloneViewer(viewer)).toBe(true);
      expect(resizeObserver.observe).toHaveBeenCalledTimes(1);

      const triggerResize = resizeObserver.callbacks[0]!;
      renderSpy.mockClear();

      // Default resize="vertical": bursts coalesce to 1 rAF render using contentRect when provided
      triggerResize(
        [{ contentRect: { width: 220, height: 100 } } as ResizeObserverEntry],
        {} as ResizeObserver,
      );
      width = 240;
      triggerResize([], {} as ResizeObserver);
      expect(raf.cancelAnimationFrame).toHaveBeenCalledTimes(1);
      expect(renderSpy).not.toHaveBeenCalled();
      raf.flushAll(0);
      expect(renderSpy).toHaveBeenCalledTimes(1);

      height = 140;
      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(renderSpy).toHaveBeenCalledTimes(1);

      // resize="horizontal": height change triggers render, width-only change does not
      viewer.setAttribute("resize", "horizontal");
      width = 250;
      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(renderSpy).toHaveBeenCalledTimes(1);

      height = 180;
      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(renderSpy).toHaveBeenCalledTimes(2);

      // resize="none": width or height change triggers render, no change skipped
      viewer.setAttribute("resize", "none");
      width = 260;
      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(renderSpy).toHaveBeenCalledTimes(3);

      height = 200;
      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(renderSpy).toHaveBeenCalledTimes(4);

      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(renderSpy).toHaveBeenCalledTimes(4);

      // resize="both": observer skips render to avoid feedback loops
      viewer.setAttribute("resize", "both");
      width = 300;
      height = 220;
      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(renderSpy).toHaveBeenCalledTimes(4);

      // Missing $selection skips render safely
      viewer.setAttribute("resize", "vertical");
      (viewer as unknown as { $selection: unknown }).$selection = undefined;
      width = 320;
      triggerResize([], {} as ResizeObserver);
      raf.flushAll(0);
      expect(renderSpy).toHaveBeenCalledTimes(4);

      // Disconnecting cancels any pending rAF callback
      width = 340;
      triggerResize([], {} as ResizeObserver);
      viewer.remove();
      triggerResize([], {} as ResizeObserver);
      expect(resizeObserver.disconnect).toHaveBeenCalledTimes(1);

      // Removing selection on an observed viewer disconnects its observer immediately
      document.body.appendChild(viewer);
      expect(commands.syncStandaloneViewer(viewer)).toBe(true);
      targetSelection.remove();
      expect(commands.syncStandaloneViewer(viewer)).toBe(false);
      expect(resizeObserver.disconnect).toHaveBeenCalledTimes(2);

      // unobserveViewerResize safely handles null, direct viewer, and host container with mounted viewer
      commands.unobserveViewerResize(null);
      commands.unobserveViewerResize(viewer);
      const host = document.createElement("div");
      const mountedViewer = document.createElement("cropper-viewer") as MockCropperViewer;
      const viewersMap = new WeakMap<HTMLElement, any>();
      viewersMap.set(host, mountedViewer);
      const hostCommands = new CropperViewerInteropCommands(() => undefined, viewersMap);
      hostCommands.unobserveViewerResize(host);
      expect(viewersMap.has(host)).toBe(false);

      viewer.remove();
    } finally {
      raf.restore();
      resizeObserver.restore();
    }
  });
});
