using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Cropper.Blazor.Exceptions;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Represents a receiver for image data or Object URLs streamed from JavaScript to .NET,
    /// supporting non-blocking chunked transfer, error handling, and final data assembly.
    /// </summary>
    public class ImageReceiver
    {
        private readonly Channel<byte[]> _channel = Channel.CreateUnbounded<byte[]>(
            new UnboundedChannelOptions
            {
                SingleReader = true
            });
        private Action? _onCompleted;
        private ImageProcessingException? imageProcessingException;

        /// <summary>
        /// Initializes a new instance of the <see cref="ImageReceiver"/> class.
        /// </summary>
        public ImageReceiver()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ImageReceiver"/> class with an internal cleanup action
        /// invoked once the JavaScript transfer completes or fails.
        /// </summary>
        /// <param name="onCompleted">An optional cleanup callback executed once upon transfer completion.</param>
        internal ImageReceiver(Action? onCompleted)
        {
            _onCompleted = onCompleted;
        }

        /// <summary>
        /// Creates an <see cref="ImageReceiver"/> with a managed <see cref="DotNetObjectReference{ImageReceiver}"/>,
        /// executes <paramref name="invokeJsAsync"/>, and guarantees disposal when the transfer completes or initiation fails.
        /// </summary>
        internal static async ValueTask<ImageReceiver> InvokeWithReceiverAsync(
            Func<DotNetObjectReference<ImageReceiver>, ValueTask> invokeJsAsync)
        {
            DotNetObjectReference<ImageReceiver>? receiverReference = null;
            ImageReceiver receiver = new(() => receiverReference?.Dispose());
            receiverReference = DotNetObjectReference.Create(receiver);

            try
            {
                await invokeJsAsync(receiverReference);
            }
            catch
            {
                receiver.CompleteImageTransfer();
                throw;
            }

            return receiver;
        }

        /// <summary>
        /// Creates an <see cref="ImageReceiver"/> paired with a <see cref="DotNetStreamReference"/>,
        /// executes <paramref name="invokeJsAsync"/>, and guarantees both references are disposed when the transfer completes or initiation fails.
        /// </summary>
        internal static async ValueTask<ImageReceiver> InvokeWithStreamReceiverAsync(
            Stream imageStream,
            bool leaveOpen,
            Func<DotNetStreamReference, DotNetObjectReference<ImageReceiver>, ValueTask> invokeJsAsync)
        {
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
                await invokeJsAsync(dotnetImageStream, receiverReference);
            }
            catch
            {
                receiver.CompleteImageTransfer();
                throw;
            }

            return receiver;
        }

        /// <summary>
        /// Gets the exception that occurred during image processing.
        /// </summary>
        public ImageProcessingException? ImageProcessingException { get => imageProcessingException; }

        /// <summary>
        /// Handles an image processing error invoked from JavaScript.
        /// Sets the exception and completes the image transfer.
        /// </summary>
        /// <param name="errorMessage">The error message from JavaScript.</param>
        [JSInvokable("HandleImageProcessingError")]
        public void HandleImageProcessingError(string errorMessage)
        {
            imageProcessingException = new(errorMessage);
            CompleteImageTransfer();
        }

        /// <summary>
        /// Receives a chunk of image data from JavaScript.
        /// </summary>
        /// <param name="chunk">The image data chunk.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        [JSInvokable("ReceiveImageChunk")]
        public ValueTask ReceiveImageChunkAsync(byte[] chunk)
        {
            if (chunk is { Length: > 0 })
            {
                _channel.Writer.TryWrite(chunk);
            }

            return ValueTask.CompletedTask;
        }

        /// <summary>
        /// Marks the end of the image data transfer from JavaScript.
        /// </summary>
        [JSInvokable("CompleteImageTransfer")]
        public void CompleteImageTransfer()
        {
            _channel.Writer.TryComplete();
            Interlocked.Exchange(ref _onCompleted, null)?.Invoke();
        }

        /// <summary>
        /// Asynchronously streams the received image data chunks.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        /// <returns>An async enumerable of byte arrays representing the image chunks.</returns>
        public async IAsyncEnumerable<byte[]> GetImageStreamAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await foreach (var chunk in _channel.Reader.ReadAllAsync(cancellationToken))
            {
                yield return chunk;
            }
        }

        /// <summary>
        /// Asynchronously streams all received image chunks directly into <paramref name="destination"/>
        /// without buffering the entire payload in an intermediate <see cref="MemoryStream"/>.
        /// Ideal for large (multi-megabyte or 100 MB+) images written to disk, network streams, or incremental hashers.
        /// </summary>
        /// <param name="destination">The writable stream that receives the image bytes incrementally.</param>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="destination"/> is <see langword="null"/>.
        /// </exception>
        /// <exception cref="ImageProcessingException">
        /// Thrown if an error occurs during image processing.
        /// </exception>
        /// <returns>A <see cref="Task{Int64}"/> representing the total number of bytes written to <paramref name="destination"/>.</returns>
        public async Task<long> CopyToAsync(Stream destination, CancellationToken cancellationToken = default)
        {
            if (destination is null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            long totalBytesWritten = 0;

            await foreach (byte[] chunk in GetImageStreamAsync(cancellationToken))
            {
                await destination.WriteAsync(chunk, 0, chunk.Length, cancellationToken);
                totalBytesWritten += chunk.Length;
            }

            if (ImageProcessingException != null)
            {
                throw ImageProcessingException;
            }

            return totalBytesWritten;
        }

        /// <summary>
        /// Asynchronously reads the image chunks into a memory stream.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        /// <exception cref="ImageProcessingException">
        /// Thrown if an error occurs during image processing.
        /// </exception>
        /// <returns>A <see cref="Task{MemoryStream}"/> representing asynchronous operation on stream image data.</returns>
        public async Task<MemoryStream> GetImageChunkStreamAsync(CancellationToken cancellationToken = default)
        {
            MemoryStream memoryStream = new MemoryStream();

            try
            {
                await CopyToAsync(memoryStream, cancellationToken);
                memoryStream.Position = 0;

                return memoryStream;
            }
            catch
            {
                await memoryStream.DisposeAsync();
                throw;
            }
        }
    }
}
