using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json.Serialization;
using Cropper.Blazor.Constants;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains cropper options.
    /// </summary>
    public partial class Options
    {
        /// <summary>
        /// Implementation of the constructor.
        /// </summary>
        public Options()
        {
            // Define the dragging mode of the cropper
            DragMode = Models.DragMode.Crop;

            HandlePlain = true;
            MoveHandleAction = CropperAction.Move;

            // Define the initial aspect ratio of the crop box
            InitialAspectRatio = null;

            // Define the aspect ratio of the crop box
            AspectRatio = null;

            // An object with the previous cropping result data
            SetDataOptions = null;

            // A selector for adding extra containers to preview
            Preview = null;

            // Show the black modal
            Modal = true;

            // Show the dashed lines for guiding
            Guides = true;

            // Show the center indicator for guiding
            Center = true;

            // Show the white modal to highlight the crop box
            Highlight = true;

            // Show the grid background
            Background = true;

            // Enable to crop the image automatically when initialize
            AutoCrop = true;

            // Define the percentage of automatic cropping area when initializes
            AutoCropArea = CropperInteropDefaults.DefaultAutoCropArea;

            // Enable to move the image
            Movable = true;

            // Enable to rotate the image
            Rotatable = true;

            // Enable to scale the image
            Scalable = true;

            // Enable to zoom the selection (crop box). Image zooming is controlled by Scalable.
            Zoomable = false;

            // Enable to zoom the image by dragging touch
            ZoomOnTouch = true;

            // Enable to zoom the image by wheeling mouse
            ZoomOnWheel = true;

            // Define zoom ratio when zoom the image by wheeling mouse
            WheelZoomRatio = CropperInteropDefaults.DefaultWheelZoomRatio;

            // Enable to move the crop box
            CropBoxMovable = true;

            // Enable to resize the crop box
            CropBoxResizable = true;

            // Size limitation
            MinCanvasWidth = CropperInteropDefaults.DefaultMinDimension;
            MinCanvasHeight = CropperInteropDefaults.DefaultMinDimension;
            MinCropBoxWidth = CropperInteropDefaults.DefaultMinDimension;
            MinCropBoxHeight = CropperInteropDefaults.DefaultMinDimension;
        }

        private object? PreviewValue = null;

        /// <summary>
        /// Define the fixed aspect ratio of the crop box.
        /// </summary>
        /// <remarks>
        /// By default, the crop box has a free ratio.
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("aspectRatio")]
        public decimal? AspectRatio { get; set; }

        /// <summary>
        /// Add extra elements (containers) for preview.
        /// An element or an array of elements or a list <see cref="ElementReference"/> or a valid string selector for <seealso href="https://developer.mozilla.org/en-US/docs/Web/API/Document/querySelectorAll">Document.querySelectorAll</seealso>.
        /// </summary>
        /// <remarks>
        /// Default: null.
        /// <br/>
        /// Notes:
        /// <br/>
        /// The maximum width is the initial width of the preview container.
        /// <br/>
        /// The maximum height is the initial height of the preview container.
        /// <br/>
        /// If you set an aspectRatio option, be sure to set the same aspect ratio to the preview container.
        /// <br/>
        /// If the preview does not display correctly, set the overflow: hidden style to the preview container.
        /// </remarks>
        /// <exception cref="ArgumentException">Thrown when assigned an unsupported type, an empty or whitespace selector string, a default <see cref="ElementReference"/>, or an empty collection or collection containing a default <see cref="ElementReference"/>.</exception>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("preview")]
        public object? Preview
        {
            get => PreviewValue;
            set
            {
                if (value is ElementReference elementReference)
                {
                    if (elementReference.Equals(default(ElementReference)))
                    {
                        throw new ArgumentException(CropperErrorMessages.PreviewEmptyElementReference);
                    }

                    PreviewValue = value;
                }
                else if (value is string classValue)
                {
                    if (!string.IsNullOrWhiteSpace(classValue))
                    {
                        PreviewValue = value;
                    }
                    else
                    {
                        throw new ArgumentException(CropperErrorMessages.PreviewEmptyOrWhitespaceString);
                    }
                }
                else if (value is IEnumerable<ElementReference> listElementReferences)
                {
                    bool hasAny = false;

                    foreach (ElementReference item in listElementReferences)
                    {
                        if (item.Equals(default(ElementReference)))
                        {
                            throw new ArgumentException(CropperErrorMessages.PreviewCollectionContainsEmptyElementReference);
                        }

                        hasAny = true;
                    }

                    if (hasAny)
                    {
                        PreviewValue = value;
                    }
                    else
                    {
                        throw new ArgumentException(CropperErrorMessages.PreviewEmptyElementReferenceCollection);
                    }
                }
                else if (value is null)
                {
                    PreviewValue = value;
                }
                else
                {
                    throw new ArgumentException(
                        string.Format(CultureInfo.InvariantCulture, CropperErrorMessages.PreviewUnsupportedTypeFormat, value!.GetType()));
                }
            }
        }

        /// <summary>
        /// Enable to crop the image automatically when initialized.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("autoCrop")]
        public bool? AutoCrop { get; set; }

        /// <summary>
        /// It should be a number between 0 and 1. Define the automatic cropping area size (percentage).
        /// </summary>
        /// <remarks>
        /// Default: 0.5 (50% of the image)
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("autoCropArea")]
        public decimal? AutoCropArea { get; set; }

        /// <summary>
        /// Show the grid background of the container.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("background")]
        public bool? Background { get; set; }

        /// <summary>
        /// Show the center indicator above the crop box.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("center")]
        public bool? Center { get; set; }

        /// <summary>
        /// Enable to move the crop box by dragging.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("cropBoxMovable")]
        public bool? CropBoxMovable { get; set; }

        /// <summary>
        /// Enable to resize the crop box by dragging.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("cropBoxResizable")]
        public bool? CropBoxResizable { get; set; }

        /// <summary>
        /// Disable the Cropper.js v2 canvas element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("disabled")]
        public bool? Disabled { get; set; }

        /// <summary>
        /// Change the cropped area position and size with new data (based on the original image).
        /// </summary>
        /// <remarks>
        /// Default: null
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("data")]
        public SetDataOptions? SetDataOptions { get; set; } = null;

        /// <summary>
        /// Define the dragging mode of the cropper.
        /// </summary>
        /// <remarks>
        /// Default: 'crop'
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("dragMode")]
        [EnumDataType(typeof(DragMode))]
        public DragMode? DragMode { get; set; }

        /// <summary>
        /// Show the dashed lines above the crop box.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("guides")]
        public bool? Guides { get; set; }

        /// <summary>
        /// Show the white modal above the crop box (highlight the crop box).
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("highlight")]
        public bool? Highlight { get; set; }

        /// <summary>
        /// Define the initial aspect ratio of the crop box. By default, it is the same as the aspect ratio of the canvas (image wrapper).
        /// </summary>
        /// <remarks>
        ///  <para>
        ///   Only applies when <see cref="AspectRatio"/> is <see langword="null"/>.
        ///  </para>
        ///  <para>
        ///   Default: <see langword="null"/>
        ///  </para>
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("initialAspectRatio")]
        public decimal? InitialAspectRatio { get; set; }

        /// <summary>
        /// The minimum height of the canvas (image wrapper).
        /// </summary>
        /// <remarks>
        /// Default: 0
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("minCanvasHeight")]
        public decimal? MinCanvasHeight { get; set; }

        /// <summary>
        /// The minimum width of the canvas (image wrapper).
        /// </summary>
        /// <remarks>
        /// Default: 0
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("minCanvasWidth")]
        public decimal? MinCanvasWidth { get; set; }

        /// <summary>
        /// The minimum height of the crop box.
        /// <br/>
        /// This size is relative to the page, not the image.
        /// </summary>
        /// <remarks>
        /// Default: 0
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("minCropBoxHeight")]
        public decimal? MinCropBoxHeight { get; set; }

        /// <summary>
        /// The minimum width of the crop box.
        /// <br/>
        /// This size is relative to the page, not the image.
        /// </summary>
        /// <remarks>
        /// Default: 0
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("minCropBoxWidth")]
        public decimal? MinCropBoxWidth { get; set; }

        /// <summary>
        /// Show the black modal above the image and under the crop box.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("modal")]
        public bool? Modal { get; set; }

        /// <summary>
        /// Enable to move the image.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("movable")]
        public bool? Movable { get; set; }

        /// <summary>
        /// Automatically rescale and recenter the image and selections when the cropper canvas container resizes.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("responsive")]
        public bool? Responsive { get; set; }

        /// <summary>
        /// Enable to rotate the image.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("rotatable")]
        public bool? Rotatable { get; set; }

        /// <summary>
        /// Enable to scale the image.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("scalable")]
        public bool? Scalable { get; set; }

        /// <summary>
        /// Enable to skew the Cropper.js v2 image element.
        /// </summary>
        /// <remarks>
        /// Default: true (via Cropper.js v2 default template).
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("skewable")]
        public bool? Skewable { get; set; }

        /// <summary>
        /// Enable keyboard interaction for the Cropper.js v2 selection element.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("keyboard")]
        public bool? Keyboard { get; set; }

        /// <summary>
        /// Show the Cropper.js v2 selection outline.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("outlined")]
        public bool? Outlined { get; set; }

        /// <summary>
        /// Define zoom ratio when zooming the image by mouse wheeling.
        /// </summary>
        /// <remarks>
        /// Default: 0.1
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("wheelZoomRatio")]
        public decimal? WheelZoomRatio { get; set; }

        /// <summary>
        /// Enable to zoom the image by dragging touch.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("zoomOnTouch")]
        public bool? ZoomOnTouch { get; set; }

        /// <summary>
        /// Enable to zoom the image by mouse wheeling.
        /// </summary>
        /// <remarks>
        /// Default: true
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("zoomOnWheel")]
        public bool? ZoomOnWheel { get; set; }

        /// <summary>
        /// Enable to zoom the selection (crop box). Image zooming is controlled by <see cref="Scalable"/>.
        /// </summary>
        /// <remarks>
        /// Default: false
        /// </remarks>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        [JsonPropertyName("zoomable")]
        public bool? Zoomable { get; set; }

        /// <summary>
        /// Set a custom HTML template string for the Cropper.js v2 instance.
        /// When specified, this template is used instead of the auto-generated Cropper.js v2 element template.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonPropertyName("template")]
        public string? Template { get; set; }

        /// <summary>
        /// A Correlation ID is a unique identifier that is added to the very first interaction (incoming request)
        /// to identify the context and is passed to all components that are involved in the transaction flow
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
        [JsonPropertyName("correlationId")]
        public string? CorrelationId { get; set; } = CropperInteropDefaults.DefaultCorrelationId;

        [JsonIgnore]
        internal CropperActiveEvents? ActiveEvents { get; set; }

        internal Options Clone()
        {
            Options clone = (Options)MemberwiseClone();

            if (SelectionsOptions is not null)
            {
                clone.SelectionsOptions = new List<SelectionElementOptions>(SelectionsOptions);
            }

            return clone;
        }
    }
}
