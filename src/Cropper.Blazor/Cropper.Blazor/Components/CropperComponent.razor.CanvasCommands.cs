using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Models;

namespace Cropper.Blazor.Components
{
    public partial class CropperComponent
    {
        /// <summary>
        /// Change the active action on the Cropper.js v2 canvas element.
        /// </summary>
        /// <param name="action">The <see cref="CropperAction"/> to set on the canvas.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetActionAsync(CropperAction action, CancellationToken cancellationToken = default)
        {
            return CropperJsIntertop!.SetActionAsync(CropperComponentId, action, cancellationToken);
        }

        /// <summary>
        /// Change the drag mode.
        /// </summary>
        /// <param name="dragMode">The <see cref="DragMode"/> used to set new drag mode.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetDragModeAsync(DragMode dragMode = DragMode.None, CancellationToken cancellationToken = default)
        {
            return CropperJsIntertop!.SetDragModeAsync(CropperComponentId, dragMode, cancellationToken);
        }

        /// <summary>
        /// Change the position and/or size of the Cropper.js v2 shade element.
        /// </summary>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="width">The optional shade width.</param>
        /// <param name="height">The optional shade height.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ChangeShadeAsync(
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            CancellationToken cancellationToken = default)
        {
            return CropperJsIntertop!.ChangeShadeAsync(CropperComponentId, x, y, width, height, cancellationToken);
        }

        /// <summary>
        /// Reset the Cropper.js v2 shade element to its initial position and size.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ResetShadeAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsIntertop!.ResetShadeAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Refresh the position and size of the Cropper.js v2 shade element.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask RenderShadeAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsIntertop!.RenderShadeAsync(CropperComponentId, cancellationToken);
        }
    }
}
