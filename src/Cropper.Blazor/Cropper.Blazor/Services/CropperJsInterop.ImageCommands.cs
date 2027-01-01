using System;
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
        public ValueTask MoveAsync(
            Guid cropperComponentId,
            decimal offsetX,
            decimal? offsetY = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Move,
                cancellationToken,
                cropperComponentId,
                offsetX,
                offsetY);
        }

        /// <inheritdoc />
        public ValueTask MoveToAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.MoveTo,
                cancellationToken,
                cropperComponentId,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask CenterAsync(
            Guid cropperComponentId,
            string? size = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Center,
                cancellationToken,
                cropperComponentId,
                size);
        }

        /// <inheritdoc />
        public ValueTask CenterAsync(
            Guid cropperComponentId,
            CropperImageFit size,
            CancellationToken cancellationToken = default)
        {
            return CenterAsync(cropperComponentId, size.ToEnumString()!, cancellationToken);
        }

        /// <inheritdoc />
        public ValueTask SkewAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Skew,
                cancellationToken,
                cropperComponentId,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask TranslateAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Translate,
                cancellationToken,
                cropperComponentId,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask TransformAsync(
            Guid cropperComponentId,
            decimal a,
            decimal b,
            decimal c,
            decimal d,
            decimal e,
            decimal f,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Transform,
                cancellationToken,
                cropperComponentId,
                a,
                b,
                c,
                d,
                e,
                f);
        }

        /// <inheritdoc />
        public ValueTask SetTransformAsync(
            Guid cropperComponentId,
            decimal[] matrix,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateTransformMatrix(matrix);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetTransform,
                cancellationToken,
                cropperComponentId,
                matrix);
        }

        /// <inheritdoc />
        public ValueTask<decimal[]> GetTransformAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleAsync<decimal[]>(
                CropperJsInteropMethods.GetTransform,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask ResetTransformAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ResetTransform,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask SetZoomLimitsAsync(
            Guid cropperComponentId,
            decimal? minRatio = null,
            decimal? maxRatio = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetZoomLimits,
                cancellationToken,
                cropperComponentId,
                minRatio,
                maxRatio);
        }

        /// <inheritdoc />
        public ValueTask ReplaceAsync(
            Guid cropperComponentId,
            string url,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Replace,
                cancellationToken,
                cropperComponentId,
                url);
        }

        /// <inheritdoc />
        public ValueTask ReplaceImageInBackgroundAsync(
            Guid cropperComponentId,
            [NotNull] DotNetStreamReference imageStream,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            if (revokePreviousBlobUrl)
            {
                return InvokeModuleVoidAsync(
                    CropperJsInteropMethods.ReplaceImageInBackground,
                    cancellationToken,
                    cropperComponentId,
                    imageStream,
                    imageReceiverReference,
                    effectiveMaximumReceiveChunkSize,
                    revokePreviousBlobUrl);
            }

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ReplaceImageInBackground,
                cancellationToken,
                cropperComponentId,
                imageStream,
                imageReceiverReference,
                effectiveMaximumReceiveChunkSize);
        }

        /// <inheritdoc />
        public ValueTask ReplaceImageFromInputElementInBackgroundAsync(
            Guid cropperComponentId,
            ElementReference inputFileElement,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            int fileIndex = CropperInteropDefaults.DefaultFileIndex,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false)
        {
            if (fileIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fileIndex), CropperErrorMessages.InvalidFileIndex);
            }

            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            if (revokePreviousBlobUrl)
            {
                return InvokeModuleVoidAsync(
                    CropperJsInteropMethods.ReplaceImageFromInputElementInBackground,
                    cancellationToken,
                    cropperComponentId,
                    inputFileElement,
                    imageReceiverReference,
                    fileIndex,
                    effectiveMaximumReceiveChunkSize,
                    revokePreviousBlobUrl);
            }

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ReplaceImageFromInputElementInBackground,
                cancellationToken,
                cropperComponentId,
                inputFileElement,
                imageReceiverReference,
                fileIndex,
                effectiveMaximumReceiveChunkSize);
        }

        /// <inheritdoc />
        public ValueTask RotateAsync(
            Guid cropperComponentId,
            decimal degree,
            CancellationToken cancellationToken = default,
            decimal? x = null,
            decimal? y = null)
        {
            return InvokeWithOptionalPivotAsync(
                CropperJsInteropMethods.Rotate,
                cropperComponentId,
                degree,
                x,
                y,
                cancellationToken);
        }

        /// <inheritdoc />
        public ValueTask RotateToAsync(
            Guid cropperComponentId,
            decimal degree,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.RotateTo,
                cancellationToken,
                cropperComponentId,
                degree);
        }

        /// <inheritdoc />
        public ValueTask ScaleAsync(
            Guid cropperComponentId,
            decimal scaleX,
            decimal? scaleY = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Scale,
                cancellationToken,
                cropperComponentId,
                scaleX,
                scaleY);
        }

        /// <inheritdoc />
        public ValueTask ScaleXAsync(
            Guid cropperComponentId,
            decimal scaleX,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ScaleX,
                cancellationToken,
                cropperComponentId,
                scaleX);
        }

        /// <inheritdoc />
        public ValueTask ScaleYAsync(
            Guid cropperComponentId,
            decimal scaleY,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ScaleY,
                cancellationToken,
                cropperComponentId,
                scaleY);
        }

        /// <inheritdoc />
        public ValueTask ZoomAsync(
            Guid cropperComponentId,
            decimal ratio,
            CancellationToken cancellationToken = default,
            decimal? x = null,
            decimal? y = null)
        {
            return InvokeWithOptionalPivotAsync(
                CropperJsInteropMethods.Zoom,
                cropperComponentId,
                ratio,
                x,
                y,
                cancellationToken);
        }

        /// <inheritdoc />
        public ValueTask ZoomToAsync(
            Guid cropperComponentId,
            decimal ratio,
            decimal pivotX,
            decimal pivotY,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ZoomTo,
                cancellationToken,
                cropperComponentId,
                ratio,
                pivotX,
                pivotY);
        }

        private ValueTask InvokeWithOptionalPivotAsync(
            string identifier,
            Guid cropperComponentId,
            decimal value,
            decimal? x,
            decimal? y,
            CancellationToken cancellationToken)
        {
            if (x.HasValue || y.HasValue)
            {
                return InvokeModuleVoidAsync(
                    identifier,
                    cancellationToken,
                    cropperComponentId,
                    value,
                    x,
                    y);
            }

            return InvokeModuleVoidAsync(
                identifier,
                cancellationToken,
                cropperComponentId,
                value);
        }
    }
}
