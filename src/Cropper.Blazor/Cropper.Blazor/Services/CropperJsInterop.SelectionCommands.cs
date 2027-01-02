using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;

namespace Cropper.Blazor.Services
{
    public partial class CropperJsInterop
    {
        /// <inheritdoc />
        public ValueTask<IReadOnlyList<CropperSelectionData>> GetSelectionsDataAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleAsync<IReadOnlyList<CropperSelectionData>>(
                CropperJsInteropMethods.GetSelectionsData,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask ResetSelectionAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ResetSelection,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask CenterSelectionAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.CenterSelection,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask ClearSelectionAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ClearSelection,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask RenderSelectionAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.RenderSelection,
                cancellationToken,
                cropperComponentId);
        }

        /// <inheritdoc />
        public ValueTask MoveSelectionAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.MoveSelection,
                cancellationToken,
                cropperComponentId,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask MoveSelectionToAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.MoveSelectionTo,
                cancellationToken,
                cropperComponentId,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask ResizeSelectionAsync(
            Guid cropperComponentId,
            CropperAction action,
            decimal? offsetX = null,
            decimal? offsetY = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ResizeSelection,
                cancellationToken,
                cropperComponentId,
                action.ToEnumString(),
                offsetX,
                offsetY,
                aspectRatio);
        }

        /// <inheritdoc />
        public ValueTask ZoomSelectionAsync(
            Guid cropperComponentId,
            decimal scale,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ZoomSelection,
                cancellationToken,
                cropperComponentId,
                scale,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask ZoomSelectionByIndexAsync(
            Guid cropperComponentId,
            int selectionIndex,
            decimal scale,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ZoomSelectionByIndex,
                cancellationToken,
                cropperComponentId,
                selectionIndex,
                scale,
                x,
                y);
        }

        /// <inheritdoc />
        public ValueTask SetSelectionAspectRatioByIndexAsync(
            Guid cropperComponentId,
            int selectionIndex,
            decimal aspectRatio,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetSelectionAspectRatioByIndex,
                cancellationToken,
                cropperComponentId,
                selectionIndex,
                aspectRatio);
        }

        /// <inheritdoc />
        public ValueTask SetSelectionZoomableByIndexAsync(
            Guid cropperComponentId,
            int selectionIndex,
            bool zoomable,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetSelectionZoomableByIndex,
                cancellationToken,
                cropperComponentId,
                selectionIndex,
                zoomable);
        }

        /// <inheritdoc />
        public ValueTask SetSelectionLimitsAsync(
            Guid cropperComponentId,
            SelectionLimits? limits,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetSelectionLimits,
                cancellationToken,
                cropperComponentId,
                limits);
        }

        /// <inheritdoc />
        public ValueTask SetSelectionLimitsByIndexAsync(
            Guid cropperComponentId,
            int selectionIndex,
            SelectionLimits? limits,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetSelectionLimitsByIndex,
                cancellationToken,
                cropperComponentId,
                selectionIndex,
                limits);
        }

        /// <inheritdoc />
        public ValueTask ChangeSelectionAsync(
            Guid cropperComponentId,
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.ChangeSelection,
                cancellationToken,
                cropperComponentId,
                x,
                y,
                width,
                height,
                aspectRatio);
        }

        /// <inheritdoc />
        public ValueTask CreateSelectionAsync(
            Guid cropperComponentId,
            decimal x,
            decimal y,
            decimal width,
            decimal height,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.CreateSelection,
                cancellationToken,
                cropperComponentId,
                x,
                y,
                width,
                height);
        }

        /// <inheritdoc />
        public ValueTask RemoveSelectionByIndexAsync(
            Guid cropperComponentId,
            int selectionIndex,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.RemoveSelectionByIndex,
                cancellationToken,
                cropperComponentId,
                selectionIndex);
        }

        /// <inheritdoc />
        public ValueTask ChangeSelectionByIndexAsync(
            Guid cropperComponentId,
            int selectionIndex,
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return InvokeModuleVoidAsync(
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

        /// <inheritdoc />
        public ValueTask SetSelectionShapeAsync(
            Guid cropperComponentId,
            string shape,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetSelectionShape,
                cancellationToken,
                cropperComponentId,
                shape);
        }

        /// <inheritdoc />
        public ValueTask SetSelectionShapeByIndexAsync(
            Guid cropperComponentId,
            int selectionIndex,
            string shape,
            CancellationToken cancellationToken = default)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.SetSelectionShapeByIndex,
                cancellationToken,
                cropperComponentId,
                selectionIndex,
                shape);
        }

        /// <inheritdoc />
        public ValueTask<int> GetSelectionCountAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleAsync<int>(
                CropperJsInteropMethods.GetSelectionCount,
                cancellationToken,
                cropperComponentId);
        }
    }
}
