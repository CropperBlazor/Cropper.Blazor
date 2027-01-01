using System;
using System.Collections.Generic;
using Cropper.Blazor.Constants;

namespace Cropper.Blazor.Models
{
    public partial class Options
    {
        /// <summary>
        /// Creates a pre-configured <see cref="Options"/> preset for circular 1:1 avatar cropping with
        /// circular selection and shade masks, center-symmetric resizing, and cover image fitting.
        /// Combine with <see cref="GetCroppedCanvasOptions.Rounded"/> set to <see langword="true"/> on export
        /// to clip the output image to an inscribed circle without custom JavaScript.
        /// </summary>
        /// <param name="initialCoverage">Initial selection coverage ratio between <c>(0, 1]</c>. Defaults to <c>0.8</c>.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="initialCoverage"/> is less than or equal to 0 or greater than 1.</exception>
        /// <returns>A configured <see cref="Options"/> instance for circular avatar cropping.</returns>
        public static Options CircularAvatar(decimal initialCoverage = CropperInteropDefaults.DefaultCircularAvatarCoverage)
        {
            ValidateInitialCoverage(initialCoverage);

            return new Options
            {
                AspectRatio = CropperInteropDefaults.SquareAspectRatio,
                AutoCropArea = initialCoverage,
                Highlight = true,
                ImageInitialFit = CropperImageFit.Cover,
                ImageMinFit = CropperImageFit.Cover,
                SelectionBorderRadius = CropperConstants.Presets.CircularBorderRadius,
                ShadeBorderRadius = CropperConstants.Presets.CircularBorderRadius,
                SelectionResizeAroundCenter = true
            };
        }

        /// <summary>
        /// Creates a pre-configured <see cref="Options"/> preset for square 1:1 avatar or thumbnail cropping
        /// with center-symmetric resizing and cover image fitting.
        /// </summary>
        /// <param name="initialCoverage">Initial selection coverage ratio between <c>(0, 1]</c>. Defaults to <c>0.8</c>.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="initialCoverage"/> is less than or equal to 0 or greater than 1.</exception>
        /// <returns>A configured <see cref="Options"/> instance for square 1:1 cropping.</returns>
        public static Options SquareAvatar(decimal initialCoverage = CropperInteropDefaults.DefaultCircularAvatarCoverage)
        {
            ValidateInitialCoverage(initialCoverage);

            return new Options
            {
                AspectRatio = CropperInteropDefaults.SquareAspectRatio,
                AutoCropArea = initialCoverage,
                Highlight = true,
                ImageInitialFit = CropperImageFit.Cover,
                ImageMinFit = CropperImageFit.Cover,
                SelectionResizeAroundCenter = true
            };
        }

        /// <summary>
        /// Creates a pre-configured <see cref="Options"/> preset for multi-selection cropping using the supplied
        /// ordered <see cref="SelectionElementOptions"/> definitions.
        /// </summary>
        /// <param name="selections">Ordered selection configurations to initialize inside the cropper.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="selections"/> is <see langword="null"/>.</exception>
        /// <returns>A configured <see cref="Options"/> instance with multi-selection enabled.</returns>
        public static Options MultiSelection(params SelectionElementOptions[] selections)
        {
            if (selections is null)
            {
                throw new ArgumentNullException(nameof(selections));
            }

            List<SelectionElementOptions> selectionList = new List<SelectionElementOptions>(selections.Length);

            foreach (SelectionElementOptions selection in selections)
            {
                if (selection is null)
                {
                    throw new ArgumentNullException(nameof(selections));
                }

                selectionList.Add(selection.Multiple.HasValue ? selection : selection.WithMultipleEnabled());
            }

            return new Options
            {
                SelectionMultiple = true,
                SelectionsOptions = selectionList
            };
        }

        private static void ValidateInitialCoverage(decimal initialCoverage)
        {
            if (initialCoverage <= CropperInteropDefaults.MinCoverageExclusive ||
                initialCoverage > CropperInteropDefaults.MaxCoverageInclusive)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(initialCoverage),
                    initialCoverage,
                    CropperErrorMessages.InvalidInitialCoverage);
            }
        }
    }
}
