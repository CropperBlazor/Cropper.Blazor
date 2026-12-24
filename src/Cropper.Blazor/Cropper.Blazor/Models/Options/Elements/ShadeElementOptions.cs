using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains options for the Cropper.js v2 <c>cropper-shade</c> element.
    /// </summary>
    public class ShadeElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// The x-axis coordinate of the shade.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("x")]
        public decimal? X { get; set; }

        /// <summary>
        /// The y-axis coordinate of the shade.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("y")]
        public decimal? Y { get; set; }

        /// <summary>
        /// The shade width.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("width")]
        public decimal? Width { get; set; }

        /// <summary>
        /// The shade height.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("height")]
        public decimal? Height { get; set; }

        /// <summary>
        /// Set the CSS border-radius of the shade cutout (for example <c>"50%"</c> or <c>"16px"</c>).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("borderRadius")]
        public string? BorderRadius { get; set; }
    }
}
