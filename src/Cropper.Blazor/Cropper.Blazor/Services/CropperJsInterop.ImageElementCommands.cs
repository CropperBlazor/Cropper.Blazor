using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Services
{
    public sealed partial class CropperJsInterop
    {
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
            CropperValidation.ValidateFiniteTransformValues(a, b, c, d, e, f);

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
            CropperValidation.ValidateTransformMatrix(matrix);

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
    }
}
