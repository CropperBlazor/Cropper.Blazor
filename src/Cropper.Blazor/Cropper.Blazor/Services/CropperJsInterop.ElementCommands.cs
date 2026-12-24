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
        public ValueTask ElementAddStylesAsync(
            ElementReference element,
            [NotNull] string styles,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ElementAddStyles,
                cancellationToken,
                element,
                styles);
        }

        /// <inheritdoc />
        public ValueTask ElementNextTickAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ElementNextTick,
                cancellationToken,
                element);
        }

        /// <inheritdoc />
        public ValueTask SubscribeElementEventAsync<TReceiver>(
            ElementReference element,
            [NotNull] string eventType,
            [NotNull] DotNetObjectReference<TReceiver> dotNetRef,
            [NotNull] string methodName,
            CancellationToken cancellationToken = default)
            where TReceiver : class
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SubscribeElementEvent,
                cancellationToken,
                element,
                eventType,
                dotNetRef,
                methodName);
        }

        /// <inheritdoc />
        public ValueTask UnsubscribeElementEventsAsync(
            ElementReference element,
            string? eventType = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.UnsubscribeElementEvent,
                cancellationToken,
                element,
                eventType);
        }

        /// <inheritdoc />
        public ValueTask CanvasElementObserveResizeAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.CanvasElementObserveResize,
                cancellationToken,
                element);
        }

        /// <inheritdoc />
        public ValueTask CanvasElementUnobserveResizeAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.CanvasElementUnobserveResize,
                cancellationToken,
                element);
        }

        /// <inheritdoc />
        public ValueTask CanvasElementSetActionAsync(
            ElementReference element,
            CropperAction action,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.CanvasElementSetAction,
                cancellationToken,
                element,
                action.ToEnumString());
        }

        /// <inheritdoc />
        public ValueTask CanvasElementToCanvasInBackgroundAsync(
            ElementReference element,
            GetCroppedCanvasOptions? options,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.CanvasElementToCanvasInBackground,
                cancellationToken,
                element,
                options,
                croppedCanvasReceiverReference);
        }

        /// <inheritdoc />
        public ValueTask CanvasElementToObjectUrlInBackgroundAsync(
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
                CropperJsInteropMethods.CanvasElementToObjectUrlInBackground,
                cancellationToken,
                element,
                options,
                imageReceiverReference,
                type,
                quality,
                effectiveMaximumReceiveChunkSize);
        }

        /// <inheritdoc />
        public ValueTask ImageElementReadyAsync(
            ElementReference imageElement,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementReady,
                cancellationToken,
                imageElement);
        }

        /// <inheritdoc />
        public ValueTask ImageElementCenterAsync(
            ElementReference element,
            string? size = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementCenter,
                cancellationToken,
                element,
                size);
        }

        /// <inheritdoc />
        public ValueTask ImageElementMoveAsync(
            ElementReference element,
            decimal offsetX,
            decimal? offsetY = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementMove,
                cancellationToken,
                element,
                offsetX,
                offsetY);
        }

        /// <inheritdoc />
        public ValueTask ImageElementMoveToAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementMoveTo,
                cancellationToken,
                element,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask ImageElementRotateAsync(
            ElementReference element,
            string angle,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementRotate,
                cancellationToken,
                element,
                angle,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask ImageElementZoomAsync(
            ElementReference element,
            decimal scale,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementZoom,
                cancellationToken,
                element,
                scale,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask ImageElementScaleAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementScale,
                cancellationToken,
                element,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask ImageElementSkewAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementSkew,
                cancellationToken,
                element,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask ImageElementTranslateAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementTranslate,
                cancellationToken,
                element,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask ImageElementTransformAsync(
            ElementReference element,
            double a,
            double b,
            double c,
            double d,
            double e,
            double f,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementTransform,
                cancellationToken,
                element,
                a,
                b,
                c,
                d,
                e,
                f);
        }

        /// <inheritdoc />
        public ValueTask ImageElementSetTransformAsync(
            ElementReference element,
            double[] matrix,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementSetTransform,
                cancellationToken,
                element,
                matrix);
        }

        /// <inheritdoc />
        public ValueTask<double[]> ImageElementGetTransformAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleAsync<double[]>(
                CropperJsInteropMethods.ImageElementGetTransform,
                cancellationToken,
                element);
        }

        /// <inheritdoc />
        public ValueTask ImageElementResetTransformAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ImageElementResetTransform,
                cancellationToken,
                element);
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
        public ValueTask ShadeElementChangeAsync(
            ElementReference element,
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ShadeElementChange,
                cancellationToken,
                element,
                x,
                y,
                width,
                height);
        }

        /// <inheritdoc />
        public ValueTask ShadeElementResetAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ShadeElementReset,
                cancellationToken,
                element);
        }

        /// <inheritdoc />
        public ValueTask ShadeElementRenderAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ShadeElementRender,
                cancellationToken,
                element);
        }
    }
}
