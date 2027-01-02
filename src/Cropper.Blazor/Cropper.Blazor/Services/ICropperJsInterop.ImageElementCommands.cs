using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Services
{
    public partial interface ICropperJsInterop
    {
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
        /// <exception cref="ArgumentException">Thrown when any matrix component is <see cref="double.NaN"/> or infinite.</exception>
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
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="matrix"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="matrix"/> does not contain exactly 6 finite elements.</exception>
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
    }
}

