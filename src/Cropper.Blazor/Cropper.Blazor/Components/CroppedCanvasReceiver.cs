using System;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Represents a receiver for cropped canvas reference streamed from JavaScript to .NET.
    /// Supports both pull-based consumption via <see cref="GetCroppedCanvasAsync"/> and callback-based delivery.
    /// </summary>
    public class CroppedCanvasReceiver
    {
        private readonly Func<CroppedCanvas, CancellationToken, Task>? _onReceive;
        private readonly CancellationToken _cancellationToken;
        private readonly TaskCompletionSource<CroppedCanvas> _canvasCompletionSource =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private Action? _onCompleted;

        /// <summary>
        /// Provides the metadata of Cropped Canvas.
        /// </summary>
        public CroppedCanvas? CroppedCanvas { get; private set; }

        /// <summary>
        /// Gets the exception that occurred during background canvas processing in JavaScript, if any.
        /// </summary>
        public ImageProcessingException? ImageProcessingException { get; private set; }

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
        {
            _onReceive = onReceive;
            _cancellationToken = cancellationToken;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="CroppedCanvasReceiver"/> class with an internal cleanup action
        /// invoked after delivery completes or fails so internal interop references are never leaked.
        /// </summary>
        /// <param name="onReceive">An optional callback function invoked when a <see cref="CroppedCanvas"/> is received.</param>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        /// <param name="onCompleted">An optional cleanup action executed once after delivery completion or error.</param>
        internal CroppedCanvasReceiver(
            Func<CroppedCanvas, CancellationToken, Task>? onReceive,
            CancellationToken cancellationToken,
            Action? onCompleted)
        {
            _onReceive = onReceive;
            _cancellationToken = cancellationToken;
            _onCompleted = onCompleted;
        }

        /// <summary>
        /// Receives a cropped canvas reference from JavaScript.
        /// </summary>
        /// <param name="jsRuntimeObjectRef">The <see cref="IJSObjectReference"/> used to reference the cropped canvas in JavaScript.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous callback execution.</returns>
        [JSInvokable("ReceiveCanvasReference")]
        public async Task ReceiveCanvasReference(IJSObjectReference jsRuntimeObjectRef)
        {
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
        [JSInvokable("HandleCanvasProcessingError")]
        public void HandleCanvasProcessingError(string errorMessage)
        {
            ImageProcessingException = new ImageProcessingException(errorMessage);
            _canvasCompletionSource.TrySetException(ImageProcessingException);
            Complete();
        }

        /// <summary>
        /// Asynchronously awaits the received <see cref="CroppedCanvas"/> without blocking the JavaScript interop call frame.
        /// </summary>
        /// <param name="cancellationToken">A cancellation token to cancel waiting for the canvas reference.</param>
        /// <exception cref="ImageProcessingException">Thrown if canvas creation fails in JavaScript.</exception>
        /// <returns>A <see cref="Task{CroppedCanvas}"/> representing the received cropped canvas.</returns>
        public Task<CroppedCanvas> GetCroppedCanvasAsync(CancellationToken cancellationToken = default)
        {
            return _canvasCompletionSource.Task.WaitAsync(cancellationToken);
        }

        internal void Complete()
        {
            Interlocked.Exchange(ref _onCompleted, null)?.Invoke();
        }
    }
}
