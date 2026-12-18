using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains options for setting canvas data options.
    /// </summary>
    public class SetCanvasDataOptions
    {
        /// <summary>
        /// The new offset left of the canvas.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("left")]
        public decimal? Left { get; set; }

        /// <summary>
        /// The new offset top of the canvas.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("top")]
        public decimal? Top { get; set; }

        /// <summary>
        /// The new width of the canvas.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("width")]
        public decimal? Width { get; set; }

        /// <summary>
        /// The new height of the canvas.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("height")]
        public decimal? Height { get; set; }
    }
}
