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
        /// <summary>
        /// Move the canvas with relative offsets.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="offsetX">The relative offset distance on the x-axis.</param>
        /// <param name="offsetY">The relative offset distance on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask MoveAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Move the canvas to an absolute point.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask MoveToAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Center the image within the cropper canvas.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="size">Optional center sizing mode (for example <c>contain</c> or <c>cover</c>). Omit or pass <see langword="null"/> to center without resizing.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask CenterAsync(
            [NotNull] Guid cropperComponentId,
            string? size = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Center,
                cancellationToken,
                cropperComponentId,
                size);
        }

        /// <summary>
        /// Center the image within the cropper canvas using a typed <see cref="CropperImageFit"/> sizing mode.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="size">The center sizing mode.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask CenterAsync(
            [NotNull] Guid cropperComponentId,
            CropperImageFit size,
            CancellationToken cancellationToken = default)
        {
            return CenterAsync(cropperComponentId, size.ToEnumString()!, cancellationToken);
        }

        /// <summary>
        /// Skew the image by relative angles.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The skew angle in radians along the x-axis.</param>
        /// <param name="y">The optional skew angle in radians along the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SkewAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Translate the image by relative offsets.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The relative translation distance on the x-axis.</param>
        /// <param name="y">The optional relative translation distance on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask TranslateAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Multiply the current image transformation matrix by a 2D affine transformation matrix.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="a">Horizontal scaling (m11).</param>
        /// <param name="b">Vertical skewing (m12).</param>
        /// <param name="c">Horizontal skewing (m21).</param>
        /// <param name="d">Vertical scaling (m22).</param>
        /// <param name="e">Horizontal translation (dx).</param>
        /// <param name="f">Vertical translation (dy).</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask TransformAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Replace the current image transformation matrix with a 6-element 2D affine matrix <c>[a, b, c, d, e, f]</c>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="matrix">The 6-element transformation matrix.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetTransformAsync(
            [NotNull] Guid cropperComponentId,
            decimal[] matrix,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetTransform,
                cancellationToken,
                cropperComponentId,
                matrix);
        }

        /// <summary>
        /// Get the current 6-element 2D affine transformation matrix <c>[a, b, c, d, e, f]</c> of the image.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the 6-element transformation matrix.</returns>
        public ValueTask<decimal[]> GetTransformAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleAsync<decimal[]>(
                CropperJsInteropMethods.GetTransform,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Reset the image transformation matrix to its initial state.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ResetTransformAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ResetTransform,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Set minimum and maximum zoom ratio bounds for the image.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="minRatio">The optional minimum allowed zoom ratio.</param>
        /// <param name="maxRatio">The optional maximum allowed zoom ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetZoomLimitsAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Replace the image's src in the active Cropper.js v2 instance.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="url">The new URL.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ReplaceAsync(
            [NotNull] Guid cropperComponentId,
            string url,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.Replace,
                cancellationToken,
                cropperComponentId,
                url);
        }

        /// <summary>
        /// Streams a replacement image file in the background without blocking the UI thread, updates the active cropper instance,
        /// and delivers the created UTF-8 Object URL to <see cref="ImageReceiver"/>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="imageStream">The <see cref="DotNetStreamReference"/> containing the replacement image file stream.</param>
        /// <param name="imageReceiverReference">Reference to the <see cref="ImageReceiver"/> receiving the created UTF-8 Object URL chunks or error.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <param name="revokePreviousBlobUrl">When <see langword="true"/>, revokes the previous <c>blob:</c> URL on the active <c>cropper-image</c> element in JavaScript after swapping. Defaults to <see langword="false"/> to stay consistent with v1.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous interop initiation.</returns>
        public ValueTask ReplaceImageInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Replaces the active cropper image directly from a selected file on an HTML <c>&lt;input type="file"&gt;</c> element
        /// with zero byte copying across the .NET/JavaScript boundary, delivering the created UTF-8 Object URL to <see cref="ImageReceiver"/>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="inputFileElement">The <see cref="ElementReference"/> pointing to the HTML file input element (e.g. <c>InputFile.Element</c>).</param>
        /// <param name="imageReceiverReference">Reference to the <see cref="ImageReceiver"/> receiving the created UTF-8 Object URL chunks or error.</param>
        /// <param name="fileIndex">The zero-based index of the selected file in <c>input.files</c>. Defaults to <c>0</c>.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <param name="revokePreviousBlobUrl">When <see langword="true"/>, revokes the previous <c>blob:</c> URL on the active <c>cropper-image</c> element in JavaScript after swapping. Defaults to <see langword="false"/> to stay consistent with v1.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous interop initiation.</returns>
        public ValueTask ReplaceImageFromInputElementInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Rotate the canvas with a relative degree.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="degree">The rotate degree.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="x">The optional horizontal rotation origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <param name="y">The optional vertical rotation origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask RotateAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Rotate the canvas to an absolute degree.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="degree">The rotate degree.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask RotateToAsync(
            [NotNull] Guid cropperComponentId,
            decimal degree,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.RotateTo,
                cancellationToken,
                cropperComponentId,
                degree);
        }

        /// <summary>
        /// Scale the image.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="scaleX">The scale ratio on the x-axis.</param>
        /// <param name="scaleY">The scale ratio on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ScaleAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Scale the image on the x-axis.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="scaleX">The scale ratio on the x-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ScaleXAsync(
            [NotNull] Guid cropperComponentId,
            decimal scaleX,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ScaleX,
                cancellationToken,
                cropperComponentId,
                scaleX);
        }

        /// <summary>
        /// Scale the image on the y-axis.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="scaleY">The scale ratio on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ScaleYAsync(
            [NotNull] Guid cropperComponentId,
            decimal scaleY,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ScaleY,
                cancellationToken,
                cropperComponentId,
                scaleY);
        }

        /// <summary>
        /// Zoom the canvas with a relative ratio.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="ratio">The target ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="x">The optional horizontal zoom origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <param name="y">The optional vertical zoom origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ZoomAsync(
            [NotNull] Guid cropperComponentId,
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

        /// <summary>
        /// Zoom the canvas to an absolute ratio.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="ratio">The target ratio.</param>
        /// <param name="pivotX">The zoom pivot point X coordinate.</param>
        /// <param name="pivotY">The zoom pivot point Y coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ZoomToAsync(
            [NotNull] Guid cropperComponentId,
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
