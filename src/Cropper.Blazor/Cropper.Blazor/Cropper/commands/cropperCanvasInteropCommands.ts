import type { CropperCanvas, CropperShade } from "cropperjs";
import { CROPPER_ATTRIBUTES, CROPPER_SELECTORS } from "../constants/cropperInteropConstants";
import { findCanvasHandle } from "../helpers/cropperEventHelpers";
import type { CropperId, CropperInstanceParts, NullableNumber } from "../cropperJsInterop.types";

type GetParts = (id: CropperId) => CropperInstanceParts;
type GetCanvasAction = (action: string | null | undefined) => string;

export class CropperCanvasInteropCommands {
  constructor(
    private readonly getParts: GetParts,
    private readonly getCanvasAction: GetCanvasAction,
  ) {}

  disable(id: CropperId) {
    const { canvas } = this.getParts(id);

    canvas.disabled = true;
  }

  enable(id: CropperId) {
    const { canvas } = this.getParts(id);

    canvas.disabled = false;
  }

  setAction(id: CropperId, action: string) {
    const { canvas } = this.getParts(id);
    const resolvedAction = this.getCanvasAction(action);

    canvas.$setAction(resolvedAction);
    this.setCanvasHandleAction(canvas, resolvedAction);
  }

  setDragMode(id: CropperId, mode: string) {
    this.setAction(id, mode);
  }

  changeShade(
    id: CropperId,
    x: number,
    y: number,
    width?: NullableNumber,
    height?: NullableNumber,
  ) {
    this.getShade(id)?.$change(x, y, width ?? undefined, height ?? undefined);
  }

  resetShade(id: CropperId) {
    this.getShade(id)?.$reset();
  }

  renderShade(id: CropperId) {
    this.getShade(id)?.$render();
  }

  private getShade(id: CropperId): CropperShade | null {
    const { canvas } = this.getParts(id);

    return canvas.querySelector(CROPPER_SELECTORS.SHADE) as CropperShade | null;
  }

  private setCanvasHandleAction(canvas: CropperCanvas, action: string) {
    const handle = findCanvasHandle(canvas);

    if (handle) {
      handle.setAttribute(CROPPER_ATTRIBUTES.ACTION, action);
    }
  }
}
