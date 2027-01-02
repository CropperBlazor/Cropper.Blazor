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
        /// Adds CSS styles to the shadow root of a standalone Cropper.js v2 custom element.
        /// </summary>
        /// <param name="element">Reference to the standalone Cropper.js custom element.</param>
        /// <param name="styles">CSS text to append to the element shadow root.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ElementAddStylesAsync(
            ElementReference element,
            [NotNull] string styles,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Waits until the next DOM update cycle on a standalone Cropper.js v2 custom element.
        /// </summary>
        /// <param name="element">Reference to the standalone Cropper.js custom element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ElementNextTickAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Subscribes to a DOM event on a standalone Cropper.js v2 custom element.
        /// </summary>
        /// <typeparam name="TReceiver">The receiver type implementing the <see cref="JSInvokableAttribute"/> callback.</typeparam>
        /// <param name="element">Reference to the standalone Cropper.js custom element.</param>
        /// <param name="eventType">The DOM event name to subscribe to.</param>
        /// <param name="dotNetRef">The .NET object reference that receives the event callback.</param>
        /// <param name="methodName">The <see cref="JSInvokableAttribute"/> method name to invoke.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask SubscribeElementEventAsync<TReceiver>(
            ElementReference element,
            [NotNull] string eventType,
            [NotNull] DotNetObjectReference<TReceiver> dotNetRef,
            [NotNull] string methodName,
            CancellationToken cancellationToken = default)
            where TReceiver : class;

        /// <summary>
        /// Unsubscribes one or all DOM event listeners previously attached to a standalone Cropper.js v2 custom element.
        /// </summary>
        /// <param name="element">Reference to the standalone Cropper.js custom element.</param>
        /// <param name="eventType">Optional event name to remove. When <see langword="null"/>, all listeners attached to <paramref name="element"/> are removed.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask UnsubscribeElementEventsAsync(
            ElementReference element,
            string? eventType = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Observes container size changes on a standalone <c>&lt;cropper-canvas&gt;</c> element to proportionally rescale its child image and selections.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-canvas&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask CanvasElementObserveResizeAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Stops observing container size changes on a standalone <c>&lt;cropper-canvas&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-canvas&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask CanvasElementUnobserveResizeAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Changes the current interaction action on a standalone <c>&lt;cropper-canvas&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-canvas&gt;</c> element.</param>
        /// <param name="action">The action to activate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask CanvasElementSetActionAsync(
            ElementReference element,
            CropperAction action,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Renders a standalone <c>&lt;cropper-canvas&gt;</c> element to an HTML canvas reference in the background via <see cref="CroppedCanvasReceiver"/>.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-canvas&gt;</c> element.</param>
        /// <param name="options">Optional output canvas configuration.</param>
        /// <param name="croppedCanvasReceiverReference">Reference to the cropped canvas receiver.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask CanvasElementToCanvasInBackgroundAsync(
            ElementReference element,
            GetCroppedCanvasOptions? options,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Renders a standalone <c>&lt;cropper-canvas&gt;</c> element directly into a browser <c>blob:</c> Object URL in the background.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-canvas&gt;</c> element.</param>
        /// <param name="options">Optional output canvas configuration.</param>
        /// <param name="imageReceiverReference">Reference to the image receiver.</param>
        /// <param name="type">MIME type of the encoded image.</param>
        /// <param name="quality">Quality factor between 0 and 1 for lossy image formats.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask CanvasElementToObjectUrlInBackgroundAsync(
            ElementReference element,
            GetCroppedCanvasOptions? options,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Renders a standalone <c>&lt;cropper-canvas&gt;</c> element and streams the encoded image bytes in chunks via <see cref="ImageReceiver"/> in the background.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-canvas&gt;</c> element.</param>
        /// <param name="options">Optional output canvas configuration.</param>
        /// <param name="imageReceiverReference">Reference to the image receiver.</param>
        /// <param name="type">MIME type of the encoded image.</param>
        /// <param name="quality">Quality factor between 0 and 1 for lossy image formats.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask CanvasElementToDataInBackgroundAsync(
            ElementReference element,
            GetCroppedCanvasOptions? options,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Changes the cutout position and dimensions of a standalone <c>&lt;cropper-shade&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-shade&gt;</c> element.</param>
        /// <param name="x">The x-coordinate.</param>
        /// <param name="y">The y-coordinate.</param>
        /// <param name="width">Optional cutout width.</param>
        /// <param name="height">Optional cutout height.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ShadeElementChangeAsync(
            ElementReference element,
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Resets a standalone <c>&lt;cropper-shade&gt;</c> element to its initial state.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-shade&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ShadeElementResetAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Re-renders a standalone <c>&lt;cropper-shade&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-shade&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ShadeElementRenderAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);
    }
}
