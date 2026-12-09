import { createCropper } from "cropperjs";
import type Cropper from "cropperjs";
import type { CropperOptions, CropperSelection } from "cropperjs";
import type { CropperBlazor as CropperComponentBaseTypes } from "../types/components/cropper-component-base.custom";
import type { CropperBlazor as DataOptionsTypes } from "../types/data/cropper-extended-options";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import { getCropperSelections } from "../commands/cropperViewerInteropCommands";
import {
  BACKGROUND_TASK_DELAY_MS,
  INTEROP_ERROR_MESSAGES,
} from "../constants/cropperInteropConstants";
import { buildCropperTemplate } from "../helpers/cropperTemplateBuilder";
import type {
  CropperId,
  CropperInstanceParts,
  CropperRuntimeState,
} from "../cropperJsInterop.types";

type CropperComponentRef =
  DotNetTypes.Global.DotNetObjectReference<CropperComponentBaseTypes.Components.ICropperComponentBase>;

export interface CropperInstanceManagerDeps {
  state: CropperRuntimeState;
  applyOptions: (id: CropperId, options: DataOptionsTypes.Data.CropperExtendedOptions) => void;
  registerEvents: (
    id: CropperId,
    imageObject: CropperComponentRef,
    correlationId: string | undefined,
  ) => void;
  unregisterEvents: (id: CropperId) => void;
}

export class CropperInstanceManager {
  constructor(private readonly deps: CropperInstanceManagerDeps) {}

  initCropper(
    id: CropperId,
    image: HTMLImageElement | HTMLCanvasElement,
    optionsImage: DataOptionsTypes.Data.CropperExtendedOptions,
    imageObject?: CropperComponentRef,
  ): void {
    if (!image) {
      throw new Error(INTEROP_ERROR_MESSAGES.NULL_IMAGE_PARAMETER);
    }

    if (!optionsImage) {
      throw new Error(INTEROP_ERROR_MESSAGES.NULL_OPTIONS_PARAMETER);
    }

    optionsImage.correlationId = optionsImage.correlationId ?? id;
    const container = image.parentElement ?? undefined;
    const options: CropperOptions = {
      container,
      template: optionsImage.template || buildCropperTemplate(optionsImage, id),
    };
    const correlationId: string | undefined = optionsImage.correlationId;

    try {
      if (image instanceof HTMLImageElement || image instanceof HTMLCanvasElement) {
        this.destroy(id);

        const cropper: Cropper = createCropper(image, options);
        this.deps.state.instances.set(id, cropper);
        this.deps.applyOptions(id, optionsImage);

        if (imageObject) {
          this.deps.registerEvents(id, imageObject, correlationId);
        }
      } else {
        throw new TypeError(INTEROP_ERROR_MESSAGES.unsupportedElementType(image));
      }
    } catch (error) {
      console.error(error);
    }
  }

  destroy(id: CropperId): void {
    const instance = this.deps.state.instances.get(id);

    this.clearPendingTimers(id);

    if (instance) {
      this.deps.unregisterEvents(id);
      instance.destroy();

      this.deps.state.instances.delete(id);
      this.deps.state.instanceOptions.delete(id);
      this.deps.state.zoomLimits.delete(id);
      this.deps.state.zoomEventRatios.delete(id);
    }
  }

  getCropperParts(id: CropperId): CropperInstanceParts {
    const parts = this.tryGetCropperParts(id);

    if (!parts) {
      throw new Error(INTEROP_ERROR_MESSAGES.cropperNotFound(id));
    }

    return parts;
  }

  tryGetCropperParts(id: CropperId): CropperInstanceParts | undefined {
    const instance = this.deps.state.instances.get(id);

    if (!instance) {
      return undefined;
    }

    const canvas = instance.getCropperCanvas();
    const image = instance.getCropperImage();
    const selection = CropperInstanceManager.getActiveSelection(instance);

    if (!canvas || !image || !selection) {
      return undefined;
    }

    return { instance, canvas, image, selection };
  }

  scheduleInstanceTimeout(
    id: CropperId,
    task: () => void | Promise<void>,
    delayMs = BACKGROUND_TASK_DELAY_MS,
  ): ReturnType<typeof setTimeout> {
    let timers = this.deps.state.pendingTimers.get(id);

    if (!timers) {
      timers = new Set<ReturnType<typeof setTimeout>>();
      this.deps.state.pendingTimers.set(id, timers);
    }

    const activeTimers = timers;
    const handle = setTimeout(() => {
      activeTimers.delete(handle);

      if (activeTimers.size === 0) {
        this.deps.state.pendingTimers.delete(id);
      }

      void task();
    }, delayMs);

    activeTimers.add(handle);

    return handle;
  }

  clearPendingTimers(id: CropperId): void {
    const timers = this.deps.state.pendingTimers.get(id);

    if (!timers) {
      return;
    }

    for (const handle of timers) {
      clearTimeout(handle);
    }

    this.deps.state.pendingTimers.delete(id);
  }

  private static getActiveSelection(instance: Cropper): CropperSelection | null {
    const selections = getCropperSelections(instance);

    return selections.find((selection) => selection.active) ?? instance.getCropperSelection();
  }
}
