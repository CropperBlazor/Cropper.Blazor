using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Services
{
    public partial interface ICropperJsInterop
    {
        /// <summary>
        /// Initializes a viewer for an existing cropper component.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="viewerElement">Reference to the viewer host element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="selectionIndex">The optional selection index to bind the viewer to. When null, the active selection is used.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask InitializeViewerAsync(
            Guid cropperComponentId,
            [NotNull] ElementReference viewerElement,
            CancellationToken cancellationToken = default,
            int? selectionIndex = null);

        /// <summary>
        /// Initializes a viewer for an existing cropper component with custom <c>&lt;cropper-viewer&gt;</c> options.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="viewerElement">Reference to the viewer host element.</param>
        /// <param name="viewerOptions">Optional attributes to apply to the underlying <c>&lt;cropper-viewer&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="selectionIndex">The optional selection index to bind the viewer to. When null, the active selection is used.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask InitializeViewerAsync(
            Guid cropperComponentId,
            [NotNull] ElementReference viewerElement,
            ViewerElementOptions? viewerOptions,
            CancellationToken cancellationToken = default,
            int? selectionIndex = null);

        /// <summary>
        /// Synchronizes a standalone <c>&lt;cropper-viewer&gt;</c> custom element with its target <c>selection</c> selector and current attributes.
        /// </summary>
        /// <param name="viewerElement">Reference to the standalone <c>&lt;cropper-viewer&gt;</c> element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> returning <see langword="true"/> when the target selection was found and synchronized; otherwise <see langword="false"/>.</returns>
        ValueTask<bool> SyncStandaloneViewerAsync(
            [NotNull] ElementReference viewerElement,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Stops observing resize changes on a <c>&lt;cropper-viewer&gt;</c> element or host container.
        /// </summary>
        /// <param name="viewerElement">Reference to the viewer element or host container.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask UnobserveViewerResizeAsync(
            [NotNull] ElementReference viewerElement,
            CancellationToken cancellationToken = default);
    }
}
