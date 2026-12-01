using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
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
        public async ValueTask MoveAsync(
            [NotNull] Guid cropperComponentId,
            decimal offsetX,
            decimal? offsetY,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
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
        public async ValueTask MoveToAsync(
            [NotNull] Guid cropperComponentId,
            decimal x,
            decimal? y,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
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
        /// <param name="size">The center sizing mode. Supported values are <c>contain</c> and <c>cover</c>.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask CenterAsync(
            [NotNull] Guid cropperComponentId,
            string size,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.Center,
                cancellationToken,
                cropperComponentId,
                size);
        }

        /// <summary>
        /// Replace the image's src in the active Cropper.js v2 instance.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="url">The new URL.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask ReplaceAsync(
            [NotNull] Guid cropperComponentId,
            string url,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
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
        public async ValueTask ReplaceImageInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            [NotNull] DotNetStreamReference imageStream,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            await TryLoadModuleAsync(cancellationToken);

            if (revokePreviousBlobUrl)
            {
                await _jsRuntime!.InvokeVoidAsync(
                    CropperJsInteropMethods.ReplaceImageInBackground,
                    cancellationToken,
                    cropperComponentId,
                    imageStream,
                    imageReceiverReference,
                    effectiveMaximumReceiveChunkSize,
                    revokePreviousBlobUrl);
            }
            else
            {
                await _jsRuntime!.InvokeVoidAsync(
                    CropperJsInteropMethods.ReplaceImageInBackground,
                    cancellationToken,
                    cropperComponentId,
                    imageStream,
                    imageReceiverReference,
                    effectiveMaximumReceiveChunkSize);
            }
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
        public async ValueTask ReplaceImageFromInputElementInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            ElementReference inputFileElement,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            int fileIndex = CropperInteropDefaults.DefaultFileIndex,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            await TryLoadModuleAsync(cancellationToken);

            if (revokePreviousBlobUrl)
            {
                await _jsRuntime!.InvokeVoidAsync(
                    CropperJsInteropMethods.ReplaceImageFromInputElementInBackground,
                    cancellationToken,
                    cropperComponentId,
                    inputFileElement,
                    imageReceiverReference,
                    fileIndex,
                    effectiveMaximumReceiveChunkSize,
                    revokePreviousBlobUrl);
            }
            else
            {
                await _jsRuntime!.InvokeVoidAsync(
                    CropperJsInteropMethods.ReplaceImageFromInputElementInBackground,
                    cancellationToken,
                    cropperComponentId,
                    inputFileElement,
                    imageReceiverReference,
                    fileIndex,
                    effectiveMaximumReceiveChunkSize);
            }
        }

        /// <summary>
        /// Rotate the canvas with a relative degree.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="degree">The rotate degree.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask RotateAsync(
            [NotNull] Guid cropperComponentId,
            decimal degree,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.Rotate,
                cancellationToken,
                cropperComponentId,
                degree);
        }

        /// <summary>
        /// Rotate the canvas to an absolute degree.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="degree">The rotate degree.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask RotateToAsync(
            [NotNull] Guid cropperComponentId,
            decimal degree,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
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
        public async ValueTask ScaleAsync(
            [NotNull] Guid cropperComponentId,
            decimal scaleX,
            decimal scaleY,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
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
        public async ValueTask ScaleXAsync(
            [NotNull] Guid cropperComponentId,
            decimal scaleX,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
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
        public async ValueTask ScaleYAsync(
            [NotNull] Guid cropperComponentId,
            decimal scaleY,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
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
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask ZoomAsync(
            [NotNull] Guid cropperComponentId,
            decimal ratio,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.Zoom,
                cancellationToken,
                cropperComponentId,
                ratio);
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
        public async ValueTask ZoomToAsync(
            [NotNull] Guid cropperComponentId,
            decimal ratio,
            decimal pivotX,
            decimal pivotY,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.ZoomTo,
                cancellationToken,
                cropperComponentId,
                ratio,
                pivotX,
                pivotY);
        }
    }
}
