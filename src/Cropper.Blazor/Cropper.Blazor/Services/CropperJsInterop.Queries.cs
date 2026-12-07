using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Models;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Services
{
    public partial class CropperJsInterop
    {
        /// <summary>
        /// Get the canvas position and size data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CanvasData}"/> representing result canvas data asynchronous operation.</returns>
        public async ValueTask<CanvasData> GetCanvasDataAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            return await _jsRuntime!.InvokeAsync<CanvasData>(
                CropperJsInteropMethods.GetCanvasData,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Get the container size data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{ContainerData}"/> representing result container data asynchronous operation.</returns>
        public async ValueTask<ContainerData> GetContainerDataAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            return await _jsRuntime!.InvokeAsync<ContainerData>(
                CropperJsInteropMethods.GetContainerData,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Get the crop box position and size data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CropBoxData}"/> representing result crop box data asynchronous operation.</returns>
        public async ValueTask<CropBoxData> GetCropBoxDataAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            return await _jsRuntime!.InvokeAsync<CropBoxData>(
                CropperJsInteropMethods.GetCropBoxData,
                cancellationToken,
                cropperComponentId);
        }

        /// <summary>
        /// Get a canvas element reference drawn from the full Cropper.js v2 canvas in background via <see cref="CroppedCanvasReceiver"/>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="getCroppedCanvasOptions">The optional config options.</param>
        /// <param name="croppedCanvasReceiverReference">Reference to cropped canvas receiver.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public async ValueTask GetCanvasInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions? getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.GetCanvasInBackground,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                croppedCanvasReceiverReference);
        }

        /// <summary>
        /// Get a canvas drawn the cropped image in background.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="getCroppedCanvasOptions">The config options.</param>
        /// <param name="croppedCanvasReceiverReference">Reference to cropped canvas receiver.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CroppedCanvas}"/> representing result canvas asynchronous operation.</returns>
        public async ValueTask GetCroppedCanvasInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.GetCroppedCanvasInBackground,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                croppedCanvasReceiverReference);
        }

        /// <summary>
        /// Get a canvas element reference from the active cropper selection in background via <see cref="CroppedCanvasReceiver"/>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="getCroppedCanvasOptions">The config options.</param>
        /// <param name="croppedCanvasReceiverReference">Reference to cropped canvas receiver.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public async ValueTask GetSelectionCanvasInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.GetSelectionCanvasInBackground,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                croppedCanvasReceiverReference);
        }

        /// <summary>
        /// Get a canvas element reference from a Cropper.js v2 selection by zero-based index in background via <see cref="CroppedCanvasReceiver"/>.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="getCroppedCanvasOptions">The config options.</param>
        /// <param name="croppedCanvasReceiverReference">Reference to cropped canvas receiver.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public async ValueTask GetSelectionCanvasByIndexInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<CroppedCanvasReceiver> croppedCanvasReceiverReference,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.GetSelectionCanvasByIndexInBackground,
                cancellationToken,
                cropperComponentId,
                selectionIndex,
                getCroppedCanvasOptions,
                croppedCanvasReceiverReference);
        }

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
        public async ValueTask GetCanvasDataInBackgroundAsync(
            [NotNull] IJSObjectReference canvasReference,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            int? maximumReceiveChunkSize,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.SendCanvasInChunks,
                cancellationToken,
                canvasReference,
                imageReceiverReference,
                type,
                number,
                ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize));
        }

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
        public async ValueTask GetCanvasObjectUrlInBackgroundAsync(
            [NotNull] IJSObjectReference canvasReference,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.SendCanvasObjectUrlInBackground,
                cancellationToken,
                canvasReference,
                imageReceiverReference,
                type,
                number,
                effectiveMaximumReceiveChunkSize);
        }

        /// <summary>
        /// Get the cropped area position and size data (base on the original image).
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="rounded">Indicate if round the data values or not.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CropperData}"/> representing result cropped data asynchronous operation.</returns>
        public async ValueTask<CropperData> GetDataAsync(
            [NotNull] Guid cropperComponentId,
            bool rounded,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            return await _jsRuntime!.InvokeAsync<CropperData>(
                CropperJsInteropMethods.GetData,
                cancellationToken,
                cropperComponentId,
                rounded);
        }

        /// <summary>
        /// Get the image position and size data.
        /// </summary>
        /// <param name="cropperComponentId">The identifier of the cropper component.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{ImageData}"/> representing result image data asynchronous operation.</returns>
        public async ValueTask<ImageData> GetImageDataAsync(
            [NotNull] Guid cropperComponentId,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            return await _jsRuntime!.InvokeAsync<ImageData>(
                CropperJsInteropMethods.GetImageData,
                cancellationToken,
                cropperComponentId);
        }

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
        public async ValueTask GetCroppedCanvasDataInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            int? maximumReceiveChunkSize,
            CancellationToken cancellationToken = default)
        {
            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime.InvokeVoidAsync(
                CropperJsInteropMethods.SendImageInChunks,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                imageReceiverReference,
                type,
                number,
                ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize));
        }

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
        public async ValueTask GetCroppedCanvasObjectUrlInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.SendCroppedCanvasObjectUrlInBackground,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                imageReceiverReference,
                type,
                number,
                effectiveMaximumReceiveChunkSize);
        }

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
        public async ValueTask GetSelectionCanvasObjectUrlInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.SendSelectionCanvasObjectUrlInBackground,
                cancellationToken,
                cropperComponentId,
                getCroppedCanvasOptions,
                imageReceiverReference,
                type,
                number,
                effectiveMaximumReceiveChunkSize);
        }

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
        public async ValueTask GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
            [NotNull] Guid cropperComponentId,
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            [NotNull] DotNetObjectReference<ImageReceiver> imageReceiverReference,
            string type,
            float number,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            await TryLoadModuleAsync(cancellationToken);

            await _jsRuntime!.InvokeVoidAsync(
                CropperJsInteropMethods.SendSelectionCanvasObjectUrlByIndexInBackground,
                cancellationToken,
                cropperComponentId,
                selectionIndex,
                getCroppedCanvasOptions,
                imageReceiverReference,
                type,
                number,
                effectiveMaximumReceiveChunkSize);
        }
    }
}
