using System;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Provides the metadata of Cropped Canvas.
    /// </summary>
    public sealed class CroppedCanvas : IDisposable, IAsyncDisposable
    {
        private int DisposedState;

        /// <summary>
        /// Represents a reference to a JavaScript Cropped Canvas object.
        /// </summary>
        public IJSObjectReference JSRuntimeObjectRef { get; }

        /// <summary>
        /// Implementation of the constructor.
        /// </summary>
        /// <param name="jsRuntimeObjectRef">The <see cref="IJSObjectReference"/>.</param>
        public CroppedCanvas(IJSObjectReference jsRuntimeObjectRef)
        {
            JSRuntimeObjectRef = jsRuntimeObjectRef;
        }

        /// <summary>
        /// Called to dispose this instance and internal services.
        /// </summary>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref DisposedState, CropperInteropDefaults.StateActive) != CropperInteropDefaults.StateInactive)
            {
                return;
            }

            if (JSRuntimeObjectRef is not null)
            {
                StartObserveDispose(JSRuntimeObjectRef);
            }

            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Asynchronously disposes the underlying JavaScript canvas reference.
        /// </summary>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous disposal operation.</returns>
        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref DisposedState, CropperInteropDefaults.StateActive) != CropperInteropDefaults.StateInactive)
            {
                return;
            }

            if (JSRuntimeObjectRef is not null)
            {
                await SafeJsInterop.TryIgnoreDisconnectAsync(() => JSRuntimeObjectRef.DisposeAsync());
            }

            GC.SuppressFinalize(this);
        }

        private static Task StartObserveDispose(IJSObjectReference jsObjectReference) =>
            ObserveDisposeAsync(jsObjectReference);

        private static async Task ObserveDisposeAsync(IJSObjectReference jsObjectReference)
        {
            try
            {
                await SafeJsInterop.TryIgnoreDisconnectAsync(() => jsObjectReference.DisposeAsync());
            }
            catch (Exception)
            {
                // Suppress unobserved task exceptions on synchronous fire-and-forget disposal.
            }
        }
    }
}
