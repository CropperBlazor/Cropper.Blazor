using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains options for the Cropper.js v2 <c>cropper-image</c> element.
    /// </summary>
    public class ImageElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// Enable image rotation.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("rotatable")]
        public bool? Rotatable { get; set; }

        /// <summary>
        /// Enable image scaling.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("scalable")]
        public bool? Scalable { get; set; }

        /// <summary>
        /// Enable image skewing.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("skewable")]
        public bool? Skewable { get; set; }

        /// <summary>
        /// Enable image translation.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("translatable")]
        public bool? Translatable { get; set; }

        /// <summary>
        /// Set the legacy initial center sizing mode (<c>initial-center-size</c>). Prefer <see cref="InitialFit"/>.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("initialCenterSize")]
        public string? InitialCenterSize { get; set; }

        /// <summary>
        /// Set how the image is initially fitted inside the canvas.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("initialFit")]
        public CropperImageFit? InitialFit { get; set; }

        /// <summary>
        /// Set the maximum fit constraint for the image inside the canvas.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("maxFit")]
        public CropperImageFit? MaxFit { get; set; }

        /// <summary>
        /// Set the minimum fit constraint for the image inside the canvas.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("minFit")]
        public CropperImageFit? MinFit { get; set; }

        /// <summary>
        /// Set the maximum CSS inset constraint for the image inside the canvas (for example <c>"auto"</c>, <c>"10%"</c>, or <c>"20px"</c>).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("maxInset")]
        public string? MaxInset { get; set; }

        /// <summary>
        /// Set the minimum CSS inset constraint for the image inside the canvas (for example <c>"auto"</c>, <c>"0"</c>, or <c>"10px"</c>).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("minInset")]
        public string? MinInset { get; set; }

        /// <summary>
        /// Zoom the image around its center instead of the pointer location.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("zoomAroundCenter")]
        public bool? ZoomAroundCenter { get; set; }

        /// <summary>
        /// Set the image alternative text.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("alt")]
        public string? Alt { get; set; }

        /// <summary>
        /// Set the CORS setting for the image element (for example <c>"anonymous"</c> or <c>"use-credentials"</c>).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("crossOrigin")]
        public string? CrossOrigin { get; set; }

        /// <summary>
        /// Set the loading mode for the image element (for example <c>"eager"</c> or <c>"lazy"</c>).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("loading")]
        public string? Loading { get; set; }

        /// <summary>
        /// Set the decoding hint for the image element (for example <c>"sync"</c>, <c>"async"</c>, or <c>"auto"</c>).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("decoding")]
        public string? Decoding { get; set; }

        /// <summary>
        /// Set the element timing identifier for performance monitoring.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("elementtiming")]
        public string? ElementTiming { get; set; }

        /// <summary>
        /// Set the fetch priority hint for the image element (for example <c>"high"</c>, <c>"low"</c>, or <c>"auto"</c>).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("fetchPriority")]
        public string? FetchPriority { get; set; }

        /// <summary>
        /// Set the referrer policy for fetching the image element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("referrerPolicy")]
        public string? ReferrerPolicy { get; set; }

        /// <summary>
        /// Set the responsive image candidate URLs (<c>srcset</c>) for the image element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("srcSet")]
        public string? SrcSet { get; set; }

        /// <summary>
        /// Set the responsive image source sizes (<c>sizes</c>) for the image element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("sizes")]
        public string? Sizes { get; set; }
    }
}
