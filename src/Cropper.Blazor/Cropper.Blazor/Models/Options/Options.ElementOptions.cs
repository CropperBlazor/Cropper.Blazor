using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    public partial class Options
    {
        /// <summary>
        /// Configure the Cropper.js v2 <c>cropper-canvas</c> element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("canvasOptions")]
        public CanvasElementOptions? CanvasOptions { get; set; }

        /// <summary>
        /// Configure the Cropper.js v2 <c>cropper-image</c> element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("imageOptions")]
        public ImageElementOptions? ImageOptions { get; set; }

        /// <summary>
        /// Configure the Cropper.js v2 <c>cropper-shade</c> element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("shadeOptions")]
        public ShadeElementOptions? ShadeOptions { get; set; }

        /// <summary>
        /// Configure the Cropper.js v2 plain <c>cropper-handle</c> element used for canvas actions.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("handleOptions")]
        public HandleElementOptions? HandleOptions { get; set; }

        /// <summary>
        /// Configure the Cropper.js v2 <c>cropper-selection</c> element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("selectionOptions")]
        public SelectionElementOptions? SelectionOptions { get; set; }

        /// <summary>
        /// Configure multiple ordered Cropper.js v2 <c>cropper-selection</c> elements.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("selectionsOptions")]
        public List<SelectionElementOptions>? SelectionsOptions { get; set; }

        /// <summary>
        /// Configure the Cropper.js v2 <c>cropper-grid</c> element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("gridOptions")]
        public GridElementOptions? GridOptions { get; set; }

        /// <summary>
        /// Configure the Cropper.js v2 <c>cropper-crosshair</c> element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("crosshairOptions")]
        public CrosshairElementOptions? CrosshairOptions { get; set; }

        /// <summary>
        /// Configure the Cropper.js v2 selection move <c>cropper-handle</c> element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("moveHandleOptions")]
        public HandleElementOptions? MoveHandleOptions { get; set; }

        /// <summary>
        /// Configure the Cropper.js v2 resize <c>cropper-handle</c> elements.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("resizeHandleOptions")]
        public ResizeHandleElementOptions? ResizeHandleOptions { get; set; }
    }
}

