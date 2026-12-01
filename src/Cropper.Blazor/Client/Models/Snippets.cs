using System.Reflection;

namespace Cropper.Blazor.Client.Models
{
    // this is needed for the copy-to-clipboard feature
    public static partial class Snippets
    {
        public static string GetCode(string component)
        {
            FieldInfo? field = typeof(Snippets).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.GetField)
                .FirstOrDefault(f => f.Name == component);

            if (field == null)
            {
                return $"Snippet for component '{component}' not found!";
            }

            return (string?)field.GetValue(null) ?? string.Empty;
        }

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
            await JSRuntime.InvokeVoidAsync(""cropper.setZoomLimits"", cropperComponent.CropperComponentId, minZoomRatio, maxZoomRatio);
            ";

        public const string BackgroundCropRoundImage_Script = @"<script>
window.getEllipseImageInBackground = (sourceCanvas, dotNetImageReceiverRef, maximumReceiveChunkSize) => {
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

            // Convert to blob and stream in chunks
            newCanvas.toBlob(async (blob) => {
                try {
                    if (!(blob instanceof Blob)) {
                        throw new TypeError('Failed to create image Blob from canvas.');
                    }
                    await window.cropper.readBlobInChunks(blob, dotNetImageReceiverRef, maximumReceiveChunkSize);
                } catch (error) {
                    const message = error instanceof Error ? error.message : String(error);
                    await dotNetImageReceiverRef.invokeMethodAsync('HandleImageProcessingError', message);
                }
            }, 'image/png', 1);
        } catch (error) {
            const message = error instanceof Error ? error.message : String(error);
            void dotNetImageReceiverRef.invokeMethodAsync('HandleImageProcessingError', message);
        }
    }, 0);
};
</script>";

        public const string BackgroundCropPolygonImage_Script = @"<script>
window.getPolygonImageInBackground = (sourceCanvas, path, dotNetImageReceiverRef, maximumReceiveChunkSize) => {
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

            // Convert to blob and stream in chunks
            createdCanvas.toBlob(async (blob) => {
                try {
                    if (!(blob instanceof Blob)) {
                        throw new TypeError('Failed to create image Blob from canvas.');
                    }
                    await window.cropper.readBlobInChunks(blob, dotNetImageReceiverRef, maximumReceiveChunkSize);
                } catch (error) {
                    const message = error instanceof Error ? error.message : String(error);
                    await dotNetImageReceiverRef.invokeMethodAsync('HandleImageProcessingError', message);
                }
            }, 'image/png', 1);
        } catch (error) {
            const message = error instanceof Error ? error.message : String(error);
            void dotNetImageReceiverRef.invokeMethodAsync('HandleImageProcessingError', message);
        }
    }, 0);
};
</script>";

        public const string CanvasCropperComponentType_Script = @"<script>
window.fillCanvasWithRandomColors = (canvas) => {
    if (!canvas) return;

    const ctx = canvas.getContext('2d');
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
    }
}
