using System;
using Cropper.Blazor.Constants;

namespace Cropper.Blazor.Extensions
{
    /// <summary>
    /// Shared internal argument validation helpers for Cropper.Blazor components and JS interop services.
    /// </summary>
    internal static class CropperValidation
    {
        public static void ValidateSelectionIndex(int selectionIndex)
        {
            if (selectionIndex < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(selectionIndex),
                    selectionIndex,
                    CropperErrorMessages.InvalidSelectionIndex);
            }
        }

        public static void ValidateTransformMatrix(decimal[] matrix)
        {
            if (matrix is null)
            {
                throw new ArgumentNullException(nameof(matrix));
            }

            if (matrix.Length != CropperInteropDefaults.AffineMatrixLength)
            {
                throw new ArgumentException(CropperErrorMessages.InvalidTransformMatrix, nameof(matrix));
            }
        }

        public static void ValidateTransformMatrix(double[] matrix)
        {
            if (matrix is null)
            {
                throw new ArgumentNullException(nameof(matrix));
            }

            if (matrix.Length != CropperInteropDefaults.AffineMatrixLength)
            {
                throw new ArgumentException(CropperErrorMessages.InvalidTransformMatrix, nameof(matrix));
            }

            ValidateFiniteTransformValues(matrix[0], matrix[1], matrix[2], matrix[3], matrix[4], matrix[5]);
        }

        public static void ValidateFiniteTransformValues(
            double a,
            double b,
            double c,
            double d,
            double e,
            double f)
        {
            if (!double.IsFinite(a)
                || !double.IsFinite(b)
                || !double.IsFinite(c)
                || !double.IsFinite(d)
                || !double.IsFinite(e)
                || !double.IsFinite(f))
            {
                throw new ArgumentException(CropperErrorMessages.NonFiniteTransformValue);
            }
        }
    }
}

