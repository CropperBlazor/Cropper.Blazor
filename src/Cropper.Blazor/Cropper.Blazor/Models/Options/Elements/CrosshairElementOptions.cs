using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains options for the Cropper.js v2 <c>cropper-crosshair</c> element.
    /// </summary>
    public class CrosshairElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// Center the crosshair element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("centered")]
        public bool? Centered { get; set; }
    }
}
