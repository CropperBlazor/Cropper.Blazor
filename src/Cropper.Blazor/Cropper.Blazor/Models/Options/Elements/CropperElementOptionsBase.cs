using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Provides shared options common to Cropper.js v2 custom elements.
    /// </summary>
    public abstract class CropperElementOptionsBase
    {
        /// <summary>
        /// Hide the element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("hidden")]
        public bool? Hidden { get; set; }

        /// <summary>
        /// Set the element theme color.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("themeColor")]
        public string? ThemeColor { get; set; }

        /// <summary>
        /// Set the shadow root mode for the element (for example <c>"open"</c> or <c>"closed"</c>).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("shadowRootMode")]
        public string? ShadowRootMode { get; set; }

        /// <summary>
        /// Enable the default slot for the element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("slottable")]
        public bool? Slottable { get; set; }
    }
}
