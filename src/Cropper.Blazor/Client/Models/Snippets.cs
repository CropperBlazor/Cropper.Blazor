namespace Cropper.Blazor.Client.Models
{
    // this is needed for the copy-to-clipboard feature
    public static partial class Snippets
    {
        public static string GetCode(string component, string? tab = null) =>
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
                _ => GetGeneratedCode(component, tab)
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

        public const string BackgroundCropRoundImage_Script = @"// CropRoundImageCustomJsExample.razor.js (colocated Blazor ES module)
export function getEllipseImageObjectUrlInBackground(sourceCanvas, dotNetImageReceiverRef, maximumReceiveChunkSize) {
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
}";

        public const string BackgroundCropPolygonImage_Script = @"// CropPolygonImageCustomJsExample.razor.js (colocated Blazor ES module)
export function getPolygonImageObjectUrlInBackground(sourceCanvas, path, dotNetImageReceiverRef, maximumReceiveChunkSize) {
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
}";

        public const string CanvasCropperComponentType_Script = @"// CanvasCropperComponentTypeExample.razor.js (colocated Blazor ES module)
export function fillCanvasWithRandomColors(canvas) {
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
}";
    }
}
