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

    /// <summary>
    /// Contains options for the Cropper.js v2 <c>cropper-canvas</c> element.
    /// </summary>
    public class CanvasElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// Show the canvas background.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("background")]
        public bool? Background { get; set; }

        /// <summary>
        /// Disable canvas interactions.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("disabled")]
        public bool? Disabled { get; set; }

        /// <summary>
        /// Set the canvas scale step.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("scaleStep")]
        public decimal? ScaleStep { get; set; }
    }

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

    /// <summary>
    /// Contains options for a Cropper.js v2 <c>cropper-handle</c> element.
    /// </summary>
    public class HandleElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// Set the Cropper.js action performed by the handle.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("action")]
        public CropperAction? Action { get; set; }

        /// <summary>
        /// Render the handle as a plain handle.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("plain")]
        public bool? Plain { get; set; }
    }

    /// <summary>
    /// Contains options for the Cropper.js v2 <c>cropper-selection</c> element.
    /// </summary>
    public class SelectionElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// The x-axis coordinate of the selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("x")]
        public decimal? X { get; set; }

        /// <summary>
        /// The y-axis coordinate of the selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("y")]
        public decimal? Y { get; set; }

        /// <summary>
        /// The selection width.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("width")]
        public decimal? Width { get; set; }

        /// <summary>
        /// The selection height.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("height")]
        public decimal? Height { get; set; }

        /// <summary>
        /// The selection aspect ratio.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("aspectRatio")]
        public decimal? AspectRatio { get; set; }

        /// <summary>
        /// Set the CSS border-radius of the selection (for example <c>"50%"</c> or <c>"16px"</c>).
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("borderRadius")]
        public string? BorderRadius { get; set; }

        /// <summary>
        /// The initial selection aspect ratio.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("initialAspectRatio")]
        public decimal? InitialAspectRatio { get; set; }

        /// <summary>
        /// The initial selection coverage.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("initialCoverage")]
        public decimal? InitialCoverage { get; set; }

        /// <summary>
        /// Enable dynamic selection updates.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("dynamic")]
        public bool? Dynamic { get; set; }

        /// <summary>
        /// Link the selection transforms with the image element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("linked")]
        public bool? Linked { get; set; }

        /// <summary>
        /// Set the maximum CSS inset constraint for the selection inside its container.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("maxInset")]
        public string? MaxInset { get; set; }

        /// <summary>
        /// Set the minimum CSS inset constraint for the selection inside its container.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("minInset")]
        public string? MinInset { get; set; }

        /// <summary>
        /// Enable selection movement.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("movable")]
        public bool? Movable { get; set; }

        /// <summary>
        /// Enable selection resizing.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("resizable")]
        public bool? Resizable { get; set; }

        /// <summary>
        /// Resize the selection symmetrically around its center.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("resizeAroundCenter")]
        public bool? ResizeAroundCenter { get; set; }

        /// <summary>
        /// Enable zooming from the selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("zoomable")]
        public bool? Zoomable { get; set; }

        /// <summary>
        /// Zoom the selection symmetrically around its center instead of the pointer location.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("zoomAroundCenter")]
        public bool? ZoomAroundCenter { get; set; }

        /// <summary>
        /// Enable multiple selections.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("multiple")]
        public bool? Multiple { get; set; }

        /// <summary>
        /// Enable keyboard interactions for the selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("keyboard")]
        public bool? Keyboard { get; set; }

        /// <summary>
        /// Show the selection outline.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("outlined")]
        public bool? Outlined { get; set; }

        /// <summary>
        /// Mark the selection element as active.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("active")]
        public bool? Active { get; set; }

        /// <summary>
        /// Enable precise selection changes.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("precise")]
        public bool? Precise { get; set; }
    }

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

    /// <summary>
    /// Contains options for the Cropper.js v2 resize handle elements.
    /// </summary>
    public class ResizeHandleElementOptions : CropperElementOptionsBase
    {
    }

    /// <summary>
    /// Contains options for the Cropper.js v2 <c>cropper-viewer</c> element.
    /// </summary>
    public class ViewerElementOptions : CropperElementOptionsBase
    {
        /// <summary>
        /// Set how the viewer element automatically resizes to match the selection aspect ratio.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("resize")]
        public CropperViewerResize? Resize { get; set; }
    }
}
