using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains options for the Cropper.js v2 <c>cropper-grid</c> element.
    /// </summary>
    public class GridElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// Set the grid row count.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("rows")]
        public decimal? Rows { get; set; }

        /// <summary>
        /// Set the grid column count.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("columns")]
        public decimal? Columns { get; set; }

        /// <summary>
        /// Show grid borders.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("bordered")]
        public bool? Bordered { get; set; }

        /// <summary>
        /// Cover the grid element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("covered")]
        public bool? Covered { get; set; }
    }
}
