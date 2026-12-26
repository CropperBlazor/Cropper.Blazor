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
        /// Decodes a data URL into a tuple containing the Base64 image data and the media type.
        /// </summary>
        /// <param name="dataUrl">The data URL to be decoded (for example, <c>data:image/png;base64,SGVsbG8gd29ybGQ=</c>).</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="dataUrl"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="dataUrl"/> does not match the expected data URL format.</exception>
        /// <returns>A <c>(string base64ImageData, string mediaType)</c> tuple containing the decoded Base64 image data and media type.</returns>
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
