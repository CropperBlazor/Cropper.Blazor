using System.ComponentModel.DataAnnotations;
using Cropper.Blazor.Client.Services;
using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Client.Components.Demo
{
    public partial class AspectRatioSettings
    {
        private decimal? MaxAspectRatioValue;
        private decimal? MinAspectRatioValue;
        private bool IsEnableAspectRatioSettings;

        public decimal? MaxAspectRatio => MaxAspectRatioValue;

        public decimal? MinAspectRatio => MinAspectRatioValue;

        private Task SetMinAspectRatioAsync(decimal? value)
        {
            (MinAspectRatioValue, MaxAspectRatioValue) = SelectionConstraintSolver.NormalizeRange(value, MaxAspectRatioValue);
            return ApplyAspectRatioRulesForCropperAsync();
        }

        private Task SetMaxAspectRatioAsync(decimal? value)
        {
            (MinAspectRatioValue, MaxAspectRatioValue) = SelectionConstraintSolver.NormalizeRange(MinAspectRatioValue, value);
            return ApplyAspectRatioRulesForCropperAsync();
        }

        [Parameter]
        public EventCallback EnableFreeAspectRatio { get; set; }

        [CascadingParameter(Name = "AspectRatio"), Required]
        private decimal? AspectRatio { get; set; }

        [CascadingParameter(Name = "CropperComponent"), Required]
        private CropperComponent CropperComponent { get; set; } = null!;

        [CascadingParameter(Name = "IsFreeAspectRatioEnabled"), Required]
        private bool IsFreeAspectRatioEnabled
        {
            get => IsEnableAspectRatioSettings;
            set
            {
                if (!value)
                {
                    MinAspectRatioValue = null;
                    MaxAspectRatioValue = null;
                }

                IsEnableAspectRatioSettings = value;
            }
        }

        public async Task ApplyAspectRatioRulesForCropperAsync()
        {
            if (!IsFreeAspectRatioEnabled || CropperComponent is null)
            {
                return;
            }

            if (MinAspectRatioValue is null && MaxAspectRatioValue is null)
            {
                return;
            }

            try
            {
                CropBoxData cropBoxData = await CropperComponent.GetCropBoxDataAsync();

                if (cropBoxData.Width <= 0m || cropBoxData.Height <= 0m)
                {
                    return;
                }

                ContainerData containerData = await CropperComponent.GetContainerDataAsync();
                (decimal resolvedWidth, decimal resolvedHeight) = SelectionConstraintSolver.ResolveDimensions(
                    cropBoxData.Width,
                    cropBoxData.Height,
                    minWidth: null,
                    maxWidth: null,
                    minHeight: null,
                    maxHeight: null,
                    fixedAspectRatio: null,
                    minAspectRatio: MinAspectRatioValue,
                    maxAspectRatio: MaxAspectRatioValue,
                    availableWidth: containerData.Width > 0m ? containerData.Width : null,
                    availableHeight: containerData.Height > 0m ? containerData.Height : null);

                if (Math.Abs(resolvedWidth - cropBoxData.Width) > SelectionConstraintSolver.FineDimensionTolerance
                    || Math.Abs(resolvedHeight - cropBoxData.Height) > SelectionConstraintSolver.FineDimensionTolerance)
                {
                    decimal left = containerData.Width > 0m
                        ? Math.Clamp(cropBoxData.Left, 0m, Math.Max(0m, containerData.Width - resolvedWidth))
                        : Math.Max(0m, cropBoxData.Left);
                    decimal top = containerData.Height > 0m
                        ? Math.Clamp(cropBoxData.Top, 0m, Math.Max(0m, containerData.Height - resolvedHeight))
                        : Math.Max(0m, cropBoxData.Top);

                    await CropperComponent.SetCropBoxDataAsync(new SetCropBoxDataOptions
                    {
                        Left = left,
                        Top = top,
                        Width = resolvedWidth,
                        Height = resolvedHeight
                    });

                    cropBoxData = await CropperComponent.GetCropBoxDataAsync();
                }

                if (cropBoxData.Height > 0m)
                {
                    SetUpAspectRatio(cropBoxData.Width / cropBoxData.Height);
                }
            }
            catch (JSException)
            {
            }
            catch (JSDisconnectedException)
            {
            }
            catch (TaskCanceledException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
        }

        public async Task ApplyRangeAsync(decimal? min, decimal? max)
        {
            (MinAspectRatioValue, MaxAspectRatioValue) = SelectionConstraintSolver.NormalizeRange(min, max);
            await ApplyAspectRatioRulesForCropperAsync();
            StateHasChanged();
        }

        public void SetUpAspectRatio(decimal? aspectRatio)
        {
            AspectRatio = aspectRatio;
            StateHasChanged();
        }

        public void Reset()
        {
            MinAspectRatioValue = null;
            MaxAspectRatioValue = null;
            AspectRatio = null;

            StateHasChanged();
        }
    }
}
