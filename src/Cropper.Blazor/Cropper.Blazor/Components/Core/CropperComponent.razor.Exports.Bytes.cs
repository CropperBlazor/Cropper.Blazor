using System;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;

namespace Cropper.Blazor.Components
{
    public partial class CropperComponent
    {
        /// <summary>
        /// Stream an already-received <see cref="CroppedCanvas"/> as chunked image data in background without blocking the UI thread.
        /// </summary>
        /// <param name="croppedCanvas">The <see cref="CroppedCanvas"/> received asynchronously from JavaScript.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="maximumReceiveChunkSize">The maximum size of each image chunk to receive, in bytes.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="croppedCanvas"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> representing the asynchronous operation to stream canvas image data.</returns>
        public ValueTask<ImageReceiver> GetCanvasDataInBackgroundAsync(
            CroppedCanvas croppedCanvas,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            int? maximumReceiveChunkSize = null,
            CancellationToken cancellationToken = default)
        {
            if (croppedCanvas is null)
            {
                throw new ArgumentNullException(nameof(croppedCanvas));
            }

            ImageReceiver.ValidateExportParameters(quality, maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithReceiverAsync(
                receiverReference => CropperJsInterop!.GetCanvasDataInBackgroundAsync(
                    croppedCanvas.JSRuntimeObjectRef,
                    receiverReference,
                    type,
                    quality,
                    maximumReceiveChunkSize,
                    cancellationToken),
                cancellationToken);
        }

        /// <summary>
        /// Renders the cropped image in the background and streams the encoded image bytes in chunks via <see cref="ImageReceiver"/>
        /// without blocking the UI thread (lossless <c>image/png</c> by default).
        /// If it is not cropped, then encodes the whole image.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The optional <see cref="GetCroppedCanvasOptions"/> used to get a cropped canvas. Defaults to a new <see cref="GetCroppedCanvasOptions"/> when <see langword="null"/>.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression (such as image/jpeg or image/webp).
        /// Different browsers have different image encoder compression, usually it is 92 or 80 percent of the full image quality. The default value is 1 with maximum image quality.
        /// </param>
        /// <param name="maximumReceiveChunkSize">
        /// The maximum size of each image chunk to receive, in bytes. For example, 65536 equals 64 KB.
        /// If specified, incoming image data will be split into chunks of this size during transmission.
        /// When <see langword="null"/>, defaults to 30 KB on Blazor Server to stay within SignalR message limits, or uses the stream's native chunking behavior on WebAssembly/Hybrid.
        /// </param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentException">Thrown when the <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> representing the asynchronous operation to retrieve cropped canvas data.</returns>
        public ValueTask<ImageReceiver> GetCroppedCanvasDataInBackgroundAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            int? maximumReceiveChunkSize = null,
            CancellationToken cancellationToken = default)
        {
            ImageReceiver.ValidateExportParameters(quality, maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithReceiverAsync(
                receiverReference => CropperJsInterop!.GetCroppedCanvasDataInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions ?? new GetCroppedCanvasOptions(),
                    receiverReference,
                    type,
                    quality,
                    maximumReceiveChunkSize,
                    cancellationToken),
                cancellationToken);
        }

        /// <summary>
        /// Renders the cropped image in the background and returns the encoded image bytes as a byte array.
        /// For multi-megabyte uploads or streaming directly to disk/network without buffering in memory,
        /// prefer <see cref="GetCroppedCanvasDataInBackgroundAsync"/> with <see cref="ImageReceiver.CopyToAsync"/>.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The optional <see cref="GetCroppedCanvasOptions"/> used to configure the output canvas.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="quality">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering image chunks to <see cref="ImageReceiver"/>.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="quality"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="ImageProcessingException">Thrown when JavaScript reports an image encoding or canvas processing error.</exception>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the encoded cropped image bytes.</returns>
        public async ValueTask<byte[]> GetCroppedCanvasBytesAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetCroppedCanvasDataInBackgroundAsync(
                getCroppedCanvasOptions,
                type,
                quality,
                maximumReceiveChunkSize,
                cancellationToken);

            return await receiver.GetBytesAsync(cancellationToken);
        }
    }
}

