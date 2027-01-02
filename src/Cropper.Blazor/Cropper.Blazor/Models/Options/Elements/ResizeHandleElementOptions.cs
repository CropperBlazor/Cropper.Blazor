using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains options for the Cropper.js v2 resize handle elements.
    /// </summary>
    public class ResizeHandleElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// Render the resize handles as plain handles.
        /// </summary>
        [JsonPropertyName("plain")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? Plain { get; set; }
    }
}
