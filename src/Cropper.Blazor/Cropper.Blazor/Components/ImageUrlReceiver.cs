using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Represents an asynchronous background receiver for an image Object URL created from a streamed file in JavaScript.
    /// Mirrors <see cref="CroppedCanvasReceiver"/> so file imports and image replacements never block the Blazor UI thread.
    /// </summary>
    public class ImageUrlReceiver
    {
        private readonly Func<string, CancellationToken, Task>? _onReceive;
        private readonly Func<string, CancellationToken, Task>? _onError;
        private readonly Action? _onCompleted;
        private readonly CancellationToken _cancellationToken;

        /// <summary>
        /// Gets the created browser Object URL once received from JavaScript.
        /// </summary>
        public string? ObjectUrl { get; private set; }

        /// <summary>
        /// Gets the error message if background streaming failed in JavaScript.
        /// </summary>
        public string? ErrorMessage { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="ImageUrlReceiver"/> class.
        /// </summary>
        /// <param name="onReceive">An asynchronous callback invoked when the browser Object URL is ready.</param>
        /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
        /// <param name="onError">An optional asynchronous callback invoked if JavaScript fails to stream the image.</param>
        /// <param name="onCompleted">An optional cleanup action invoked after either callback finishes.</param>
        public ImageUrlReceiver(
            Func<string, CancellationToken, Task> onReceive,
            CancellationToken cancellationToken = default,
            Func<string, CancellationToken, Task>? onError = null,
            Action? onCompleted = null)
        {
            _onReceive = onReceive;
            _cancellationToken = cancellationToken;
            _onError = onError;
            _onCompleted = onCompleted;
        }

        /// <summary>
        /// Receives the created browser Object URL from JavaScript.
        /// </summary>
        /// <param name="objectUrl">The created <c>blob:</c> Object URL.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous callback execution.</returns>
        [JSInvokable("ReceiveImageUrl")]
        public async Task ReceiveImageUrlAsync(string objectUrl)
        {
            ObjectUrl = objectUrl;

            try
            {
                if (_onReceive is not null)
                {
                    await _onReceive(objectUrl, _cancellationToken);
                }
            }
            finally
            {
                _onCompleted?.Invoke();
            }
        }

        /// <summary>
        /// Receives a streaming error message from JavaScript.
        /// </summary>
        /// <param name="errorMessage">The diagnostic error message.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous error callback execution.</returns>
        [JSInvokable("ReceiveImageUrlError")]
        public async Task ReceiveImageUrlErrorAsync(string errorMessage)
        {
            ErrorMessage = errorMessage;

            try
            {
                if (_onError is not null)
                {
                    await _onError(errorMessage, _cancellationToken);
                }
            }
            finally
            {
                _onCompleted?.Invoke();
            }
        }
    }
}

