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
    }
}

