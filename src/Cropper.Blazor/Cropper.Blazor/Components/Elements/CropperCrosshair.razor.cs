using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Standalone Blazor wrapper for the Cropper.js v2 <c>&lt;cropper-crosshair&gt;</c> custom element.
    /// </summary>
    public partial class CropperCrosshair : CropperElementBase
    {
        /// <summary>
        /// Center the crosshair inside its container.
        /// </summary>
        [Parameter]
        public bool? Centered { get; set; }
    }
}

