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
        /// Centers a standalone <c>&lt;cropper-selection&gt;</c> element within its container.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementCenterAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Moves a standalone <c>&lt;cropper-selection&gt;</c> element by relative offsets.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="x">Horizontal offset in pixels.</param>
        /// <param name="y">Optional vertical offset in pixels.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementMoveAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Moves a standalone <c>&lt;cropper-selection&gt;</c> element to absolute coordinates.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="x">Target x-coordinate.</param>
        /// <param name="y">Optional target y-coordinate. Defaults to <paramref name="x"/> when omitted.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementMoveToAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Resizes a standalone <c>&lt;cropper-selection&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="action">Resize direction action.</param>
        /// <param name="offsetX">Optional horizontal resize offset.</param>
        /// <param name="offsetY">Optional vertical resize offset.</param>
        /// <param name="aspectRatio">Optional aspect ratio constraint.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementResizeAsync(
            ElementReference element,
            CropperAction action,
            decimal? offsetX = null,
            decimal? offsetY = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Zooms a standalone <c>&lt;cropper-selection&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="scale">Relative zoom scale delta.</param>
        /// <param name="x">Optional zoom pivot x-coordinate.</param>
        /// <param name="y">Optional zoom pivot y-coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementZoomAsync(
            ElementReference element,
            decimal scale,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Changes the position and dimensions of a standalone <c>&lt;cropper-selection&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="x">The x-coordinate.</param>
        /// <param name="y">The y-coordinate.</param>
        /// <param name="width">Optional selection width. Defaults to the current width when omitted.</param>
        /// <param name="height">Optional selection height. Defaults to the current height when omitted.</param>
        /// <param name="aspectRatio">Optional aspect ratio override.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementChangeAsync(
            ElementReference element,
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Resets a standalone <c>&lt;cropper-selection&gt;</c> element to its initial state.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementResetAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Clears a standalone <c>&lt;cropper-selection&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementClearAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Re-renders a standalone <c>&lt;cropper-selection&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementRenderAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Renders a standalone <c>&lt;cropper-selection&gt;</c> element to an HTML canvas reference in the background via <see cref="CroppedCanvasReceiver"/>.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="options">Optional output canvas configuration.</param>
        /// <param name="croppedCanvasReceiverReference">Reference to the cropped canvas receiver.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementToCanvasInBackgroundAsync(
            ElementReference element,
            GetCroppedCanvasOptions? options,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Renders a standalone <c>&lt;cropper-selection&gt;</c> element directly into a browser <c>blob:</c> Object URL in the background.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="options">Optional output canvas configuration.</param>
        /// <param name="imageReceiverReference">Reference to the image receiver.</param>
        /// <param name="type">MIME type of the encoded image.</param>
        /// <param name="quality">Quality factor between 0 and 1 for lossy image formats.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementToObjectUrlInBackgroundAsync(
            ElementReference element,
            GetCroppedCanvasOptions? options,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Renders a standalone <c>&lt;cropper-selection&gt;</c> element and streams the encoded image bytes in chunks via <see cref="ImageReceiver"/> in the background.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-selection&gt;</c> element.</param>
        /// <param name="options">Optional output canvas configuration.</param>
        /// <param name="imageReceiverReference">Reference to the image receiver.</param>
        /// <param name="type">MIME type of the encoded image.</param>
        /// <param name="quality">Quality factor between 0 and 1 for lossy image formats.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SelectionElementToDataInBackgroundAsync(
            ElementReference element,
            GetCroppedCanvasOptions? options,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);
    }
}

