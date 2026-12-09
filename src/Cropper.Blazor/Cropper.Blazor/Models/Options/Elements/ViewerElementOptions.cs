using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains options for the Cropper.js v2 <c>cropper-viewer</c> element.
    /// </summary>
    public class ViewerElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// Set how the viewer element automatically resizes to match the selection aspect ratio.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("resize")]
        public CropperViewerResize? Resize { get; set; }
    }
}
