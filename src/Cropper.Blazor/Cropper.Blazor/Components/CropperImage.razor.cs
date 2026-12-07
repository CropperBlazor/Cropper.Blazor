using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Standalone Blazor wrapper for the Cropper.js v2 <c>&lt;cropper-image&gt;</c> custom element.
    /// </summary>
    public partial class CropperImage : CropperElementBase
    {
        /// <summary>
        /// Set the image source URL.
        /// </summary>
        [Parameter]
        public string? Src { get; set; }

        /// <summary>
        /// Set the image alternative text.
        /// </summary>
        [Parameter]
        public string? Alt { get; set; }

        /// <summary>
        /// Set the CORS setting for the image element (for example <c>"anonymous"</c> or <c>"use-credentials"</c>).
        /// </summary>
        [Parameter]
        public string? CrossOrigin { get; set; }

        /// <summary>
        /// Set the decoding hint for the image element (for example <c>"sync"</c>, <c>"async"</c>, or <c>"auto"</c>).
        /// </summary>
        [Parameter]
        public string? Decoding { get; set; }

        /// <summary>
        /// Set the element timing identifier for performance monitoring.
        /// </summary>
        [Parameter]
        public string? ElementTiming { get; set; }

        /// <summary>
        /// Set the fetch priority hint for the image element (for example <c>"high"</c>, <c>"low"</c>, or <c>"auto"</c>).
        /// </summary>
        [Parameter]
        public string? FetchPriority { get; set; }

        /// <summary>
        /// Set the loading mode for the image element (for example <c>"eager"</c> or <c>"lazy"</c>).
        /// </summary>
        [Parameter]
        public string? Loading { get; set; }

        /// <summary>
        /// Set the referrer policy for fetching the image element.
        /// </summary>
        [Parameter]
        public string? ReferrerPolicy { get; set; }

        /// <summary>
        /// Set the responsive image source sizes (<c>sizes</c>) for the image element.
        /// </summary>
        [Parameter]
        public string? Sizes { get; set; }

        /// <summary>
        /// Set the responsive image candidate URLs (<c>srcset</c>) for the image element.
        /// </summary>
        [Parameter]
        public string? SrcSet { get; set; }

        /// <summary>
        /// Set the legacy initial center sizing mode (<c>initial-center-size</c>). Prefer <see cref="InitialFit"/>.
        /// </summary>
        [Parameter]
        public string? InitialCenterSize { get; set; }

        /// <summary>
        /// Set how the image is initially fitted inside the canvas.
        /// </summary>
        [Parameter]
        public CropperImageFit? InitialFit { get; set; }

        /// <summary>
        /// Set the maximum fit constraint for the image inside the canvas.
        /// </summary>
        [Parameter]
        public CropperImageFit? MaxFit { get; set; }

        /// <summary>
        /// Set the maximum CSS inset constraint for the image inside the canvas.
        /// </summary>
        [Parameter]
        public string? MaxInset { get; set; }

        /// <summary>
        /// Set the minimum fit constraint for the image inside the canvas.
        /// </summary>
        [Parameter]
        public CropperImageFit? MinFit { get; set; }

        /// <summary>
        /// Set the minimum CSS inset constraint for the image inside the canvas.
        /// </summary>
        [Parameter]
        public string? MinInset { get; set; }

        /// <summary>
        /// Enable image rotation.
        /// </summary>
        [Parameter]
        public bool? Rotatable { get; set; }

        /// <summary>
        /// Enable image scaling.
        /// </summary>
        [Parameter]
        public bool? Scalable { get; set; }

        /// <summary>
        /// Enable image skewing.
        /// </summary>
        [Parameter]
        public bool? Skewable { get; set; }

        /// <summary>
        /// Enable image translation.
        /// </summary>
        [Parameter]
        public bool? Translatable { get; set; }

        /// <summary>
        /// Zoom the image around its center instead of the pointer location.
        /// </summary>
        [Parameter]
        public bool? ZoomAroundCenter { get; set; }
    }
}

