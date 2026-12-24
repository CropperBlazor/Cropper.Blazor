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
        /// <summary>
        /// Initializes cropper.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="image">Reference to img html-DOM</param>
        /// <param name="options">Cropper options</param>
        /// <param name="cropperComponentBase">Reference to base cropper component. Default equal to 'this' object.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask InitCropperAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Clear the crop box.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ClearAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Clear,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Show the crop box manually.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask CropAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Crop,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Destroy the cropper and remove the instance from the image.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask DestroyAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Destroy,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Disable (freeze) the cropper.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask DisableAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Disable,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Enable (unfreeze) the cropper.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask EnableAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Enable,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Reset the image and crop box to their initial states.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ResetAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Reset,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Change the aspect ratio of the crop box.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="aspectRatio">The new aspect ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetAspectRatioAsync(
            [NotNull] Guid cropperComponentId,
            decimal aspectRatio,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetAspectRatio,
                cancellationToken,
                cropperComponentId,
                aspectRatio);
        }

        /// <summary>
        /// Set the canvas position and size with new data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="setCanvasDataOptions">The new canvas data.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetCanvasDataAsync(
            [NotNull] Guid cropperComponentId,
            SetCanvasDataOptions setCanvasDataOptions,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetCanvasData,
                cancellationToken,
                cropperComponentId,
                setCanvasDataOptions);
        }

        /// <summary>
        /// Set the crop box position and size with new data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cropBoxDataOptions">The new crop box data.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetCropBoxDataAsync(
            [NotNull] Guid cropperComponentId,
            SetCropBoxDataOptions cropBoxDataOptions,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetCropBoxData,
                cancellationToken,
                cropperComponentId,
                cropBoxDataOptions);
        }

        /// <summary>
        /// Set the cropped area position and size with new data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="setDataOptions">The new data.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetDataAsync(
            [NotNull] Guid cropperComponentId,
            SetDataOptions setDataOptions,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetData,
                cancellationToken,
                cropperComponentId,
                setDataOptions);
        }

        /// <summary>
        /// Change the active action on the Cropper.js v2 canvas element.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="action">The new <see cref="CropperAction"/>.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetActionAsync(
            [NotNull] Guid cropperComponentId,
            CropperAction action,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetAction,
                cancellationToken,
                cropperComponentId,
                action.ToEnumString());
        }

        /// <summary>
        /// Change the drag mode.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="dragMode">The new drag mode.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetDragModeAsync(
            [NotNull] Guid cropperComponentId,
            DragMode dragMode,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetDragMode,
                cancellationToken,
                cropperComponentId,
                dragMode.ToEnumString());
        }

        /// <summary>
        /// Change the position and/or size of the Cropper.js v2 shade element.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="width">The optional shade width.</param>
        /// <param name="height">The optional shade height.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ChangeShadeAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Reset the Cropper.js v2 shade element to its initial position and size.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ResetShadeAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ResetShade,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Refresh the position and size of the Cropper.js v2 shade element.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask RenderShadeAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.RenderShade,
                cancellationToken,
                cropperComponentId);
        }
    }
}
