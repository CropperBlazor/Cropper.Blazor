using System;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;

namespace Cropper.Blazor.Components
{
    public partial class CropperComponent
    {
        /// <summary>
        /// Center the image within the cropper canvas.
        /// </summary>
        /// <param name="size">Optional center sizing mode (for example <c>contain</c> or <c>cover</c>). Omit or pass <see langword="null"/> to center without resizing.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask CenterAsync(string? size = null, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.CenterAsync(CropperComponentId, size, cancellationToken);
        }

        /// <summary>
        /// Center the image within the cropper canvas using a typed <see cref="CropperImageFit"/> sizing mode.
        /// </summary>
        /// <param name="size">The center sizing mode.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask CenterAsync(CropperImageFit size, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.CenterAsync(CropperComponentId, size, cancellationToken);
        }

        /// <summary>
        /// Zoom the image with a relative ratio.
        /// </summary>
        /// <param name="ratio">
        /// Zoom in: requires a positive number (ratio &gt; 0).
        /// <br/>
        /// Zoom out: requires a negative number (ratio &lt; 0).
        /// </param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="x">The optional horizontal zoom origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <param name="y">The optional vertical zoom origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ZoomAsync(decimal ratio, CancellationToken cancellationToken = default, decimal? x = null, decimal? y = null)
        {
            return CropperJsInterop!.ZoomAsync(CropperComponentId, ratio, cancellationToken, x, y);
        }

        /// <summary>
        /// Zoom the image to an absolute ratio.
        /// </summary>
        /// <param name="ratio">Requires a positive number (ratio &gt; 0).</param>
        /// <param name="pivotX">The X coordinate of the center point for zooming, based on the top left corner of the cropper container.</param>
        /// <param name="pivotY">The Y coordinate of the center point for zooming, based on the top left corner of the cropper container.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ZoomToAsync(decimal ratio, decimal pivotX, decimal pivotY, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ZoomToAsync(CropperComponentId, ratio, pivotX, pivotY, cancellationToken);
        }

        /// <summary>
        /// Set minimum and maximum zoom ratio bounds for the image.
        /// </summary>
        /// <param name="minRatio">The optional minimum allowed zoom ratio.</param>
        /// <param name="maxRatio">The optional maximum allowed zoom ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetZoomLimitsAsync(decimal? minRatio = null, decimal? maxRatio = null, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.SetZoomLimitsAsync(CropperComponentId, minRatio, maxRatio, cancellationToken);
        }

        /// <summary>
        /// Move the image with relative offsets.
        /// </summary>
        /// <param name="offsetX">Moving size (px) in the horizontal direction.</param>
        /// <param name="offsetY">Moving size (px) in the vertical direction. If not present, its default value is offsetX.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask MoveAsync(decimal offsetX, decimal? offsetY = null, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.MoveAsync(CropperComponentId, offsetX, offsetY, cancellationToken);
        }

        /// <summary>
        /// Move the image to an absolute point.
        /// </summary>
        /// <param name="x">The left value of the image wrapper.</param>
        /// <param name="y">The top value of the image wrapper. If not present, its default value is x.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask MoveToAsync(decimal x, decimal? y = null, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.MoveToAsync(CropperComponentId, x, y, cancellationToken);
        }

        /// <summary>
        /// Rotate the image to a relative degree.
        /// </summary>
        /// <param name="degree">
        /// Rotate right: requires a positive number (degree &gt; 0).
        /// <br/>
        /// Rotate left: requires a negative number (degree &lt; 0).
        /// </param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="x">The optional horizontal rotation origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <param name="y">The optional vertical rotation origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask RotateAsync(decimal degree, CancellationToken cancellationToken = default, decimal? x = null, decimal? y = null)
        {
            return CropperJsInterop!.RotateAsync(CropperComponentId, degree, cancellationToken, x, y);
        }

        /// <summary>
        /// Rotate the image to an absolute degree.
        /// </summary>
        /// <param name="degree">The absolute rotation angle in degrees.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask RotateToAsync(decimal degree, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.RotateToAsync(CropperComponentId, degree, cancellationToken);
        }

        /// <summary>
        /// Scale the abscissa of the image.
        /// </summary>
        /// <param name="scaleX">
        /// The multiplicative scaling factor to apply to the abscissa of the image.
        /// <br/>
        /// A value of <c>1</c> leaves the horizontal scale unchanged, while <c>-1</c> flips the image horizontally.
        /// </param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ScaleXAsync(decimal scaleX, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ScaleXAsync(CropperComponentId, scaleX, cancellationToken);
        }

        /// <summary>
        /// Scale the ordinate of the image.
        /// </summary>
        /// <param name="scaleY">
        /// The multiplicative scaling factor to apply to the ordinate of the image.
        /// <br/>
        /// A value of <c>1</c> leaves the vertical scale unchanged, while <c>-1</c> flips the image vertically.
        /// </param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ScaleYAsync(decimal scaleY, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ScaleYAsync(CropperComponentId, scaleY, cancellationToken);
        }

        /// <summary>
        /// Scale the image.
        /// </summary>
        /// <param name="scaleX">
        /// The multiplicative scaling factor to apply to the abscissa of the image.
        /// <br/>
        /// A value of <c>1</c> leaves the horizontal scale unchanged, while <c>-1</c> flips the image horizontally.
        /// </param>
        /// <param name="scaleY">
        /// The multiplicative scaling factor to apply to the ordinate of the image.
        /// <br/>
        /// If not present, defaults to <paramref name="scaleX"/>. A value of <c>1</c> leaves the vertical scale unchanged, while <c>-1</c> flips the image vertically.
        /// </param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ScaleAsync(decimal scaleX, decimal? scaleY = null, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ScaleAsync(CropperComponentId, scaleX, scaleY, cancellationToken);
        }

        /// <summary>
        /// Skew the image by relative angles.
        /// </summary>
        /// <param name="x">The skew angle in radians along the x-axis.</param>
        /// <param name="y">The optional skew angle in radians along the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SkewAsync(decimal x, decimal? y = null, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.SkewAsync(CropperComponentId, x, y, cancellationToken);
        }

        /// <summary>
        /// Translate the image by relative offsets.
        /// </summary>
        /// <param name="x">The relative translation distance on the x-axis.</param>
        /// <param name="y">The optional relative translation distance on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask TranslateAsync(decimal x, decimal? y = null, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.TranslateAsync(CropperComponentId, x, y, cancellationToken);
        }

        /// <summary>
        /// Multiply the current image transformation matrix by a 2D affine transformation matrix.
        /// </summary>
        /// <param name="a">Horizontal scaling (m11).</param>
        /// <param name="b">Vertical skewing (m12).</param>
        /// <param name="c">Horizontal skewing (m21).</param>
        /// <param name="d">Vertical scaling (m22).</param>
        /// <param name="e">Horizontal translation (dx).</param>
        /// <param name="f">Vertical translation (dy).</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask TransformAsync(
            decimal a,
            decimal b,
            decimal c,
            decimal d,
            decimal e,
            decimal f,
            CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.TransformAsync(CropperComponentId, a, b, c, d, e, f, cancellationToken);
        }

        /// <summary>
        /// Replace the current image transformation matrix with a 6-element 2D affine matrix <c>[a, b, c, d, e, f]</c>.
        /// </summary>
        /// <param name="matrix">The 6-element transformation matrix.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="matrix"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="matrix"/> does not contain exactly 6 elements.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetTransformAsync(decimal[] matrix, CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateTransformMatrix(matrix);

            return CropperJsInterop!.SetTransformAsync(CropperComponentId, matrix, cancellationToken);
        }

        /// <summary>
        /// Get the current 6-element 2D affine transformation matrix <c>[a, b, c, d, e, f]</c> of the image.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the 6-element transformation matrix.</returns>
        public ValueTask<decimal[]> GetTransformAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.GetTransformAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Reset the image transformation matrix to its initial state.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ResetTransformAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ResetTransformAsync(CropperComponentId, cancellationToken);
        }
    }
}
