using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Standalone Blazor wrapper for the Cropper.js v2 <c>&lt;cropper-selection&gt;</c> custom element.
    /// </summary>
    public partial class CropperSelection : CropperElementBase
    {
        /// <summary>
        /// Mark the selection element as active.
        /// </summary>
        [Parameter]
        public bool? Active { get; set; }

        /// <summary>
        /// Set the fixed aspect ratio of the selection.
        /// </summary>
        [Parameter]
        public decimal? AspectRatio { get; set; }

        /// <summary>
        /// Set the CSS border-radius of the selection (for example <c>"50%"</c> or <c>"16px"</c>).
        /// </summary>
        [Parameter]
        public string? BorderRadius { get; set; }

        /// <summary>
        /// Enable dynamic selection updates.
        /// </summary>
        [Parameter]
        public bool? Dynamic { get; set; }

        /// <summary>
        /// The selection height.
        /// </summary>
        [Parameter]
        public decimal? Height { get; set; }

        /// <summary>
        /// The initial selection aspect ratio.
        /// </summary>
        [Parameter]
        public decimal? InitialAspectRatio { get; set; }

        /// <summary>
        /// The initial selection coverage ratio.
        /// </summary>
        [Parameter]
        public decimal? InitialCoverage { get; set; }

        /// <summary>
        /// Enable keyboard interactions for the selection.
        /// </summary>
        [Parameter]
        public bool? Keyboard { get; set; }

        /// <summary>
        /// Link the selection transforms with the image element.
        /// </summary>
        [Parameter]
        public bool? Linked { get; set; }

        /// <summary>
        /// Set the maximum CSS inset constraint for the selection inside its container.
        /// </summary>
        [Parameter]
        public string? MaxInset { get; set; }

        /// <summary>
        /// Set the minimum CSS inset constraint for the selection inside its container.
        /// </summary>
        [Parameter]
        public string? MinInset { get; set; }

        /// <summary>
        /// Enable selection movement.
        /// </summary>
        [Parameter]
        public bool? Movable { get; set; }

        /// <summary>
        /// Enable multiple selections.
        /// </summary>
        [Parameter]
        public bool? Multiple { get; set; }

        /// <summary>
        /// Show the selection outline.
        /// </summary>
        [Parameter]
        public bool? Outlined { get; set; }

        /// <summary>
        /// Enable precise selection changes without rounding.
        /// </summary>
        [Parameter]
        public bool? Precise { get; set; }

        /// <summary>
        /// Enable selection resizing.
        /// </summary>
        [Parameter]
        public bool? Resizable { get; set; }

        /// <summary>
        /// Resize the selection symmetrically around its center.
        /// </summary>
        [Parameter]
        public bool? ResizeAroundCenter { get; set; }

        /// <summary>
        /// The selection width.
        /// </summary>
        [Parameter]
        public decimal? Width { get; set; }

        /// <summary>
        /// The x-axis coordinate of the selection.
        /// </summary>
        [Parameter]
        public decimal? X { get; set; }

        /// <summary>
        /// The y-axis coordinate of the selection.
        /// </summary>
        [Parameter]
        public decimal? Y { get; set; }

        /// <summary>
        /// Zoom the selection symmetrically around its center instead of the pointer location.
        /// </summary>
        [Parameter]
        public bool? ZoomAroundCenter { get; set; }

        /// <summary>
        /// Enable zooming from the selection.
        /// </summary>
        [Parameter]
        public bool? Zoomable { get; set; }
    }
}

