using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    public partial class CropperComponent
    {
        /// <summary>
        /// Returns the reference to the cropper element, which can be either a canvas or an image, depending on the <see cref="CropperComponentType"/>.
        /// If an error occurs while loading the image (when <see cref="IsErrorLoadImage"/> equal to true), null is returned.
        /// </summary>
        /// <returns>A <see cref="Nullable{ElementReference}"/> representing reference to the cropper element.</returns>
        public ElementReference? GetCropperElementReference()
        {
            if (IsErrorLoadImage)
            {
                return null;
            }

            if (CropperComponentType == CropperComponentType.Canvas)
            {
                return CanvasReference;
            }
            else
            {
                return ImageReference;
            }
        }

        /// <summary>
        /// Output the crop box position and size data.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CropBoxData}"/> representing cropper box options asynchronous operation.</returns>
        public ValueTask<CropBoxData> GetCropBoxDataAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsIntertop!.GetCropBoxDataAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Output the final cropped area position and size data (based on the natural size of the original image).
        /// </summary>
        /// <param name="rounded">Indicate if round the data values or not.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CropperData}"/> representing cropper options asynchronous operation.</returns>
        public ValueTask<CropperData> GetDataAsync(bool rounded, CancellationToken cancellationToken = default)
        {
            return CropperJsIntertop!.GetDataAsync(CropperComponentId, rounded, cancellationToken);
        }

        /// <summary>
        /// Output the final cropped area position and size data (based on the natural size of the original image).
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{ContainerData}"/> representing container options asynchronous operation.</returns>
        public ValueTask<ContainerData> GetContainerDataAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsIntertop!.GetContainerDataAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Output the image position, size and other related data.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{ImageData}"/> representing image options asynchronous operation.</returns>
        public ValueTask<ImageData> GetImageDataAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsIntertop!.GetImageDataAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Output the canvas (image wrapper) position and size data.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CanvasData}"/> representing canvas options asynchronous operation.</returns>
        public ValueTask<CanvasData> GetCanvasDataAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsIntertop!.GetCanvasDataAsync(CropperComponentId, cancellationToken);
        }

        private static async ValueTask<CroppedCanvasReceiver> InvokeCroppedCanvasReceiverAsync(
            Func<CroppedCanvas, CancellationToken, Task>? onReceive,
            CancellationToken cancellationToken,
            Func<DotNetObjectReference<CroppedCanvasReceiver>, ValueTask> invoker,
            Func<ImageProcessingException, Task>? onError = null)
        {
            DotNetObjectReference<CroppedCanvasReceiver>? receiverReference = null;
            CroppedCanvasReceiver croppedCanvasReceiver = new(
                onReceive,
                cancellationToken,
                onCompleted: () => receiverReference?.Dispose(),
                onError: onError);
            receiverReference = DotNetObjectReference.Create(croppedCanvasReceiver);

            try
            {
                await invoker(receiverReference);
            }
            catch
            {
                croppedCanvasReceiver.Cancel();
                throw;
            }

            return croppedCanvasReceiver;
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
                receiverReference => CropperJsIntertop!.GetCanvasInBackgroundAsync(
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
                receiverReference => CropperJsIntertop!.GetCanvasInBackgroundAsync(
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
                receiverReference => CropperJsIntertop!.GetSelectionCanvasInBackgroundAsync(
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
        /// <returns>A <see cref="ValueTask{CroppedCanvasReceiver}"/> representing the asynchronous operation to retrieve the selection canvas receiver.</returns>
        public ValueTask<CroppedCanvasReceiver> GetSelectionCanvasByIndexInBackgroundAsync(
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            Func<CroppedCanvas, CancellationToken, Task> onReceive,
            CancellationToken cancellationToken = default,
            Func<ImageProcessingException, Task>? onError = null)
        {
            return InvokeCroppedCanvasReceiverAsync(
                onReceive,
                cancellationToken,
                receiverReference => CropperJsIntertop!.GetSelectionCanvasByIndexInBackgroundAsync(
                    CropperComponentId,
                    selectionIndex,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken),
                onError);
        }

        private static void ValidateImageExportParameters(float number, int? maximumReceiveChunkSize = null)
        {
            if (number < CropperInteropDefaults.MinimumImageQuality || number > CropperInteropDefaults.MaximumImageQuality)
            {
                throw new ArgumentException(
                    string.Format(CropperErrorMessages.InvalidImageQualityFormat, number),
                    nameof(number));
            }

            if (maximumReceiveChunkSize is not null && maximumReceiveChunkSize <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maximumReceiveChunkSize),
                    CropperErrorMessages.InvalidMaximumReceiveChunkSize);
            }
        }

        private static ValueTask<ImageReceiver> InvokeImageReceiverAsync(
            Func<DotNetObjectReference<ImageReceiver>, ValueTask> invoker,
            CancellationToken cancellationToken)
        {
            return ImageReceiver.InvokeWithReceiverAsync(invoker, cancellationToken);
        }

        /// <summary>
        /// Stream an already-received <see cref="CroppedCanvas"/> as chunked image data in background without blocking the UI thread.
        /// </summary>
        /// <param name="croppedCanvas">The <see cref="CroppedCanvas"/> received asynchronously from JavaScript.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="maximumReceiveChunkSize">The maximum size of each image chunk to receive, in bytes.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="croppedCanvas"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> representing the asynchronous operation to stream canvas image data.</returns>
        public ValueTask<ImageReceiver> GetCanvasDataInBackgroundAsync(
            CroppedCanvas croppedCanvas,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            int? maximumReceiveChunkSize = null,
            CancellationToken cancellationToken = default)
        {
            if (croppedCanvas is null)
            {
                throw new ArgumentNullException(nameof(croppedCanvas));
            }

            ValidateImageExportParameters(number, maximumReceiveChunkSize);

            return InvokeImageReceiverAsync(
                receiverReference => CropperJsIntertop!.GetCanvasDataInBackgroundAsync(
                    croppedCanvas.JSRuntimeObjectRef,
                    receiverReference,
                    type,
                    number,
                    maximumReceiveChunkSize,
                    cancellationToken),
                cancellationToken);
        }

        /// <summary>
        /// Get a canvas drawn from the cropped image (lossy compression) in background.
        /// If it is not cropped, then returns a canvas drawn the whole image.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The optional <see cref="GetCroppedCanvasOptions"/> used to get a cropped canvas. Defaults to a new <see cref="GetCroppedCanvasOptions"/> when <see langword="null"/>.</param>
        /// <param name="type">A string indicating the image format. The default type is image/png; this image format will be also used if the specified type is not supported.</param>
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression (such as image/jpeg or image/webp).
        /// Different browsers have different image encoder compression, usually it is 92 or 80 percent of the full image quality. The default value is 1 with maximum image quality.
        /// </param>
        /// <param name="maximumReceiveChunkSize">
        /// The maximum size of each image chunk to receive, in bytes. For example, 65536 equals 64 KB.
        /// If specified, incoming image data will be split into chunks of this size during transmission.
        /// If null, the chunk size will be handled automatically based on the stream's native chunking behavior.
        /// This helps control memory usage and ensures compatibility with interop limits.
        /// </param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <exception cref="ArgumentException">Thrown when the <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> representing the asynchronous operation to retrieve cropped canvas data.</returns>
        public ValueTask<ImageReceiver> GetCroppedCanvasDataInBackgroundAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            int? maximumReceiveChunkSize = null,
            CancellationToken cancellationToken = default)
        {
            ValidateImageExportParameters(number, maximumReceiveChunkSize);

            return InvokeImageReceiverAsync(
                receiverReference => CropperJsIntertop!.GetCroppedCanvasDataInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions ?? new GetCroppedCanvasOptions(),
                    receiverReference,
                    type,
                    number,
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
                receiverReference => CropperJsIntertop!.GetSelectionCanvasInBackgroundAsync(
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
        /// <returns>A <see cref="ValueTask{CroppedCanvasReceiver}"/> representing the asynchronous operation to retrieve the selection canvas receiver.</returns>
        public ValueTask<CroppedCanvasReceiver> GetSelectionCanvasByIndexInBackgroundAsync(
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            CancellationToken cancellationToken = default)
        {
            return InvokeCroppedCanvasReceiverAsync(
                onReceive: null,
                cancellationToken,
                receiverReference => CropperJsIntertop!.GetSelectionCanvasByIndexInBackgroundAsync(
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
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="croppedCanvas"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL.</returns>
        public ValueTask<ImageReceiver> GetCanvasObjectUrlInBackgroundAsync(
            CroppedCanvas croppedCanvas,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            if (croppedCanvas is null)
            {
                throw new ArgumentNullException(nameof(croppedCanvas));
            }

            ValidateImageExportParameters(number, maximumReceiveChunkSize);

            return InvokeImageReceiverAsync(
                receiverReference => CropperJsIntertop!.GetCanvasObjectUrlInBackgroundAsync(
                    croppedCanvas.JSRuntimeObjectRef,
                    receiverReference,
                    type,
                    number,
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
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL.</returns>
        public ValueTask<ImageReceiver> GetCroppedCanvasObjectUrlInBackgroundAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            ValidateImageExportParameters(number, maximumReceiveChunkSize);

            return InvokeImageReceiverAsync(
                receiverReference => CropperJsIntertop!.GetCroppedCanvasObjectUrlInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions ?? new GetCroppedCanvasOptions(),
                    receiverReference,
                    type,
                    number,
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
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL.</returns>
        public ValueTask<ImageReceiver> GetSelectionCanvasObjectUrlInBackgroundAsync(
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            ValidateImageExportParameters(number, maximumReceiveChunkSize);

            return InvokeImageReceiverAsync(
                receiverReference => CropperJsIntertop!.GetSelectionCanvasObjectUrlInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions,
                    receiverReference,
                    type,
                    number,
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
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative or <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL.</returns>
        public ValueTask<ImageReceiver> GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
            int selectionIndex,
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            if (selectionIndex < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(selectionIndex),
                    selectionIndex,
                    CropperErrorMessages.InvalidSelectionIndex);
            }

            ValidateImageExportParameters(number, maximumReceiveChunkSize);

            return InvokeImageReceiverAsync(
                receiverReference => CropperJsIntertop!.GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
                    CropperComponentId,
                    selectionIndex,
                    getCroppedCanvasOptions,
                    receiverReference,
                    type,
                    number,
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
                receiverReference => CropperJsIntertop!.GetCroppedCanvasInBackgroundAsync(
                    CropperComponentId,
                    getCroppedCanvasOptions,
                    receiverReference,
                    cancellationToken));
        }

        /// <summary>
        /// Get a canvas drawn from the cropped image (lossy compression).
        /// If it is not cropped, then returns a canvas drawn the whole image.
        /// </summary>
        /// <param name="getCroppedCanvasOptions">The <see cref="GetCroppedCanvasOptions"/> used to get a cropped canvas.</param>
        /// <param name="onReceive">A function that takes a <see cref="CroppedCanvas"/> as input and returns a <see cref="Task"/>. Used for handling the cropped image result asynchronously.</param>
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
                receiverReference => CropperJsIntertop!.GetCroppedCanvasInBackgroundAsync(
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
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> GetCroppedCanvasObjectUrlAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetCroppedCanvasObjectUrlInBackgroundAsync(
                getCroppedCanvasOptions,
                type,
                number,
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
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> GetSelectionCanvasObjectUrlAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetSelectionCanvasObjectUrlInBackgroundAsync(
                getCroppedCanvasOptions ?? new GetCroppedCanvasOptions(),
                type,
                number,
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
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="selectionIndex"/> is negative or <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> GetSelectionCanvasObjectUrlByIndexAsync(
            int selectionIndex,
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
                selectionIndex,
                getCroppedCanvasOptions ?? new GetCroppedCanvasOptions(),
                type,
                number,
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
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> GetCanvasObjectUrlAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            ValidateImageExportParameters(number, maximumReceiveChunkSize);

            using CroppedCanvasReceiver canvasReceiver = await GetCanvasInBackgroundAsync(
                getCroppedCanvasOptions,
                cancellationToken);
            await using CroppedCanvas croppedCanvas = await canvasReceiver.GetCroppedCanvasAsync(cancellationToken);

            return await GetCanvasObjectUrlAsync(
                croppedCanvas,
                type,
                number,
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
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="croppedCanvas"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> GetCanvasObjectUrlAsync(
            CroppedCanvas croppedCanvas,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetCanvasObjectUrlInBackgroundAsync(
                croppedCanvas,
                type,
                number,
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
        /// <param name="number">A number between 0 and 1 indicating the image quality to be used when creating images using file formats that support lossy compression.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering image chunks to <see cref="ImageReceiver"/>.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="number"/> is outside the range of 0 and 1.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{TResult}"/> containing the encoded cropped image bytes.</returns>
        public async ValueTask<byte[]> GetCroppedCanvasBytesAsync(
            GetCroppedCanvasOptions? getCroppedCanvasOptions = null,
            string type = CropperInteropDefaults.DefaultImageMimeType,
            float number = CropperInteropDefaults.DefaultImageQuality,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetCroppedCanvasDataInBackgroundAsync(
                getCroppedCanvasOptions,
                type,
                number,
                maximumReceiveChunkSize,
                cancellationToken);
            using MemoryStream memoryStream = new();
            await receiver.CopyToAsync(memoryStream, cancellationToken);

            return memoryStream.ToArray();
        }
    }
}
