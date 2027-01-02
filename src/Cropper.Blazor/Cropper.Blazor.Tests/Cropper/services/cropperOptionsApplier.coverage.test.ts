import { describe, expect, it, vi } from "vitest";
import type Cropper from "cropperjs";
import type { CropperCanvas, CropperImage, CropperSelection } from "cropperjs";
import type { CropperBlazor as DataOptionsTypes } from "../../../Cropper.Blazor/Cropper/types/data/cropper-extended-options";
import { applyCropperOptions } from "../../../Cropper.Blazor/Cropper/services/cropperOptionsApplier";
import { patchCanvas, patchImage, patchSelection } from "../../test-utils/mockCropperJs";

describe("cropperOptionsApplier coverage", () => {
  function createHarness() {
    const canvas = patchCanvas(document.createElement("cropper-canvas"));
    const image = patchImage(document.createElement("cropper-image"));
    const selection = patchSelection(document.createElement("cropper-selection"));
    canvas.appendChild(image);
    canvas.appendChild(selection);

    const instance = {
      getCropperCanvas: () => canvas,
      getCropperImage: () => image,
      getCropperSelection: () => selection,
    } as unknown as Cropper;

    const parts = {
      instance,
      canvas: canvas as unknown as CropperCanvas,
      image: image as unknown as CropperImage,
      selection: selection as unknown as CropperSelection,
    };

    const setInstanceOptions = vi.fn();
    const setSelectionLimits = vi.fn();
    const setData = vi.fn();
    const initializeViewer = vi.fn();

    return {
      parts,
      setInstanceOptions,
      setSelectionLimits,
      setData,
      initializeViewer,
    };
  }

  it("forwards minCropBoxWidth and minCropBoxHeight to setSelectionLimits callback", () => {
    const harness = createHarness();

    // Neither set -> setSelectionLimits is not called
    applyCropperOptions("id-none", {} as DataOptionsTypes.Data.CropperExtendedOptions, {
      getCropperParts: () => harness.parts,
      tryGetCropperParts: () => harness.parts,
      setInstanceOptions: harness.setInstanceOptions,
      setSelectionLimits: harness.setSelectionLimits,
      setData: harness.setData,
      initializeViewer: harness.initializeViewer,
    });
    expect(harness.setSelectionLimits).not.toHaveBeenCalled();

    // Only minCropBoxWidth set
    applyCropperOptions(
      "id-width",
      { minCropBoxWidth: 64 } as DataOptionsTypes.Data.CropperExtendedOptions,
      {
        getCropperParts: () => harness.parts,
        tryGetCropperParts: () => harness.parts,
        setInstanceOptions: harness.setInstanceOptions,
        setSelectionLimits: harness.setSelectionLimits,
        setData: harness.setData,
        initializeViewer: harness.initializeViewer,
      },
    );
    expect(harness.setSelectionLimits).toHaveBeenLastCalledWith("id-width", {
      minWidth: 64,
      minHeight: undefined,
    });

    // Only minCropBoxHeight set
    applyCropperOptions(
      "id-height",
      { minCropBoxHeight: 48 } as DataOptionsTypes.Data.CropperExtendedOptions,
      {
        getCropperParts: () => harness.parts,
        tryGetCropperParts: () => harness.parts,
        setInstanceOptions: harness.setInstanceOptions,
        setSelectionLimits: harness.setSelectionLimits,
        setData: harness.setData,
        initializeViewer: harness.initializeViewer,
      },
    );
    expect(harness.setSelectionLimits).toHaveBeenLastCalledWith("id-height", {
      minWidth: undefined,
      minHeight: 48,
    });

    // Both set with callback omitted safely no-ops and does not write inline CSS minWidth/minHeight
    applyCropperOptions(
      "id-no-cb",
      { minCropBoxWidth: 40, minCropBoxHeight: 30 } as DataOptionsTypes.Data.CropperExtendedOptions,
      {
        getCropperParts: () => harness.parts,
        tryGetCropperParts: () => harness.parts,
        setInstanceOptions: harness.setInstanceOptions,
        setData: harness.setData,
        initializeViewer: harness.initializeViewer,
      },
    );
    expect(harness.parts.selection.style.minWidth).toBe("");
    expect(harness.parts.selection.style.minHeight).toBe("");

    // setSelectionLimits runs AFTER setData and also runs in the custom template branch when parts exist
    const callOrder: string[] = [];
    applyCropperOptions(
      "id-order",
      {
        minCropBoxWidth: 50,
        setDataOptions: { width: 60, height: 60 },
      } as DataOptionsTypes.Data.CropperExtendedOptions,
      {
        getCropperParts: () => harness.parts,
        tryGetCropperParts: () => harness.parts,
        setInstanceOptions: harness.setInstanceOptions,
        setSelectionLimits: () => callOrder.push("setSelectionLimits"),
        setData: () => callOrder.push("setData"),
        initializeViewer: harness.initializeViewer,
      },
    );
    expect(callOrder).toEqual(["setData", "setSelectionLimits"]);

    harness.setSelectionLimits.mockClear();
    applyCropperOptions(
      "id-template-with-parts",
      {
        template: "<cropper-canvas></cropper-canvas>",
        minCropBoxWidth: 70,
        minCropBoxHeight: 55,
      } as DataOptionsTypes.Data.CropperExtendedOptions,
      {
        getCropperParts: () => harness.parts,
        tryGetCropperParts: () => harness.parts,
        setInstanceOptions: harness.setInstanceOptions,
        setSelectionLimits: harness.setSelectionLimits,
        setData: harness.setData,
        initializeViewer: harness.initializeViewer,
      },
    );
    expect(harness.setSelectionLimits).toHaveBeenCalledWith("id-template-with-parts", {
      minWidth: 70,
      minHeight: 55,
    });

    harness.setSelectionLimits.mockClear();
    applyCropperOptions(
      "id-template-no-parts",
      {
        template: "<cropper-canvas></cropper-canvas>",
        minCropBoxWidth: 70,
      } as DataOptionsTypes.Data.CropperExtendedOptions,
      {
        getCropperParts: () => harness.parts,
        tryGetCropperParts: () => undefined,
        setInstanceOptions: harness.setInstanceOptions,
        setSelectionLimits: harness.setSelectionLimits,
        setData: harness.setData,
        initializeViewer: harness.initializeViewer,
      },
    );
    expect(harness.setSelectionLimits).not.toHaveBeenCalled();
  });
});
