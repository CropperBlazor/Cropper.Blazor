using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Cropper.Blazor.Constants;

namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Built-in normalized polygon vertex presets (<c>0</c>–<c>100</c> percentage coordinates) and CSS <c>clip-path</c> formatting helpers
    /// for matching <c>&lt;cropper-selection&gt;</c> visual masks with <see cref="GetCroppedCanvasOptions.Polygon"/> exports.
    /// </summary>
    public static class CropperShapePresets
    {
        /// <summary>
        /// Normalized 5-vertex regular pentagon coordinates (<c>50% 0%, 100% 38%, 82% 100%, 18% 100%, 0% 38%</c>).
        /// </summary>
        public static IReadOnlyList<decimal> Pentagon { get; } =
            Array.AsReadOnly(new decimal[] { 50m, 0m, 100m, 38m, 82m, 100m, 18m, 100m, 0m, 38m });

        /// <summary>
        /// Normalized 4-vertex diamond coordinates (<c>50% 0%, 100% 50%, 50% 100%, 0% 50%</c>).
        /// </summary>
        public static IReadOnlyList<decimal> Diamond { get; } =
            Array.AsReadOnly(new decimal[] { 50m, 0m, 100m, 50m, 50m, 100m, 0m, 50m });

        /// <summary>
        /// Normalized 8-vertex regular octagon coordinates (<c>30% 0%, 70% 0%, 100% 30%, 100% 70%, 70% 100%, 30% 100%, 0% 70%, 0% 30%</c>).
        /// </summary>
        public static IReadOnlyList<decimal> Octagon { get; } =
            Array.AsReadOnly(new decimal[] { 30m, 0m, 70m, 0m, 100m, 30m, 100m, 70m, 70m, 100m, 30m, 100m, 0m, 70m, 0m, 30m });

        /// <summary>
        /// Converts a flat percentage coordinate list (<c>[x0, y0, x1, y1, ...]</c>) into a CSS <c>polygon(...)</c> expression
        /// suitable for <c>clip-path</c> rules on <c>cropper-selection</c>.
        /// </summary>
        /// <param name="polygonPoints">Even-length flat list of percentage coordinates containing at least 3 vertices (6 values).</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="polygonPoints"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException">Thrown when <paramref name="polygonPoints"/> contains fewer than 6 values or an odd number of values.</exception>
        /// <returns>A CSS <c>polygon(...)</c> function string.</returns>
        public static string ToCssClipPath(IReadOnlyList<decimal> polygonPoints)
        {
            if (polygonPoints is null)
            {
                throw new ArgumentNullException(nameof(polygonPoints));
            }

            if (polygonPoints.Count < CropperConstants.Presets.MinPolygonCoordinateCount ||
                polygonPoints.Count % CropperConstants.Presets.CoordinatePairStride != 0)
            {
                throw new ArgumentException(CropperErrorMessages.InvalidPolygonPoints, nameof(polygonPoints));
            }

            StringBuilder builder = new StringBuilder("polygon(");

            for (int index = 0; index < polygonPoints.Count; index += CropperConstants.Presets.CoordinatePairStride)
            {
                if (index > 0)
                {
                    builder.Append(", ");
                }

                builder.Append(polygonPoints[index].ToString(CultureInfo.InvariantCulture));
                builder.Append("% ");
                builder.Append(polygonPoints[index + 1].ToString(CultureInfo.InvariantCulture));
                builder.Append('%');
            }

            builder.Append(')');

            return builder.ToString();
        }
    }
}

