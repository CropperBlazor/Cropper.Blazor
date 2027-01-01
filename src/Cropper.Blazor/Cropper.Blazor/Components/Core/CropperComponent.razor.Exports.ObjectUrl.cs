using System;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;

namespace Cropper.Blazor.Components
{
    public partial class CropperComponent
    {
        /// <summary>
        /// Encodes an already-received <see cref="CroppedCanvas"/> into a browser <c>blob:</c> Object URL in the background
        /// without transferring image bytes across the .NET/JavaScript boundary, delivering only the UTF-8 Object URL via <see cref="ImageReceiver"/>.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="croppedCanvas">The <see cref="CroppedCanvas"/> received asynchronously from JavaScript.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="croppedCanvas"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL.</returns>
        public ValueTask<ImageReceiver> GetCanvasObjectUrlInBackgroundAsync(
            CroppedCanvas croppedCanvas,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            if (croppedCanvas is null)
            {
                throw new ArgumentNullException(nameof(croppedCanvas));
            }

            ImageReceiver.ValidateExportParameters(quality, maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithReceiverAsync(
                receiverReference => CropperJsInterop!.GetCanvasObjectUrlInBackgroundAsync(
                    croppedCanvas.JSRuntimeObjectRef,
                    receiverReference,
                    type,
                    quality,
                    cancellationToken,
                    maximumReceiveChunkSize),
                cancellationToken);
        }

        /// <summary>
        /// Renders the cropped image into a browser <c>blob:</c> Object URL in the background without transferring image bytes
        /// across the .NET/JavaScript boundary, delivering only the UTF-8 Object URL via <see cref="ImageReceiver"/>.
        /// Ideal for zero-copy preview rendering (<c>&lt;img src&gt;</c>) and downloads across Blazor WebAssembly, Server, and Hybrid.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The optional <see cref="GetCroppedCanvasOptions"/> used to get a cropped canvas. Defaults to a new <see cref="GetCroppedCanvasOptions"/> when <see langword="null"/>.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL.</returns>
        public ValueTask<ImageReceiver> GetCroppedCanvasObjectUrlInBackgroundAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            ImageReceiver.ValidateExportParameters(quality, maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithReceiverAsync(
                receiverReference => CropperJsInterop!.GetCroppedCanvasObjectUrlInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions ?? new GetCroppedCanvasOptions(),
                    receiverReference,
                    type,
                    quality,
                    cancellationToken,
                    maximumReceiveChunkSize),
                cancellationToken);
        }

        /// <summary>
        /// Renders the active selection directly into a browser <c>blob:</c> Object URL in the background in a single interop hop
        /// without creating an intermediate <see cref="CroppedCanvas"/> handle or transferring image bytes to .NET.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The <see cref="GetCroppedCanvasOptions"/> used to get a selection canvas.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL.</returns>
        public ValueTask<ImageReceiver> GetSelectionCanvasObjectUrlInBackgroundAsync(
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            ImageReceiver.ValidateExportParameters(quality, maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithReceiverAsync(
                receiverReference => CropperJsInterop!.GetSelectionCanvasObjectUrlInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions,
                    receiverReference,
                    type,
                    quality,
                    cancellationToken,
                    maximumReceiveChunkSize),
                cancellationToken);
        }

        /// <summary>
        /// Renders a specific selection by zero-based index directly into a browser <c>blob:</c> Object URL in the background
        /// in a single interop hop without creating an intermediate <see cref="CroppedCanvas"/> handle or transferring image bytes to .NET.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="getCroppedCanvasOptions">The <see cref="GetCroppedCanvasOptions"/> used to get a selection canvas.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative or <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL.</returns>
        public ValueTask<ImageReceiver> GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            CropperValidation.ValidateSelectionIndex(selectionIndex);

            ImageReceiver.ValidateExportParameters(quality, maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithReceiverAsync(
                receiverReference => CropperJsInterop!.GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
                    CropperComponentId,
                    selectionIndex,
                    getCroppedCanvasOptions,
                    receiverReference,
                    type,
                    quality,
                    cancellationToken,
                    maximumReceiveChunkSize),
                cancellationToken);
        }

