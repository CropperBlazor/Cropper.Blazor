using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Provides the metadata of Cropped Canvas.
    /// </summary>
    public class CroppedCanvas : IDisposable, IAsyncDisposable
    {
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
            JSRuntimeObjectRef?.DisposeAsync();
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Asynchronously disposes the underlying JavaScript canvas reference.
        /// </summary>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous disposal operation.</returns>
        public async ValueTask DisposeAsync()
        {
            if (JSRuntimeObjectRef is not null)
            {
                await JSRuntimeObjectRef.DisposeAsync();
            }

            GC.SuppressFinalize(this);
        }
    }
}
