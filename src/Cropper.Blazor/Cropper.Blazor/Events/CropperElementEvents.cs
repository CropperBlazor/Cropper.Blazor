using System.Text.Json.Serialization;

namespace Cropper.Blazor.Events
{
    /// <summary>
    /// Provides event detail metadata for standalone <c>&lt;cropper-canvas&gt;</c> pointer and wheel actions
    /// (<c>actionstart</c>, <c>actionmove</c>, <c>action</c>, and <c>actionend</c>).
    /// </summary>
    public class CropperCanvasActionEvent
    {
        /// <summary>
        /// Gets or sets the Cropper.js action name (for example <c>"move"</c>, <c>"select"</c>, or <c>"scale"</c>).
        /// </summary>
        [JsonPropertyName("action")]
        public string? Action { get; set; }

        /// <summary>
        /// Gets or sets the relative scale delta for zoom/scale actions.
        /// </summary>
        [JsonPropertyName("scale")]
        public decimal? Scale { get; set; }

        /// <summary>
        /// Gets or sets the rotation angle delta for rotate actions.
        /// </summary>
        [JsonPropertyName("rotate")]
        public decimal? Rotate { get; set; }

        /// <summary>
        /// Gets or sets the starting x-coordinate of the pointer interaction.
        /// </summary>
        [JsonPropertyName("startX")]
        public decimal? StartX { get; set; }

        /// <summary>
        /// Gets or sets the starting y-coordinate of the pointer interaction.
        /// </summary>
        [JsonPropertyName("startY")]
        public decimal? StartY { get; set; }

        /// <summary>
        /// Gets or sets the ending x-coordinate of the pointer interaction.
        /// </summary>
        [JsonPropertyName("endX")]
        public decimal? EndX { get; set; }

        /// <summary>
        /// Gets or sets the ending y-coordinate of the pointer interaction.
        /// </summary>
        [JsonPropertyName("endY")]
        public decimal? EndY { get; set; }

        /// <summary>
        /// Gets or sets the horizontal center coordinate of the pointer interaction.
        /// </summary>
        [JsonPropertyName("centerX")]
        public decimal? CenterX { get; set; }

        /// <summary>
        /// Gets or sets the vertical center coordinate of the pointer interaction.
        /// </summary>
        [JsonPropertyName("centerY")]
        public decimal? CenterY { get; set; }

        /// <summary>
        /// Gets or sets the sanitized originating DOM event, if any.
        /// </summary>
        [JsonPropertyName("originalEvent")]
        public OriginalEvent? OriginalEvent { get; set; }
    }

    /// <summary>
    /// Provides event detail metadata for standalone <c>&lt;cropper-image&gt;</c> <c>transform</c> events.
    /// </summary>
    public class CropperImageTransformEvent
    {
        /// <summary>
        /// Gets or sets the new 2D affine transformation matrix (<c>[a, b, c, d, e, f]</c>).
        /// </summary>
        [JsonPropertyName("matrix")]
        public double[]? Matrix { get; set; }

        /// <summary>
        /// Gets or sets the previous 2D affine transformation matrix (<c>[a, b, c, d, e, f]</c>).
        /// </summary>
        [JsonPropertyName("oldMatrix")]
        public double[]? OldMatrix { get; set; }
    }

    /// <summary>
    /// Provides event detail metadata for standalone <c>&lt;cropper-selection&gt;</c> <c>change</c> events.
    /// </summary>
    public class CropperSelectionChangeEvent
    {
        /// <summary>
        /// Gets or sets the x-axis coordinate of the selection.
        /// </summary>
        [JsonPropertyName("x")]
        public decimal? X { get; set; }

        /// <summary>
        /// Gets or sets the y-axis coordinate of the selection.
        /// </summary>
        [JsonPropertyName("y")]
        public decimal? Y { get; set; }

        /// <summary>
        /// Gets or sets the width of the selection.
        /// </summary>
        [JsonPropertyName("width")]
        public decimal? Width { get; set; }

        /// <summary>
        /// Gets or sets the height of the selection.
        /// </summary>
        [JsonPropertyName("height")]
        public decimal? Height { get; set; }
    }
}

