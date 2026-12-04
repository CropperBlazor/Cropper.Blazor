import { describe, expect, it } from "vitest";
import { CropperSelectionInteropCommands } from "../../Cropper.Blazor/Cropper/commands/cropperSelectionInteropCommands";
import {
  createMockCropperSelection,
  type MockCropperSelection,
} from "../../Cropper.Blazor/test-utils/mockCropperJs";

describe("cropper selection visibility behavior", () => {
  function createCommands(selection: MockCropperSelection) {
    return new CropperSelectionInteropCommands(
      () => ({ selection }) as any,
      () => [selection as any],
      (_id, nextSelection) => ({
        x: nextSelection.x ?? 0,
        y: nextSelection.y ?? 0,
        width: nextSelection.width ?? 0,
        height: nextSelection.height ?? 0,
      }),
      (currentSelection) => {
        currentSelection.hidden = false;
        currentSelection.$reset();
      },
      () => ({ beforeDraw: () => undefined }),
    );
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
    const commands = createCommands(selection);

    commands.changeSelection("id", 0, 0, 0, 0);

    expect(selection.width).toBe(0);
    expect(selection.height).toBe(0);
    expect(selection.hidden).toBe(true);
  });

  it("restores visibility only for non-zero selection changes", () => {
    const selection = createHiddenSelection();
    const commands = createCommands(selection);

    commands.changeSelection("id", 3, 4, 30, 40);

    expect(selection.width).toBe(30);
    expect(selection.height).toBe(40);
    expect(selection.hidden).toBe(false);
  });
});

