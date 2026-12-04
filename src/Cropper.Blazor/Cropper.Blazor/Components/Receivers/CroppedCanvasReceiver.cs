using System;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Represents a receiver for cropped canvas reference streamed from JavaScript to .NET.
    /// Supports both pull-based consumption via <see cref="GetCroppedCanvasAsync"/> and callback-based delivery,
    /// with end-to-end cancellation and leak-free disposal of late-arriving JS canvas references.
    /// </summary>
    public class CroppedCanvasReceiver : IDisposable
    {
        private readonly Func<CroppedCanvas, CancellationToken, Task>? _onReceive;
        private readonly Func<ImageProcessingException, Task>? _onError;
        private readonly CancellationToken _cancellationToken;
        private readonly TaskCompletionSource<CroppedCanvas> _canvasCompletionSource =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private CancellationTokenRegistration _cancellationRegistration;
        private Action? _onCompleted;
        private int _isCanceled;
        private int _isDisposed;

        /// <summary>
        /// Provides the metadata of Cropped Canvas.
        /// </summary>
        public CroppedCanvas? CroppedCanvas { get; private set; }

        /// <summary>
        /// Gets the exception that occurred during background canvas processing in JavaScript, if any.
        /// </summary>
        public ImageProcessingException? ImageProcessingException { get; private set; }

        /// <summary>
        /// Gets a value indicating whether the receiver has been canceled or disposed.
        /// </summary>
        public bool IsCanceled => Volatile.Read(ref _isCanceled) != 0;

        /// <summary>
        /// Initializes a new instance of the <see cref="CroppedCanvasReceiver"/> class for pull-based consumption
        /// via <see cref="GetCroppedCanvasAsync"/>.
        /// </summary>
        public CroppedCanvasReceiver()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CroppedCanvasReceiver"/> class,
        /// which handles the reception of a <see cref="CroppedCanvas"/> asynchronously.
        /// </summary>
        /// <param name="onReceive">A callback function invoked when a <see cref="CroppedCanvas"/> is received.</param>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        public CroppedCanvasReceiver(
            Func<CroppedCanvas, CancellationToken, Task> onReceive,
            CancellationToken cancellationToken)
            : this(onReceive, cancellationToken, onCompleted: null, onError: null)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CroppedCanvasReceiver"/> class with an internal cleanup action
        /// invoked after delivery completes, fails, or is canceled so internal interop references are never leaked.
        /// </summary>
        /// <param name="onReceive">An optional callback function invoked when a <see cref="CroppedCanvas"/> is received.</param>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        /// <param name="onCompleted">An optional cleanup action executed once after delivery completion or error.</param>
        /// <param name="onError">An optional callback invoked when JavaScript reports a canvas processing error.</param>
        internal CroppedCanvasReceiver(
            Func<CroppedCanvas, CancellationToken, Task>? onReceive,
            CancellationToken cancellationToken,
            Action? onCompleted,
            Func<ImageProcessingException, Task>? onError = null)
        {
            _onReceive = onReceive;
            _onError = onError;
            _cancellationToken = cancellationToken;
            _onCompleted = onCompleted;

            if (cancellationToken.CanBeCanceled)
            {
                _cancellationRegistration = cancellationToken.Register(static state => ((CroppedCanvasReceiver)state!).Cancel(), this);
            }
        }

        /// <summary>
        /// Receives a cropped canvas reference from JavaScript.
        /// If the receiver was already canceled or disposed, the incoming <see cref="IJSObjectReference"/>
        /// is immediately disposed to prevent browser memory leaks.
        /// </summary>
        /// <param name="jsRuntimeObjectRef">The <see cref="IJSObjectReference"/> used to reference the cropped canvas in JavaScript.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous callback execution.</returns>
        [JSInvokable(CropperReceiverInvokableMethods.ReceiveCanvasReference)]
        public async Task ReceiveCanvasReference(IJSObjectReference jsRuntimeObjectRef)
        {
            if (IsCanceled)
            {
                try
                {
                    await jsRuntimeObjectRef.DisposeAsync();
                }
                catch (JSDisconnectedException)
                {
                }
                catch (ObjectDisposedException)
                {
                }

                Complete();
                return;
            }

            CroppedCanvas = new CroppedCanvas(jsRuntimeObjectRef);
            _canvasCompletionSource.TrySetResult(CroppedCanvas);

            try
            {
                if (_onReceive is not null)
                {
                    await _onReceive(CroppedCanvas, _cancellationToken);
                }
            }
            finally
            {
                Complete();
            }
        }

        /// <summary>
        /// Handles a canvas processing error reported from JavaScript and releases internal interop references.
        /// </summary>
        /// <param name="errorMessage">The error message from JavaScript.</param>
        /// <returns>A <see cref="Task"/> representing optional error callback invocation.</returns>
        [JSInvokable(CropperReceiverInvokableMethods.HandleCanvasProcessingError)]
        public async Task HandleCanvasProcessingError(string errorMessage)
        {
            ImageProcessingException = new ImageProcessingException(errorMessage);
            _canvasCompletionSource.TrySetException(ImageProcessingException);

            if (_onReceive is not null || _onError is not null)
            {
                // Observe task exception for callback-driven consumers that do not await GetCroppedCanvasAsync().
                _ = _canvasCompletionSource.Task.Exception;
            }

            try
            {
                if (_onError is not null)
                {
                    await _onError(ImageProcessingException);
                }
            }
            finally
            {
                Complete();
            }
        }

        /// <summary>
        /// Asynchronously awaits the received <see cref="CroppedCanvas"/> without blocking the JavaScript interop call frame.
        /// Canceling <paramref name="cancellationToken"/> cancels the receiver so any late-arriving JS canvas reference is disposed immediately.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel waiting for the canvas reference.</param>
        /// <exception cref="ImageProcessingException">Thrown if canvas creation fails in JavaScript.</exception>
        /// <returns>A <see cref="Task{CroppedCanvas}"/> representing the received cropped canvas.</returns>
        public async Task<CroppedCanvas> GetCroppedCanvasAsync(CancellationToken cancellationToken = default)
        {
            using CancellationTokenRegistration registration = cancellationToken.CanBeCanceled
                ? cancellationToken.Register(static state => ((CroppedCanvasReceiver)state!).Cancel(), this)
                : default;

            return await _canvasCompletionSource.Task.WaitAsync(cancellationToken);
        }

        /// <summary>
        /// Cancels waiting for the cropped canvas and releases internal interop references.
        /// </summary>
        public void Cancel()
        {
            if (Interlocked.Exchange(ref _isCanceled, 1) == 0)
            {
                _canvasCompletionSource.TrySetCanceled(_cancellationToken);
            }

            Complete();
        }

        /// <summary>
        /// Cancels any pending canvas delivery and releases managed interop resources.
        /// </summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _isDisposed, 1) == 0)
            {
                Cancel();
                GC.SuppressFinalize(this);
            }
        }

        internal void Complete()
        {
            _cancellationRegistration.Dispose();
            Interlocked.Exchange(ref _onCompleted, null)?.Invoke();
        }
    }
}
