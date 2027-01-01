import { createCropper } from "cropperjs";
import type Cropper from "cropperjs";
import type { CropperOptions, CropperSelection } from "cropperjs";
import type { CropperBlazor as CropperComponentBaseTypes } from "../types/components/cropper-component-base.custom";
import type { CropperBlazor as DataOptionsTypes } from "../types/data/cropper-extended-options";
import type { CropperBlazor as DotNetTypes } from "../types/global/dotnet-global.custom";
import { getCropperSelections } from "../commands/cropperViewerInteropCommands";
import { INTEROP_ERROR_MESSAGES } from "../constants/cropperProtocolConstants";
import { observeCanvasElementResize } from "../helpers/cropperResizeObserver";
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
  runWithImageRestrictSuspended?: (id: CropperId, action: () => void) => void;
}

export class CropperInstanceManager {
  constructor(private readonly deps: CropperInstanceManagerDeps) {}

  initCropper(
    id: CropperId,
    image: HTMLImageElement | HTMLCanvasElement,
    optionsImage: DataOptionsTypes.Data.CropperExtendedOptions,
    imageObject?: CropperComponentRef,
    activeEvents?: DataOptionsTypes.Data.CropperActiveEvents | null,
  ): void {
    if (!image) {
      throw new Error(INTEROP_ERROR_MESSAGES.NULL_IMAGE_PARAMETER);
    }

    if (!optionsImage) {
      throw new Error(INTEROP_ERROR_MESSAGES.NULL_OPTIONS_PARAMETER);
    }

    if (activeEvents !== undefined) {
      optionsImage.activeEvents = activeEvents;
    }

    optionsImage.correlationId = optionsImage.correlationId ?? id;
    const container = optionsImage.container ?? image.parentElement ?? undefined;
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

        this.observeCanvasResize(id, optionsImage);
      } else {
        throw new TypeError(INTEROP_ERROR_MESSAGES.unsupportedElementType(image));
      }
    } catch (error) {
      this.destroy(id);
      console.error(error);
      throw error;
    }
  }

  destroy(id: CropperId): void {
    const instance = this.deps.state.instances.get(id);

    this.disconnectResizeObserver(id);
    this.deps.unregisterEvents(id);

    if (instance) {
      instance.destroy();
      this.deps.state.instances.delete(id);
    }

    this.deps.state.instanceOptions.delete(id);
    this.deps.state.zoomLimits.delete(id);
    this.deps.state.zoomEventRatios.delete(id);
    this.deps.state.selectionLimits.delete(id);
    this.deps.state.selectionIndexLimits.delete(id);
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

  private observeCanvasResize(
    id: CropperId,
    options: DataOptionsTypes.Data.CropperExtendedOptions,
  ): void {
    if (options.responsive === false) {
      return;
    }

    const parts = this.tryGetCropperParts(id);

    if (!parts) {
      return;
    }

    const cleanup = observeCanvasElementResize(parts.canvas, () => {
      const currentParts = this.tryGetCropperParts(id);

      if (!currentParts) {
        return undefined;
      }

      const runSuspended = this.deps.runWithImageRestrictSuspended;

      return {
        canvas: currentParts.canvas,
        image: currentParts.image,
        selections: getCropperSelections(currentParts.instance),
        runRescale: runSuspended ? (rescale) => runSuspended(id, rescale) : undefined,
      };
    });

    if (cleanup) {
      this.deps.state.resizeCleanups.set(id, cleanup);
    }
  }

  private disconnectResizeObserver(id: CropperId): void {
    const cleanup = this.deps.state.resizeCleanups.get(id);

    if (cleanup) {
      cleanup();
      this.deps.state.resizeCleanups.delete(id);
    }
  }

  private static getActiveSelection(instance: Cropper): CropperSelection | null {
    const selections = getCropperSelections(instance);

    return selections.find((selection) => selection.active) ?? instance.getCropperSelection();
  }
}
