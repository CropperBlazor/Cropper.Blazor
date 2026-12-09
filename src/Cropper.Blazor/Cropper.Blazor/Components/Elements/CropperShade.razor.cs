using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Standalone Blazor wrapper for the Cropper.js v2 <c>&lt;cropper-shade&gt;</c> custom element.
    /// </summary>
    public partial class CropperShade : CropperElementBase
    {
        /// <summary>
        /// The x-axis coordinate of the shade cutout.
        /// </summary>
        [Parameter]
        public decimal? X { get; set; }

        /// <summary>
        /// The y-axis coordinate of the shade cutout.
        /// </summary>
        [Parameter]
        public decimal? Y { get; set; }

        /// <summary>
        /// The width of the shade cutout.
        /// </summary>
        [Parameter]
        public decimal? Width { get; set; }

        /// <summary>
        /// The height of the shade cutout.
        /// </summary>
        [Parameter]
        public decimal? Height { get; set; }

        /// <summary>
        /// Set the CSS border-radius of the shade cutout (for example <c>"50%"</c> or <c>"16px"</c>).
        /// </summary>
        [Parameter]
        public string? BorderRadius { get; set; }

        /// <summary>
        /// Changes the cutout position and dimensions of this <c>&lt;cropper-shade&gt;</c> element.
        /// </summary>
        /// <param name="x">The x-coordinate.</param>
        /// <param name="y">The y-coordinate.</param>
        /// <param name="width">Optional cutout width.</param>
        /// <param name="height">Optional cutout height.</param>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask ChangeAsync(
            decimal x,
            decimal y,
            decimal? width = null,
            decimal? height = null,
            CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ShadeElementChangeAsync(
                ElementReference,
                x,
                y,
                width,
                height,
                cancellationToken);
        }

        /// <summary>
        /// Resets this <c>&lt;cropper-shade&gt;</c> element to its initial state.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask ResetAsync(CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ShadeElementResetAsync(ElementReference, cancellationToken);
        }

        /// <summary>
        /// Re-renders this <c>&lt;cropper-shade&gt;</c> element.
        /// </summary>
        /// <param name="cancellationToken">The <see cref="CancellationToken"/> used to propagate notifications that the operation should be canceled.</param>
        /// <returns>A <see cref="ValueTask"/> representing the asynchronous operation.</returns>
        public ValueTask RenderAsync(CancellationToken cancellationToken = default)
        {
            return GetRequiredJsInterop().ShadeElementRenderAsync(ElementReference, cancellationToken);
        }
    }
}

