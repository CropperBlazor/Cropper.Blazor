using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Models;

namespace Cropper.Blazor.Components
{
    public partial class CropperComponent
    {
        /// <summary>
        /// Change the aspect ratio of the crop box. Pass <c>0</c> or a non-positive value to restore free aspect ratio.
        /// </summary>
        /// <param name="aspectRatio">The target aspect ratio, or <c>0</c> for free aspect ratio.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetAspectRatioAsync(decimal aspectRatio, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.SetAspectRatioAsync(CropperComponentId, aspectRatio, cancellationToken);
        }

        /// <summary>
        /// Change the crop box position and size with new data.
        /// </summary>
        /// <param name="cropBoxDataOptions">The <see cref="SetCropBoxDataOptions"/> used to set new crop box data.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetCropBoxDataAsync(SetCropBoxDataOptions cropBoxDataOptions, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.SetCropBoxDataAsync(CropperComponentId, cropBoxDataOptions, cancellationToken);
        }

        /// <summary>
        /// Change the cropped area position and size with new data (based on the original image).
        /// </summary>
        /// <param name="setDataOptions">The <see cref="SetDataOptions"/> used to set new data.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetDataAsync(SetDataOptions setDataOptions, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.SetDataAsync(CropperComponentId, setDataOptions, cancellationToken);
        }

        /// <summary>
        /// Change the image wrapper (canvas) position and size with new data.
        /// </summary>
        /// <param name="setCanvasDataOptions">The <see cref="SetCanvasDataOptions"/> used to set new canvas data.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing any asynchronous operation.</returns>
        public ValueTask SetCanvasDataAsync(SetCanvasDataOptions setCanvasDataOptions, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.SetCanvasDataAsync(CropperComponentId, setCanvasDataOptions, cancellationToken);
        }
    }
}
