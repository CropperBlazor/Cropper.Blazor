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
    public sealed partial class CropperJsInterop
    {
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
        public ValueTask CanvasElementToDataInBackgroundAsync(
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
                CropperJsInteropMethods.CanvasElementToDataInBackground,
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
