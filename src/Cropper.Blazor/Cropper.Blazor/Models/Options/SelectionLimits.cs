using System.Text.Json.Serialization;
using Cropper.Blazor.Components;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Defines synchronous client-side dimension and aspect ratio bounds enforced on
    /// <c>&lt;cropper-selection&gt;</c> <c>change</c> events (resize, selection zoom, canvas drag-select, and programmatic updates).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Any property left <see langword="null"/> or set to a non-positive value disables that specific bound.
    /// </para>
    /// <para>
    /// When applied per selection via <see cref="CropperComponent.SetSelectionLimitsByIndexAsync"/>, each positive property overrides the corresponding
    /// global limit configured via <see cref="CropperComponent.SetSelectionLimitsAsync"/>, while omitted (<see langword="null"/>) properties inherit the global limit.
    /// </para>
    /// <para>
    /// If a selection has a positive fixed <c>AspectRatio</c>, that fixed aspect ratio takes precedence over
    /// <see cref="MinAspectRatio"/> and <see cref="MaxAspectRatio"/>.
    /// </para>
    /// </remarks>
    public sealed class SelectionLimits
    {
        /// <summary>
        /// The minimum selection width in pixels.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("minWidth")]
        public decimal? MinWidth { get; set; }

        /// <summary>
        /// The maximum selection width in pixels.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("maxWidth")]
        public decimal? MaxWidth { get; set; }

        /// <summary>
        /// The minimum selection height in pixels.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("minHeight")]
        public decimal? MinHeight { get; set; }

        /// <summary>
        /// The maximum selection height in pixels.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("maxHeight")]
        public decimal? MaxHeight { get; set; }

        /// <summary>
        /// The minimum selection aspect ratio (<c>width / height</c>) when the selection uses free aspect ratio.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("minAspectRatio")]
        public decimal? MinAspectRatio { get; set; }

        /// <summary>
        /// The maximum selection aspect ratio (<c>width / height</c>) when the selection uses free aspect ratio.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("maxAspectRatio")]
        public decimal? MaxAspectRatio { get; set; }
    }
}

