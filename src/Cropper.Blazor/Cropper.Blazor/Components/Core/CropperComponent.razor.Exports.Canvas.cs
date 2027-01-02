using System;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Components
{
    public partial class CropperComponent
    {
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
            CropperValidation.ValidateSelectionIndex(selectionIndex);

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
            CropperValidation.ValidateSelectionIndex(selectionIndex);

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
    }
}

