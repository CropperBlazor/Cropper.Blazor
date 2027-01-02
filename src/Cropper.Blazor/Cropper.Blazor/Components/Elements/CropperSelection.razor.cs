using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Events;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Standalone Blazor wrapper for the Cropper.js v2 <c>&lt;cropper-selection&gt;</c> custom element.
    /// </summary>
    public partial class CropperSelection : CropperElementBase
    {
        private static readonly (string EventType, string MethodName)[] ChangeEventSubscription =
        {
            (CropperDomEvents.Change, nameof(HandleChangeAsync))
        };

        private bool HasRenderedMaxInset;
        private bool HasRenderedMinInset;

        /// <summary>
        /// Mark the selection element as active.
        /// </summary>
        [Parameter]
        public bool? Active { get; set; }

        /// <summary>
        /// Set the fixed aspect ratio of the selection.
        /// </summary>
        [Parameter]
        public decimal? AspectRatio { get; set; }

        /// <summary>
        /// Set the CSS border-radius of the selection (for example <c>"50%"</c> or <c>"16px"</c>).
        /// </summary>
        [Parameter]
        public string? BorderRadius { get; set; }

        /// <summary>
        /// Render the default move handle and all 8 directional resize <c>&lt;cropper-handle&gt;</c> child elements
        /// inside this <c>&lt;cropper-selection&gt;</c>. Defaults to <see langword="false"/>.
        /// </summary>
        [Parameter]
        public bool DefaultHandles { get; set; }

        /// <summary>
        /// Enable dynamic selection updates.
        /// </summary>
        [Parameter]
        public bool? Dynamic { get; set; }

        /// <summary>
        /// The selection height.
        /// </summary>
        [Parameter]
        public decimal? Height { get; set; }

        /// <summary>
        /// The initial selection aspect ratio.
        /// </summary>
        [Parameter]
        public decimal? InitialAspectRatio { get; set; }

        /// <summary>
        /// The initial selection coverage ratio.
        /// </summary>
        [Parameter]
        public decimal? InitialCoverage { get; set; }

        /// <summary>
        /// Enable keyboard interactions for the selection.
        /// </summary>
        [Parameter]
        public bool? Keyboard { get; set; }

        /// <summary>
        /// Link the selection transforms with the image element.
        /// </summary>
        [Parameter]
        public bool? Linked { get; set; }

        /// <summary>
        /// Set the maximum CSS inset constraint for the selection inside its container.
        /// </summary>
        [Parameter]
        public string? MaxInset { get; set; }

        /// <summary>
        /// Set the minimum CSS inset constraint for the selection inside its container.
        /// </summary>
        [Parameter]
        public string? MinInset { get; set; }

        /// <summary>
        /// Enable selection movement.
        /// </summary>
        [Parameter]
        public bool? Movable { get; set; }

        /// <summary>
        /// Enable multiple selections.
        /// </summary>
        [Parameter]
        public bool? Multiple { get; set; }

        /// <summary>
        /// Show the selection outline.
        /// </summary>
        [Parameter]
        public bool? Outlined { get; set; }

        /// <summary>
        /// Enable precise selection changes without rounding.
        /// </summary>
        [Parameter]
        public bool? Precise { get; set; }

        /// <summary>
        /// Enable selection resizing.
        /// </summary>
        [Parameter]
        public bool? Resizable { get; set; }

        /// <summary>
        /// Resize the selection symmetrically around its center.
        /// </summary>
        [Parameter]
        public bool? ResizeAroundCenter { get; set; }

        /// <summary>
        /// The selection width.
        /// </summary>
        [Parameter]
        public decimal? Width { get; set; }

        /// <summary>
        /// The x-axis coordinate of the selection.
        /// </summary>
        [Parameter]
        public decimal? X { get; set; }

        /// <summary>
        /// The y-axis coordinate of the selection.
        /// </summary>
        [Parameter]
        public decimal? Y { get; set; }

        /// <summary>
        /// Zoom the selection symmetrically around its center instead of the pointer location.
        /// </summary>
        [Parameter]
        public bool? ZoomAroundCenter { get; set; }

        /// <summary>
        /// Enable zooming from the selection.
        /// </summary>
        [Parameter]
        public bool? Zoomable { get; set; }

        /// <summary>
        /// Invoked when the <c>&lt;cropper-selection&gt;</c> element position or dimensions change (<c>change</c>).
        /// </summary>
        [Parameter]
        public EventCallback<JSEventData<CropperSelectionChangeEvent>> OnChange { get; set; }

        /// <summary>
        /// Centers this <c>&lt;cropper-selection&gt;</c> element within its container.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask CenterAsync(CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().SelectionElementCenterAsync(ElementReference, cancellationToken);
        }

        /// <summary>
        /// Moves this <c>&lt;cropper-selection&gt;</c> element by relative offsets.
        /// </summary>
        /// <param name="x">Horizontal offset in pixels.</param>
        /// <param name="y">Optional vertical offset in pixels.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask MoveAsync(
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().SelectionElementMoveAsync(ElementReference, x, y, cancellationToken);
        }

        /// <summary>
        /// Moves this <c>&lt;cropper-selection&gt;</c> element to absolute coordinates.
        /// </summary>
        /// <param name="x">Target x-coordinate.</param>
        /// <param name="y">Optional target y-coordinate. Defaults to <paramref name="x"/> when omitted.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask MoveToAsync(
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().SelectionElementMoveToAsync(ElementReference, x, y, cancellationToken);
        }

        /// <summary>
        /// Resizes this <c>&lt;cropper-selection&gt;</c> element.
        /// </summary>
        /// <param name="action">Resize direction action.</param>
        /// <param name="offsetX">Optional horizontal resize offset.</param>
        /// <param name="offsetY">Optional vertical resize offset.</param>
        /// <param name="aspectRatio">Optional aspect ratio constraint.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask ResizeAsync(
            CropperAction action,
            decimal? offsetX = null,
            decimal? offsetY = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().SelectionElementResizeAsync(
                ElementReference,
                action,
                offsetX,
                offsetY,
                aspectRatio,
                cancellationToken);
        }

        /// <summary>
        /// Zooms this <c>&lt;cropper-selection&gt;</c> element.
        /// </summary>
        /// <remarks>
        /// Requires <see cref="Zoomable"/> to be <see langword="true"/>; otherwise Cropper.js v2 ignores programmatic <c>$zoom</c> calls.
        /// </remarks>
        /// <param name="scale">Relative zoom scale delta.</param>
        /// <param name="x">Optional zoom pivot x-coordinate.</param>
        /// <param name="y">Optional zoom pivot y-coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask ZoomAsync(
            decimal scale,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().SelectionElementZoomAsync(ElementReference, scale, x, y, cancellationToken);
        }

        /// <summary>
        /// Changes the position and dimensions of this <c>&lt;cropper-selection&gt;</c> element.
        /// </summary>
        /// <param name="x">The x-coordinate.</param>
        /// <param name="y">The y-coordinate.</param>
        /// <param name="width">Optional selection width. Defaults to the current width when omitted.</param>
        /// <param name="height">Optional selection height. Defaults to the current height when omitted.</param>
        /// <param name="aspectRatio">Optional aspect ratio override.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask ChangeAsync(
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().SelectionElementChangeAsync(
                ElementReference,
                x,
                y,
                width,
                height,
                aspectRatio,
                cancellationToken);
        }

        /// <summary>
        /// Resets this <c>&lt;cropper-selection&gt;</c> element to its initial state.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask ResetAsync(CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().SelectionElementResetAsync(ElementReference, cancellationToken);
        }

        /// <summary>
        /// Clears this <c>&lt;cropper-selection&gt;</c> element.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask ClearAsync(CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().SelectionElementClearAsync(ElementReference, cancellationToken);
        }

        /// <summary>
        /// Re-renders this <c>&lt;cropper-selection&gt;</c> element.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask RenderAsync(CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().SelectionElementRenderAsync(ElementReference, cancellationToken);
        }

        /// <summary>
        /// Renders this <c>&lt;cropper-selection&gt;</c> element into an HTML canvas reference in the background
        /// for pull-based consumption via <see cref="CroppedCanvasReceiver.GetCroppedCanvasAsync"/>.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">Optional output canvas configuration.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the <see cref="CroppedCanvasReceiver"/>.</returns>
        public ValueTask<CroppedCanvasReceiver> GetCanvasInBackgroundAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            CancellationToken cancellationToken = default)
        {
            return CroppedCanvasReceiver.InvokeWithReceiverAsync(
                onReceive: null,
                cancellationToken,
                receiverReference => GetRequiredJsInterop().SelectionElementToCanvasInBackgroundAsync(
                    ElementReference,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken));
        }

        /// <summary>
        /// Renders this <c>&lt;cropper-selection&gt;</c> element directly into a browser <c>blob:</c> Object URL in the background.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">Optional output canvas configuration.</param>
        /// <param name="type">MIME type of the encoded image.</param>
        /// <param name="quality">Quality factor between 0 and 1 for lossy image formats.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="InvalidOperationException">Thrown when <see cref="Services.ICropperJsInterop"/> is not registered in dependency injection.</exception>
        /// <exception cref="Exceptions.ImageProcessingException">Thrown when JavaScript reports an image encoding or canvas processing error.</exception>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the browser Object URL.</returns>
        public ValueTask<string> GetCanvasObjectUrlAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            ImageReceiver.ValidateExportParameters(quality, maximumReceiveChunkSize);

            return ImageReceiver.InvokeForObjectUrlAsync(
                receiverReference => GetRequiredJsInterop().SelectionElementToObjectUrlInBackgroundAsync(
                    ElementReference,
                    getCroppedCanvasOptions,
                    receiverReference,
                    type,
                    quality,
                    cancellationToken,
                    maximumReceiveChunkSize),
                cancellationToken);
        }

        /// <summary>
        /// Renders this <c>&lt;cropper-selection&gt;</c> element in the background and streams the encoded image bytes
        /// in chunks via <see cref="ImageReceiver"/> without blocking the UI thread.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">Optional output canvas configuration.</param>
        /// <param name="type">MIME type of the encoded image.</param>
        /// <param name="quality">Quality factor between 0 and 1 for lossy image formats.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="InvalidOperationException">Thrown when <see cref="Services.ICropperJsInterop"/> is not registered in dependency injection.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the streamed image bytes.</returns>
        public ValueTask<ImageReceiver> GetCanvasDataInBackgroundAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            int? maximumReceiveChunkSize = null,
            CancellationToken cancellationToken = default)
        {
            ImageReceiver.ValidateExportParameters(quality, maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithReceiverAsync(
                receiverReference => GetRequiredJsInterop().SelectionElementToDataInBackgroundAsync(
                    ElementReference,
                    getCroppedCanvasOptions,
                    receiverReference,
                    type,
                    quality,
                    cancellationToken,
                    maximumReceiveChunkSize),
                cancellationToken);
        }

        /// <summary>
        /// Renders this <c>&lt;cropper-selection&gt;</c> element in the background and returns the encoded image bytes as a byte array.
        /// For multi-megabyte uploads or streaming directly to disk/network without buffering in memory,
        /// prefer <see cref="GetCanvasDataInBackgroundAsync"/> with <see cref="ImageReceiver.CopyToAsync"/>.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">Optional output canvas configuration.</param>
        /// <param name="type">MIME type of the encoded image.</param>
        /// <param name="quality">Quality factor between 0 and 1 for lossy image formats.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="InvalidOperationException">Thrown when <see cref="Services.ICropperJsInterop"/> is not registered in dependency injection.</exception>
        /// <exception cref="Exceptions.ImageProcessingException">Thrown when JavaScript reports an image encoding or canvas processing error.</exception>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the encoded image bytes.</returns>
        public async ValueTask<byte[]> GetCanvasBytesAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetCanvasDataInBackgroundAsync(
                getCroppedCanvasOptions,
                type,
                quality,
                maximumReceiveChunkSize,
                cancellationToken);

            return await receiver.GetBytesAsync(cancellationToken);
        }

        /// <summary>
        /// Handles <c>change</c> notifications from JavaScript.
        /// </summary>
        /// <param name="eventData">The serialized selection change event.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous callback invocation.</returns>
        [JSInvokable]
        public Task HandleChangeAsync(JSEventData<CropperSelectionChangeEvent> eventData) =>
            IsDisposed ? Task.CompletedTask : OnChange.InvokeAsync(eventData);

        /// <inheritdoc />
        protected override IReadOnlyList<(string EventType, string MethodName)> GetDesiredEventSubscriptions()
        {
            return OnChange.HasDelegate
                ? ChangeEventSubscription
                : Array.Empty<(string, string)>();
        }
    }
}

