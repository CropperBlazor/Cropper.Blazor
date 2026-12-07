using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Services
{
    public partial class CropperJsInterop
    {
        /// <summary>
        /// Get the current Cropper.js v2 selection elements for a cropper component.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the current selections.</returns>
        public async ValueTask<IReadOnlyList<CropperSelectionData>> GetSelectionsDataAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            return await _jsRuntime!.InvokeAsync<IReadOnlyList<CropperSelectionData>>(
                CropperJsInteropMethods.GetSelectionsData,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Reset the cropper selection to its initial state.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask ResetSelectionAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.ResetSelection,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Center the cropper selection within the canvas.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask CenterSelectionAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.CenterSelection,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Clear the cropper selection.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask ClearSelectionAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.ClearSelection,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Refresh the position and size of the active Cropper.js v2 selection element.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask RenderSelectionAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.RenderSelection,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Move the cropper selection by relative offsets.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The relative offset distance on the x-axis.</param>
        /// <param name="y">The optional relative offset distance on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask MoveSelectionAsync(
            [NotNull] Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.MoveSelection,
                cancellationToken,
                cropperComponentId,
                x,
                y);
        }

        /// <summary>
        /// Move the cropper selection to an absolute point.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask MoveSelectionToAsync(
            [NotNull] Guid cropperComponentId,
            decimal x,
            decimal y,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.MoveSelectionTo,
                cancellationToken,
                cropperComponentId,
                x,
                y);
        }

        /// <summary>
        /// Resize the active cropper selection using a Cropper.js v2 resize action.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="action">The resize action (for example <see cref="CropperAction.ResizeNorthEast"/>).</param>
        /// <param name="offsetX">The optional horizontal resize offset.</param>
        /// <param name="offsetY">The optional vertical resize offset.</param>
        /// <param name="aspectRatio">The optional aspect ratio for this resize operation.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask ResizeSelectionAsync(
            [NotNull] Guid cropperComponentId,
            CropperAction action,
            decimal? offsetX = null,
            decimal? offsetY = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.ResizeSelection,
                cancellationToken,
                cropperComponentId,
                action.ToEnumString(),
                offsetX,
                offsetY,
                aspectRatio);
        }

        /// <summary>
        /// Zoom the active cropper selection by a relative scale factor.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="scale">The relative zoom factor.</param>
        /// <param name="x">The optional zoom center x-axis coordinate.</param>
        /// <param name="y">The optional zoom center y-axis coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask ZoomSelectionAsync(
            [NotNull] Guid cropperComponentId,
            decimal scale,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.ZoomSelection,
                cancellationToken,
                cropperComponentId,
                scale,
                x,
                y);
        }

        /// <summary>
        /// Change the cropper selection position and size.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="width">The selection width.</param>
        /// <param name="height">The selection height.</param>
        /// <param name="aspectRatio">The optional selection aspect ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask ChangeSelectionAsync(
            [NotNull] Guid cropperComponentId,
            decimal x,
            decimal y,
            decimal width,
            decimal height,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.ChangeSelection,
                cancellationToken,
                cropperComponentId,
                x,
                y,
                width,
                height,
                aspectRatio);
        }

        /// <summary>
        /// Create a new Cropper.js v2 selection when multiple selection mode is enabled.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="width">The selection width.</param>
        /// <param name="height">The selection height.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask CreateSelectionAsync(
            [NotNull] Guid cropperComponentId,
            decimal x,
            decimal y,
            decimal width,
            decimal height,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.CreateSelection,
                cancellationToken,
                cropperComponentId,
                x,
                y,
                width,
                height);
        }

        /// <summary>
        /// Remove a cropper selection by zero-based selection index.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask RemoveSelectionByIndexAsync(
            [NotNull] Guid cropperComponentId,
            int selectionIndex,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.RemoveSelectionByIndex,
                cancellationToken,
                cropperComponentId,
                selectionIndex);
        }

        /// <summary>
        /// Change a cropper selection by zero-based selection index.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="width">The selection width.</param>
        /// <param name="height">The selection height.</param>
        /// <param name="aspectRatio">The optional selection aspect ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask ChangeSelectionByIndexAsync(
            [NotNull] Guid cropperComponentId,
            int selectionIndex,
            decimal x,
            decimal y,
            decimal width,
            decimal height,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.ChangeSelectionByIndex,
                cancellationToken,
                cropperComponentId,
                selectionIndex,
                x,
                y,
                width,
                height,
                aspectRatio);
        }

        /// <summary>
        /// Set the figure/shape attribute on the active cropper selection.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="shape">The selection figure (for example <c>"default"</c>, <c>"circle"</c>, <c>"pentagon"</c>).</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask SetSelectionShapeAsync(
            [NotNull] Guid cropperComponentId,
            string shape,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.SetSelectionShape,
                cancellationToken,
                cropperComponentId,
                shape);
        }

        /// <summary>
        /// Set a cropper selection figure by zero-based selection index.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="shape">The selection figure.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask SetSelectionShapeByIndexAsync(
            [NotNull] Guid cropperComponentId,
            int selectionIndex,
            string shape,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.SetSelectionShapeByIndex,
                cancellationToken,
                cropperComponentId,
                selectionIndex,
                shape);
        }

        /// <summary>
        /// Get the number of Cropper.js v2 selection elements for a cropper component.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing selection count.</returns>
        public async ValueTask<int> GetSelectionCountAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            return await _jsRuntime!.InvokeAsync<int>(
                CropperJsInteropMethods.GetSelectionCount,
                cancellationToken,
                cropperComponentId);
        }
    }
}
