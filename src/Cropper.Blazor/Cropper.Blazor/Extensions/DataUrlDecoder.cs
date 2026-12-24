using System;
using System.Globalization;
using System.Text.RegularExpressions;
using Cropper.Blazor.Constants;

namespace Cropper.Blazor.Extensions
{
    /// <summary>
    /// Class for decoding data URLs.
    /// </summary>
    public static partial class DataUrlDecoder
    {
        // lang=regex
        private const string DataUrlPattern = @"data:(?<type>.+?),(?<data>.+)";
#pragma warning disable SYSLIB1045 // Use GeneratedRegexAttribute — compiled Regex avoids source-generated engine branches in coverage instrumentation
        private static readonly Regex DataUrlRegex = new(DataUrlPattern, RegexOptions.Compiled);
#pragma warning restore SYSLIB1045

        /// <summary>
        /// Decodes a data url into a Base64 image data and outs the media type.
        /// </summary>
        /// <param name="dataUrl">The data url to be decoded (e.g. data:image/png;base64,SGVsbG8gd29ybGQ=).</param>
        /// <returns>A Base64 image data and outs the media type.</returns>
        public static (string base64ImageData, string mediaType) Decode(this string dataUrl)
        {
            Match match = DataUrlRegex.Match(dataUrl);

            if (!match.Success)
            {
                throw new ArgumentException(
                    string.Format(CultureInfo.InvariantCulture, CropperErrorMessages.InvalidDataUrlPatternFormat, dataUrl));
            }

            string mediaType = match.Groups[CropperInteropDefaults.DataUrlTypeGroupName].Value;
            string base64ImageData = match.Groups[CropperInteropDefaults.DataUrlDataGroupName].Value;

            return (base64ImageData, mediaType);
        }
    }
}
