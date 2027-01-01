using System;
using System.Threading.Tasks;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Provides shared synchronization state between a cropper component and cropper viewers.
    /// </summary>
    public sealed class CropperState
    {
        internal CropperComponent? CropperComponent { get; private set; }

        internal int Version { get; private set; }

        internal event Func<CropperComponent, ValueTask>? CropperInitialized;

        internal void ClearCropperComponent(CropperComponent component)
        {
            if (ReferenceEquals(CropperComponent, component))
            {
                CropperComponent = null;
            }
        }

        /// <summary>
        /// Notifies viewers that the cropper component is initialized.
        /// </summary>
        /// <param name="cropperComponent">The initialized cropper component.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="cropperComponent"/> is <see langword="null"/>.</exception>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public async ValueTask NotifyCropperInitializedAsync(CropperComponent cropperComponent)
        {
            if (cropperComponent is null)
            {
                throw new ArgumentNullException(nameof(cropperComponent));
            }

            CropperComponent = cropperComponent;
            Version++;

            Func<CropperComponent, ValueTask>? handlers = CropperInitialized;

            if (handlers is null)
            {
                return;
            }

            foreach (Delegate invocation in handlers.GetInvocationList())
            {
                try
                {
                    await ((Func<CropperComponent, ValueTask>)invocation)(cropperComponent);
                }
                catch
                {
                    // Isolate per-viewer callback failures so subsequent viewers still receive initialization.
                }
            }
        }
    }
}
