using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Provides the metadata of a Get Cropped Canvas Options.
    /// </summary>
    public class GetCroppedCanvasOptions
    {
        /// <summary>
        /// The destination width of the output canvas.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("width")]
        public decimal? Width { get; set; }

        /// <summary>
        /// The destination height of the output canvas.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("height")]
        public decimal? Height { get; set; }

        /// <summary>
        /// The minimum destination width of the output canvas, the default value is 0.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("minWidth")]
        public decimal? MinWidth { get; set; } = CropperInteropDefaults.DefaultMinDimension;

        /// <summary>
        /// The minimum destination height of the output canvas, the default value is 0.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("minHeight")]
        public decimal? MinHeight { get; set; } = CropperInteropDefaults.DefaultMinDimension;

        /// <summary>
        /// The maximum destination width of the output canvas, the default value is null (Infinity).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("maxWidth")]
        public decimal? MaxWidth { get; set; }

        /// <summary>
        /// The maximum destination height of the output canvas, the default value is null (Infinity).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("maxHeight")]
        public decimal? MaxHeight { get; set; }

        /// <summary>
        /// A color to fill any alpha values in the output canvas, the default value is the transparent.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("fillColor")]
        public string? FillColor { get; set; } = CropperInteropDefaults.DefaultFillColor;

        /// <summary>
        /// Set to change if images are smoothed (true, default) or not (false).
        /// For more information see official <seealso href="https://developer.mozilla.org/en-US/docs/Web/API/CanvasRenderingContext2D/imageSmoothingEnabled">imageSmoothingEnabled</seealso> documentation.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("imageSmoothingEnabled")]
        public bool? ImageSmoothingEnabled { get; set; } = true;

        /// <summary>
        /// Set the quality of image smoothing, one of "low" (default), "medium", or "high".
        /// For more information see official <seealso href="https://developer.mozilla.org/en-US/docs/Web/API/CanvasRenderingContext2D/imageSmoothingQuality">imageSmoothingQuality</seealso> documentation.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("imageSmoothingQuality")]
        [EnumDataType(typeof(ImageSmoothingQuality))]
        public string? ImageSmoothingQuality { get; set; } = Models.ImageSmoothingQuality.Low.ToEnumString();

        /// <summary>
        /// Set true to clip the output canvas to an inscribed ellipse/circle, the default value is false.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("rounded")]
        public bool? Rounded { get; set; } = false;

        /// <summary>
        /// Optional normalized polygon vertex coordinates (<c>[x0, y0, x1, y1, ...]</c> in percentages from <c>0</c> to <c>100</c>,
        /// matching CSS <c>clip-path: polygon(...)</c>) used to clip the exported canvas natively without custom JavaScript.
        /// Must contain at least 3 vertices (6 values). See <see cref="CropperShapePresets"/> for built-in polygon presets.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("polygon")]
        public IReadOnlyList<decimal>? Polygon { get; set; }
    }
}
