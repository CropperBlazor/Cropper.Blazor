using System.ComponentModel.DataAnnotations;
using Cropper.Blazor.Client.Extensions;
using Cropper.Blazor.Client.Services;
using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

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

        [CascadingParameter(Name = "ResetCropperAction"), Required]
        public Func<Task> ResetCropperAction { get; set; } = null!;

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
            if (ResetCropperAction is not null)
            {
                await ResetCropperAction.Invoke();
            }

            if (!IsFreeAspectRatioEnabled || CropperComponent is null)
            {
                return;
            }

            await SafeJsRuntimeExtensions.TryRunAsync(async () =>
            {
                CropBoxData cropBoxData = await CropperComponent.GetCropBoxDataAsync();

                if (cropBoxData.Height > 0m)
                {
                    SetUpAspectRatio(cropBoxData.Width / cropBoxData.Height);
                }
            });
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
