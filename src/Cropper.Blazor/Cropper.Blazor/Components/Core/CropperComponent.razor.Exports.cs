using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    public partial class CropperComponent
    {
        private static void ValidateSelectionIndex(int selectionIndex)
        {
            if (selectionIndex < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(selectionIndex),
                    selectionIndex,
                    CropperErrorMessages.InvalidSelectionIndex);
            }
        }

        private static ValueTask<CroppedCanvasReceiver> InvokeCroppedCanvasReceiverAsync(
            Func<CroppedCanvas, CancellationToken, Task>? onReceive,
            CancellationToken cancellationToken,
            Func<DotNetObjectReference<CroppedCanvasReceiver>, ValueTask> invoker,
            Func<ImageProcessingException, Task>? onError = null)
        {
            return CroppedCanvasReceiver.InvokeWithReceiverAsync(onReceive, cancellationToken, invoker, onError);
        }

        /// <summary>
        /// Get a canvas drawn from the full Cropper.js v2 canvas element in background for pull-based consumption via
        /// <see cref="CroppedCanvasReceiver.GetCroppedCanvasAsync"/>.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The optional <see cref="GetCroppedCanvasOptions"/> used to configure the output canvas.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CroppedCanvasReceiver}"/> representing the asynchronous operation to retrieve the canvas receiver.</returns>
        public ValueTask<CroppedCanvasReceiver> GetCanvasInBackgroundAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            CancellationToken cancellationToken = default)
        {
            return InvokeCroppedCanvasReceiverAsync(
                onReceive: null,
                cancellationToken,
                receiverReference => CropperJsInterop!.GetCanvasInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken));
        }

        /// <summary>
        /// Get a canvas drawn from the full Cropper.js v2 canvas element in background using <see cref="CroppedCanvasReceiver"/>.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The optional <see cref="GetCroppedCanvasOptions"/> used to configure the output canvas.</param>
        /// <param name="onReceive">A callback invoked asynchronously when the <see cref="CroppedCanvas"/> reference is received.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="onError">Optional callback invoked asynchronously when JavaScript reports a canvas processing error.</param>
        /// <returns>A <see cref="ValueTask{CroppedCanvasReceiver}"/> representing the asynchronous operation to retrieve the canvas receiver.</returns>
        public ValueTask<CroppedCanvasReceiver> GetCanvasInBackgroundAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions,
            Func<CroppedCanvas, CancellationToken, Task> onReceive,
            CancellationToken cancellationToken = default,
            Func<ImageProcessingException, Task>? onError = null)
        {
            return InvokeCroppedCanvasReceiverAsync(
                onReceive,
                cancellationToken,
                receiverReference => CropperJsInterop!.GetCanvasInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken),
                onError);
        }

        /// <summary>
        /// Get a canvas drawn from the active cropper selection in background using <see cref="CroppedCanvasReceiver"/>.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The <see cref="GetCroppedCanvasOptions"/> used to get a selection canvas.</param>
        /// <param name="onReceive">A callback invoked asynchronously when the <see cref="CroppedCanvas"/> reference is received.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="onError">Optional callback invoked asynchronously when JavaScript reports a canvas processing error.</param>
        /// <returns>A <see cref="ValueTask{CroppedCanvasReceiver}"/> representing the asynchronous operation to retrieve the selection canvas receiver.</returns>
        public ValueTask<CroppedCanvasReceiver> GetSelectionCanvasInBackgroundAsync(
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            Func<CroppedCanvas, CancellationToken, Task> onReceive,
            CancellationToken cancellationToken = default,
            Func<ImageProcessingException, Task>? onError = null)
        {
            return InvokeCroppedCanvasReceiverAsync(
                onReceive,
                cancellationToken,
                receiverReference => CropperJsInterop!.GetSelectionCanvasInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken),
                onError);
        }

        /// <summary>
        /// Get a canvas drawn from a Cropper.js v2 selection by zero-based index in background using <see cref="CroppedCanvasReceiver"/>.
        /// </summary>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="getCroppedCanvasOptions">The <see cref="GetCroppedCanvasOptions"/> used to get a selection canvas.</param>
        /// <param name="onReceive">A callback invoked asynchronously when the <see cref="CroppedCanvas"/> reference is received.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="onError">Optional callback invoked asynchronously when JavaScript reports a canvas processing error.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative.</exception>
        /// <returns>A <see cref="ValueTask{CroppedCanvasReceiver}"/> representing the asynchronous operation to retrieve the selection canvas receiver.</returns>
        public ValueTask<CroppedCanvasReceiver> GetSelectionCanvasByIndexInBackgroundAsync(
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            Func<CroppedCanvas, CancellationToken, Task> onReceive,
            CancellationToken cancellationToken = default,
            Func<ImageProcessingException, Task>? onError = null)
        {
            ValidateSelectionIndex(selectionIndex);

            return InvokeCroppedCanvasReceiverAsync(
                onReceive,
                cancellationToken,
                receiverReference => CropperJsInterop!.GetSelectionCanvasByIndexInBackgroundAsync(
                    CropperComponentId,
                    selectionIndex,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken),
                onError);
        }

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
        /// Get a canvas drawn from the active cropper selection in background for pull-based consumption via
        /// <see cref="CroppedCanvasReceiver.GetCroppedCanvasAsync"/>.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The <see cref="GetCroppedCanvasOptions"/> used to get a selection canvas.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CroppedCanvasReceiver}"/> representing the asynchronous operation to retrieve the selection canvas receiver.</returns>
        public ValueTask<CroppedCanvasReceiver> GetSelectionCanvasInBackgroundAsync(
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            CancellationToken cancellationToken = default)
        {
            return InvokeCroppedCanvasReceiverAsync(
                onReceive: null,
                cancellationToken,
                receiverReference => CropperJsInterop!.GetSelectionCanvasInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken));
        }

        /// <summary>
        /// Get a canvas drawn from a Cropper.js v2 selection by zero-based index in background for pull-based consumption via
        /// <see cref="CroppedCanvasReceiver.GetCroppedCanvasAsync"/>.
        /// </summary>
        /// <param name="selectionIndex">The zero-based selection index.</param>
        /// <param name="getCroppedCanvasOptions">The <see cref="GetCroppedCanvasOptions"/> used to get a selection canvas.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative.</exception>
        /// <returns>A <see cref="ValueTask{CroppedCanvasReceiver}"/> representing the asynchronous operation to retrieve the selection canvas receiver.</returns>
        public ValueTask<CroppedCanvasReceiver> GetSelectionCanvasByIndexInBackgroundAsync(
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            CancellationToken cancellationToken = default)
        {
            ValidateSelectionIndex(selectionIndex);

            return InvokeCroppedCanvasReceiverAsync(
                onReceive: null,
                cancellationToken,
                receiverReference => CropperJsInterop!.GetSelectionCanvasByIndexInBackgroundAsync(
                    CropperComponentId,
                    selectionIndex,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken));
        }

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
            ValidateSelectionIndex(selectionIndex);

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
        /// Get a canvas drawn from the cropped image in background for pull-based consumption via
        /// <see cref="CroppedCanvasReceiver.GetCroppedCanvasAsync"/>.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The <see cref="GetCroppedCanvasOptions"/> used to get a cropped canvas.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CroppedCanvasReceiver}"/> representing the asynchronous operation to retrieve cropped canvas receiver reference.</returns>
        public ValueTask<CroppedCanvasReceiver> GetCroppedCanvasInBackgroundAsync(
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            CancellationToken cancellationToken = default)
        {
            return InvokeCroppedCanvasReceiverAsync(
                onReceive: null,
                cancellationToken,
                receiverReference => CropperJsInterop!.GetCroppedCanvasInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken));
        }

        /// <summary>
        /// Renders the cropped image into an unencoded <see cref="CroppedCanvas"/> (<c>HTMLCanvasElement</c>) reference in the background
        /// using <see cref="CroppedCanvasReceiver"/>.
        /// If it is not cropped, then renders the whole image.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The <see cref="GetCroppedCanvasOptions"/> used to get a cropped canvas.</param>
        /// <param name="onReceive">A callback invoked asynchronously with the received <see cref="CroppedCanvas"/> and <see cref="CancellationToken"/> when the canvas reference is ready.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="onError">Optional callback invoked asynchronously when JavaScript reports a canvas processing error.</param>
        /// <returns>A <see cref="ValueTask{CroppedCanvasReceiver}"/> representing the asynchronous operation to retrieve cropped canvas receiver reference.</returns>
        public ValueTask<CroppedCanvasReceiver> GetCroppedCanvasInBackgroundAsync(
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            Func<CroppedCanvas, CancellationToken, Task> onReceive,
            CancellationToken cancellationToken = default,
            Func<ImageProcessingException, Task>? onError = null)
        {
            return InvokeCroppedCanvasReceiverAsync(
                onReceive,
                cancellationToken,
                receiverReference => CropperJsInterop!.GetCroppedCanvasInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken),
                onError);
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
        /// Renders the full Cropper.js v2 canvas element into a browser <c>blob:</c> Object URL in the background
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
        public async ValueTask<string> GetCanvasObjectUrlAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float quality = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            ImageReceiver.ValidateExportParameters(quality, maximumReceiveChunkSize);

            using CroppedCanvasReceiver canvasReceiver = await GetCanvasInBackgroundAsync(
                getCroppedCanvasOptions,
                cancellationToken);
            await using CroppedCanvas croppedCanvas = await canvasReceiver.GetCroppedCanvasAsync(cancellationToken);

            return await GetCanvasObjectUrlAsync(
                croppedCanvas,
                type,
                quality,
                cancellationToken,
                maximumReceiveChunkSize);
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
            using MemoryStream memoryStream = new();
            await receiver.CopyToAsync(memoryStream, cancellationToken);

            return memoryStream.ToArray();
        }
    }
}

