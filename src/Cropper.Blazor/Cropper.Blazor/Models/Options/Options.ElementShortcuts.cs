using System.Text.Json.Serialization;

namespace Cropper.Blazor.Models
{
    public partial class Options
    {
        /// <summary>
        /// Hide the Cropper.js v2 canvas element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("canvasHidden")]
        public bool? CanvasHidden { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 canvas theme color.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("canvasThemeColor")]
        public string? CanvasThemeColor { get; set; }

        /// <summary>
        /// Hide the Cropper.js v2 image element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("imageHidden")]
        public bool? ImageHidden { get; set; }

        /// <summary>
        /// Set how the Cropper.js v2 image element is initially fitted inside the canvas.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("imageInitialFit")]
        public CropperImageFit? ImageInitialFit { get; set; }

        /// <summary>
        /// Set the maximum fit constraint for the Cropper.js v2 image element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("imageMaxFit")]
        public CropperImageFit? ImageMaxFit { get; set; }

        /// <summary>
        /// Set the minimum fit constraint for the Cropper.js v2 image element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("imageMinFit")]
        public CropperImageFit? ImageMinFit { get; set; }

        /// <summary>
        /// Set the maximum CSS inset constraint for the Cropper.js v2 image element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("imageMaxInset")]
        public string? ImageMaxInset { get; set; }

        /// <summary>
        /// Set the minimum CSS inset constraint for the Cropper.js v2 image element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("imageMinInset")]
        public string? ImageMinInset { get; set; }

        /// <summary>
        /// When <see langword="true"/>, synchronously constrains every selection to the rendered
        /// <c>&lt;cropper-image&gt;</c> bounds (intersected with <c>&lt;cropper-canvas&gt;</c>) and prevents
        /// moving or zooming the image away from any visible selection.
        /// </summary>
        /// <remarks>
        /// Combine with native Cropper.js v2 fit/inset options (<see cref="ImageInitialFit"/>, <see cref="ImageMinFit"/>,
        /// <see cref="ImageMaxInset"/>, <see cref="SelectionMinInset"/>) to achieve exact v1 VM1, VM2, or VM3 behavior
        /// with zero custom JavaScript.
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("restrictSelectionToImage")]
        public bool? RestrictSelectionToImage { get; set; }

        /// <summary>
        /// Zoom the Cropper.js v2 image element around its center instead of the pointer location.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("imageZoomAroundCenter")]
        public bool? ImageZoomAroundCenter { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 image alternative text.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("imageAlt")]
        public string? ImageAlt { get; set; }

        /// <summary>
        /// Hide the Cropper.js v2 shade element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("shadeHidden")]
        public bool? ShadeHidden { get; set; }

        /// <summary>
        /// Set the CSS border-radius of the Cropper.js v2 shade cutout.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("shadeBorderRadius")]
        public string? ShadeBorderRadius { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 shade theme color.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("shadeThemeColor")]
        public string? ShadeThemeColor { get; set; }

        /// <summary>
        /// Hide the Cropper.js v2 plain handle element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("handleHidden")]
        public bool? HandleHidden { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 action performed by the plain handle.
        /// </summary>
        /// <remarks>
        /// Defaults to <see langword="null"/> so <see cref="DragMode"/> determines the canvas drag action unless explicitly overridden.
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("handleAction")]
        public CropperAction? HandleAction { get; set; }

        /// <summary>
        /// Render the Cropper.js v2 plain handle as a plain handle.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("handlePlain")]
        public bool? HandlePlain { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 plain handle theme color.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("handleThemeColor")]
        public string? HandleThemeColor { get; set; }

        /// <summary>
        /// Hide the Cropper.js v2 selection element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("selectionHidden")]
        public bool? SelectionHidden { get; set; }

        /// <summary>
        /// Set the CSS border-radius of the Cropper.js v2 selection element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("selectionBorderRadius")]
        public string? SelectionBorderRadius { get; set; }

        /// <summary>
        /// Enable Cropper.js v2 dynamic selection updates.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("selectionDynamic")]
        public bool? SelectionDynamic { get; set; }

        /// <summary>
        /// Link the Cropper.js v2 selection transforms with the image element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("selectionLinked")]
        public bool? SelectionLinked { get; set; }

        /// <summary>
        /// Set the maximum CSS inset constraint for the Cropper.js v2 selection element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("selectionMaxInset")]
        public string? SelectionMaxInset { get; set; }

        /// <summary>
        /// Set the minimum CSS inset constraint for the Cropper.js v2 selection element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("selectionMinInset")]
        public string? SelectionMinInset { get; set; }

        /// <summary>
        /// Resize the Cropper.js v2 selection symmetrically around its center.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("selectionResizeAroundCenter")]
        public bool? SelectionResizeAroundCenter { get; set; }

        /// <summary>
        /// Zoom the Cropper.js v2 selection symmetrically around its center instead of the pointer location.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("selectionZoomAroundCenter")]
        public bool? SelectionZoomAroundCenter { get; set; }

        /// <summary>
        /// Enable Cropper.js v2 multiple selections.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("selectionMultiple")]
        public bool? SelectionMultiple { get; set; }

        /// <summary>
        /// The maximum number of Cropper.js v2 selections that can be created by canvas selection.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("selectionMaximumCount")]
        public int? SelectionMaximumCount { get; set; }

        /// <summary>
        /// Enable Cropper.js v2 precise selection changes.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("selectionPrecise")]
        public bool? SelectionPrecise { get; set; }

        /// <summary>
        /// Hide the Cropper.js v2 grid element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("gridHidden")]
        public bool? GridHidden { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 grid row count.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("gridRows")]
        public decimal? GridRows { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 grid column count.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("gridColumns")]
        public decimal? GridColumns { get; set; }

        /// <summary>
        /// Show borders on the Cropper.js v2 grid element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("gridBordered")]
        public bool? GridBordered { get; set; }

        /// <summary>
        /// Cover the Cropper.js v2 grid element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("gridCovered")]
        public bool? GridCovered { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 grid theme color.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("gridThemeColor")]
        public string? GridThemeColor { get; set; }

        /// <summary>
        /// Hide the Cropper.js v2 crosshair element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("crosshairHidden")]
        public bool? CrosshairHidden { get; set; }

        /// <summary>
        /// Center the Cropper.js v2 crosshair element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("crosshairCentered")]
        public bool? CrosshairCentered { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 crosshair theme color.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("crosshairThemeColor")]
        public string? CrosshairThemeColor { get; set; }

        /// <summary>
        /// Hide the Cropper.js v2 move handle element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("moveHandleHidden")]
        public bool? MoveHandleHidden { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 action performed by the selection move handle.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("moveHandleAction")]
        public CropperAction? MoveHandleAction { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 move handle theme color.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("moveHandleThemeColor")]
        public string? MoveHandleThemeColor { get; set; }

        /// <summary>
        /// Hide the Cropper.js v2 resize handle elements.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("resizeHandleHidden")]
        public bool? ResizeHandleHidden { get; set; }

        /// <summary>
        /// Set the Cropper.js v2 resize handle theme color.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("resizeHandleThemeColor")]
        public string? ResizeHandleThemeColor { get; set; }
    }
}

