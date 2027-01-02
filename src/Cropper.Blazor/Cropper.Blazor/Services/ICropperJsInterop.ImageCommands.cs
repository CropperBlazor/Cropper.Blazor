using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Services
{
    public partial interface ICropperJsInterop
    {
        /// <summary>
        /// Move the image with relative offsets.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="offsetX">The relative offset distance on the x-axis.</param>
        /// <param name="offsetY">The relative offset distance on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask MoveAsync(
            Guid cropperComponentId,
            decimal offsetX,
            decimal? offsetY = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Move the image to an absolute point.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask MoveToAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Center the image within the cropper canvas.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="size">Optional center sizing mode (for example <c>contain</c> or <c>cover</c>). Omit or pass <see langword="null"/> to center without resizing.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask CenterAsync(
            Guid cropperComponentId,
            string? size = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Center the image within the cropper canvas using a typed <see cref="CropperImageFit"/> sizing mode.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="size">The center sizing mode.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask CenterAsync(
            Guid cropperComponentId,
            CropperImageFit size,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Skew the image by relative angles.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The skew angle in radians along the x-axis.</param>
        /// <param name="y">The optional skew angle in radians along the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SkewAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Translate the image by relative offsets.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The relative translation distance on the x-axis.</param>
        /// <param name="y">The optional relative translation distance on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask TranslateAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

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
        ValueTask TransformAsync(
            Guid cropperComponentId,
            decimal a,
            decimal b,
            decimal c,
            decimal d,
            decimal e,
            decimal f,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Replace the current image transformation matrix with a 6-element 2D affine matrix <c>[a, b, c, d, e, f]</c>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="matrix">The 6-element transformation matrix.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="matrix"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="matrix"/> does not contain exactly 6 elements.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetTransformAsync(
            Guid cropperComponentId,
            decimal[] matrix,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the current 6-element 2D affine transformation matrix <c>[a, b, c, d, e, f]</c> of the image.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the 6-element transformation matrix.</returns>
        ValueTask<decimal[]> GetTransformAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Reset the image transformation matrix to its initial state.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ResetTransformAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Set minimum and maximum zoom ratio bounds for the image.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="minRatio">The optional minimum allowed zoom ratio.</param>
        /// <param name="maxRatio">The optional maximum allowed zoom ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetZoomLimitsAsync(
            Guid cropperComponentId,
            decimal? minRatio = null,
            decimal? maxRatio = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Replace the image's src in the active Cropper.js v2 instance.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="url">The new URL.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ReplaceAsync(
            Guid cropperComponentId,
            string url,
            CancellationToken cancellationToken = default);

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
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous interop initiation.</returns>
        ValueTask ReplaceImageInBackgroundAsync(
            Guid cropperComponentId,
            [NotNull] DotNetStreamReference imageStream,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false);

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
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="fileIndex"/> is negative or <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous interop initiation.</returns>
        ValueTask ReplaceImageFromInputElementInBackgroundAsync(
            Guid cropperComponentId,
            ElementReference inputFileElement,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            int fileIndex = CropperInteropDefaults.DefaultFileIndex,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false);

        /// <summary>
        /// Rotate the image with a relative degree.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="degree">The rotate degree.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="x">The optional horizontal rotation origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <param name="y">The optional vertical rotation origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask RotateAsync(
            Guid cropperComponentId,
            decimal degree,
            CancellationToken cancellationToken = default,
            decimal? x = null,
            decimal? y = null);

        /// <summary>
        /// Rotate the image to an absolute degree.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="degree">The rotate degree.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask RotateToAsync(
            Guid cropperComponentId,
            decimal degree,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Scale the image.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="scaleX">The scale ratio on the x-axis.</param>
        /// <param name="scaleY">The scale ratio on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ScaleAsync(
            Guid cropperComponentId,
            decimal scaleX,
            decimal? scaleY = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Scale the image on the x-axis.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="scaleX">The scale ratio on the x-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ScaleXAsync(
            Guid cropperComponentId,
            decimal scaleX,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Scale the image on the y-axis.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="scaleY">The scale ratio on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ScaleYAsync(
            Guid cropperComponentId,
            decimal scaleY,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Zoom the image with a relative ratio.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="ratio">The target ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="x">The optional horizontal zoom origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <param name="y">The optional vertical zoom origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ZoomAsync(
            Guid cropperComponentId,
            decimal ratio,
            CancellationToken cancellationToken = default,
            decimal? x = null,
            decimal? y = null);

        /// <summary>
        /// Zoom the image to an absolute ratio.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="ratio">The target ratio.</param>
        /// <param name="pivotX">The zoom pivot point X coordinate.</param>
        /// <param name="pivotY">The zoom pivot point Y coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ZoomToAsync(
            Guid cropperComponentId,
            decimal ratio,
            decimal pivotX,
            decimal pivotY,
            CancellationToken cancellationToken = default);
    }
}
