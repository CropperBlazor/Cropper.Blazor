using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Base;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    public partial class CropperComponent
    {
        /// <summary>
        /// Initializes cropper.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        public void InitCropper(CancellationToken cancellationToken = default)
        {
            ICropperComponentBase cropperComponentBase = this;
            ElementReference? cropperElementReference = GetCropperElementReference();

            if (cropperElementReference.HasValue)
            {
                cropperComponentBaseReference?.Dispose();
                cropperComponentBaseReference = DotNetObjectReference.Create(cropperComponentBase);

                _ = InitializeCropperAsync(
                    CropperComponentId,
                    cropperElementReference.Value,
                    GetEffectiveOptions(),
                    cropperComponentBaseReference,
                    cancellationToken);

                OnLoadImageEvent?.Invoke();
            }
        }

        private async Task InitializeCropperAsync(
            Guid cropperComponentId,
            ElementReference cropperElementReference,
            Options options,
            DotNetObjectReference<ICropperComponentBase> cropperComponentBase,
            CancellationToken cancellationToken)
        {
            await CropperJsIntertop!.InitCropperAsync(
                cropperComponentId,
                cropperElementReference,
                options,
                cropperComponentBase,
                cancellationToken);

            if (CropperState is not null)
            {
                await CropperState.NotifyCropperInitializedAsync(this);
            }
        }

        /// <summary>
        /// Show the crop box manually.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        public void Crop(CancellationToken cancellationToken = default)
        {
            CropperJsIntertop!.CropAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Clear the crop box.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        public void Clear(CancellationToken cancellationToken = default)
        {
            CropperJsIntertop!.ClearAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Enable (unfreeze) the cropper.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        public void Enable(CancellationToken cancellationToken = default)
        {
            CropperJsIntertop!.EnableAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Disable (freeze) the cropper.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        public void Disable(CancellationToken cancellationToken = default)
        {
            CropperJsIntertop!.DisableAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Reset the image and crop box to its initial states.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        public void Reset(CancellationToken cancellationToken = default)
        {
            CropperJsIntertop!.ResetAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Destroy the cropper and remove the instance from the image.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        public void Destroy(CancellationToken cancellationToken = default)
        {
            DestroyAsync(cancellationToken);
        }

        private async ValueTask DestroyAsync(CancellationToken cancellationToken = default)
        {
            await CropperJsIntertop!.DestroyAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Replace the image's src and rebuild the cropper.
        /// </summary>
        /// <param name="url">The new URL.</param>
        /// <param name="hasSameSize">If the new image has the same size as the old one, then it will not rebuild the cropper and only update the URLs of all related images. This can be used for applying filters.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask ReplaceAsync(
            string url,
            bool hasSameSize = true,
            CancellationToken cancellationToken = default)
        {
            Src = url;
            await CropperJsIntertop!.ReplaceAsync(CropperComponentId, url, hasSameSize, cancellationToken);
        }

        /// <summary>
        /// Streams a replacement <see cref="IBrowserFile"/> in the background without blocking the UI thread,
        /// replaces the cropper image in JavaScript, and delivers the created UTF-8 Object URL via <see cref="ImageReceiver"/>.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when replacing or disposing a previous browser Object URL.
        /// </summary>
        /// <param name="imageFile">The <see cref="IBrowserFile"/> to stream and replace into the active cropper.</param>
        /// <param name="hasSameSize">If the new image has the same size as the old one, updates URLs without rebuilding the cropper.</param>
        /// <param name="maxAllowedSize">The maximum number of bytes that can be supplied by the stream. Defaults to 500 KB.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL chunks.</returns>
        public async ValueTask<ImageReceiver> ReplaceInBackgroundAsync(
            IBrowserFile imageFile,
            bool hasSameSize = false,
            long maxAllowedSize = 512000L,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            if (imageFile is null)
            {
                throw new ArgumentNullException(nameof(imageFile));
            }

            Stream jsImageStream = imageFile.OpenReadStream(maxAllowedSize, cancellationToken);

            return await ReplaceInBackgroundAsync(
                jsImageStream,
                hasSameSize: hasSameSize,
                leaveOpen: false,
                cancellationToken: cancellationToken,
                maximumReceiveChunkSize: maximumReceiveChunkSize);
        }

        /// <summary>
        /// Streams a replacement <see cref="Stream"/> in the background without blocking the UI thread,
        /// replaces the cropper image in JavaScript, and delivers the created UTF-8 Object URL via <see cref="ImageReceiver"/>.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when replacing or disposing a previous browser Object URL.
        /// </summary>
        /// <param name="imageStream">The readable <see cref="Stream"/> containing replacement image data.</param>
        /// <param name="hasSameSize">If the new image has the same size as the old one, updates URLs without rebuilding the cropper.</param>
        /// <param name="leaveOpen">If <c>false</c>, disposes <paramref name="imageStream"/> once JavaScript finishes reading it.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL chunks.</returns>
        public async ValueTask<ImageReceiver> ReplaceInBackgroundAsync(
            Stream imageStream,
            bool hasSameSize = false,
            bool leaveOpen = true,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            if (imageStream is null)
            {
                throw new ArgumentNullException(nameof(imageStream));
            }

            DotNetStreamReference dotnetImageStream = new(imageStream, leaveOpen);
            DotNetObjectReference<ImageReceiver>? receiverReference = null;

            ImageReceiver receiver = new(() =>
            {
                receiverReference?.Dispose();
                dotnetImageStream.Dispose();
            });

            receiverReference = DotNetObjectReference.Create(receiver);

            try
            {
                await CropperJsIntertop!.ReplaceImageInBackgroundAsync(
                    CropperComponentId,
                    dotnetImageStream,
                    hasSameSize,
                    receiverReference,
                    cancellationToken,
                    maximumReceiveChunkSize);
            }
            catch
            {
                receiver.CompleteImageTransfer();
                throw;
            }

            return receiver;
        }

        /// <summary>
        /// Replaces the active cropper image directly from a selected file on an HTML <c>&lt;input type="file"&gt;</c> element
        /// with zero byte copying across the .NET/JavaScript boundary, delivering the created UTF-8 Object URL via <see cref="ImageReceiver"/>.
        /// Works identically across Blazor WebAssembly, Blazor Server, and Blazor Hybrid.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when replacing or disposing a previous browser Object URL.
        /// </summary>
        /// <param name="inputFileElement">The <see cref="ElementReference"/> pointing to the HTML file input element (e.g. <c>InputFile.Element</c>).</param>
        /// <param name="hasSameSize">If the new image has the same size as the old one, updates URLs without rebuilding the cropper.</param>
        /// <param name="fileIndex">The zero-based index of the selected file in <c>input.files</c>. Defaults to <c>0</c>.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL chunks.</returns>
        public async ValueTask<ImageReceiver> ReplaceFromInputElementInBackgroundAsync(
            ElementReference inputFileElement,
            bool hasSameSize = false,
            int fileIndex = 0,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            if (fileIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fileIndex), "File index must be non-negative.");
            }

            DotNetObjectReference<ImageReceiver>? receiverReference = null;

            ImageReceiver receiver = new(() => receiverReference?.Dispose());
            receiverReference = DotNetObjectReference.Create(receiver);

            try
            {
                await CropperJsIntertop!.ReplaceImageFromInputElementInBackgroundAsync(
                    CropperComponentId,
                    inputFileElement,
                    hasSameSize,
                    receiverReference,
                    fileIndex,
                    cancellationToken,
                    maximumReceiveChunkSize);
            }
            catch
            {
                receiver.CompleteImageTransfer();
                throw;
            }

            return receiver;
        }
    }
}
