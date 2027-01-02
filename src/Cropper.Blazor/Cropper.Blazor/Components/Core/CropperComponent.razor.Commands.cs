using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Base;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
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
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask InitCropperAsync(CancellationToken cancellationToken = default)
        {
            if (Volatile.Read(ref DisposedState) != CropperInteropDefaults.StateInactive)
            {
                return ValueTask.CompletedTask;
            }

            ICropperComponentBase cropperComponentBase = this;
            ElementReference? cropperElementReference = GetCropperElementReference();

            if (!cropperElementReference.HasValue)
            {
                return ValueTask.CompletedTask;
            }

            CropperComponentBaseReference?.Dispose();
            CropperComponentBaseReference = DotNetObjectReference.Create(cropperComponentBase);

            ValueTask initializeTask = InitializeCropperAsync(
                CropperComponentId,
                cropperElementReference.Value,
                GetEffectiveOptions(),
                CropperComponentBaseReference,
                cancellationToken);

            OnLoadImageEvent?.Invoke();

            return initializeTask;
        }

        private ValueTask InitializeCropperAsync(
            Guid cropperComponentId,
            ElementReference cropperElementReference,
            Options options,
            DotNetObjectReference<ICropperComponentBase> cropperComponentBase,
            CancellationToken cancellationToken)
        {
            return SafeJsInterop.TryIgnoreDisconnectAsync(async ValueTask () =>
            {
                await CropperJsInterop!.InitCropperAsync(
                    cropperComponentId,
                    cropperElementReference,
                    options,
                    cropperComponentBase,
                    cancellationToken);

                if (Volatile.Read(ref DisposedState) != CropperInteropDefaults.StateInactive)
                {
                    await DestroySafelyAsync();
                    return;
                }

                IsInitialized = true;
                ActiveSrc = Src;

                if (CropperState is not null)
                {
                    await CropperState.NotifyCropperInitializedAsync(this);
                }
            });
        }

        /// <summary>
        /// Show the crop box manually.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask CropAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.CropAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Clear the crop box.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ClearAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ClearAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Enable (unfreeze) the cropper.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask EnableAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.EnableAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Disable (freeze) the cropper.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask DisableAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.DisableAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Reset the image and crop box to its initial states.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask ResetAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.ResetAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Destroy the cropper and remove the instance from the image.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask DestroyAsync(CancellationToken cancellationToken = default)
        {
            IsInitialized = false;

            return CropperJsInterop!.DestroyAsync(CropperComponentId, cancellationToken);
        }

        private ValueTask DestroySafelyAsync(CancellationToken cancellationToken = default) =>
            SafeJsInterop.TryIgnoreDisconnectAsync(() => DestroyAsync(cancellationToken));

        private Task NotifyActiveSrcChangedAsync(string url)
        {
            ActiveSrc = url;

            return SrcChanged.HasDelegate
                ? SrcChanged.InvokeAsync(url)
                : Task.CompletedTask;
        }

        /// <summary>
        /// Replace the image's src in the active Cropper.js v2 instance.
        /// </summary>
        /// <param name="url">The new URL.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask ReplaceAsync(
            string url,
            CancellationToken cancellationToken = default)
        {
            await CropperJsInterop!.ReplaceAsync(CropperComponentId, url, cancellationToken);
            await NotifyActiveSrcChangedAsync(url);
        }

        /// <summary>
        /// Streams a replacement <see cref="IBrowserFile"/> in the background without blocking the UI thread,
        /// replaces the cropper image in JavaScript, and delivers the created UTF-8 Object URL via <see cref="ImageReceiver"/>.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when replacing or disposing a previous browser Object URL,
        /// or pass <paramref name="revokePreviousBlobUrl"/> as <see langword="true"/> to revoke the previous <c>blob:</c> URL automatically in JavaScript.
        /// </summary>
        /// <param name="imageFile">The <see cref="IBrowserFile"/> to stream and replace into the active cropper.</param>
        /// <param name="maxAllowedSize">The maximum number of bytes that can be supplied by the stream. Defaults to 500 KB.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <param name="revokePreviousBlobUrl">When <see langword="true"/>, revokes the previous <c>blob:</c> URL on the active <c>cropper-image</c> element in JavaScript after swapping. Defaults to <see langword="false"/> to stay consistent with v1.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="imageFile"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL.</returns>
        public ValueTask<ImageReceiver> ReplaceInBackgroundAsync(
            IBrowserFile imageFile,
            long maxAllowedSize = CropperInteropDefaults.DefaultMaxAllowedFileSize,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false)
        {
            if (imageFile is null)
            {
                throw new ArgumentNullException(nameof(imageFile));
            }

            ImageReceiver.ValidateMaximumReceiveChunkSize(maximumReceiveChunkSize);

            Stream jsImageStream = imageFile.OpenReadStream(maxAllowedSize, cancellationToken);

            return ReplaceInBackgroundAsync(
                jsImageStream,
                leaveOpen: false,
                cancellationToken: cancellationToken,
                maximumReceiveChunkSize: maximumReceiveChunkSize,
                revokePreviousBlobUrl: revokePreviousBlobUrl);
        }

        /// <summary>
        /// Streams a replacement <see cref="Stream"/> in the background without blocking the UI thread,
        /// replaces the cropper image in JavaScript, and delivers the created UTF-8 Object URL via <see cref="ImageReceiver"/>.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when replacing or disposing a previous browser Object URL,
        /// or pass <paramref name="revokePreviousBlobUrl"/> as <see langword="true"/> to revoke the previous <c>blob:</c> URL automatically in JavaScript.
        /// </summary>
        /// <param name="imageStream">The readable <see cref="Stream"/> containing replacement image data.</param>
        /// <param name="leaveOpen">If <c>false</c>, disposes <paramref name="imageStream"/> once JavaScript finishes reading it.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <param name="revokePreviousBlobUrl">When <see langword="true"/>, revokes the previous <c>blob:</c> URL on the active <c>cropper-image</c> element in JavaScript after swapping. Defaults to <see langword="false"/> to stay consistent with v1.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="imageStream"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL.</returns>
        public ValueTask<ImageReceiver> ReplaceInBackgroundAsync(
            Stream imageStream,
            bool leaveOpen = true,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false)
        {
            if (imageStream is null)
            {
                throw new ArgumentNullException(nameof(imageStream));
            }

            ImageReceiver.ValidateMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithStreamReceiverAsync(
                imageStream,
                leaveOpen,
                (dotnetImageStream, receiverReference) => CropperJsInterop!.ReplaceImageInBackgroundAsync(
                    CropperComponentId,
                    dotnetImageStream,
                    receiverReference,
                    cancellationToken,
                    maximumReceiveChunkSize,
                    revokePreviousBlobUrl),
                cancellationToken,
                onStringReceived: NotifyActiveSrcChangedAsync);
        }

        /// <summary>
        /// Replaces the active cropper image directly from a selected file on an HTML <c>&lt;input type="file"&gt;</c> element
        /// with zero byte copying across the .NET/JavaScript boundary, delivering the created UTF-8 Object URL via <see cref="ImageReceiver"/>.
        /// Works identically across Blazor WebAssembly, Blazor Server, and Blazor Hybrid.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when replacing or disposing a previous browser Object URL,
        /// or pass <paramref name="revokePreviousBlobUrl"/> as <see langword="true"/> to revoke the previous <c>blob:</c> URL automatically in JavaScript.
        /// </summary>
        /// <param name="inputFileElement">The <see cref="ElementReference"/> pointing to the HTML file input element (e.g. <c>InputFile.Element</c>).</param>
        /// <param name="fileIndex">The zero-based index of the selected file in <c>input.files</c>. Defaults to <c>0</c>.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <param name="revokePreviousBlobUrl">When <see langword="true"/>, revokes the previous <c>blob:</c> URL on the active <c>cropper-image</c> element in JavaScript after swapping. Defaults to <see langword="false"/> to stay consistent with v1.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="fileIndex"/> is negative or <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <returns>A <see cref="ValueTask{ImageReceiver}"/> for consuming the created UTF-8 Object URL.</returns>
        public ValueTask<ImageReceiver> ReplaceFromInputElementInBackgroundAsync(
            ElementReference inputFileElement,
            int fileIndex = CropperInteropDefaults.DefaultFileIndex,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false)
        {
            if (fileIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fileIndex), CropperErrorMessages.InvalidFileIndex);
            }

            ImageReceiver.ValidateMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithReceiverAsync(
                receiverReference => CropperJsInterop!.ReplaceImageFromInputElementInBackgroundAsync(
                    CropperComponentId,
                    inputFileElement,
                    receiverReference,
                    fileIndex,
                    cancellationToken,
                    maximumReceiveChunkSize,
                    revokePreviousBlobUrl),
                cancellationToken,
                onStringReceived: NotifyActiveSrcChangedAsync);
        }

        /// <summary>
        /// Replaces the active cropper image directly from a selected file on an HTML <c>&lt;input type="file"&gt;</c> element
        /// with zero byte copying across the .NET/JavaScript boundary and returns the created UTF-8 Object URL string.
        /// Works identically across Blazor WebAssembly, Blazor Server, and Blazor Hybrid.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when replacing or disposing a previous browser Object URL,
        /// or pass <paramref name="revokePreviousBlobUrl"/> as <see langword="true"/> to revoke the previous <c>blob:</c> URL automatically in JavaScript.
        /// </summary>
        /// <param name="inputFileElement">The <see cref="ElementReference"/> pointing to the HTML file input element (e.g. <c>InputFile.Element</c>).</param>
        /// <param name="fileIndex">The zero-based index of the selected file in <c>input.files</c>. Defaults to <c>0</c>.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <param name="revokePreviousBlobUrl">When <see langword="true"/>, revokes the previous <c>blob:</c> URL on the active <c>cropper-image</c> element in JavaScript after swapping. Defaults to <see langword="false"/> to stay consistent with v1.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="fileIndex"/> is negative or <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="Exceptions.ImageProcessingException">Thrown when JavaScript reports an error reading or replacing the image from the input element.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> ReplaceFromInputElementAsync(
            ElementReference inputFileElement,
            int fileIndex = CropperInteropDefaults.DefaultFileIndex,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false)
        {
            using ImageReceiver receiver = await ReplaceFromInputElementInBackgroundAsync(
                inputFileElement,
                fileIndex,
                cancellationToken,
                maximumReceiveChunkSize,
                revokePreviousBlobUrl);

            return await receiver.GetObjectUrlAsync(cancellationToken);
        }

        /// <summary>
        /// Streams a replacement <see cref="IBrowserFile"/> in the background without blocking the UI thread,
        /// replaces the cropper image in JavaScript, and returns the created browser <c>blob:</c> Object URL string.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when replacing or disposing a previous browser Object URL,
        /// or pass <paramref name="revokePreviousBlobUrl"/> as <see langword="true"/> to revoke the previous <c>blob:</c> URL automatically in JavaScript.
        /// </summary>
        /// <param name="imageFile">The <see cref="IBrowserFile"/> to stream to JavaScript.</param>
        /// <param name="maxAllowedSize">The maximum number of bytes that can be supplied by the stream. Defaults to 500 KB.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <param name="revokePreviousBlobUrl">When <see langword="true"/>, revokes the previous <c>blob:</c> URL on the active <c>cropper-image</c> element in JavaScript after swapping. Defaults to <see langword="false"/> to stay consistent with v1.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="imageFile"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="Exceptions.ImageProcessingException">Thrown when JavaScript reports an error reading or replacing the image.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> ReplaceFromFileAsync(
            IBrowserFile imageFile,
            long maxAllowedSize = CropperInteropDefaults.DefaultMaxAllowedFileSize,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false)
        {
            using ImageReceiver receiver = await ReplaceInBackgroundAsync(
                imageFile,
                maxAllowedSize,
                cancellationToken,
                maximumReceiveChunkSize,
                revokePreviousBlobUrl);

            return await receiver.GetObjectUrlAsync(cancellationToken);
        }

        /// <summary>
        /// Streams a replacement <see cref="Stream"/> in the background without blocking the UI thread,
        /// replaces the cropper image in JavaScript, and returns the created browser <c>blob:</c> Object URL string.
        /// Call <see cref="Services.IUrlImageInterop.RevokeObjectUrlAsync"/> when replacing or disposing a previous browser Object URL,
        /// or pass <paramref name="revokePreviousBlobUrl"/> as <see langword="true"/> to revoke the previous <c>blob:</c> URL automatically in JavaScript.
        /// </summary>
        /// <param name="imageStream">The readable <see cref="Stream"/> containing replacement image data.</param>
        /// <param name="leaveOpen">If <c>false</c>, disposes <paramref name="imageStream"/> once JavaScript finishes reading it.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes for delivering the UTF-8 Object URL to <see cref="ImageReceiver"/>. Defaults to 30 KB on Blazor Server when null.</param>
        /// <param name="revokePreviousBlobUrl">When <see langword="true"/>, revokes the previous <c>blob:</c> URL on the active <c>cropper-image</c> element in JavaScript after swapping. Defaults to <see langword="false"/> to stay consistent with v1.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="imageStream"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="maximumReceiveChunkSize"/> is less than or equal to 0.</exception>
        /// <exception cref="Exceptions.ImageProcessingException">Thrown when JavaScript reports an error reading or replacing the image.</exception>
        /// <returns>A <see cref="ValueTask{String}"/> containing the created browser <c>blob:</c> Object URL.</returns>
        public async ValueTask<string> ReplaceFromStreamAsync(
            Stream imageStream,
            bool leaveOpen = true,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null,
            bool revokePreviousBlobUrl = false)
        {
            using ImageReceiver receiver = await ReplaceInBackgroundAsync(
                imageStream,
                leaveOpen,
                cancellationToken,
                maximumReceiveChunkSize,
                revokePreviousBlobUrl);

            return await receiver.GetObjectUrlAsync(cancellationToken);
        }
    }
}
