using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains options for setting crop box data options.
    /// </summary>
    public class SetCropBoxDataOptions
    {
        /// <summary>
        /// The new offset left of the crop box.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("left")]
        public decimal? Left { get; set; }

        /// <summary>
        /// The new offset top of the crop box.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("top")]
        public decimal? Top { get; set; }

        /// <summary>
        /// The new width of the crop box.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("width")]
        public decimal? Width { get; set; }

        /// <summary>
        /// The new height of the crop box.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("height")]
        public decimal? Height { get; set; }
    }
}
