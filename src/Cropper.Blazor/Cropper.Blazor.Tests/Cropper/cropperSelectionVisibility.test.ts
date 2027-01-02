import { describe, expect, it, vi } from "vitest";
import { CropperSelectionInteropCommands } from "../../Cropper.Blazor/Cropper/commands/cropperSelectionInteropCommands";
import {
  createMockCropperSelection,
  patchCanvas,
  type MockCropperSelection,
} from "../test-utils/mockCropperJs";

describe("cropper selection visibility behavior", () => {
  function createCommands(selection: MockCropperSelection, selections?: MockCropperSelection[]) {
    const canvas = patchCanvas(document.createElement("cropper-canvas"));
    const ensureVisibleSelection = vi.fn((currentSelection: MockCropperSelection) => {
      currentSelection.hidden = false;
      currentSelection.$reset();
    });

    const commands = new CropperSelectionInteropCommands(
      () => ({ canvas, selection }) as any,
      () => (selections ?? [selection]) as any,
      (_id, nextSelection) => ({
        x: nextSelection.x ?? 0,
        y: nextSelection.y ?? 0,
        width: nextSelection.width ?? 0,
        height: nextSelection.height ?? 0,
      }),
      ensureVisibleSelection as any,
      () => ({ beforeDraw: () => undefined }),
    );

    return { commands, canvas, ensureVisibleSelection };
  }

  function createHiddenSelection(): MockCropperSelection {
    return createMockCropperSelection({
      x: 1,
      y: 2,
      width: 10,
      height: 20,
      hidden: true,
    });
  }

  it("keeps zero-size selection changes at zero and hidden", () => {
    const selection = createHiddenSelection();
    const { commands } = createCommands(selection);

    commands.changeSelection("id", 0, 0, 0, 0);

    expect(selection.width).toBe(0);
    expect(selection.height).toBe(0);
    expect(selection.hidden).toBe(true);
  });

  it("restores visibility only for non-zero selection changes", () => {
    const selection = createHiddenSelection();
    const { commands } = createCommands(selection);

    commands.changeSelection("id", 3, 4, 30, 40);

    expect(selection.width).toBe(30);
    expect(selection.height).toBe(40);
    expect(selection.hidden).toBe(false);
  });

  it("persists aspectRatio before $change and clears initialAspectRatio when reset to non-positive", () => {
    const selection = createMockCropperSelection({
      x: 10,
      y: 10,
      width: 100,
      height: 100,
      aspectRatio: 1,
      initialAspectRatio: 1,
    });
    const observedRatiosInChange: number[] = [];
    selection.$change.mockImplementation((x, y, width, height) => {
      // Simulate real cropperjs $change: reads selection.aspectRatio without mutating it
      observedRatiosInChange.push(selection.aspectRatio);
      selection.x = x;
      selection.y = y;
      selection.width = width;
      selection.height = height;
      return selection;
    });
    const { commands } = createCommands(selection);

    commands.changeSelection("id", 10, 10, 160, 90, 16 / 9);
    expect(selection.aspectRatio).toBeCloseTo(16 / 9);
    expect(observedRatiosInChange[0]).toBeCloseTo(16 / 9);
    expect(selection.$change).toHaveBeenLastCalledWith(10, 10, 160, 90, 16 / 9, true);

    // Subsequent move uses the persisted aspectRatio without snapping back to 1
    commands.moveSelection("id", 5, 5);
    expect(selection.aspectRatio).toBeCloseTo(16 / 9);

    // Setting aspectRatio to 0 clears both aspectRatio and initialAspectRatio to NaN
    commands.changeSelection("id", 15, 15, 120, 80, 0);
    expect(Number.isNaN(selection.aspectRatio)).toBe(true);
    expect(Number.isNaN(selection.initialAspectRatio)).toBe(true);
    expect(Number.isNaN(observedRatiosInChange[1]!)).toBe(true);
    expect(selection.$change).toHaveBeenLastCalledWith(15, 15, 120, 80, Number.NaN, true);
  });

  it("does not resurrect a hidden selection during createSelection while keeping visible selections intact", () => {
    const hiddenSelection = createHiddenSelection();
    const { commands, canvas, ensureVisibleSelection } = createCommands(hiddenSelection);
    let wasHiddenAtActionDispatch = false;

    canvas.addEventListener("action", () => {
      wasHiddenAtActionDispatch = Boolean(hiddenSelection.hidden);
    });

    commands.createSelection("id", 20, 30, 80, 60);

    expect(wasHiddenAtActionDispatch).toBe(true);
    expect(hiddenSelection.hidden).toBe(true);
    expect(ensureVisibleSelection).not.toHaveBeenCalled();

    const visibleSelection = createMockCropperSelection({
      x: 5,
      y: 5,
      width: 50,
      height: 50,
      hidden: false,
    });
    const visibleHarness = createCommands(visibleSelection);
    visibleHarness.commands.createSelection("id", 10, 10, 40, 40);
    expect(visibleHarness.ensureVisibleSelection).toHaveBeenCalledWith(visibleSelection);
  });

  it("zooms a selection by index with or without pivot coordinates and returns undefined when out of range", () => {
    const first = createMockCropperSelection({ x: 0, y: 0, width: 80, height: 60 });
    const second = createMockCropperSelection({ x: 10, y: 20, width: 100, height: 50 });
    const { commands, ensureVisibleSelection } = createCommands(first, [first, second]);

    expect(commands.zoomSelectionByIndex("id", 1, 0.25, 40, 30)).toBe(second);
    expect(ensureVisibleSelection).toHaveBeenCalledWith(second);
    expect(second.$zoom).toHaveBeenLastCalledWith(0.25, 40, 30);

    expect(commands.zoomSelectionByIndex("id", 1, -0.1, null, null)).toBe(second);
    expect(second.$zoom).toHaveBeenLastCalledWith(-0.1, undefined, undefined);

    ensureVisibleSelection.mockClear();
    expect(commands.zoomSelectionByIndex("id", 5, 0.2)).toBeUndefined();
    expect(ensureVisibleSelection).not.toHaveBeenCalled();
  });

  it("updates aspect ratio by index only calling $change for visible positive-size selections", () => {
    const visible = createMockCropperSelection({
      x: 10,
      y: 20,
      width: 100,
      height: 80,
      hidden: false,
      aspectRatio: 1,
      initialAspectRatio: 1,
    });
    const hidden = createMockCropperSelection({
      x: 5,
      y: 5,
      width: 50,
      height: 50,
      hidden: true,
    });
    const zeroWidth = createMockCropperSelection({
      x: 5,
      y: 5,
      width: 0,
      height: 50,
      hidden: false,
    });
    const zeroHeight = createMockCropperSelection({
      x: 5,
      y: 5,
      width: 50,
      height: 0,
      hidden: false,
    });
    const { commands } = createCommands(visible, [visible, hidden, zeroWidth, zeroHeight]);

    commands.setSelectionAspectRatioByIndex("id", 0, 16 / 9);
    expect(visible.aspectRatio).toBeCloseTo(16 / 9);
    expect(visible.$change).toHaveBeenLastCalledWith(10, 20, 100, 80, 16 / 9, true);

    commands.setSelectionAspectRatioByIndex("id", 0, 0);
    expect(Number.isNaN(visible.aspectRatio)).toBe(true);
    expect(Number.isNaN(visible.initialAspectRatio)).toBe(true);
    expect(visible.$change).toHaveBeenLastCalledWith(10, 20, 100, 80, Number.NaN, true);

    commands.setSelectionAspectRatioByIndex("id", 1, 4 / 3);
    expect(hidden.aspectRatio).toBeCloseTo(4 / 3);
    expect(hidden.$change).not.toHaveBeenCalled();

    commands.setSelectionAspectRatioByIndex("id", 2, 1);
    expect(zeroWidth.aspectRatio).toBe(1);
    expect(zeroWidth.$change).not.toHaveBeenCalled();

    commands.setSelectionAspectRatioByIndex("id", 3, 2);
    expect(zeroHeight.aspectRatio).toBe(2);
    expect(zeroHeight.$change).not.toHaveBeenCalled();

    commands.setSelectionAspectRatioByIndex("id", 99, 1);
  });

  it("sets zoomable state by index, ignores out-of-range indices, and exposes zoomable in getSelectionsData", () => {
    const first = createMockCropperSelection({ zoomable: false });
    const second = createMockCropperSelection({ zoomable: true });
    const { commands } = createCommands(first, [first, second]);

    commands.setSelectionZoomableByIndex("id", 0, true);
    commands.setSelectionZoomableByIndex("id", 1, false);
    commands.setSelectionZoomableByIndex("id", 4, true);

    expect(first.zoomable).toBe(true);
    expect(second.zoomable).toBe(false);
    expect(commands.getSelectionsData("id").map((item) => item.zoomable)).toEqual([true, false]);
  });
});

