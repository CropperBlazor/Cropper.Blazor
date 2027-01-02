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
      vi.fn(),
      () => 1,
      (_id, ratio) => ratio,
      vi.fn(),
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
          selection: { x: 12, y: 24, width: 160, height: 90, dispatchEvent },
        }) as any,
      vi.fn(),
      () => 1,
      (_id, ratio) => ratio,
      dispatchZoomEvent,
    );

    commands.rotate("id", 45);
    expect(rotateSpy).toHaveBeenLastCalledWith("45deg");
    const rotateChangeEvent = dispatchEvent.mock.calls[0]?.[0] as CustomEvent;
    expect(rotateChangeEvent.type).toBe("change");
    expect(rotateChangeEvent.detail).toEqual({ x: 12, y: 24, width: 160, height: 90 });

    const centerSpy = vi.fn();
    const centerCommands = new CropperImageInteropCommands(
      () => ({ image: { $center: centerSpy } }) as any,
      vi.fn(),
      () => 1,
      (_id, ratio) => ratio,
      vi.fn(),
    );
    centerCommands.center("id");
    expect(centerSpy).toHaveBeenLastCalledWith();
    centerCommands.center("id", "contain");
    expect(centerSpy).toHaveBeenLastCalledWith("contain");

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

  it("uses multiplicative unit axis for scaleX/scaleY, validates zoom inputs, and normalizes zoom limits", () => {
    const scaleSpy = vi.fn();
    const zoomSpy = vi.fn();
    const dispatchEvent = vi.fn();
    const dispatchZoomEvent = vi.fn();
    const setZoomLimitsValue = vi.fn();
    const commands = new CropperImageInteropCommands(
      () =>
        ({
          canvas: {},
          image: { $scale: scaleSpy, $zoom: zoomSpy },
          selection: { x: 15, y: 25, width: 200, height: 100, dispatchEvent },
        }) as any,
      setZoomLimitsValue,
      () => 1,
      (_id, ratio) => ratio,
      dispatchZoomEvent,
    );

    commands.scaleX("id", -1);
    expect(scaleSpy).toHaveBeenLastCalledWith(-1, 1);
    const scaleXChangeEvent = dispatchEvent.mock.calls[0]?.[0] as CustomEvent;
    expect(scaleXChangeEvent.type).toBe("change");
    expect(scaleXChangeEvent.detail).toEqual({ x: 15, y: 25, width: 200, height: 100 });

    commands.scaleY("id", -1);
    expect(scaleSpy).toHaveBeenLastCalledWith(1, -1);

    commands.scale("id", 2, null);
    expect(scaleSpy).toHaveBeenLastCalledWith(2, undefined);

    commands.scale("id", 2, 3);
    expect(scaleSpy).toHaveBeenLastCalledWith(2, 3);

    // Non-finite zoom / non-positive zoomTo return early
    commands.zoom("id", Number.NaN);
    commands.zoom("id", Number.POSITIVE_INFINITY);
    commands.zoomTo("id", Number.NaN, 0, 0);
    commands.zoomTo("id", 0, 0, 0);
    commands.zoomTo("id", -2, 0, 0);
    expect(zoomSpy).not.toHaveBeenCalled();

    // Zoom-out computes exact v2 $zoom scale
    commands.zoom("id", -1);
    expect(zoomSpy).toHaveBeenLastCalledWith(-1);

    commands.zoomTo("id", 0.5, 10, 20);
    expect(zoomSpy).toHaveBeenLastCalledWith(-1, 10, 20);

    // setZoomLimits normalizes invalid bounds and swaps inverted bounds
    commands.setZoomLimits("id", 0, Number.NaN);
    expect(setZoomLimitsValue).toHaveBeenLastCalledWith("id", {
      minRatio: undefined,
      maxRatio: undefined,
    });

    commands.setZoomLimits("id", 3, 0.5);
    expect(setZoomLimitsValue).toHaveBeenLastCalledWith("id", {
      minRatio: 0.5,
      maxRatio: 3,
    });

    commands.setZoomLimits("id", 0.5, 2);
    expect(setZoomLimitsValue).toHaveBeenLastCalledWith("id", {
      minRatio: 0.5,
      maxRatio: 2,
    });
  });

  it("preserves reflection sign in rotateTo when image is flipped", () => {
    let matrix = [-2, 0, 0, 2, 10, 20];
    const setTransformSpy = vi.fn((a: number, b: number, c: number, d: number, e: number, f: number) => {
      matrix = [a, b, c, d, e, f];
    });
    const commands = new CropperImageInteropCommands(
      () =>
        ({
          canvas: {},
          image: {
            $getTransform: () => matrix,
            $setTransform: setTransformSpy,
          },
          selection: { dispatchEvent: vi.fn() },
        }) as any,
      vi.fn(),
      () => 2,
      (_id, ratio) => ratio,
      vi.fn(),
    );

    commands.rotateTo("id", 90);

    const [a, b, c, d, e, f] = matrix;
    expect(a).toBeCloseTo(0);
    expect(b).toBeCloseTo(-2);
    expect(c).toBeCloseTo(-2);
    expect(d).toBeCloseTo(0);
    expect(e).toBe(10);
    expect(f).toBe(20);
    expect(a * d - b * c).toBeLessThan(0);
  });
});
