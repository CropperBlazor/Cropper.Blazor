using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.ModuleOptions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Services
{
    /// <summary>
    /// Provides JavaScript interop functionality for working with image URLs in Blazor.
    /// <br/>
    /// Supports non-blocking creation of browser Object URLs via <see cref="ImageReceiver"/>
    /// (zero-copy from HTML file inputs or chunked streaming from streams) and revoking Object URLs when no longer needed.
    /// </summary>
    public sealed class UrlImageInterop : BaseJsInterop, IUrlImageInterop
    {
        /// <summary>
        /// Implementation of the constructor.
        /// </summary>
        /// <param name="jsRuntime">The <see cref="IJSRuntime"/>.</param>
        /// <param name="navigationManager">The <see cref="NavigationManager"/>.</param>
        /// <param name="cropperJsInteropOptions">The <see cref="ICropperJsInteropOptions"/>.</param>
        public UrlImageInterop(
            IJSRuntime jsRuntime,
            NavigationManager navigationManager,
            ICropperJsInteropOptions cropperJsInteropOptions) : base(jsRuntime, navigationManager, cropperJsInteropOptions)
        {
        }

        /// <inheritdoc />
        public ValueTask<ImageReceiver> GetImageUsingStreamingInBackgroundAsync(
            IBrowserFile imageFile,
            long maxAllowedSize = CropperInteropDefaults.DefaultMaxAllowedFileSize,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            if (imageFile is null)
            {
                throw new ArgumentNullException(nameof(imageFile));
            }

            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);
            Stream jsImageStream = imageFile.OpenReadStream(maxAllowedSize, cancellationToken);

            return GetImageUsingStreamingInBackgroundAsync(
                jsImageStream,
                leaveOpen: false,
                cancellationToken: cancellationToken,
                maximumReceiveChunkSize: effectiveMaximumReceiveChunkSize);
        }

        /// <inheritdoc />
        public ValueTask<ImageReceiver> GetImageUsingStreamingInBackgroundAsync(
            Stream imageStream,
            bool leaveOpen = true,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            if (imageStream is null)
            {
                throw new ArgumentNullException(nameof(imageStream));
            }

            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithStreamReceiverAsync(
                imageStream,
                leaveOpen,
                (dotnetImageStream, receiverReference) => InvokeModuleVoidAsync(
                    CropperJsInteropMethods.GetImageUsingStreamingInBackground,
                    cancellationToken,
                    dotnetImageStream,
                    receiverReference,
                    effectiveMaximumReceiveChunkSize),
                cancellationToken);
        }

        /// <inheritdoc />
        public async ValueTask<string> GetImageObjectUrlUsingStreamingAsync(
            IBrowserFile imageFile,
            long maxAllowedSize = CropperInteropDefaults.DefaultMaxAllowedFileSize,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetImageUsingStreamingInBackgroundAsync(
                imageFile,
                maxAllowedSize,
                cancellationToken,
                maximumReceiveChunkSize);

            return await receiver.GetObjectUrlAsync(cancellationToken);
        }

        /// <inheritdoc />
        public async ValueTask<string> GetImageObjectUrlUsingStreamingAsync(
            Stream imageStream,
            bool leaveOpen = true,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetImageUsingStreamingInBackgroundAsync(
                imageStream,
                leaveOpen,
                cancellationToken,
                maximumReceiveChunkSize);

            return await receiver.GetObjectUrlAsync(cancellationToken);
        }

        /// <inheritdoc />
        public ValueTask<ImageReceiver> GetImageFromInputElementInBackgroundAsync(
            ElementReference inputFileElement,
            int fileIndex = CropperInteropDefaults.DefaultFileIndex,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            if (fileIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fileIndex), CropperErrorMessages.InvalidFileIndex);
            }

            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithReceiverAsync(
                receiverReference => InvokeModuleVoidAsync(
                    CropperJsInteropMethods.GetImageFromInputElementInBackground,
                    cancellationToken,
                    inputFileElement,
                    receiverReference,
                    fileIndex,
                    effectiveMaximumReceiveChunkSize),
                cancellationToken);
        }

        /// <inheritdoc />
        public async ValueTask<string> GetImageObjectUrlFromInputElementAsync(
            ElementReference inputFileElement,
            int fileIndex = CropperInteropDefaults.DefaultFileIndex,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            using ImageReceiver receiver = await GetImageFromInputElementInBackgroundAsync(
                inputFileElement,
                fileIndex,
                cancellationToken,
                maximumReceiveChunkSize);

            return await receiver.GetObjectUrlAsync(cancellationToken);
        }

        /// <inheritdoc />
        public ValueTask<ImageReceiver> ReadInputFileInChunksInBackgroundAsync(
            ElementReference inputElement,
            CancellationToken cancellationToken = default,
            int? maximumReceiveChunkSize = null)
        {
            int? effectiveMaximumReceiveChunkSize = ResolveMaximumReceiveChunkSize(maximumReceiveChunkSize);

            return ImageReceiver.InvokeWithReceiverAsync(
                receiverReference => InvokeModuleVoidAsync(
                    CropperJsInteropMethods.ReadInputFileInChunks,
                    cancellationToken,
                    inputElement,
                    receiverReference,
                    CropperInteropDefaults.DefaultFileIndex,
                    effectiveMaximumReceiveChunkSize),
                cancellationToken);
        }

        /// <inheritdoc />
        public ValueTask RevokeObjectUrlAsync(
            string? url,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(url) || !url.StartsWith(CropperInteropDefaults.BlobUrlPrefix, StringComparison.OrdinalIgnoreCase))
            {
                return ValueTask.CompletedTask;
            }

            return SafeJsInterop.TryIgnoreDisconnectAsync(
                () => InvokeModuleVoidAsync(
                    CropperJsInteropMethods.RevokeObjectUrl,
                    cancellationToken,
                    url));
        }

        /// <inheritdoc />
        public ValueTask RevokeObjectUrlFromElementAsync(
            ElementReference element,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(element.Id))
            {
                return ValueTask.CompletedTask;
            }

            return SafeJsInterop.TryIgnoreDisconnectAsync(
                () => InvokeModuleVoidAsync(
                    CropperJsInteropMethods.RevokeObjectUrlFromElement,
                    cancellationToken,
                    element));
        }
    }
}
