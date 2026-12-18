using System.Runtime.Serialization;
using System.Text.Json.Serialization;
using Cropper.Blazor.Converters;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Defines how the Cropper.js v2 <c>cropper-image</c> element fits inside the canvas
    /// (<c>initial-fit</c>, <c>min-fit</c>, <c>max-fit</c>).
    /// </summary>
    [JsonConverter(typeof(EnumMemberJsonConverter<CropperImageFit>))]
    public enum CropperImageFit
    {
        /// <summary>
        /// Fit the whole image inside the canvas while preserving aspect ratio.
        /// </summary>
        [EnumMember(Value = "contain")]
        Contain,

        /// <summary>
        /// Cover the entire canvas with the image while preserving aspect ratio.
        /// </summary>
        [EnumMember(Value = "cover")]
        Cover,

        /// <summary>
        /// Fill the entire canvas with the image.
        /// </summary>
        [EnumMember(Value = "fill")]
        Fill,

        /// <summary>
        /// Render the image at its natural size without scaling.
        /// </summary>
        [EnumMember(Value = "none")]
        None,

        /// <summary>
        /// Render the image as either <see cref="None"/> or <see cref="Contain"/>, whichever results in a smaller image size.
        /// </summary>
        [EnumMember(Value = "scale-down")]
        ScaleDown
    }
}

