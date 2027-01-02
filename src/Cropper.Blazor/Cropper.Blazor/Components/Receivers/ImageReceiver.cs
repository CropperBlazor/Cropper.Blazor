using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Exceptions;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Represents a receiver for image data or Object URLs streamed from JavaScript to .NET,
    /// supporting bounded backpressure, end-to-end cancellation, non-blocking chunked transfer,
    /// error handling, and leak-free disposal.
    /// </summary>
    public sealed class ImageReceiver : CropperReceiverBase
    {
        private readonly Channel<byte[]> _channel;
        private readonly CancellationTokenSource _disposeCts = new();
        private readonly CancellationToken _disposeToken;
        private readonly Func<string, Task>? _onStringReceived;

        /// <summary>
        /// Initializes a new instance of the <see cref="ImageReceiver"/> class with the default bounded channel capacity.
        /// </summary>
        public ImageReceiver()
            : this(onCompleted: null, cancellationToken: default, capacity: CropperInteropDefaults.DefaultImageReceiverChannelCapacity)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ImageReceiver"/> class with a custom bounded channel capacity.
        /// </summary>
        /// <param name="capacity">Maximum number of buffered chunks before backpressure is applied to JavaScript.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="capacity"/> is less than or equal to 0.</exception>
        public ImageReceiver(int capacity)
            : this(onCompleted: null, cancellationToken: default, capacity: capacity)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ImageReceiver"/> class with an internal cleanup action
        /// invoked once the JavaScript transfer completes, fails, or is canceled.
        /// </summary>
        /// <param name="onCompleted">An optional cleanup callback executed once upon transfer completion.</param>
        /// <param name="cancellationToken">Optional cancellation token linked to the transfer lifecycle.</param>
        /// <param name="capacity">Maximum number of buffered chunks before backpressure is applied to JavaScript.</param>
        /// <param name="onStringReceived">Optional asynchronous callback invoked when a UTF-8 string payload is decoded.</param>
        internal ImageReceiver(
            Action? onCompleted,
            CancellationToken cancellationToken = default,
            int capacity = CropperInteropDefaults.DefaultImageReceiverChannelCapacity,
            Func<string, Task>? onStringReceived = null)
            : base(onCompleted)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), CropperErrorMessages.InvalidChannelCapacity);
            }

            _onStringReceived = onStringReceived;
            _disposeToken = _disposeCts.Token;
            _channel = Channel.CreateBounded<byte[]>(
                new BoundedChannelOptions(capacity)
                {
                    SingleReader = true,
                    FullMode = BoundedChannelFullMode.Wait
                });
            RegisterCancellationToken(cancellationToken);
        }

        /// <summary>
        /// Validates image export quality and optional maximum receive chunk size parameters.
        /// </summary>
        /// <param name="quality">Quality factor between 0 and 1.</param>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes.</param>
        internal static void ValidateExportParameters(float quality, int? maximumReceiveChunkSize = null)
        {
            if (!(quality >= CropperInteropDefaults.MinimumImageQuality && quality <= CropperInteropDefaults.MaximumImageQuality))
            {
                throw new ArgumentException(
                    string.Format(CultureInfo.InvariantCulture, CropperErrorMessages.InvalidImageQualityFormat, quality),
                    nameof(quality));
            }

            ValidateMaximumReceiveChunkSize(maximumReceiveChunkSize);
        }

        /// <summary>
        /// Validates an optional maximum receive chunk size parameter.
        /// </summary>
        /// <param name="maximumReceiveChunkSize">Optional maximum chunk size in bytes.</param>
        internal static void ValidateMaximumReceiveChunkSize(int? maximumReceiveChunkSize)
        {
            if (maximumReceiveChunkSize is <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maximumReceiveChunkSize),
                    maximumReceiveChunkSize,
                    CropperErrorMessages.InvalidMaximumReceiveChunkSize);
            }
        }

        /// <summary>
        /// Invokes a background JS export that streams an Object URL into a temporary <see cref="ImageReceiver"/>
        /// and returns the resulting UTF-8 Object URL string.
        /// </summary>
        internal static async ValueTask<string> InvokeForObjectUrlAsync(
            Func<DotNetObjectReference<ImageReceiver>, ValueTask> invokeJsAsync,
            CancellationToken cancellationToken = default)
        {
            using ImageReceiver receiver = await InvokeWithReceiverAsync(invokeJsAsync, cancellationToken);

            return await receiver.GetObjectUrlAsync(cancellationToken);
        }

        /// <summary>
        /// Creates an <see cref="ImageReceiver"/> with a managed <see cref="DotNetObjectReference{ImageReceiver}"/>,
        /// executes <paramref name="invokeJsAsync"/>, and guarantees disposal when the transfer completes, cancels, or initiation fails.
        /// </summary>
        internal static ValueTask<ImageReceiver> InvokeWithReceiverAsync(
            Func<DotNetObjectReference<ImageReceiver>, ValueTask> invokeJsAsync,
            CancellationToken cancellationToken = default,
            Func<string, Task>? onStringReceived = null)
        {
            return CreateAndInvokeAsync(
                onCompleted: static receiverReference => receiverReference.Dispose(),
                invokeJsAsync,
                cancellationToken,
                onStringReceived);
        }

        /// <summary>
        /// Creates an <see cref="ImageReceiver"/> paired with a <see cref="DotNetStreamReference"/>,
        /// executes <paramref name="invokeJsAsync"/>, and guarantees both references are disposed when the transfer completes, cancels, or initiation fails.
        /// </summary>
        internal static ValueTask<ImageReceiver> InvokeWithStreamReceiverAsync(
            Stream imageStream,
            bool leaveOpen,
            Func<DotNetStreamReference, DotNetObjectReference<ImageReceiver>, ValueTask> invokeJsAsync,
            CancellationToken cancellationToken = default,
            Func<string, Task>? onStringReceived = null)
        {
            DotNetStreamReference dotnetImageStream = new(imageStream, leaveOpen);

            return CreateAndInvokeAsync(
                onCompleted: receiverReference =>
                {
                    receiverReference.Dispose();
                    dotnetImageStream.Dispose();
                },
                invokeJsAsync: receiverReference => invokeJsAsync(dotnetImageStream, receiverReference),
                cancellationToken,
                onStringReceived);
        }

        private static async ValueTask<ImageReceiver> CreateAndInvokeAsync(
            Action<DotNetObjectReference<ImageReceiver>> onCompleted,
            Func<DotNetObjectReference<ImageReceiver>, ValueTask> invokeJsAsync,
            CancellationToken cancellationToken,
            Func<string, Task>? onStringReceived)
        {
            ImageReceiver receiver = new(
                onCompleted: null,
                cancellationToken,
                onStringReceived: onStringReceived);
            DotNetObjectReference<ImageReceiver> receiverReference = DotNetObjectReference.Create(receiver);
            receiver.SetOnCompleted(() => onCompleted(receiverReference));

            try
            {
                await invokeJsAsync(receiverReference);
            }
            catch
            {
                receiver.Dispose();
                throw;
            }

            return receiver;
        }

        /// <summary>
        /// Handles an image processing error invoked from JavaScript.
        /// Sets the exception and completes the image transfer.
        /// </summary>
        /// <param name="errorMessage">The error message from JavaScript.</param>
        [JSInvokable(CropperReceiverInvokableMethods.HandleImageProcessingError)]
        public void HandleImageProcessingError(string errorMessage)
        {
            ImageProcessingException = new(errorMessage);
            CompleteImageTransfer();
        }

        /// <summary>
        /// Receives a chunk of image data from JavaScript, applying bounded channel backpressure
        /// and returning <see langword="false"/> if the receiver has been canceled or disposed.
        /// </summary>
        /// <remarks>
        /// Returns <see cref="Task{Boolean}"/> (rather than <c>ValueTask&lt;bool&gt;</c>) because .NET 6.0's
        /// <c>DotNetDispatcher</c> only awaits <see cref="Task"/> / <see cref="Task{TResult}"/> on <c>[JSInvokable]</c> callbacks.
        /// </remarks>
        /// <param name="chunk">The image data chunk.</param>
        /// <returns>
        /// A <see cref="Task{Boolean}"/> yielding <see langword="true"/> if JavaScript should continue streaming,
        /// or <see langword="false"/> if the transfer was canceled or disposed.
        /// </returns>
        [JSInvokable(CropperReceiverInvokableMethods.ReceiveImageChunk)]
        public async Task<bool> ReceiveImageChunkAsync(byte[] chunk)
        {
            if (IsCanceled)
            {
                return false;
            }

            if (chunk is { Length: > 0 })
            {
                try
                {
                    await _channel.Writer.WriteAsync(chunk, _disposeToken);
                }
                catch (OperationCanceledException)
                {
                    return false;
                }
                catch (ChannelClosedException)
                {
                    return false;
                }
            }

            return !IsCanceled;
        }

        /// <summary>
        /// Receives a final or single chunk of image data from JavaScript and immediately completes the transfer
        /// in a single JS-to-.NET round-trip.
        /// </summary>
        /// <remarks>
        /// Returns <see cref="Task{Boolean}"/> for full .NET 6.0–.NET 11.0 <c>[JSInvokable]</c> compatibility.
        /// </remarks>
        /// <param name="chunk">The final image or UTF-8 Object URL chunk.</param>
        /// <returns>
        /// A <see cref="Task{Boolean}"/> yielding <see langword="true"/> if the chunk was accepted,
        /// or <see langword="false"/> if the receiver was already canceled or disposed.
        /// </returns>
        [JSInvokable(CropperReceiverInvokableMethods.CompleteImageTransferWithChunk)]
        public async Task<bool> CompleteImageTransferWithChunkAsync(byte[] chunk)
        {
            bool accepted = await ReceiveImageChunkAsync(chunk);
            CompleteImageTransfer();

            return accepted;
        }

        /// <summary>
        /// Marks the end of the image data transfer from JavaScript and releases internal interop resources.
        /// </summary>
        [JSInvokable(CropperReceiverInvokableMethods.CompleteImageTransfer)]
        public void CompleteImageTransfer()
        {
            _channel.Writer.TryComplete();
            ReleaseInteropResources();
        }

        /// <inheritdoc />
        protected override void OnCanceled()
        {
            _disposeCts.Cancel();
            _channel.Writer.TryComplete();
        }

        /// <summary>
        /// Asynchronously streams the received image data chunks.
        /// Canceling <paramref name="cancellationToken"/> signals JavaScript to abort the transfer immediately.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        /// <returns>An async enumerable of byte arrays representing the image chunks.</returns>
        public async IAsyncEnumerable<byte[]> GetImageStreamAsync([EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            using CancellationTokenRegistration registration = cancellationToken.CanBeCanceled
                ? cancellationToken.Register(static state => ((ImageReceiver)state!).Cancel(), this)
                : default;

            await foreach (byte[] chunk in _channel.Reader.ReadAllAsync(cancellationToken))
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

            ThrowIfFailedOrCanceled(cancellationToken);

            return totalBytesWritten;
        }

        /// <summary>
        /// Asynchronously reads the received UTF-8 text payload (such as a browser <c>blob:</c> Object URL)
        /// without allocating an intermediate <see cref="MemoryStream"/> when delivered in a single chunk.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        /// <exception cref="ImageProcessingException">
        /// Thrown if an error occurs during image processing.
        /// </exception>
        /// <returns>A <see cref="Task{String}"/> containing the decoded UTF-8 string.</returns>
        public async Task<string> GetStringAsync(CancellationToken cancellationToken = default)
        {
            byte[]? firstChunk = null;
            MemoryStream? multiChunkBuffer = null;

            try
            {
                await foreach (byte[] chunk in GetImageStreamAsync(cancellationToken))
                {
                    if (firstChunk is null)
                    {
                        firstChunk = chunk;
                    }
                    else
                    {
                        if (multiChunkBuffer is null)
                        {
                            multiChunkBuffer = new MemoryStream(firstChunk.Length + chunk.Length);
                            await multiChunkBuffer.WriteAsync(firstChunk, 0, firstChunk.Length, cancellationToken);
                        }

                        await multiChunkBuffer.WriteAsync(chunk, 0, chunk.Length, cancellationToken);
                    }
                }

                ThrowIfFailedOrCanceled(cancellationToken);

                string result;

                if (multiChunkBuffer is not null)
                {
                    multiChunkBuffer.TryGetBuffer(out ArraySegment<byte> segment);
                    result = Encoding.UTF8.GetString(segment.Array!, segment.Offset, segment.Count);
                }
                else
                {
                    result = firstChunk is null ? string.Empty : Encoding.UTF8.GetString(firstChunk);
                }

                if (_onStringReceived is not null)
                {
                    await _onStringReceived(result);
                }

                return result;
            }
            finally
            {
                if (multiChunkBuffer is not null)
                {
                    await multiChunkBuffer.DisposeAsync();
                }
            }
        }

        /// <summary>
        /// Asynchronously reads the received UTF-8 browser <c>blob:</c> Object URL without intermediate
        /// <see cref="MemoryStream"/> or <c>ToArray()</c> allocations on single-chunk transfers.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        /// <exception cref="ImageProcessingException">
        /// Thrown if an error occurs during image processing.
        /// </exception>
        /// <returns>A <see cref="Task{String}"/> containing the browser Object URL.</returns>
        public Task<string> GetObjectUrlAsync(CancellationToken cancellationToken = default)
        {
            return GetStringAsync(cancellationToken);
        }

        /// <summary>
        /// Asynchronously reads all received image chunks and returns them as a single byte array.
        /// For multi-megabyte uploads or streaming directly to disk/network without buffering in memory,
        /// prefer <see cref="CopyToAsync"/>.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        /// <exception cref="ImageProcessingException">
        /// Thrown if an error occurs during image processing.
        /// </exception>
        /// <returns>A <see cref="Task{TResult}"/> containing the received image bytes.</returns>
        public async Task<byte[]> GetBytesAsync(CancellationToken cancellationToken = default)
        {
            using MemoryStream memoryStream = new MemoryStream();
            await CopyToAsync(memoryStream, cancellationToken);

            return memoryStream.ToArray();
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

        /// <inheritdoc />
        protected override void DisposeManagedResources()
        {
            _disposeCts.Dispose();
        }

        private void ThrowIfFailedOrCanceled(CancellationToken cancellationToken)
        {
            if (ImageProcessingException != null)
            {
                throw ImageProcessingException;
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (IsCanceled)
            {
                throw new OperationCanceledException();
            }
        }
    }
}
