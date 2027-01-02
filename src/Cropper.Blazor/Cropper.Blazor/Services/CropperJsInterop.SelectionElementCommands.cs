using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Services
{
    public partial class CropperJsInterop
    {
        /// <inheritdoc />
        public ValueTask SelectionElementMoveAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementMove,
                cancellationToken,
                element,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask SelectionElementCenterAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementCenter,
                cancellationToken,
                element);
        }

        /// <inheritdoc />
        public ValueTask SelectionElementMoveToAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementMoveTo,
                cancellationToken,
                element,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask SelectionElementResizeAsync(
            ElementReference element,
            CropperAction action,
            decimal? offsetX = null,
            decimal? offsetY = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementResize,
                cancellationToken,
                element,
                action.ToEnumString(),
                offsetX,
                offsetY,
                aspectRatio);
        }

        /// <inheritdoc />
        public ValueTask SelectionElementZoomAsync(
            ElementReference element,
            decimal scale,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementZoom,
                cancellationToken,
                element,
                scale,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask SelectionElementChangeAsync(
            ElementReference element,
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementChange,
                cancellationToken,
                element,
                x,
                y,
                width,
                height,
                aspectRatio);
        }

        /// <inheritdoc />
        public ValueTask SelectionElementResetAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementReset,
                cancellationToken,
                element);
        }

        /// <inheritdoc />
        public ValueTask SelectionElementClearAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementClear,
                cancellationToken,
                element);
        }

        /// <inheritdoc />
        public ValueTask SelectionElementRenderAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementRender,
                cancellationToken,
                element);
        }

        /// <inheritdoc />
        public ValueTask SelectionElementToCanvasInBackgroundAsync(
            ElementReference element,
            GetCroppedCanvasOptions? options,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementToCanvasInBackground,
                cancellationToken,
                element,
                options,
                croppedCanvasReceiverReference);
        }

        /// <inheritdoc />
        public ValueTask SelectionElementToObjectUrlInBackgroundAsync(
            ElementReference element,
            GetCroppedCanvasOptions? options,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementToObjectUrlInBackground,
                cancellationToken,
                element,
                options,
                imageReceiverReference,
                type,
                quality,
                effectiveMaximumReceiveChunkSize);
        }

        /// <inheritdoc />
        public ValueTask SelectionElementToDataInBackgroundAsync(
            ElementReference element,
            GetCroppedCanvasOptions? options,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SelectionElementToDataInBackground,
                cancellationToken,
                element,
                options,
                imageReceiverReference,
                type,
                quality,
                effectiveMaximumReceiveChunkSize);
        }
    }
}

