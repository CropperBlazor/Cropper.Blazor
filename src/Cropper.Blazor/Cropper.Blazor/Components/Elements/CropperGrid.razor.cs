using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Standalone Blazor wrapper for the Cropper.js v2 <c>&lt;cropper-grid&gt;</c> custom element.
    /// </summary>
    public partial class CropperGrid : CropperElementBase
    {
        private bool HasRenderedColumns;
        private bool HasRenderedRows;
        /// <summary>
        /// Show borders around the grid.
        /// </summary>
        [Parameter]
        public bool? Bordered { get; set; }

        /// <summary>
        /// Set the grid column count.
        /// </summary>
        [Parameter]
        public decimal? Columns { get; set; }

        /// <summary>
        /// Cover the parent container with the grid.
        /// </summary>
        [Parameter]
        public bool? Covered { get; set; }

        /// <summary>
        /// Set the grid row count.
        /// </summary>
        [Parameter]
        public decimal? Rows { get; set; }
    }
}

