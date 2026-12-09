using System.Runtime.Serialization;
using System.Text.Json.Serialization;
using Cropper.Blazor.Converters;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Defines how the Cropper.js v2 <c>&lt;cropper-viewer&gt;</c> element automatically resizes to match the selection aspect ratio.
    /// </summary>
    [JsonConverter(typeof(EnumMemberJsonConverter<CropperViewerResize>))]
    public enum CropperViewerResize
    {
        /// <summary>
        /// Resize both width and height of the viewer.
        /// </summary>
        [EnumMember(Value = "both")]
        Both,

        /// <summary>
        /// Resize only the width of the viewer.
        /// </summary>
        [EnumMember(Value = "horizontal")]
        Horizontal,

        /// <summary>
        /// Resize only the height of the viewer.
        /// </summary>
        [EnumMember(Value = "vertical")]
        Vertical,

        /// <summary>
        /// Disable automatic viewer resizing.
        /// </summary>
        [EnumMember(Value = "none")]
        None
    }
}

