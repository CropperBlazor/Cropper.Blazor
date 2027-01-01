using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Services
{
    public partial class CropperJsInterop
    {
        /// <inheritdoc />
        public ValueTask InitializeViewerAsync(
            Guid cropperComponentId,
            [NotNull] ElementReference viewerElement,
            CancellationToken cancellationToken = default,
            int? selectionIndex = null)
        {
            if (selectionIndex.HasValue)
            {
                CropperValidation.ValidateSelectionIndex(selectionIndex.Value);
            }

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.InitializeViewer,
                cancellationToken,
                cropperComponentId,
                viewerElement,
                selectionIndex);
        }

        /// <inheritdoc />
        public ValueTask InitializeViewerAsync(
            Guid cropperComponentId,
            [NotNull] ElementReference viewerElement,
            ViewerElementOptions? viewerOptions,
            CancellationToken cancellationToken = default,
            int? selectionIndex = null)
        {
            if (selectionIndex.HasValue)
            {
                CropperValidation.ValidateSelectionIndex(selectionIndex.Value);
            }

            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.InitializeViewer,
                cancellationToken,
                cropperComponentId,
                viewerElement,
                selectionIndex,
                viewerOptions);
        }

        /// <inheritdoc />
        public ValueTask<bool> SyncStandaloneViewerAsync(
            [NotNull] ElementReference viewerElement,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleAsync<bool>(
                CropperJsInteropMethods.SyncStandaloneViewer,
                cancellationToken,
                viewerElement);
        }

        /// <inheritdoc />
        public ValueTask UnobserveViewerResizeAsync(
            [NotNull] ElementReference viewerElement,
            CancellationToken cancellationToken = default)
        {
            return InvokeModuleVoidAsync(
                CropperJsInteropMethods.UnobserveViewerResize,
                cancellationToken,
                viewerElement);
        }
    }
}
