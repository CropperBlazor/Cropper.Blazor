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
    const { canvas } = this.getParts(id);
    const shade = canvas.querySelector(CROPPER_SELECTORS.SHADE) as CropperShade | null;

    shade?.$change(x, y, width ?? undefined, height ?? undefined);
  }

  resetShade(id: CropperId) {
    const { canvas } = this.getParts(id);
    const shade = canvas.querySelector(CROPPER_SELECTORS.SHADE) as CropperShade | null;

    shade?.$reset();
  }

  renderShade(id: CropperId) {
    const { canvas } = this.getParts(id);
    const shade = canvas.querySelector(CROPPER_SELECTORS.SHADE) as CropperShade | null;

    shade?.$render();
  }

  private setCanvasHandleAction(canvas: CropperCanvas, action: string) {
    const handle = findCanvasHandle(canvas);

    if (handle) {
      handle.setAttribute(CROPPER_ATTRIBUTES.ACTION, action);
    }
  }
}
