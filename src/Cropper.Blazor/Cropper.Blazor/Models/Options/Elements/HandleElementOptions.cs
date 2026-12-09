using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains options for a Cropper.js v2 <c>cropper-handle</c> element.
    /// </summary>
    public class HandleElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// Set the Cropper.js action performed by the handle.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("action")]
        public CropperAction? Action { get; set; }

        /// <summary>
        /// Render the handle as a plain handle.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("plain")]
        public bool? Plain { get; set; }
    }
}
