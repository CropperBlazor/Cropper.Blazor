using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Events;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Standalone Blazor wrapper for the Cropper.js v2 <c>&lt;cropper-image&gt;</c> custom element.
    /// </summary>
    public partial class CropperImage : CropperElementBase
    {
        private bool HasRenderedInitialFit;
        private bool HasRenderedMaxInset;
        private bool HasRenderedMinInset;
        /// <summary>
        /// Set the image source URL.
        /// </summary>
        [Parameter]
        public string? Src { get; set; }

        /// <summary>
        /// Set the image alternative text.
        /// </summary>
        [Parameter]
        public string? Alt { get; set; }

        /// <summary>
        /// Set the CORS setting for the image element (for example <c>"anonymous"</c> or <c>"use-credentials"</c>).
        /// </summary>
        [Parameter]
        public string? CrossOrigin { get; set; }

        /// <summary>
        /// Set the decoding hint for the image element (for example <c>"sync"</c>, <c>"async"</c>, or <c>"auto"</c>).
        /// </summary>
        [Parameter]
        public string? Decoding { get; set; }

        /// <summary>
        /// Set the element timing identifier for performance monitoring.
        /// </summary>
        [Parameter]
        public string? ElementTiming { get; set; }

        /// <summary>
        /// Set the fetch priority hint for the image element (for example <c>"high"</c>, <c>"low"</c>, or <c>"auto"</c>).
        /// </summary>
        [Parameter]
        public string? FetchPriority { get; set; }

        /// <summary>
        /// Set the loading mode for the image element (for example <c>"eager"</c> or <c>"lazy"</c>).
        /// </summary>
        [Parameter]
        public string? Loading { get; set; }

        /// <summary>
        /// Set the referrer policy for fetching the image element.
        /// </summary>
        [Parameter]
        public string? ReferrerPolicy { get; set; }

        /// <summary>
        /// Set the responsive image source sizes (<c>sizes</c>) for the image element.
        /// </summary>
        [Parameter]
        public string? Sizes { get; set; }

        /// <summary>
        /// Set the responsive image candidate URLs (<c>srcset</c>) for the image element.
        /// </summary>
        [Parameter]
        public string? SrcSet { get; set; }

        /// <summary>
        /// Set how the image is initially fitted inside the canvas.
        /// </summary>
        [Parameter]
        public CropperImageFit? InitialFit { get; set; }

        /// <summary>
        /// Set the maximum fit constraint for the image inside the canvas.
        /// </summary>
        [Parameter]
        public CropperImageFit? MaxFit { get; set; }

        /// <summary>
        /// Set the maximum CSS inset constraint for the image inside the canvas.
        /// </summary>
        [Parameter]
        public string? MaxInset { get; set; }

        /// <summary>
        /// Set the minimum fit constraint for the image inside the canvas.
        /// </summary>
        [Parameter]
        public CropperImageFit? MinFit { get; set; }

        /// <summary>
        /// Set the minimum CSS inset constraint for the image inside the canvas.
        /// </summary>
        [Parameter]
        public string? MinInset { get; set; }

        /// <summary>
        /// Enable image rotation.
        /// </summary>
        [Parameter]
        public bool? Rotatable { get; set; }

        /// <summary>
        /// Enable image scaling.
        /// </summary>
        [Parameter]
        public bool? Scalable { get; set; }

        /// <summary>
        /// Enable image skewing.
        /// </summary>
        [Parameter]
        public bool? Skewable { get; set; }

        /// <summary>
        /// Enable image translation.
        /// </summary>
        [Parameter]
        public bool? Translatable { get; set; }

        /// <summary>
        /// Zoom the image around its center instead of the pointer location.
        /// </summary>
        [Parameter]
        public bool? ZoomAroundCenter { get; set; }

        /// <summary>
        /// Invoked when the <c>&lt;cropper-image&gt;</c> element transformation matrix changes (<c>transform</c>).
        /// </summary>
        [Parameter]
        public EventCallback<JSEventData<CropperImageTransformEvent>> OnTransform { get; set; }

        /// <summary>
        /// Invoked when the <c>&lt;cropper-image&gt;</c> element dispatches a <c>change</c> event.
        /// </summary>
        [Parameter]
        public EventCallback<JSEventData<CropperSelectionChangeEvent>> OnChange { get; set; }

        /// <summary>
        /// Waits for this <c>&lt;cropper-image&gt;</c> element to finish loading and initializing its internal image.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask ReadyAsync(CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ImageElementReadyAsync(ElementReference, cancellationToken);
        }

        /// <summary>
        /// Centers this <c>&lt;cropper-image&gt;</c> element inside its container.
        /// </summary>
        /// <param name="size">Optional sizing mode (<c>"contain"</c> or <c>"cover"</c>).</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask CenterAsync(string? size = null, CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ImageElementCenterAsync(ElementReference, size, cancellationToken);
        }

        /// <summary>
        /// Centers this <c>&lt;cropper-image&gt;</c> element inside its container using a typed <see cref="CropperImageFit"/> sizing mode.
        /// </summary>
        /// <param name="size">The sizing mode.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask CenterAsync(CropperImageFit size, CancellationToken cancellationToken = default)
        {
            return CenterAsync(size.ToEnumString(), cancellationToken);
        }

        /// <summary>
        /// Moves this <c>&lt;cropper-image&gt;</c> element by relative offsets.
        /// </summary>
        /// <param name="offsetX">Horizontal offset in pixels.</param>
        /// <param name="offsetY">Optional vertical offset in pixels.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask MoveAsync(
            decimal offsetX,
            decimal? offsetY = null,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ImageElementMoveAsync(ElementReference, offsetX, offsetY, cancellationToken);
        }

        /// <summary>
        /// Moves this <c>&lt;cropper-image&gt;</c> element to absolute coordinates.
        /// </summary>
        /// <param name="x">Target x-coordinate.</param>
        /// <param name="y">Optional target y-coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask MoveToAsync(
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ImageElementMoveToAsync(ElementReference, x, y, cancellationToken);
        }

        /// <summary>
        /// Rotates this <c>&lt;cropper-image&gt;</c> element by the specified angle in degrees.
        /// </summary>
        /// <param name="degree">Rotation angle in degrees.</param>
        /// <param name="x">Optional rotation origin x-coordinate.</param>
        /// <param name="y">Optional rotation origin y-coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask RotateAsync(
            decimal degree,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            string angle = string.Concat(degree.ToString(CultureInfo.InvariantCulture), CropperInteropDefaults.DegreeUnit);

            return GetRequiredJsInterop().ImageElementRotateAsync(ElementReference, angle, x, y, cancellationToken);
        }

        /// <summary>
        /// Zooms this <c>&lt;cropper-image&gt;</c> element by a relative scale delta.
        /// </summary>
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
            return GetRequiredJsInterop().ImageElementZoomAsync(ElementReference, scale, x, y, cancellationToken);
        }

        /// <summary>
        /// Scales this <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="x">Horizontal scale factor.</param>
        /// <param name="y">Optional vertical scale factor.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask ScaleAsync(
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ImageElementScaleAsync(ElementReference, x, y, cancellationToken);
        }

        /// <summary>
        /// Skews this <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="x">Horizontal skew angle in radians.</param>
        /// <param name="y">Optional vertical skew angle in radians.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask SkewAsync(
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ImageElementSkewAsync(ElementReference, x, y, cancellationToken);
        }

        /// <summary>
        /// Translates this <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="x">Horizontal translation in pixels.</param>
        /// <param name="y">Optional vertical translation in pixels.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask TranslateAsync(
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ImageElementTranslateAsync(ElementReference, x, y, cancellationToken);
        }

        /// <summary>
        /// Multiplies the transformation matrix of this <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="a">Horizontal scaling component.</param>
        /// <param name="b">Vertical skewing component.</param>
        /// <param name="c">Horizontal skewing component.</param>
        /// <param name="d">Vertical scaling component.</param>
        /// <param name="e">Horizontal translation component.</param>
        /// <param name="f">Vertical translation component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentException">Thrown when any matrix component is <see cref="double.NaN"/> or infinite.</exception>
        /// <exception cref="InvalidOperationException">Thrown when <see cref="Services.ICropperJsInterop"/> is not registered in dependency injection.</exception>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask TransformAsync(
            double a,
            double b,
            double c,
            double d,
            double e,
            double f,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateFiniteTransformValues(a, b, c, d, e, f);

            return GetRequiredJsInterop().ImageElementTransformAsync(ElementReference, a, b, c, d, e, f, cancellationToken);
        }

        /// <summary>
        /// Replaces the 2D transformation matrix of this <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="matrix">Six-element 2D affine matrix (<c>[a, b, c, d, e, f]</c>).</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="matrix"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="matrix"/> does not contain exactly 6 finite elements.</exception>
        /// <exception cref="InvalidOperationException">Thrown when <see cref="Services.ICropperJsInterop"/> is not registered in dependency injection.</exception>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask SetTransformAsync(
            double[] matrix,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateTransformMatrix(matrix);

            return GetRequiredJsInterop().ImageElementSetTransformAsync(ElementReference, matrix, cancellationToken);
        }

        /// <summary>
        /// Gets the current 2D transformation matrix of this <c>&lt;cropper-image&gt;</c> element.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the 6-element transformation matrix.</returns>
        public ValueTask<double[]> GetTransformAsync(CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ImageElementGetTransformAsync(ElementReference, cancellationToken);
        }

        /// <summary>
        /// Resets the transformation matrix of this <c>&lt;cropper-image&gt;</c> element to its initial state.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask ResetTransformAsync(CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ImageElementResetTransformAsync(ElementReference, cancellationToken);
        }

        /// <summary>
        /// Handles <c>transform</c> notifications from JavaScript.
        /// </summary>
        /// <param name="eventData">The serialized image transform event.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous callback invocation.</returns>
        [JSInvokable]
        public Task HandleTransformAsync(JSEventData<CropperImageTransformEvent> eventData) =>
            IsDisposed ? Task.CompletedTask : OnTransform.InvokeAsync(eventData);

        /// <summary>
        /// Handles <c>change</c> notifications from JavaScript.
        /// </summary>
        /// <param name="eventData">The serialized change event.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous callback invocation.</returns>
        [JSInvokable]
        public Task HandleChangeAsync(JSEventData<CropperSelectionChangeEvent> eventData) =>
            IsDisposed ? Task.CompletedTask : OnChange.InvokeAsync(eventData);

        /// <inheritdoc />
        protected override IReadOnlyList<(string EventType, string MethodName)> GetDesiredEventSubscriptions()
        {
            if (!OnTransform.HasDelegate && !OnChange.HasDelegate)
            {
                return Array.Empty<(string, string)>();
            }

            List<(string EventType, string MethodName)> subscriptions = new(2);

            if (OnTransform.HasDelegate)
            {
                subscriptions.Add((CropperDomEvents.Transform, nameof(HandleTransformAsync)));
            }

            if (OnChange.HasDelegate)
            {
                subscriptions.Add((CropperDomEvents.Change, nameof(HandleChangeAsync)));
            }

            return subscriptions;
        }
    }
}

