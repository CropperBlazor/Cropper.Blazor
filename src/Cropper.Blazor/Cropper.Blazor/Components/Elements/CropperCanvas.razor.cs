using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Events;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Cropper.Blazor.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Standalone Blazor wrapper for the Cropper.js v2 <c>&lt;cropper-canvas&gt;</c> custom element.
    /// </summary>
    public partial class CropperCanvas : CropperElementBase
    {
        private bool IsObservingResize;
        private bool HasRenderedScaleStep;

        /// <summary>
        /// Show the checkered canvas background.
        /// </summary>
        [Parameter]
        public bool? Background { get; set; }

        /// <summary>
        /// Disable pointer and wheel interactions on the canvas.
        /// </summary>
        [Parameter]
        public bool? Disabled { get; set; }

        /// <summary>
        /// Automatically rescale and recenter child <c>&lt;cropper-image&gt;</c> and <c>&lt;cropper-selection&gt;</c> elements when this canvas resizes.
        /// Defaults to <see langword="true"/>.
        /// </summary>
        [Parameter]
        public bool Responsive { get; set; } = true;

        /// <summary>
        /// Set the zoom scale step used for wheel interactions.
        /// </summary>
        [Parameter]
        public decimal? ScaleStep { get; set; }

        /// <summary>
        /// Invoked when a pointer interaction starts on the <c>&lt;cropper-canvas&gt;</c> element (<c>actionstart</c>).
        /// </summary>
        [Parameter]
        public EventCallback<JSEventData<CropperCanvasActionEvent>> OnActionStart { get; set; }

        /// <summary>
        /// Invoked while a pointer interaction moves on the <c>&lt;cropper-canvas&gt;</c> element (<c>actionmove</c>).
        /// </summary>
        [Parameter]
        public EventCallback<JSEventData<CropperCanvasActionEvent>> OnActionMove { get; set; }

        /// <summary>
        /// Invoked when a canvas action occurs on the <c>&lt;cropper-canvas&gt;</c> element (<c>action</c>).
        /// </summary>
        [Parameter]
        public EventCallback<JSEventData<CropperCanvasActionEvent>> OnAction { get; set; }

        /// <summary>
        /// Invoked when a pointer interaction ends on the <c>&lt;cropper-canvas&gt;</c> element (<c>actionend</c>).
        /// </summary>
        [Parameter]
        public EventCallback<JSEventData<CropperCanvasActionEvent>> OnActionEnd { get; set; }

        /// <summary>
        /// Changes the current interaction action on this <c>&lt;cropper-canvas&gt;</c> element.
        /// </summary>
        /// <param name="action">The action to activate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask SetActionAsync(
            CropperAction action,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().CanvasElementSetActionAsync(ElementReference, action, cancellationToken);
        }

        /// <summary>
        /// Renders this <c>&lt;cropper-canvas&gt;</c> element into an HTML canvas reference in the background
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
                receiverReference => GetRequiredJsInterop().CanvasElementToCanvasInBackgroundAsync(
                    ElementReference,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken));
        }

        /// <summary>
        /// Renders this <c>&lt;cropper-canvas&gt;</c> element directly into a browser <c>blob:</c> Object URL in the background.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">Optional output canvas configuration.</param>
        /// <param name="type">MIME type of the encoded image.</param>
        /// <param name="quality">Quality factor between 0 and 1 for lossy image formats.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="InvalidOperationException">Thrown when <see cref="ICropperJsInterop"/> is not registered in dependency injection.</exception>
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
                receiverReference => GetRequiredJsInterop().CanvasElementToObjectUrlInBackgroundAsync(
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
        /// Renders this <c>&lt;cropper-canvas&gt;</c> element in the background and streams the encoded image bytes
        /// in chunks via <see cref="ImageReceiver"/> without blocking the UI thread.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">Optional output canvas configuration.</param>
        /// <param name="type">MIME type of the encoded image.</param>
        /// <param name="quality">Quality factor between 0 and 1 for lossy image formats.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="InvalidOperationException">Thrown when <see cref="ICropperJsInterop"/> is not registered in dependency injection.</exception>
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
                receiverReference => GetRequiredJsInterop().CanvasElementToDataInBackgroundAsync(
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
        /// Renders this <c>&lt;cropper-canvas&gt;</c> element in the background and returns the encoded image bytes as a byte array.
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
        /// <exception cref="InvalidOperationException">Thrown when <see cref="ICropperJsInterop"/> is not registered in dependency injection.</exception>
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
        /// Handles <c>actionstart</c> notifications from JavaScript.
        /// </summary>
        /// <param name="eventData">The serialized canvas action event.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous callback invocation.</returns>
        [JSInvokable]
        public Task HandleActionStartAsync(JSEventData<CropperCanvasActionEvent> eventData) =>
            IsDisposed ? Task.CompletedTask : OnActionStart.InvokeAsync(eventData);

        /// <summary>
        /// Handles <c>actionmove</c> notifications from JavaScript.
        /// </summary>
        /// <param name="eventData">The serialized canvas action event.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous callback invocation.</returns>
        [JSInvokable]
        public Task HandleActionMoveAsync(JSEventData<CropperCanvasActionEvent> eventData) =>
            IsDisposed ? Task.CompletedTask : OnActionMove.InvokeAsync(eventData);

        /// <summary>
        /// Handles <c>action</c> notifications from JavaScript.
        /// </summary>
        /// <param name="eventData">The serialized canvas action event.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous callback invocation.</returns>
        [JSInvokable]
        public Task HandleActionAsync(JSEventData<CropperCanvasActionEvent> eventData) =>
            IsDisposed ? Task.CompletedTask : OnAction.InvokeAsync(eventData);

        /// <summary>
        /// Handles <c>actionend</c> notifications from JavaScript.
        /// </summary>
        /// <param name="eventData">The serialized canvas action event.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous callback invocation.</returns>
        [JSInvokable]
        public Task HandleActionEndAsync(JSEventData<CropperCanvasActionEvent> eventData) =>
            IsDisposed ? Task.CompletedTask : OnActionEnd.InvokeAsync(eventData);

        /// <inheritdoc />
        protected override IReadOnlyList<(string EventType, string MethodName)> GetDesiredEventSubscriptions()
        {
            if (!OnActionStart.HasDelegate
                && !OnActionMove.HasDelegate
                && !OnAction.HasDelegate
                && !OnActionEnd.HasDelegate)
            {
                return Array.Empty<(string, string)>();
            }

            List<(string EventType, string MethodName)> subscriptions = new(4);

            if (OnActionStart.HasDelegate)
            {
                subscriptions.Add((CropperDomEvents.ActionStart, nameof(HandleActionStartAsync)));
            }

            if (OnActionMove.HasDelegate)
            {
                subscriptions.Add((CropperDomEvents.ActionMove, nameof(HandleActionMoveAsync)));
            }

            if (OnAction.HasDelegate)
            {
                subscriptions.Add((CropperDomEvents.Action, nameof(HandleActionAsync)));
            }

            if (OnActionEnd.HasDelegate)
            {
                subscriptions.Add((CropperDomEvents.ActionEnd, nameof(HandleActionEndAsync)));
            }

            return subscriptions;
        }

        /// <inheritdoc />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            ICropperJsInterop? cropperJsInterop = CropperJsInterop;

            if (IsDisposed || cropperJsInterop is null)
            {
                return;
            }

            if (Responsive && !IsObservingResize)
            {
                bool observed = false;

                await SafeJsInterop.TryIgnoreDisconnectAsync(async ValueTask () =>
                {
                    await cropperJsInterop.CanvasElementObserveResizeAsync(ElementReference);
                    observed = true;
                });

                if (observed && (IsDisposed || !Responsive))
                {
                    await SafeJsInterop.TryIgnoreDisconnectAsync(
                        () => cropperJsInterop.CanvasElementUnobserveResizeAsync(ElementReference));
                    return;
                }

                IsObservingResize = observed;
            }
            else if (!Responsive && IsObservingResize)
            {
                await SafeJsInterop.TryIgnoreDisconnectAsync(
                    () => cropperJsInterop.CanvasElementUnobserveResizeAsync(ElementReference));
                IsObservingResize = false;
            }
        }

        /// <inheritdoc />
        public override async ValueTask DisposeAsync()
        {
            ICropperJsInterop? cropperJsInterop = CropperJsInterop;
            bool shouldUnobserve = IsObservingResize;
            IsObservingResize = false;

            await base.DisposeAsync();

            if (shouldUnobserve && cropperJsInterop is not null)
            {
                await SafeJsInterop.TryIgnoreDisconnectAsync(
                    () => cropperJsInterop.CanvasElementUnobserveResizeAsync(ElementReference));
            }

            GC.SuppressFinalize(this);
        }
    }
}

