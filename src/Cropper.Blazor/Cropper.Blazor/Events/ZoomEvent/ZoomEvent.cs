using System.Text.Json.Serialization;

namespace Cropper.Blazor.Events.ZoomEvent
{
    /// <summary>
    /// Provides the metadata of a Zoom Event.
    /// </summary>
    public class ZoomEvent
    {
        /// <summary>
        /// The previous (old) zoom ratio of the image.
        /// </summary>
        [JsonPropertyName("oldRatio")]
        public decimal OldRatio { get; set; }

        /// <summary>
        /// The next (new) zoom ratio of the image (rendered image width / natural image width).
        /// </summary>
        [JsonPropertyName("ratio")]
        public decimal Ratio { get; set; }

        /// <summary>
        /// Represents a sanitized wheel, pointermove, touchmove, or mousemove original event.
        /// </summary>
        [JsonPropertyName("originalEvent")]
        public OriginalEvent? OriginalEvent { get; set; }
    }
}
