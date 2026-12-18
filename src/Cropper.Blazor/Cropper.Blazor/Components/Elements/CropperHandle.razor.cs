using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Standalone Blazor wrapper for the Cropper.js v2 <c>&lt;cropper-handle&gt;</c> custom element.
    /// </summary>
    public partial class CropperHandle : CropperElementBase
    {
        /// <summary>
        /// Set the Cropper.js action performed by the handle.
        /// </summary>
        [Parameter]
        public CropperAction? Action { get; set; }

        /// <summary>
        /// Render the handle as a plain transparent handle.
        /// </summary>
        [Parameter]
        public bool? Plain { get; set; }
    }
}

