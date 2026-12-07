using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Standalone Blazor wrapper for the Cropper.js v2 <c>&lt;cropper-canvas&gt;</c> custom element.
    /// </summary>
    public partial class CropperCanvas : CropperElementBase
    {
        /// <summary>
        /// Show the checkered canvas background.
        /// </summary>
        [Parameter]
        public bool? Background { get; set; }

        /// <summary>
        /// Disable pointer and wheel interactions on the canvas.
        /// </summary>
        [Parameter]
        public bool? Disabled { get; set; }

        /// <summary>
        /// Set the zoom scale step used for wheel interactions.
        /// </summary>
        [Parameter]
        public decimal? ScaleStep { get; set; }
    }
}