        /// <summary>
        /// Renders the cropped image into a browser <c>blob:</c> Object URL in the background without transferring image bytes
        /// across the .NET/JavaScript boundary and returns the created UTF-8 Object URL string.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The optional <see cref="GetCroppedCanvasOptions"/> used to configure the output canvas.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="ImageProcessingException">Thrown when JavaScript reports an image encoding or canvas processing error.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> GetCroppedCanvasObjectUrlAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetCroppedCanvasObjectUrlInBackgroundAsync(
                getCroppedCanvasOptions,
                type,
                quality,
                cancellationToken,
                maximumReceiveChunkSize);

            return await receiver.GetObjectUrlAsync(cancellationToken);
        }

        /// <summary>
        /// Renders the active selection directly into a browser <c>blob:</c> Object URL in the background
        /// without transferring image bytes across the .NET/JavaScript boundary and returns the created UTF-8 Object URL string.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The optional <see cref="GetCroppedCanvasOptions"/> used to configure the output canvas.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="ImageProcessingException">Thrown when JavaScript reports an image encoding or canvas processing error.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> GetSelectionCanvasObjectUrlAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetSelectionCanvasObjectUrlInBackgroundAsync(
                getCroppedCanvasOptions ?? new GetCroppedCanvasOptions(),
                type,
                quality,
                cancellationToken,
                maximumReceiveChunkSize);

            return await receiver.GetObjectUrlAsync(cancellationToken);
        }

        /// <summary>
        /// Renders a specific selection by zero-based index directly into a browser <c>blob:</c> Object URL in the background
        /// without transferring image bytes across the .NET/JavaScript boundary and returns the created UTF-8 Object URL string.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="getCroppedCanvasOptions">The optional <see cref="GetCroppedCanvasOptions"/> used to configure the output canvas.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative or <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="ImageProcessingException">Thrown when JavaScript reports an image encoding or canvas processing error.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> GetSelectionCanvasObjectUrlByIndexAsync(
            int selectionIndex,
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
                selectionIndex,
                getCroppedCanvasOptions ?? new GetCroppedCanvasOptions(),
                type,
                quality,
                cancellationToken,
                maximumReceiveChunkSize);

            return await receiver.GetObjectUrlAsync(cancellationToken);
        }

        /// <summary>
        /// Renders the full Cropper.js v2 canvas element directly into a browser <c>blob:</c> Object URL in the background
        /// in a single interop hop without creating an intermediate <see cref="CroppedCanvas"/> handle or transferring image bytes to .NET.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The optional <see cref="GetCroppedCanvasOptions"/> used to configure the output canvas.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="ImageProcessingException">Thrown when JavaScript reports an image encoding or canvas processing error.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public ValueTask<string> GetCanvasObjectUrlAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            ImageReceiver.ValidateExportParameters(quality, maximumReceiveChunkSize);

            return ImageReceiver.InvokeForObjectUrlAsync(
                receiverReference => CropperJsInterop!.GetFullCanvasObjectUrlInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions,
                    receiverReference,
                    type,
                    quality,
                    cancellationToken,
                    maximumReceiveChunkSize),
                cancellationToken);
        }

        /// <summary>
        /// Encodes an already-received <see cref="CroppedCanvas"/> into a browser <c>blob:</c> Object URL in the background
        /// without transferring image bytes across the .NET/JavaScript boundary and returns the created UTF-8 Object URL string.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when the Object URL is no longer needed.
        /// </summary>
        /// <param name="croppedCanvas">The <see cref="CroppedCanvas"/> received asynchronously from JavaScript.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="croppedCanvas"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="ImageProcessingException">Thrown when JavaScript reports an image encoding or canvas processing error.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> GetCanvasObjectUrlAsync(
            CroppedCanvas croppedCanvas,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetCanvasObjectUrlInBackgroundAsync(
                croppedCanvas,
                type,
                quality,
                cancellationToken,
                maximumReceiveChunkSize);

            return await receiver.GetObjectUrlAsync(cancellationToken);
        }
    }
}

