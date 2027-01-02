using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains options for the Cropper.js v2 <c>cropper-selection</c> element.
    /// </summary>
    public class SelectionElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// The x-axis coordinate of the selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("x")]
        public decimal? X { get; set; }

        /// <summary>
        /// The y-axis coordinate of the selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("y")]
        public decimal? Y { get; set; }

        /// <summary>
        /// The selection width.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("width")]
        public decimal? Width { get; set; }

        /// <summary>
        /// The selection height.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("height")]
        public decimal? Height { get; set; }

        /// <summary>
        /// The selection aspect ratio.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("aspectRatio")]
        public decimal? AspectRatio { get; set; }

        /// <summary>
        /// Set the CSS border-radius of the selection (for example <c>"50%"</c> or <c>"16px"</c>).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("borderRadius")]
        public string? BorderRadius { get; set; }

        /// <summary>
        /// The initial selection aspect ratio.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("initialAspectRatio")]
        public decimal? InitialAspectRatio { get; set; }

        /// <summary>
        /// The initial selection coverage.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("initialCoverage")]
        public decimal? InitialCoverage { get; set; }

        /// <summary>
        /// Enable dynamic selection updates.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("dynamic")]
        public bool? Dynamic { get; set; }

        /// <summary>
        /// Link the selection transforms with the image element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("linked")]
        public bool? Linked { get; set; }

        /// <summary>
        /// Set the maximum CSS inset constraint for the selection inside its container.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("maxInset")]
        public string? MaxInset { get; set; }

        /// <summary>
        /// Set the minimum CSS inset constraint for the selection inside its container.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("minInset")]
        public string? MinInset { get; set; }

        /// <summary>
        /// Enable selection movement.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("movable")]
        public bool? Movable { get; set; }

        /// <summary>
        /// Enable selection resizing.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("resizable")]
        public bool? Resizable { get; set; }

        /// <summary>
        /// Resize the selection symmetrically around its center.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("resizeAroundCenter")]
        public bool? ResizeAroundCenter { get; set; }

        /// <summary>
        /// Enable zooming from the selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("zoomable")]
        public bool? Zoomable { get; set; }

        /// <summary>
        /// Zoom the selection symmetrically around its center instead of the pointer location.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("zoomAroundCenter")]
        public bool? ZoomAroundCenter { get; set; }

        /// <summary>
        /// Enable multiple selections.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("multiple")]
        public bool? Multiple { get; set; }

        /// <summary>
        /// Enable keyboard interactions for the selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("keyboard")]
        public bool? Keyboard { get; set; }

        /// <summary>
        /// Show the selection outline.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("outlined")]
        public bool? Outlined { get; set; }

        /// <summary>
        /// Mark the selection element as active.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("active")]
        public bool? Active { get; set; }

        /// <summary>
        /// Enable precise selection changes.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("precise")]
        public bool? Precise { get; set; }

        /// <summary>
        /// Configure a nested Cropper.js v2 <c>cropper-grid</c> element scoped to this selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("gridOptions")]
        public GridElementOptions? GridOptions { get; set; }

        /// <summary>
        /// Configure a nested Cropper.js v2 <c>cropper-crosshair</c> element scoped to this selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("crosshairOptions")]
        public CrosshairElementOptions? CrosshairOptions { get; set; }

        /// <summary>
        /// Configure a nested Cropper.js v2 move <c>cropper-handle</c> element scoped to this selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("moveHandleOptions")]
        public HandleElementOptions? MoveHandleOptions { get; set; }

        /// <summary>
        /// Configure nested Cropper.js v2 resize <c>cropper-handle</c> elements scoped to this selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("resizeHandleOptions")]
        public ResizeHandleElementOptions? ResizeHandleOptions { get; set; }

        internal SelectionElementOptions WithMultipleEnabled()
        {
            SelectionElementOptions clone = (SelectionElementOptions)MemberwiseClone();
            clone.Multiple = true;
            return clone;
        }
    }
}
