using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Components
{
    public partial class CropperComponent
    {
        /// <summary>
        /// Returns the reference to the cropper element, which can be either a canvas or an image, depending on the <see cref="CropperComponentType"/>.
        /// If an error occurs while loading the image (when <see cref="IsErrorLoadImage"/> equal to true), null is returned.
        /// </summary>
        /// <returns>A <see cref="System.Nullable{ElementReference}"/> representing reference to the cropper element.</returns>
        public ElementReference? GetCropperElementReference()
        {
            if (IsErrorLoadImage)
            {
                return null;
            }

            if (CropperComponentType == CropperComponentType.Canvas)
            {
                return CanvasReference;
            }
            else
            {
                return ImageReference;
            }
        }

        /// <summary>
        /// Output the crop box position and size data.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CropBoxData}"/> representing the asynchronous operation to retrieve crop box data.</returns>
        public ValueTask<CropBoxData> GetCropBoxDataAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.GetCropBoxDataAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Output the final cropped area position and size data (based on the natural size of the original image).
        /// </summary>
        /// <param name="rounded">Indicate if round the data values or not.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CropperData}"/> representing the asynchronous operation to retrieve cropper data.</returns>
        public ValueTask<CropperData> GetDataAsync(bool rounded, CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.GetDataAsync(CropperComponentId, rounded, cancellationToken);
        }

        /// <summary>
        /// Output the container size data.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{ContainerData}"/> representing the asynchronous operation to retrieve container data.</returns>
        public ValueTask<ContainerData> GetContainerDataAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.GetContainerDataAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Output the image position, size and other related data.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{ImageData}"/> representing the asynchronous operation to retrieve image data.</returns>
        public ValueTask<ImageData> GetImageDataAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.GetImageDataAsync(CropperComponentId, cancellationToken);
        }

        /// <summary>
        /// Output the canvas (image wrapper) position and size data.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask{CanvasData}"/> representing the asynchronous operation to retrieve canvas data.</returns>
        public ValueTask<CanvasData> GetCanvasDataAsync(CancellationToken cancellationToken = default)
        {
            return CropperJsInterop!.GetCanvasDataAsync(CropperComponentId, cancellationToken);
        }
    }
}
