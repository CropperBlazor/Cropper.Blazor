namespace Cropper.Blazor.Client.Models
{
    // this is needed for the copy-to-clipboard feature
    public static partial class Snippets
    {
        public static string GetCode(string component) =>
            (component switch
            {
                nameof(InstallScriptManual) => InstallScriptManual,
                nameof(InstallServicesManual) => InstallServicesManual,
                nameof(InstallServicesOverrideInternal) => InstallServicesOverrideInternal,
                nameof(InstallServicesOverrideGlobal) => InstallServicesOverrideGlobal,
                nameof(InstallServicesOverrideBaseUri) => InstallServicesOverrideBaseUri,
                nameof(InstallServicesForBlazorServerManual) => InstallServicesForBlazorServerManual,
                nameof(MinMaxZoomRatio_Script) => MinMaxZoomRatio_Script,
                nameof(BackgroundCropRoundImage_Script) => BackgroundCropRoundImage_Script,
                nameof(BackgroundCropPolygonImage_Script) => BackgroundCropPolygonImage_Script,
                nameof(CanvasCropperComponentType_Script) => CanvasCropperComponentType_Script,
                nameof(AllViewModes_Script) => AllViewModes_Script,
                _ => GetGeneratedCode(component)
            }) ?? $"Snippet for component '{component}' not found!";

        public const string InstallScriptManual = @"<script src=""_content/Cropper.Blazor/cropper.min.js""></script>";

        public const string InstallServicesManual = @"
            using Cropper.Blazor.Extensions;

            builder.Services.AddCropper();
            ";

        public const string InstallServicesOverrideInternal = @"
            using Cropper.Blazor.Extensions;
            using Cropper.Blazor.ModuleOptions;

            builder.Services.AddCropper(new CropperJsInteropOptions()
            {
                DefaultInternalPathToCropperModule = ""{YourPath}/_content/Cropper.Blazor/cropperJsInterop.min.js""
            });
            ";

        public const string InstallServicesOverrideGlobal = @"
            using Cropper.Blazor.Extensions;
            using Cropper.Blazor.ModuleOptions;

            builder.Services.AddCropper(new CropperJsInteropOptions()
            {
                IsActiveGlobalPath = true,
                GlobalPathToCropperModule = ""{StartUrlWithPath}/_content/Cropper.Blazor/cropperJsInterop.min.js""
            });
            ";

        public const string InstallServicesOverrideBaseUri = @"
            using Cropper.Blazor.Extensions;
            using Cropper.Blazor.ModuleOptions;

            builder.Services.AddCropper(new CropperJsInteropOptions()
            {
                IsActiveBaseUri = true
            });
            ";

        public const string InstallServicesForBlazorServerManual = @"
            using Cropper.Blazor.Extensions;

            builder.Services.AddServerSideBlazor()
                .AddHubOptions(options =>
                {
                    options.MaximumReceiveMessageSize = 32 * 1024 * 100;
                });

            app.MapBlazorHub();
            ";

        public const string MinMaxZoomRatio_Script = @"
            await cropperComponent.SetZoomLimitsAsync(minZoomRatio, maxZoomRatio);
            ";

        public const string BackgroundCropRoundImage_Script = @"<script>
window.getEllipseImageObjectUrlInBackground = (sourceCanvas, dotNetImageReceiverRef, maximumReceiveChunkSize) => {
    setTimeout(() => {
        try {
            const newCanvas = document.createElement('canvas');
            const ctxCanvas = newCanvas.getContext('2d');
            if (!ctxCanvas) {
                throw new Error('Failed to acquire 2D canvas rendering context.');
            }

            const widthCanvas = sourceCanvas.width;
            const heightCanvas = sourceCanvas.height;

            newCanvas.width = widthCanvas;
            newCanvas.height = heightCanvas;
            ctxCanvas.imageSmoothingEnabled = true;

            // Draw the source image
            ctxCanvas.drawImage(sourceCanvas, 0, 0, widthCanvas, heightCanvas);

            // Clip to ellipse
            ctxCanvas.globalCompositeOperation = 'destination-in';
            ctxCanvas.beginPath();
            ctxCanvas.ellipse(widthCanvas / 2, heightCanvas / 2, widthCanvas / 2, heightCanvas / 2, 0, 0, 2 * Math.PI, true);
            ctxCanvas.fill();

            // Encode to Blob and deliver only a zero-copy blob: Object URL in 1 round-trip
            newCanvas.toBlob(async (blob) => {
                try {
                    if (!(blob instanceof Blob)) {
                        throw new TypeError('Failed to create image Blob from canvas.');
                    }

                    const objectUrl = URL.createObjectURL(blob);
                    try {
                        const accepted = await window.cropperUrlImageHelper.sendTextToImageReceiver(
                            objectUrl,
                            dotNetImageReceiverRef,
                            maximumReceiveChunkSize);
                        if (!accepted) {
                            URL.revokeObjectURL(objectUrl);
                        }
                    } catch (sendError) {
                        URL.revokeObjectURL(objectUrl);
                        throw sendError;
                    }
                } catch (error) {
                    const message = error instanceof Error ? error.message : String(error);
                    await dotNetImageReceiverRef.invokeMethodAsync('HandleImageProcessingError', message).catch(() => undefined);
                }
            }, 'image/png', 1);
        } catch (error) {
            const message = error instanceof Error ? error.message : String(error);
            void dotNetImageReceiverRef.invokeMethodAsync('HandleImageProcessingError', message).catch(() => undefined);
        }
    }, 0);
};
</script>";

        public const string BackgroundCropPolygonImage_Script = @"<script>
window.getPolygonImageObjectUrlInBackground = (sourceCanvas, path, dotNetImageReceiverRef, maximumReceiveChunkSize) => {
    setTimeout(() => {
        try {
            const createdCanvas = document.createElement('canvas');
            const contextCanvas = createdCanvas.getContext('2d');
            if (!contextCanvas) {
                throw new Error('Failed to acquire 2D canvas rendering context.');
            }

            const widthCanvas = sourceCanvas.width;
            const heightCanvas = sourceCanvas.height;

            createdCanvas.width = widthCanvas;
            createdCanvas.height = heightCanvas;
            contextCanvas.imageSmoothingEnabled = true;
            contextCanvas.drawImage(sourceCanvas, 0, 0, widthCanvas, heightCanvas);
            contextCanvas.globalCompositeOperation = 'destination-in';

            contextCanvas.beginPath();
            contextCanvas.moveTo(path[0] * widthCanvas / 100, path[1] * heightCanvas / 100);
            for (let i = 2; i < path.length; i += 2) {
                contextCanvas.lineTo(path[i] * widthCanvas / 100, path[i + 1] * heightCanvas / 100);
            }
            contextCanvas.closePath();
            contextCanvas.fill();

            // Encode to Blob and deliver only a zero-copy blob: Object URL in 1 round-trip
            createdCanvas.toBlob(async (blob) => {
                try {
                    if (!(blob instanceof Blob)) {
                        throw new TypeError('Failed to create image Blob from canvas.');
                    }

                    const objectUrl = URL.createObjectURL(blob);
                    try {
                        const accepted = await window.cropperUrlImageHelper.sendTextToImageReceiver(
                            objectUrl,
                            dotNetImageReceiverRef,
                            maximumReceiveChunkSize);
                        if (!accepted) {
                            URL.revokeObjectURL(objectUrl);
                        }
                    } catch (sendError) {
                        URL.revokeObjectURL(objectUrl);
                        throw sendError;
                    }
                } catch (error) {
                    const message = error instanceof Error ? error.message : String(error);
                    await dotNetImageReceiverRef.invokeMethodAsync('HandleImageProcessingError', message).catch(() => undefined);
                }
            }, 'image/png', 1);
        } catch (error) {
            const message = error instanceof Error ? error.message : String(error);
            void dotNetImageReceiverRef.invokeMethodAsync('HandleImageProcessingError', message).catch(() => undefined);
        }
    }, 0);
};
</script>";

        public const string CanvasCropperComponentType_Script = @"<script>
window.fillCanvasWithRandomColors = (canvas) => {
    if (!canvas) return;

    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const width = canvas.width;
    const height = canvas.height;
    const imageData = ctx.createImageData(width, height);
    const data = imageData.data;

    for (let i = 0; i < data.length; i += 4) {
        data[i] = Math.random() * 255;
        data[i + 1] = Math.random() * 255;
        data[i + 2] = Math.random() * 255;
        data[i + 3] = 255;
    }

    ctx.putImageData(imageData, 0, 0);
};
</script>";

        public const string AllViewModes_Script = @"<script>
window.cropperViewMode = (() => {
  const stateByContainer = new WeakMap();

  function attach(container, mode) {
    if (!container) return;

    const previousMode = stateByContainer.get(container)?.mode ?? 0;
    detach(container);

    const state = {
      mode: Number(mode) || 0,
      limitingSelection: false,
      applyingMode: false,
      rafId: null
    };

    state.onElementChange = (event) => handleElementChange(container, state, event);
    state.onImageTransform = (event) => limitAfterImageTransform(container, state, event);

    // Delegate on container so listeners survive cropper re-init and multi-selection creation
    container.addEventListener('change', state.onElementChange, true);
    container.addEventListener('transform', state.onImageTransform, true);
    stateByContainer.set(container, state);

    applyModeNow(container, state, previousMode);
  }

  function detach(container) {
    const state = stateByContainer.get(container);
    if (!state) return;

    if (state.rafId !== null) {
      cancelAnimationFrame(state.rafId);
      state.rafId = null;
    }

    container.removeEventListener('change', state.onElementChange, true);
    container.removeEventListener('transform', state.onImageTransform, true);
    stateByContainer.delete(container);
  }

  function scheduleClampAllSelections(container, state) {
    if (state.mode < 1 || state.rafId !== null) return;

    state.rafId = requestAnimationFrame(() => {
      state.rafId = null;
      clampAllSelections(container, state);
    });
  }

  function applyImageConstraints(container, state, previousMode, image) {
    state.applyingMode = true;
    try {
      // Configure native Cropper.js v2 fit and inset constraints on <cropper-image>
      if (state.mode === 0 || state.mode === 1) {
        if (previousMode >= 2) {
          image.minFit = '';
          image.maxFit = '';
          image.minInset = 'auto';
          image.maxInset = 'auto';
          if (typeof image.$center === 'function') {
            image.$center('contain');
          }
        }
      } else if (state.mode === 2) {
        image.minFit = 'contain';
        image.maxFit = '';
        image.minInset = 'auto';
        image.maxInset = 'auto';
        if (typeof image.$center === 'function') {
          image.$center('contain');
        }
      } else if (state.mode >= 3) {
        image.minFit = 'cover';
        image.maxFit = '';
        image.minInset = 'auto';
        image.maxInset = '0';
        if (typeof image.$center === 'function') {
          image.$center('cover');
        }
      }
    } finally {
      state.applyingMode = false;
    }

    if (state.mode >= 1) {
      clampAllSelections(container, state);
      scheduleClampAllSelections(container, state);
    }
  }

  function applyModeNow(container, state, previousMode) {
    const canvas = container.querySelector('cropper-canvas');
    const image = container.querySelector('cropper-image');
    if (!canvas || !image) return;

    if (image.$isReady === false && typeof image.$ready === 'function') {
      image.$ready(() => {
        if (stateByContainer.get(container) === state) {
          applyImageConstraints(container, state, previousMode, image);
        }
      }).catch(() => undefined);
      return;
    }

    applyImageConstraints(container, state, previousMode, image);
  }

  function getAllowedBounds(container, mode) {
    const canvas = container.querySelector('cropper-canvas');
    const image = container.querySelector('cropper-image');
    if (!canvas) return null;

    const canvasRect = canvas.getBoundingClientRect();
    if (canvasRect.width <= 0 || canvasRect.height <= 0) return null;

    if (mode >= 3 || !image) {
      return { canvasRect, bounds: canvasRect };
    }

    const imageRect = image.getBoundingClientRect();
    if (imageRect.width <= 0 || imageRect.height <= 0) {
      return { canvasRect, bounds: canvasRect };
    }

    const left = Math.max(canvasRect.left, imageRect.left);
    const top = Math.max(canvasRect.top, imageRect.top);
    const right = Math.min(canvasRect.right, imageRect.right);
    const bottom = Math.min(canvasRect.bottom, imageRect.bottom);

    if (right - left <= 1 || bottom - top <= 1) {
      return { canvasRect, bounds: canvasRect };
    }

    return {
      canvasRect,
      bounds: { left, top, right, bottom, width: right - left, height: bottom - top }
    };
  }

  function clampAllSelections(container, state) {
    if (state.mode < 1 || state.limitingSelection) return;

    const info = getAllowedBounds(container, state.mode);
    if (!info) return;

    container.querySelectorAll('cropper-selection').forEach((selection) => {
      if (selection.hidden || !selection.width || !selection.height) return;

      const proposed = {
        left: info.canvasRect.left + selection.x,
        top: info.canvasRect.top + selection.y,
        width: selection.width,
        height: selection.height
      };
      const clamped = limitRectToBounds(proposed, info.bounds, info.canvasRect, selection.aspectRatio);
      if (!clamped) return;

      state.limitingSelection = true;
      try {
        selection.$change(clamped.x, clamped.y, clamped.width, clamped.height);
      } finally {
        state.limitingSelection = false;
      }
    });
  }

  function handleElementChange(container, state, event) {
    if (state.mode < 1) return;

    const target = event.target;
    if (!target) return;

    if (target.localName === 'cropper-selection') {
      limitSelection(container, state, event);
    } else if (target.localName === 'cropper-image') {
      limitImage(container, state, event);
    }
  }

  function limitImage(container, state, event) {
    if (state.mode < 1 || state.applyingMode || state.limitingSelection) return;

    const detail = event.detail;
    if (
      !detail ||
      typeof detail.x !== 'number' ||
      typeof detail.y !== 'number' ||
      typeof detail.width !== 'number' ||
      typeof detail.height !== 'number' ||
      detail.width <= 0 ||
      detail.height <= 0
    ) {
      return;
    }

    const imgLeft = detail.x;
    const imgTop = detail.y;
    const imgRight = detail.x + detail.width;
    const imgBottom = detail.y + detail.height;
    const tolerance = 0.5;

    const selections = container.querySelectorAll('cropper-selection');
    for (const selection of selections) {
      if (selection.hidden || selection.width <= 0 || selection.height <= 0) continue;

      const selLeft = selection.x;
      const selTop = selection.y;
      const selRight = selection.x + selection.width;
      const selBottom = selection.y + selection.height;

      if (
        imgLeft > selLeft + tolerance ||
        imgTop > selTop + tolerance ||
        imgRight < selRight - tolerance ||
        imgBottom < selBottom - tolerance
      ) {
        event.preventDefault();
        return;
      }
    }
  }

  function limitSelection(container, state, event) {
    if (state.mode < 1 || state.limitingSelection) return;

    const selection = event.target;
    if (!selection || selection.localName !== 'cropper-selection') return;

    const info = getAllowedBounds(container, state.mode);
    if (!info) return;

    const detail = event.detail;
    const x = typeof detail?.x === 'number' ? detail.x : selection.x;
    const y = typeof detail?.y === 'number' ? detail.y : selection.y;
    const width = typeof detail?.width === 'number' ? detail.width : selection.width;
    const height = typeof detail?.height === 'number' ? detail.height : selection.height;

    if (width <= 0 || height <= 0) return;

    const proposed = {
      left: info.canvasRect.left + x,
      top: info.canvasRect.top + y,
      width,
      height
    };
    const clamped = limitRectToBounds(proposed, info.bounds, info.canvasRect, selection.aspectRatio);
    if (!clamped) return;

    event.preventDefault();
    state.limitingSelection = true;
    try {
      selection.$change(clamped.x, clamped.y, clamped.width, clamped.height);
    } finally {
      state.limitingSelection = false;
    }
  }

  function limitAfterImageTransform(container, state, event) {
    if (state.mode < 1 || state.applyingMode) return;

    const image = event.target;
    if (!image || image.localName !== 'cropper-image') return;

    scheduleClampAllSelections(container, state);
  }

  function limitRectToBounds(rect, bounds, canvasRect, aspectRatio) {
    let width = Math.min(rect.width, bounds.width);
    let height = Math.min(rect.height, bounds.height);

    if (Number.isFinite(aspectRatio) && aspectRatio > 0 && width > 0 && height > 0) {
      if (width / height > aspectRatio) {
        width = height * aspectRatio;
      } else {
        height = width / aspectRatio;
      }

      if (width > bounds.width) {
        width = bounds.width;
        height = width / aspectRatio;
      }

      if (height > bounds.height) {
        height = bounds.height;
        width = height * aspectRatio;
      }
    }

    const left = Math.min(Math.max(rect.left, bounds.left), bounds.right - width);
    const top = Math.min(Math.max(rect.top, bounds.top), bounds.bottom - height);

    if (
      Math.abs(left - rect.left) < 0.5 &&
      Math.abs(top - rect.top) < 0.5 &&
      Math.abs(width - rect.width) < 0.5 &&
      Math.abs(height - rect.height) < 0.5
    ) {
      return null;
    }

    return {
      x: left - canvasRect.left,
      y: top - canvasRect.top,
      width,
      height
    };
  }

  return { attach, detach };
})();
</script>";
    }
}
