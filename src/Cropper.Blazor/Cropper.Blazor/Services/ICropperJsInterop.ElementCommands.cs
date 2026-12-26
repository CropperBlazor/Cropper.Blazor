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
        /// Waits for a standalone <c>&lt;cropper-image&gt;</c> element to finish loading and initializing its internal image.
        /// </summary>
        /// <param name="imageElement">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementReadyAsync(
            ElementReference imageElement,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Centers a standalone <c>&lt;cropper-image&gt;</c> element inside its container.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="size">Optional sizing mode (<c>"contain"</c> or <c>"cover"</c>).</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementCenterAsync(
            ElementReference element,
            string? size = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Moves a standalone <c>&lt;cropper-image&gt;</c> element by relative offsets.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="offsetX">Horizontal offset in pixels.</param>
        /// <param name="offsetY">Optional vertical offset in pixels.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementMoveAsync(
            ElementReference element,
            decimal offsetX,
            decimal? offsetY = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Moves a standalone <c>&lt;cropper-image&gt;</c> element to absolute coordinates.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="x">Target x-coordinate.</param>
        /// <param name="y">Optional target y-coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementMoveToAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Rotates a standalone <c>&lt;cropper-image&gt;</c> element by the specified CSS angle string (for example <c>"90deg"</c>).
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="angle">Angle expression (for example <c>"45deg"</c> or <c>"0.5rad"</c>).</param>
        /// <param name="x">Optional rotation origin x-coordinate.</param>
        /// <param name="y">Optional rotation origin y-coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementRotateAsync(
            ElementReference element,
            string angle,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Zooms a standalone <c>&lt;cropper-image&gt;</c> element by a relative scale factor.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="scale">Relative zoom scale delta.</param>
        /// <param name="x">Optional zoom pivot x-coordinate.</param>
        /// <param name="y">Optional zoom pivot y-coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementZoomAsync(
            ElementReference element,
            decimal scale,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Scales a standalone <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="x">Horizontal scale factor.</param>
        /// <param name="y">Optional vertical scale factor.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementScaleAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Skews a standalone <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="x">Horizontal skew angle in radians.</param>
        /// <param name="y">Optional vertical skew angle in radians.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementSkewAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Translates a standalone <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="x">Horizontal translation in pixels.</param>
        /// <param name="y">Optional vertical translation in pixels.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementTranslateAsync(
            ElementReference element,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Multiplies the transformation matrix of a standalone <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="a">Horizontal scaling component.</param>
        /// <param name="b">Vertical skewing component.</param>
        /// <param name="c">Horizontal skewing component.</param>
        /// <param name="d">Vertical scaling component.</param>
        /// <param name="e">Horizontal translation component.</param>
        /// <param name="f">Vertical translation component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementTransformAsync(
            ElementReference element,
            double a,
            double b,
            double c,
            double d,
            double e,
            double f,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Replaces the 2D transformation matrix of a standalone <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="matrix">Six-element 2D affine matrix (<c>[a, b, c, d, e, f]</c>).</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementSetTransformAsync(
            ElementReference element,
            double[] matrix,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Gets the current 2D transformation matrix of a standalone <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the 6-element transformation matrix.</returns>
        ValueTask<double[]> ImageElementGetTransformAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Resets the transformation matrix of a standalone <c>&lt;cropper-image&gt;</c> element to its initial state.
        /// </summary>
        /// <param name="element">Reference to the <c>&lt;cropper-image&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask ImageElementResetTransformAsync(
            ElementReference element,
            CancellationToken cancellationToken = default);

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
