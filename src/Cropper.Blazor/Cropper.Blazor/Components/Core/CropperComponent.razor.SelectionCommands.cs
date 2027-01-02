using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;

namespace Cropper.Blazor.Components
{
    public partial class CropperComponent
    {
        /// <summary>
        /// Reset the cropper selection to its initial state.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ResetSelectionAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ResetSelectionAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Center the cropper selection within the canvas.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask CenterSelectionAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.CenterSelectionAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Clear the cropper selection.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ClearSelectionAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ClearSelectionAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Refresh the position and size of the active Cropper.js v2 selection element.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask RenderSelectionAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.RenderSelectionAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Move the cropper selection by relative offsets.
        /// </summary>
        /// <param name="x">The relative offset distance on the x-axis.</param>
        /// <param name="y">The optional relative offset distance on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask MoveSelectionAsync(decimal x, decimal? y = null, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.MoveSelectionAsync(CropperComponentId, x, y, cancellationToken);
        }

        /// <summary>
        /// Move the cropper selection to an absolute point.
        /// </summary>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The optional y-axis coordinate. Defaults to <paramref name="x"/> when omitted.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask MoveSelectionToAsync(decimal x, decimal? y = null, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.MoveSelectionToAsync(CropperComponentId, x, y, cancellationToken);
        }

        /// <summary>
        /// Resize the active cropper selection using a Cropper.js v2 resize action.
        /// </summary>
        /// <param name="action">The resize action (for example <see cref="CropperAction.ResizeNorthEast"/>).</param>
        /// <param name="offsetX">The optional horizontal resize offset.</param>
        /// <param name="offsetY">The optional vertical resize offset.</param>
        /// <param name="aspectRatio">The optional aspect ratio for this resize operation.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ResizeSelectionAsync(
            CropperAction action,
            decimal? offsetX = null,
            decimal? offsetY = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ResizeSelectionAsync(CropperComponentId, action, offsetX, offsetY, aspectRatio, cancellationToken);
        }

        /// <summary>
        /// Zoom the active cropper selection by a relative scale factor.
        /// </summary>
        /// <remarks>
        /// Requires <see cref="Options.Zoomable"/> (or <see cref="SelectionElementOptions.Zoomable"/>) to be <see langword="true"/> on the target selection;
        /// otherwise Cropper.js v2 ignores programmatic <c>$zoom</c> calls.
        /// </remarks>
        /// <param name="scale">The relative zoom factor.</param>
        /// <param name="x">The optional zoom center x-axis coordinate.</param>
        /// <param name="y">The optional zoom center y-axis coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ZoomSelectionAsync(
            decimal scale,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ZoomSelectionAsync(CropperComponentId, scale, x, y, cancellationToken);
        }

        /// <summary>
        /// Zoom a Cropper.js v2 selection by zero-based selection index.
        /// </summary>
        /// <remarks>
        /// Requires <see cref="CropperSelectionData.Zoomable"/> to be <see langword="true"/> on the target selection
        /// (for example via <see cref="SetSelectionZoomableByIndexAsync"/>); otherwise Cropper.js v2 ignores programmatic <c>$zoom</c> calls.
        /// </remarks>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="scale">The relative zoom factor.</param>
        /// <param name="x">The optional zoom center x-axis coordinate.</param>
        /// <param name="y">The optional zoom center y-axis coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ZoomSelectionByIndexAsync(
            int selectionIndex,
            decimal scale,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return CropperJsInterop!.ZoomSelectionByIndexAsync(CropperComponentId, selectionIndex, scale, x, y, cancellationToken);
        }

        /// <summary>
        /// Set the aspect ratio of a specific Cropper.js v2 selection by zero-based selection index.
        /// Pass <c>0</c> or a non-positive value to switch that selection to free aspect ratio.
        /// </summary>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="aspectRatio">The target aspect ratio, or <c>0</c> for free aspect ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetSelectionAspectRatioByIndexAsync(
            int selectionIndex,
            decimal aspectRatio,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return CropperJsInterop!.SetSelectionAspectRatioByIndexAsync(CropperComponentId, selectionIndex, aspectRatio, cancellationToken);
        }

        /// <summary>
        /// Enable or disable independent selection zooming on a specific Cropper.js v2 selection by zero-based selection index.
        /// </summary>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="zoomable">Whether the selection can be zoomed independently.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetSelectionZoomableByIndexAsync(
            int selectionIndex,
            bool zoomable,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return CropperJsInterop!.SetSelectionZoomableByIndexAsync(CropperComponentId, selectionIndex, zoomable, cancellationToken);
        }

        /// <summary>
        /// Configure global synchronous client-side selection dimension and aspect ratio limits enforced immediately
        /// on every <c>&lt;cropper-selection&gt;</c> <c>change</c> event (resize, selection zoom, canvas drag-select, and programmatic updates)
        /// without round-trip blinking or overshoot. Pass <see langword="null"/> to clear all global selection limits.
        /// </summary>
        /// <param name="limits">The global <see cref="SelectionLimits"/> to enforce, or <see langword="null"/> to clear.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetSelectionLimitsAsync(
            SelectionLimits? limits,
            CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.SetSelectionLimitsAsync(CropperComponentId, limits, cancellationToken);
        }

        /// <summary>
        /// Configure synchronous client-side selection dimension and aspect ratio limits for a specific Cropper.js v2 selection
        /// by zero-based index. Each positive property overrides the corresponding global limit configured via
        /// <see cref="SetSelectionLimitsAsync"/>, while omitted (<see langword="null"/>) properties inherit the global limit.
        /// Pass <see langword="null"/> for <paramref name="limits"/> to remove all overrides for that selection.
        /// </summary>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="limits">The per-selection <see cref="SelectionLimits"/> overrides, or <see langword="null"/> to clear.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetSelectionLimitsByIndexAsync(
            int selectionIndex,
            SelectionLimits? limits,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return CropperJsInterop!.SetSelectionLimitsByIndexAsync(CropperComponentId, selectionIndex, limits, cancellationToken);
        }

        /// <summary>
        /// Change the cropper selection position and size.
        /// </summary>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="width">The optional selection width. Defaults to the current width when omitted.</param>
        /// <param name="height">The optional selection height. Defaults to the current height when omitted.</param>
        /// <param name="aspectRatio">The optional selection aspect ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ChangeSelectionAsync(
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ChangeSelectionAsync(CropperComponentId, x, y, width, height, aspectRatio, cancellationToken);
        }

        /// <summary>
        /// Change a Cropper.js v2 selection by zero-based selection index.
        /// </summary>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="width">The optional selection width. Defaults to the current width when omitted.</param>
        /// <param name="height">The optional selection height. Defaults to the current height when omitted.</param>
        /// <param name="aspectRatio">The optional selection aspect ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ChangeSelectionByIndexAsync(int selectionIndex, decimal x, decimal y, decimal? width = null, decimal? height = null, decimal? aspectRatio = null, CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return CropperJsInterop!.ChangeSelectionByIndexAsync(CropperComponentId, selectionIndex, x, y, width, height, aspectRatio, cancellationToken);
        }

        /// <summary>
        /// Create a new Cropper.js v2 selection when multiple selection mode is enabled.
        /// </summary>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="width">The selection width.</param>
        /// <param name="height">The selection height.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask CreateSelectionAsync(decimal x, decimal y, decimal width, decimal height, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.CreateSelectionAsync(CropperComponentId, x, y, width, height, cancellationToken);
        }

        /// <summary>
        /// Remove a Cropper.js v2 selection by zero-based selection index.
        /// </summary>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask RemoveSelectionByIndexAsync(int selectionIndex, CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return CropperJsInterop!.RemoveSelectionByIndexAsync(CropperComponentId, selectionIndex, cancellationToken);
        }

        /// <summary>
        /// Set the figure/shape attribute on the active cropper selection.
        /// </summary>
        /// <param name="shape">The selection figure (for example <c>"default"</c>, <c>"circle"</c>, <c>"pentagon"</c>).</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetSelectionShapeAsync(string shape, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.SetSelectionShapeAsync(CropperComponentId, shape, cancellationToken);
        }

        /// <summary>
        /// Set a Cropper.js v2 selection figure by zero-based selection index.
        /// </summary>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="shape">The selection figure.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetSelectionShapeByIndexAsync(int selectionIndex, string shape, CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return CropperJsInterop!.SetSelectionShapeByIndexAsync(CropperComponentId, selectionIndex, shape, cancellationToken);
        }

        /// <summary>
        /// Get the number of Cropper.js v2 selection elements.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing selection count.</returns>
        public ValueTask<int> GetSelectionCountAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.GetSelectionCountAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Get the current Cropper.js v2 selection elements as a Blazor collection.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the current selections.</returns>
        public ValueTask<IReadOnlyList<CropperSelectionData>> GetSelectionsDataAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.GetSelectionsDataAsync(CropperComponentId, cancellationToken);
        }
    }
}
