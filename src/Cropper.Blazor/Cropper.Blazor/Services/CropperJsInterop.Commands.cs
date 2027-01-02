using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Base;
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
        public ValueTask InitCropperAsync(
            Guid cropperComponentId,
            [NotNull] ElementReference image,
            [NotNull] Options options,
            [NotNull] DotNetObjectReference<ICropperComponentBase> cropperComponentBase,
            CancellationToken cancellationToken = default)
        {
            if (options.ActiveEvents is not null)
            {
                return InvokeModuleVoidAsync(
                    CropperJsInteropMethods.InitCropper,
                    cancellationToken,
                    cropperComponentId,
                    image,
                    options,
                    cropperComponentBase,
                    options.ActiveEvents);
            }

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.InitCropper,
                cancellationToken,
                cropperComponentId,
                image,
                options,
                cropperComponentBase);
        }

        /// <inheritdoc />
        public ValueTask ClearAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Clear,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask CropAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Crop,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask DestroyAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Destroy,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask DisableAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Disable,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask EnableAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Enable,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask ResetAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Reset,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask SetAspectRatioAsync(
            Guid cropperComponentId,
            decimal aspectRatio,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetAspectRatio,
                cancellationToken,
                cropperComponentId,
                aspectRatio);
        }

        /// <inheritdoc />
        public ValueTask SetCanvasDataAsync(
            Guid cropperComponentId,
            SetCanvasDataOptions setCanvasDataOptions,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetCanvasData,
                cancellationToken,
                cropperComponentId,
                setCanvasDataOptions);
        }

        /// <inheritdoc />
        public ValueTask SetCropBoxDataAsync(
            Guid cropperComponentId,
            SetCropBoxDataOptions cropBoxDataOptions,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetCropBoxData,
                cancellationToken,
                cropperComponentId,
                cropBoxDataOptions);
        }

        /// <inheritdoc />
        public ValueTask SetDataAsync(
            Guid cropperComponentId,
            SetDataOptions setDataOptions,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetData,
                cancellationToken,
                cropperComponentId,
                setDataOptions);
        }

        /// <inheritdoc />
        public ValueTask SetActionAsync(
            Guid cropperComponentId,
            CropperAction action,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetAction,
                cancellationToken,
                cropperComponentId,
                action.ToEnumString());
        }

        /// <inheritdoc />
        public ValueTask SetDragModeAsync(
            Guid cropperComponentId,
            DragMode dragMode,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetDragMode,
                cancellationToken,
                cropperComponentId,
                dragMode.ToEnumString());
        }

        /// <inheritdoc />
        public ValueTask ChangeShadeAsync(
            Guid cropperComponentId,
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ChangeShade,
                cancellationToken,
                cropperComponentId,
                x,
                y,
                width,
                height);
        }

        /// <inheritdoc />
        public ValueTask ResetShadeAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ResetShade,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask RenderShadeAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.RenderShade,
                cancellationToken,
                cropperComponentId);
        }
    }
}
