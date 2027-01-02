using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Services
{
    public partial class CropperJsInterop
    {
        /// <inheritdoc />
        public ValueTask<CanvasData> GetCanvasDataAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleAsync<CanvasData>(
                CropperJsInteropMethods.GetCanvasData,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask<ContainerData> GetContainerDataAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleAsync<ContainerData>(
                CropperJsInteropMethods.GetContainerData,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask<CropBoxData> GetCropBoxDataAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleAsync<CropBoxData>(
                CropperJsInteropMethods.GetCropBoxData,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask GetCanvasInBackgroundAsync(
            Guid cropperComponentId,
            GetCroppedCanvasOptions? getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.GetCanvasInBackground,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                croppedCanvasReceiverReference);
        }

        /// <inheritdoc />
        public ValueTask GetCroppedCanvasInBackgroundAsync(
            Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.GetCroppedCanvasInBackground,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                croppedCanvasReceiverReference);
        }

        /// <inheritdoc />
        public ValueTask GetSelectionCanvasInBackgroundAsync(
            Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.GetSelectionCanvasInBackground,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                croppedCanvasReceiverReference);
        }

        /// <inheritdoc />
        public ValueTask GetSelectionCanvasByIndexInBackgroundAsync(
            Guid cropperComponentId,
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.GetSelectionCanvasByIndexInBackground,
                cancellationToken,
                cropperComponentId,
                selectionIndex,
                getCroppedCanvasOptions,
                croppedCanvasReceiverReference);
        }

        /// <inheritdoc />
        public ValueTask GetCanvasDataInBackgroundAsync(
            [NotNull] IJSObjectReference canvasReference,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float quality,
            int? maximumReceiveChunkSize,
            CancellationToken cancellationToken = default)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SendCanvasInChunks,
                cancellationToken,
                canvasReference,
                imageReceiverReference,
                type,
                quality,
                effectiveMaximumReceiveChunkSize);
        }

        /// <inheritdoc />
        public ValueTask GetCanvasObjectUrlInBackgroundAsync(
            [NotNull] IJSObjectReference canvasReference,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float quality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SendCanvasObjectUrlInBackground,
                cancellationToken,
                canvasReference,
                imageReceiverReference,
                type,
                quality,
                effectiveMaximumReceiveChunkSize);
        }

        /// <inheritdoc />
        public ValueTask GetFullCanvasObjectUrlInBackgroundAsync(
            Guid cropperComponentId,
            GetCroppedCanvasOptions? getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float quality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SendFullCanvasObjectUrlInBackground,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                imageReceiverReference,
                type,
                quality,
                effectiveMaximumReceiveChunkSize);
        }

        /// <inheritdoc />
        public ValueTask<CropperData> GetDataAsync(
            Guid cropperComponentId,
            bool rounded,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleAsync<CropperData>(
                CropperJsInteropMethods.GetData,
                cancellationToken,
                cropperComponentId,
                rounded);
        }

        /// <inheritdoc />
        public ValueTask<ImageData> GetImageDataAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleAsync<ImageData>(
                CropperJsInteropMethods.GetImageData,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask GetCroppedCanvasDataInBackgroundAsync(
            Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float quality,
            int? maximumReceiveChunkSize,
            CancellationToken cancellationToken = default)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SendImageInChunks,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                imageReceiverReference,
                type,
                quality,
                effectiveMaximumReceiveChunkSize);
        }

        /// <inheritdoc />
        public ValueTask GetCroppedCanvasObjectUrlInBackgroundAsync(
            Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float quality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SendCroppedCanvasObjectUrlInBackground,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                imageReceiverReference,
                type,
                quality,
                effectiveMaximumReceiveChunkSize);
        }

        /// <inheritdoc />
        public ValueTask GetSelectionCanvasObjectUrlInBackgroundAsync(
            Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float quality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SendSelectionCanvasObjectUrlInBackground,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                imageReceiverReference,
                type,
                quality,
                effectiveMaximumReceiveChunkSize);
        }

        /// <inheritdoc />
        public ValueTask GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
            Guid cropperComponentId,
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float quality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SendSelectionCanvasObjectUrlByIndexInBackground,
                cancellationToken,
                cropperComponentId,
                selectionIndex,
                getCroppedCanvasOptions,
                imageReceiverReference,
                type,
                quality,
                effectiveMaximumReceiveChunkSize);
        }
    }
}
