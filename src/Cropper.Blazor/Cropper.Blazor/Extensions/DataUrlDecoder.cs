using System;
using System.Globalization;
using Cropper.Blazor.Constants;

namespace Cropper.Blazor.Extensions
{
    /// <summary>
    /// Class for decoding data URLs.
    /// </summary>
    public static class DataUrlDecoder
    {
        private const string DataUrlPrefix = "data:";

        /// <summary>
        /// Decodes a data URL into a tuple containing the Base64 image data and the media type.
        /// </summary>
        /// <param name="dataUrl">The data URL to be decoded (for example, <c>data:image/png;base64,SGVsbG8gd29ybGQ=</c>).</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="dataUrl"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="dataUrl"/> does not match the expected data URL format.</exception>
        /// <returns>A <c>(string base64ImageData, string mediaType)</c> tuple containing the decoded Base64 image data and media type.</returns>
        public static (string base64ImageData, string mediaType) Decode(this string dataUrl)
        {
            if (dataUrl is null)
            {
                throw new ArgumentNullException(nameof(dataUrl));
            }

            if (!dataUrl.StartsWith(DataUrlPrefix, StringComparison.Ordinal))
            {
                throw CreateInvalidDataUrlException(dataUrl);
            }

            int commaIndex = dataUrl.IndexOf(',', DataUrlPrefix.Length);

            if (commaIndex <= DataUrlPrefix.Length || commaIndex >= dataUrl.Length - 1)
            {
                throw CreateInvalidDataUrlException(dataUrl);
            }

            string mediaType = dataUrl.Substring(DataUrlPrefix.Length, commaIndex - DataUrlPrefix.Length);
            string base64ImageData = dataUrl.Substring(commaIndex + 1);

            return (base64ImageData, mediaType);
        }

        private static ArgumentException CreateInvalidDataUrlException(string dataUrl) =>
            new(string.Format(CultureInfo.InvariantCulture, CropperErrorMessages.InvalidDataUrlPatternFormat, dataUrl));
    }
}
