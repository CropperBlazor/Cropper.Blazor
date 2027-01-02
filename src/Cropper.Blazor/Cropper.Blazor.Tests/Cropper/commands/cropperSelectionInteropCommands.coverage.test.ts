import { describe, expect, it, vi } from "vitest";
import type Cropper from "cropperjs";
import type { CropperCanvas, CropperImage, CropperSelection } from "cropperjs";
import type { CropperId, SelectionLimits } from "../../../Cropper.Blazor/Cropper/cropperJsInterop.types";
import { patchCanvas, patchImage, patchSelection } from "../../test-utils/mockCropperJs";

vi.mock("cropperjs", async () => {
  const { createCropperJsMockModule } = await import("../../test-utils/mockCropperJs");
  return createCropperJsMockModule();
});

import { CropperSelectionInteropCommands } from "../../../Cropper.Blazor/Cropper/commands/cropperSelectionInteropCommands";
import { fitSelectionRectToAspectAndBounds } from "../../../Cropper.Blazor/Cropper/services/cropperSelectionLimitsManager";

describe("CropperSelectionInteropCommands coverage", () => {
  function createHarness(useDefaultMaps = false) {
    const canvas = patchCanvas(document.createElement("cropper-canvas"));
    const image = patchImage(document.createElement("cropper-image"));
    const first = patchSelection(document.createElement("cropper-selection"));
    const second = patchSelection(document.createElement("cropper-selection"));
    first.active = true;
    first.x = 10;
    first.y = 10;
    first.width = 120;
    first.height = 80;
    second.active = false;
    second.x = 140;
    second.y = 20;
    second.width = 90;
    second.height = 70;
    canvas.appendChild(image);
    canvas.appendChild(first);
    canvas.appendChild(second);

    const instance = {
      getCropperCanvas: () => canvas,
      getCropperImage: () => image,
      getCropperSelection: () => first,
      getCropperSelections: () =>
        Array.from(
          canvas.querySelectorAll("cropper-selection"),
        ) as unknown as NodeListOf<CropperSelection>,
    } as unknown as Cropper;

    const parts = {
      instance,
      canvas: canvas as unknown as CropperCanvas,
      image: image as unknown as CropperImage,
      selection: first as unknown as CropperSelection,
    };

    const selectionLimits = new Map<CropperId, SelectionLimits>();
    const selectionIndexLimits = new Map<CropperId, Map<number, SelectionLimits>>();

    const commands = useDefaultMaps
      ? new CropperSelectionInteropCommands(
          () => parts,
          () => Array.from(canvas.querySelectorAll("cropper-selection")) as unknown as CropperSelection[],
          (_id, sel) => ({
            x: sel.x ?? sel.left ?? 0,
            y: sel.y ?? sel.top ?? 0,
            width: sel.width ?? 0,
            height: sel.height ?? 0,
          }),
          vi.fn(),
          () => ({ beforeDraw: vi.fn() }),
        )
      : new CropperSelectionInteropCommands(
          () => parts,
          () => Array.from(canvas.querySelectorAll("cropper-selection")) as unknown as CropperSelection[],
          (_id, sel) => ({
            x: sel.x ?? sel.left ?? 0,
            y: sel.y ?? sel.top ?? 0,
            width: sel.width ?? 0,
            height: sel.height ?? 0,
          }),
          vi.fn(),
          () => ({ beforeDraw: vi.fn() }),
          selectionLimits,
          selectionIndexLimits,
        );

    return {
      canvas,
      image,
      first,
      second,
      selectionLimits,
      selectionIndexLimits,
      commands,
    };
  }

  it("sets, merges, enforces, and clears global and per-index selection limits", () => {
    const { first, second, selectionLimits, selectionIndexLimits, commands } = createHarness();

    expect(commands.hasSelectionLimits("id")).toBe(false);

    // Global limits clamp both selections immediately when out of bounds
    commands.setSelectionLimits("id", { minWidth: 150, maxHeight: 60 });
    expect(commands.hasSelectionLimits("id")).toBe(true);
    expect(selectionLimits.get("id")).toEqual({ minWidth: 150, maxHeight: 60 });
    expect(first.width).toBe(150);
    expect(first.height).toBe(60);
    expect(second.width).toBe(150);
    expect(second.height).toBe(60);

    // Explicit minInset / maxInset clamps position to bounds during immediate enforcement
    first.minInset = "0px";
    first.x = 250;
    commands.setSelectionLimits("id", { minWidth: 160, maxHeight: 60 });
    expect(first.x).toBeLessThanOrEqual(140);
    first.minInset = "auto";
    first.maxInset = "0px";
    first.x = 250;
    commands.setSelectionLimits("id", { minWidth: 165, maxHeight: 60 });
    expect(first.x).toBeLessThanOrEqual(135);
    first.maxInset = "auto";

    // Setting same limits again is an unchanged no-op (does not re-invoke $change)
    first.$change.mockClear();
    second.$change.mockClear();
    commands.setSelectionLimits("id", { minWidth: 165, maxHeight: 60 });
    expect(first.$change).not.toHaveBeenCalled();
    expect(second.$change).not.toHaveBeenCalled();

    // Hidden or zero-sized selections are skipped during immediate enforcement
    second.hidden = true;
    commands.setSelectionLimits("id", { minWidth: 170 });
    expect(first.width).toBe(170);
    expect(second.width).toBe(165);
    second.hidden = false;

    // Per-index limits create index map, merge with global, and clamp target selection
    commands.setSelectionLimitsByIndex("id", 0, { minWidth: 180 });
    commands.setSelectionLimitsByIndex("id", 1, { maxWidth: 100 });
    expect(commands.getEffectiveSelectionLimits("id", 0)).toEqual({ minWidth: 180 });
    expect(commands.getEffectiveSelectionLimits("id", 1)).toEqual({ minWidth: 170, maxWidth: 100 });
    expect(first.width).toBe(180);

    // Out-of-range index stores map entry without throwing
    commands.setSelectionLimitsByIndex("id", 5, { minHeight: 30 });
    expect(selectionIndexLimits.get("id")?.get(5)).toEqual({ minHeight: 30 });

    // Clearing global limits while index limits exist still reports hasSelectionLimits=true
    commands.setSelectionLimits("id", null);
    expect(commands.hasSelectionLimits("id")).toBe(true);

    // Clearing individual index entries keeps map until last entry is cleared
    commands.setSelectionLimitsByIndex("id", 5, null);
    expect(selectionIndexLimits.has("id")).toBe(true);
    commands.setSelectionLimitsByIndex("id", 0, null);
    commands.setSelectionLimitsByIndex("id", 1, null);
    expect(selectionIndexLimits.has("id")).toBe(false);
    expect(commands.hasSelectionLimits("id")).toBe(false);

    // Clearing index limit when no map exists is a safe no-op
    commands.setSelectionLimitsByIndex("id", 0, null);

    // Clearing global limits deletes map entry and skips enforcement cleanly
    first.$change.mockClear();
    commands.setSelectionLimits("id", null);
    expect(selectionLimits.has("id")).toBe(false);
    expect(commands.getEffectiveSelectionLimits("id", 0)).toBeUndefined();
    expect(first.$change).not.toHaveBeenCalled();
  });

  it("tracks clamping re-entrancy guard, resets $changingAroundCenter, passes NaN aspectRatio, and uses default limit maps", () => {
    const { first, commands } = createHarness(true);
    let clampingInsideChange = false;
    let changingAroundCenterInsideChange: boolean | undefined;
    (first as unknown as { $changingAroundCenter?: boolean }).$changingAroundCenter = true;
    first.aspectRatio = 2;

    first.$change.mockImplementationOnce(() => {
      clampingInsideChange = commands.isSelectionClamping(first as unknown as CropperSelection);
      changingAroundCenterInsideChange = (
        first as unknown as { $changingAroundCenter?: boolean }
      ).$changingAroundCenter;
      return first;
    });

    expect(commands.isSelectionClamping(first as unknown as CropperSelection)).toBe(false);
    commands.applyClampedSelection(first as unknown as CropperSelection, {
      x: 5,
      y: 6,
      width: 100,
      height: 80,
    });
    expect(clampingInsideChange).toBe(true);
    expect(changingAroundCenterInsideChange).toBe(false);
    expect((first as unknown as { $changingAroundCenter?: boolean }).$changingAroundCenter).toBe(
      true,
    );
    expect(first.$change).toHaveBeenCalledWith(5, 6, 100, 80, Number.NaN, false);
    expect(first.aspectRatio).toBe(2);
    expect(commands.isSelectionClamping(first as unknown as CropperSelection)).toBe(false);

    commands.setSelectionLimits("default-maps", { minWidth: 50 });
    expect(commands.getEffectiveSelectionLimits("default-maps", 0)).toEqual({ minWidth: 50 });
  });

  it("re-indexes per-selection limits map on removeSelectionByIndex including last selection and handles setSelectionShape fallbacks", () => {
    const { canvas, first, second, selectionIndexLimits, commands } = createHarness();
    const third = patchSelection(document.createElement("cropper-selection"));
    third.x = 200;
    third.y = 30;
    third.width = 60;
    third.height = 60;
    canvas.appendChild(third);

    commands.setSelectionLimitsByIndex("id", 0, { minWidth: 20 });
    commands.setSelectionLimitsByIndex("id", 2, { minWidth: 40 });

    // Remove index 1 -> index 2 shifts down to 1, index 0 stays 0
    commands.removeSelectionByIndex("id", 1);
    expect(selectionIndexLimits.get("id")?.get(0)).toEqual({ minWidth: 20 });
    expect(selectionIndexLimits.get("id")?.get(1)).toEqual({ minWidth: 40 });
    expect(selectionIndexLimits.get("id")?.has(2)).toBe(false);

    // Clear index 0, then remove index 1 -> index map becomes empty and is deleted
    commands.setSelectionLimitsByIndex("id", 0, null);
    commands.removeSelectionByIndex("id", 1);
    expect(selectionIndexLimits.has("id")).toBe(false);

    // Last selection removal also clears per-selection limits (both index map and WeakMap elementLimits)
    commands.setSelectionLimitsByIndex("id", 0, { minWidth: 35 });
    expect(selectionIndexLimits.has("id")).toBe(true);
    expect(
      commands.getEffectiveSelectionLimits("id", 0, first as unknown as CropperSelection),
    ).toEqual({ minWidth: 35 });
    commands.removeSelectionByIndex("id", 0);
    expect(selectionIndexLimits.has("id")).toBe(false);
    expect(
      commands.getEffectiveSelectionLimits("id", 0, first as unknown as CropperSelection),
    ).toBeUndefined();

    // setSelectionShape falls back to first selection when none is active, and no-ops when empty
    first.active = false;
    second.remove();
    commands.setSelectionShape("id", "circle");
    expect(first.getAttribute("data-cropper-face")).toBe("circle");

    first.remove();
    commands.setSelectionShape("id", "pentagon");
    commands.enforceAllSelectionsLimits("id");
  });

  it("fits selection rect to aspect and bounds and preserves elementLimits across DOM changes", () => {
    const { canvas, image, first, second, commands } = createHarness();
    Object.defineProperty(canvas, "offsetWidth", { value: 300, configurable: true });
    Object.defineProperty(canvas, "offsetHeight", { value: 200, configurable: true });

    // 1. Unclamped selection returns unchanged rect
    first.x = 220;
    first.y = 140;
    first.width = 120;
    first.height = 120;
    expect(
      fitSelectionRectToAspectAndBounds(
        canvas as unknown as CropperCanvas,
        image as unknown as CropperImage,
        first as unknown as CropperSelection,
        2,
      ),
    ).toEqual({ x: 220, y: 140, width: 120, height: 120 });

    // 2. Clamped selection with zero canvas dimensions returns unchanged rect
    first.minInset = "0";
    Object.defineProperty(canvas, "offsetWidth", { value: 0, configurable: true });
    Object.defineProperty(canvas, "offsetHeight", { value: 0, configurable: true });
    vi.spyOn(canvas, "getBoundingClientRect").mockReturnValueOnce({
      left: 0,
      top: 0,
      right: 0,
      bottom: 0,
      width: 0,
      height: 0,
      x: 0,
      y: 0,
      toJSON: () => ({}),
    });
    expect(
      fitSelectionRectToAspectAndBounds(
        canvas as unknown as CropperCanvas,
        image as unknown as CropperImage,
        first as unknown as CropperSelection,
        2,
      ),
    ).toEqual({ x: 220, y: 140, width: 120, height: 120 });

    // 3. Clamped selection with positive vs free aspectRatio fits inside bounds (including explicit minX/minY)
    Object.defineProperty(canvas, "offsetWidth", { value: 300, configurable: true });
    Object.defineProperty(canvas, "offsetHeight", { value: 200, configurable: true });
    expect(
      fitSelectionRectToAspectAndBounds(
        canvas as unknown as CropperCanvas,
        image as unknown as CropperImage,
        first as unknown as CropperSelection,
        2,
      ),
    ).toEqual({ x: 180, y: 140, width: 120, height: 60 });
    expect(
      fitSelectionRectToAspectAndBounds(
        canvas as unknown as CropperCanvas,
        image as unknown as CropperImage,
        first as unknown as CropperSelection,
        Number.NaN,
      ),
    ).toEqual({ x: 180, y: 80, width: 120, height: 120 });

    // Image-bounded restrictToImage with non-zero minX/minY
    vi.spyOn(canvas, "getBoundingClientRect").mockReturnValue({
      left: 0,
      top: 0,
      right: 300,
      bottom: 200,
      width: 300,
      height: 200,
      x: 0,
      y: 0,
      toJSON: () => ({}),
    });
    vi.spyOn(image, "getBoundingClientRect").mockReturnValue({
      left: 20,
      top: 15,
      right: 260,
      bottom: 185,
      width: 240,
      height: 170,
      x: 20,
      y: 15,
      toJSON: () => ({}),
    });
    expect(
      fitSelectionRectToAspectAndBounds(
        canvas as unknown as CropperCanvas,
        image as unknown as CropperImage,
        first as unknown as CropperSelection,
        1,
        true,
      ),
    ).toEqual({ x: 140, y: 65, width: 120, height: 120 });

    // 4. enforceSelectionLimitsByIndex (valid & out-of-range) + elementLimits WeakMap lookup + out-of-range setSelectionLimitsByIndex(null)
    commands.setSelectionLimitsByIndex("id", 0, { maxWidth: 90, maxHeight: 90 });
    commands.enforceSelectionLimitsByIndex("id", 0);
    commands.enforceSelectionLimitsByIndex("id", 99);
    commands.setSelectionLimitsByIndex("id", 99, null);
    expect(
      commands.getEffectiveSelectionLimits("id", 1, first as unknown as CropperSelection),
    ).toEqual({ maxWidth: 90, maxHeight: 90 });
    expect(
      commands.getEffectiveSelectionLimits("id", 1, second as unknown as CropperSelection),
    ).toBeUndefined();
    commands.enforceAllSelectionsLimits("id");

    // 5. isSelectionRestrictedToImage clamps selections even without explicit SelectionLimits
    const restrictedCommands = new CropperSelectionInteropCommands(
      () => ({
        instance: {
          getCropperCanvas: () => canvas,
          getCropperImage: () => image,
          getCropperSelection: () => first,
          getCropperSelections: () => canvas.querySelectorAll("cropper-selection"),
        } as unknown as Cropper,
        canvas: canvas as unknown as CropperCanvas,
        image: image as unknown as CropperImage,
        selection: first as unknown as CropperSelection,
      }),
      () => [first as unknown as CropperSelection],
      (_id, rect) => ({
        x: rect.x ?? 0,
        y: rect.y ?? 0,
        width: rect.width ?? 0,
        height: rect.height ?? 0,
      }),
      vi.fn(),
      () => ({ beforeDraw: vi.fn() }),
      new Map(),
      new Map(),
      () => true,
    );
    first.x = 0;
    first.y = 0;
    first.width = 80;
    first.height = 80;
    first.maxInset = "auto";
    first.minInset = "auto";
    first.$change.mockClear();
    restrictedCommands.enforceAllSelectionsLimits("id");
    expect(first.$change).toHaveBeenCalledWith(20, 15, 80, 80, Number.NaN, false);
  });
});
