using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Services
{
    public partial class CropperJsInterop
    {
        /// <summary>
        /// Initializes a viewer for an existing cropper component.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="viewerElement">Reference to the viewer host element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="selectionIndex">The optional selection index to bind the viewer to. When null, the active selection is used.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask InitializeViewerAsync(
            [NotNull] Guid cropperComponentId,
            [NotNull] ElementReference viewerElement,
            CancellationToken cancellationToken = default,
            int? selectionIndex = null)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.InitializeViewer,
                cancellationToken,
                cropperComponentId,
                viewerElement,
                selectionIndex);
        }

        /// <summary>
        /// Initializes a viewer for an existing cropper component with custom <c>&lt;cropper-viewer&gt;</c> options.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="viewerElement">Reference to the viewer host element.</param>
        /// <param name="viewerOptions">Optional attributes to apply to the underlying <c>&lt;cropper-viewer&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="selectionIndex">The optional selection index to bind the viewer to. When null, the active selection is used.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask InitializeViewerAsync(
            [NotNull] Guid cropperComponentId,
            [NotNull] ElementReference viewerElement,
            ViewerElementOptions? viewerOptions,
            CancellationToken cancellationToken = default,
            int? selectionIndex = null)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.InitializeViewer,
                cancellationToken,
                cropperComponentId,
                viewerElement,
                selectionIndex,
                viewerOptions);
        }
    }
}
