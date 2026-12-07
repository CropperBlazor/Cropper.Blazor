using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Base;
using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Services
{
    /// <summary>
    /// Provides the metadata of a ICropperJsInterop.
    /// </summary>
    public interface ICropperJsInterop : IBaseJsInterop
    {
        /// <summary>
        /// Initializes cropper. 
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="image">Reference to img html-DOM</param>
        /// <param name="options">Cropper options</param>
        /// <param name="cropperComponentBase">Reference to base cropper component. Default equal to 'this' object.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask InitCropperAsync(
            Guid cropperComponentId,
            [NotNull] ElementReference image,
            [NotNull] Options options,
            [NotNull] DotNetObjectReference<ICropperComponentBase> cropperComponentBase,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Initializes a viewer for an existing cropper component.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="viewerElement">Reference to the viewer host element.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="selectionIndex">The optional selection index to bind the viewer to. When null, the active selection is used.</param>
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
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask InitializeViewerAsync(
            Guid cropperComponentId,
            [NotNull] ElementReference viewerElement,
            ViewerElementOptions? viewerOptions,
            CancellationToken cancellationToken = default,
            int? selectionIndex = null);

        /// <summary>
        /// Clear the crop box.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ClearAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Show the crop box manually.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask CropAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Destroy the cropper and remove the instance from the image.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask DestroyAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Disable (freeze) the cropper.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask DisableAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Enable (unfreeze) the cropper.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask EnableAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the canvas position and size data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CanvasData}"/> representing result canvas data asynchronous operation.</returns>
        ValueTask<CanvasData> GetCanvasDataAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the container size data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{ContainerData}"/> representing result container data asynchronous operation.</returns>
        ValueTask<ContainerData> GetContainerDataAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the crop box position and size data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CropBoxData}"/> representing result crop box data asynchronous operation.</returns>
        ValueTask<CropBoxData> GetCropBoxDataAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the cropped area position and size data (base on the original image).
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="rounded">Indicate if round the data values or not.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CropperData}"/> representing result cropped data asynchronous operation.</returns>
        ValueTask<CropperData> GetDataAsync(
            Guid cropperComponentId,
            bool rounded,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the image position and size data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{ImageData}"/> representing result image data asynchronous operation.</returns>
        ValueTask<ImageData> GetImageDataAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Move the canvas with relative offsets.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="offsetX">The relative offset distance on the x-axis.</param>
        /// <param name="offsetY">The relative offset distance on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask MoveAsync(
            Guid cropperComponentId,
            decimal offsetX,
            decimal? offsetY,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Move the canvas to an absolute point.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask MoveToAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Center the image within the cropper canvas.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="size">The center sizing mode. Supported values are <c>contain</c> and <c>cover</c>.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask CenterAsync(
            Guid cropperComponentId,
            string size,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Center the image within the cropper canvas using a typed <see cref="CropperImageFit"/> sizing mode.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="size">The center sizing mode.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask CenterAsync(
            Guid cropperComponentId,
            CropperImageFit size,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Skew the image by relative angles.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The skew angle in radians along the x-axis.</param>
        /// <param name="y">The optional skew angle in radians along the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SkewAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Translate the image by relative offsets.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The relative translation distance on the x-axis.</param>
        /// <param name="y">The optional relative translation distance on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask TranslateAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Multiply the current image transformation matrix by a 2D affine transformation matrix.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="a">Horizontal scaling (m11).</param>
        /// <param name="b">Vertical skewing (m12).</param>
        /// <param name="c">Horizontal skewing (m21).</param>
        /// <param name="d">Vertical scaling (m22).</param>
        /// <param name="e">Horizontal translation (dx).</param>
        /// <param name="f">Vertical translation (dy).</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask TransformAsync(
            Guid cropperComponentId,
            decimal a,
            decimal b,
            decimal c,
            decimal d,
            decimal e,
            decimal f,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Replace the current image transformation matrix with a 6-element 2D affine matrix <c>[a, b, c, d, e, f]</c>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="matrix">The 6-element transformation matrix.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetTransformAsync(
            Guid cropperComponentId,
            decimal[] matrix,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the current 6-element 2D affine transformation matrix <c>[a, b, c, d, e, f]</c> of the image.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the 6-element transformation matrix.</returns>
        ValueTask<decimal[]> GetTransformAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Reset the image transformation matrix to its initial state.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ResetTransformAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Set minimum and maximum zoom ratio bounds for the image.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="minRatio">The optional minimum allowed zoom ratio.</param>
        /// <param name="maxRatio">The optional maximum allowed zoom ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetZoomLimitsAsync(
            Guid cropperComponentId,
            decimal? minRatio = null,
            decimal? maxRatio = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Reset the cropper selection to its initial state.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ResetSelectionAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Center the cropper selection within the canvas.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask CenterSelectionAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Clear the cropper selection.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ClearSelectionAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Refresh the position and size of the active Cropper.js v2 selection element.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask RenderSelectionAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Move the cropper selection by relative offsets.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The relative offset distance on the x-axis.</param>
        /// <param name="y">The optional relative offset distance on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask MoveSelectionAsync(
            Guid cropperComponentId,
            decimal x,
            decimal? y = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Move the cropper selection to an absolute point.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask MoveSelectionToAsync(
            Guid cropperComponentId,
            decimal x,
            decimal y,
            CancellationToken cancellationToken = default);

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
        ValueTask ResizeSelectionAsync(
            Guid cropperComponentId,
            CropperAction action,
            decimal? offsetX = null,
            decimal? offsetY = null,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Zoom the active cropper selection by a relative scale factor.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="scale">The relative zoom factor.</param>
        /// <param name="x">The optional zoom center x-axis coordinate.</param>
        /// <param name="y">The optional zoom center y-axis coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ZoomSelectionAsync(
            Guid cropperComponentId,
            decimal scale,
            decimal? x = null,
            decimal? y = null,
            CancellationToken cancellationToken = default);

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
        ValueTask ChangeSelectionAsync(
            Guid cropperComponentId,
            decimal x,
            decimal y,
            decimal width,
            decimal height,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default);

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
        ValueTask CreateSelectionAsync(
            Guid cropperComponentId,
            decimal x,
            decimal y,
            decimal width,
            decimal height,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Remove a Cropper.js v2 selection by zero-based selection index.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask RemoveSelectionByIndexAsync(
            Guid cropperComponentId,
            int selectionIndex,
            CancellationToken cancellationToken = default);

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
        ValueTask ChangeSelectionByIndexAsync(
            Guid cropperComponentId,
            int selectionIndex,
            decimal x,
            decimal y,
            decimal width,
            decimal height,
            decimal? aspectRatio = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Set the figure/shape attribute on the active cropper selection.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="shape">The selection figure (for example <c>"default"</c>, <c>"circle"</c>, <c>"pentagon"</c>).</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetSelectionShapeAsync(
            Guid cropperComponentId,
            string shape,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Set a cropper selection figure by zero-based selection index.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="shape">The selection figure.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetSelectionShapeByIndexAsync(
            Guid cropperComponentId,
            int selectionIndex,
            string shape,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the number of Cropper.js v2 selection elements for a cropper component.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing selection count.</returns>
        ValueTask<int> GetSelectionCountAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get the current Cropper.js v2 selection elements for a cropper component.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the current selections.</returns>
        ValueTask<IReadOnlyList<CropperSelectionData>> GetSelectionsDataAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Replace the image's src in the active Cropper.js v2 instance.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="url">The new URL.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ReplaceAsync(
            Guid cropperComponentId,
            string url,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Streams a replacement image file in the background without blocking the UI thread, updates the active cropper instance,
        /// and delivers the created UTF-8 Object URL to <see cref="ImageReceiver"/>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="imageStream">The <see cref="DotNetStreamReference"/> containing the replacement image file stream.</param>
        /// <param name="imageReceiverReference">Reference to the <see cref="ImageReceiver"/> receiving the created UTF-8 Object URL chunks or error.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <param name="revokePreviousBlobUrl">When <see langword="true"/>, revokes the previous <c>blob:</c> URL on the active <c>cropper-image</c> element in JavaScript after swapping. Defaults to <see langword="false"/> to stay consistent with v1.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous interop initiation.</returns>
        ValueTask ReplaceImageInBackgroundAsync(
            Guid cropperComponentId,
            [NotNull] DotNetStreamReference imageStream,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false);

        /// <summary>
        /// Replaces the active cropper image directly from a selected file on an HTML <c>&lt;input type="file"&gt;</c> element
        /// with zero byte copying across the .NET/JavaScript boundary, delivering the created UTF-8 Object URL to <see cref="ImageReceiver"/>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="inputFileElement">The <see cref="ElementReference"/> pointing to the HTML file input element (e.g. <c>InputFile.Element</c>).</param>
        /// <param name="imageReceiverReference">Reference to the <see cref="ImageReceiver"/> receiving the created UTF-8 Object URL chunks or error.</param>
        /// <param name="fileIndex">The zero-based index of the selected file in <c>input.files</c>. Defaults to <c>0</c>.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <param name="revokePreviousBlobUrl">When <see langword="true"/>, revokes the previous <c>blob:</c> URL on the active <c>cropper-image</c> element in JavaScript after swapping. Defaults to <see langword="false"/> to stay consistent with v1.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous interop initiation.</returns>
        ValueTask ReplaceImageFromInputElementInBackgroundAsync(
            Guid cropperComponentId,
            ElementReference inputFileElement,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            int fileIndex = 0,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false);

        /// <summary>
        /// Reset the image and crop box to their initial states.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ResetAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Rotate the canvas with a relative degree.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="degree">The rotate degree.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="x">The optional horizontal rotation origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <param name="y">The optional vertical rotation origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask RotateAsync(
            Guid cropperComponentId,
            decimal degree,
            CancellationToken cancellationToken = default,
            decimal? x = null,
            decimal? y = null);

        /// <summary>
        /// Rotate the canvas to an absolute degree.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="degree">The rotate degree.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask RotateToAsync(
            Guid cropperComponentId,
            decimal degree,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Scale the image.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="scaleX">The scale ratio on the x-axis.</param>
        /// <param name="scaleY">The scale ratio on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ScaleAsync(
            Guid cropperComponentId,
            decimal scaleX,
            decimal scaleY,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Scale the image on the x-axis.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="scaleX">The scale ratio on the x-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ScaleXAsync(
            Guid cropperComponentId,
            decimal scaleX,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Scale the image on the y-axis.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="scaleY">The scale ratio on the y-axis.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ScaleYAsync(
            Guid cropperComponentId,
            decimal scaleY,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Set the canvas position and size with new data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="setCanvasDataOptions">The new canvas data.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetCanvasDataAsync(
            Guid cropperComponentId,
            SetCanvasDataOptions setCanvasDataOptions,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Set the crop box position and size with new data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cropBoxDataOptions">The new crop box data.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetCropBoxDataAsync(
            Guid cropperComponentId,
            SetCropBoxDataOptions cropBoxDataOptions,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Set the cropped area position and size with new data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="setDataOptions">The new data.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetDataAsync(
            Guid cropperComponentId,
            SetDataOptions setDataOptions,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Change the active action on the Cropper.js v2 canvas element.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="action">The new <see cref="CropperAction"/>.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetActionAsync(
            Guid cropperComponentId,
            CropperAction action,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Change the drag mode.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="dragMode">The new drag mode.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetDragModeAsync(
            Guid cropperComponentId,
            DragMode dragMode,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Change the position and/or size of the Cropper.js v2 shade element.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="x">The x-axis coordinate.</param>
        /// <param name="y">The y-axis coordinate.</param>
        /// <param name="width">The optional shade width.</param>
        /// <param name="height">The optional shade height.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ChangeShadeAsync(
            Guid cropperComponentId,
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Reset the Cropper.js v2 shade element to its initial position and size.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ResetShadeAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Refresh the position and size of the Cropper.js v2 shade element.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask RenderShadeAsync(
            Guid cropperComponentId,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Zoom the canvas with a relative ratio.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="ratio">The target ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="x">The optional horizontal zoom origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <param name="y">The optional vertical zoom origin coordinate. Defaults to the center of the image when <see langword="null"/>.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ZoomAsync(
            Guid cropperComponentId,
            decimal ratio,
            CancellationToken cancellationToken = default,
            decimal? x = null,
            decimal? y = null);

        /// <summary>
        /// Zoom the canvas to an absolute ratio.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="ratio">The target ratio.</param>
        /// <param name="pivotX">The zoom pivot point X coordinate.</param>
        /// <param name="pivotY">The zoom pivot point Y coordinate.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask ZoomToAsync(
            Guid cropperComponentId,
            decimal ratio,
            decimal pivotX,
            decimal pivotY,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Change the aspect ratio of the crop box.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="aspectRatio">The new aspect ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask SetAspectRatioAsync(
            Guid cropperComponentId,
            decimal aspectRatio,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get a canvas element reference from the active cropper selection in background via <see cref="CroppedCanvasReceiver"/>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="getCroppedCanvasOptions">The config options.</param>
        /// <param name="croppedCanvasReceiverReference">Reference to cropped canvas receiver.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask GetSelectionCanvasInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get a canvas element reference from a Cropper.js v2 selection by zero-based index in background via <see cref="CroppedCanvasReceiver"/>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="getCroppedCanvasOptions">The config options.</param>
        /// <param name="croppedCanvasReceiverReference">Reference to cropped canvas receiver.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask GetSelectionCanvasByIndexInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Stream an existing JavaScript canvas element as chunked image data in background via <see cref="ImageReceiver"/>.
        /// </summary>
        /// <param name="canvasReference">JavaScript object reference to the source canvas element.</param>
        /// <param name="imageReceiverReference">Reference to image receiver.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="maximumReceiveChunkSize">The maximum size of each image chunk to receive, in bytes.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask GetCanvasDataInBackgroundAsync(
            [NotNull] IJSObjectReference canvasReference,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            int? maximumReceiveChunkSize,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Encodes an existing JavaScript canvas element into a browser Blob in the background without transferring image bytes
        /// to .NET, delivering only the resulting UTF-8 <c>blob:</c> Object URL via <see cref="ImageReceiver"/>.
        /// </summary>
        /// <param name="canvasReference">JavaScript object reference to the source canvas element.</param>
        /// <param name="imageReceiverReference">Reference to the image receiver receiving the UTF-8 Object URL.</param>
        /// <param name="type">A string indicating the image format (for example <c>image/png</c>, <c>image/jpeg</c>, or <c>image/webp</c>).</param>
        /// <param name="number">A number between 0 and 1 indicating the image quality for lossy formats.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous interop initiation.</returns>
        ValueTask GetCanvasObjectUrlInBackgroundAsync(
            [NotNull] IJSObjectReference canvasReference,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Renders the cropped image to a browser Blob in the background without transferring image bytes to .NET,
        /// delivering only the resulting UTF-8 <c>blob:</c> Object URL via <see cref="ImageReceiver"/>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="getCroppedCanvasOptions">The config options.</param>
        /// <param name="imageReceiverReference">Reference to the image receiver receiving the UTF-8 Object URL.</param>
        /// <param name="type">A string indicating the image format (for example <c>image/png</c>, <c>image/jpeg</c>, or <c>image/webp</c>).</param>
        /// <param name="number">A number between 0 and 1 indicating the image quality for lossy formats.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous interop initiation.</returns>
        ValueTask GetCroppedCanvasObjectUrlInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Renders the active selection directly into a browser <c>blob:</c> Object URL in the background
        /// without an intermediate <see cref="CroppedCanvas"/> interop handle or image byte transfer to .NET.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="getCroppedCanvasOptions">The config options.</param>
        /// <param name="imageReceiverReference">Reference to the image receiver receiving the UTF-8 Object URL.</param>
        /// <param name="type">A string indicating the image format (for example <c>image/png</c>, <c>image/jpeg</c>, or <c>image/webp</c>).</param>
        /// <param name="number">A number between 0 and 1 indicating the image quality for lossy formats.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous interop initiation.</returns>
        ValueTask GetSelectionCanvasObjectUrlInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Renders a specific selection by zero-based index directly into a browser <c>blob:</c> Object URL in the background
        /// without an intermediate <see cref="CroppedCanvas"/> interop handle or image byte transfer to .NET.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="getCroppedCanvasOptions">The config options.</param>
        /// <param name="imageReceiverReference">Reference to the image receiver receiving the UTF-8 Object URL.</param>
        /// <param name="type">A string indicating the image format (for example <c>image/png</c>, <c>image/jpeg</c>, or <c>image/webp</c>).</param>
        /// <param name="number">A number between 0 and 1 indicating the image quality for lossy formats.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous interop initiation.</returns>
        ValueTask GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null);

        /// <summary>
        /// Get a canvas drawn the cropped image in background.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="getCroppedCanvasOptions">The config options.</param>
        /// <param name="imageReceiverReference">Reference to image receiver.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression (such as image/jpeg or image/webp). A user agent will use its default quality value if this option is not specified, or if the number is outside the allowed range.
        /// Different browsers have different image encoder compression, usually it is 92 or 80 percent of the full image quality.
        /// </param>
        /// <param name="maximumReceiveChunkSize">
        /// The maximum size of each image chunk to receive, in bytes. For example, 65536 equals 64 KB.
        /// If specified, incoming image data will be split into chunks of this size during transmission.
        /// If null, the chunk size will be handled automatically based on the stream's native chunking behavior.
        /// This helps control memory usage and ensures compatibility with interop limits.
        /// </param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        ValueTask GetCroppedCanvasDataInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            int? maximumReceiveChunkSize,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get a canvas element reference drawn from the full Cropper.js v2 canvas in background via <see cref="CroppedCanvasReceiver"/>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="getCroppedCanvasOptions">The optional config options.</param>
        /// <param name="croppedCanvasReceiverReference">Reference to cropped canvas receiver.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        ValueTask GetCanvasInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions? getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Get a canvas drawn the cropped image in background.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="getCroppedCanvasOptions">The config options.</param>
        /// <param name="croppedCanvasReceiverReference">Reference to cropped canvas receiver.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CroppedCanvas}"/> representing result canvas asynchronous operation.</returns>
        ValueTask GetCroppedCanvasInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default);
    }
}
