using System.ComponentModel.DataAnnotations;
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

        public decimal? MaxAspectRatio
        {
            get => MaxAspectRatioValue;
            set
            {
                MaxAspectRatioValue = value is <= 0 ? 0.01m : value;
                if (MaxAspectRatioValue is not null && MinAspectRatioValue is not null && MaxAspectRatioValue < MinAspectRatioValue)
                {
                    MinAspectRatioValue = MaxAspectRatioValue;
                }

                InvokeAsync(ApplyAspectRatioRulesForCropperAsync);
            }
        }

        public decimal? MinAspectRatio
        {
            get => MinAspectRatioValue;
            set
            {
                MinAspectRatioValue = value is <= 0 ? 0.01m : value;
                if (MinAspectRatioValue is not null && MaxAspectRatioValue is not null && MinAspectRatioValue > MaxAspectRatioValue)
                {
                    MaxAspectRatioValue = MinAspectRatioValue;
                }

                InvokeAsync(ApplyAspectRatioRulesForCropperAsync);
            }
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

            if (MinAspectRatioValue is not null || MaxAspectRatioValue is not null)
            {
                CropBoxData cropBoxData = await CropperComponent.GetCropBoxDataAsync();

                if (cropBoxData.Height > 0)
                {
                    decimal aspectRatio = cropBoxData.Width / cropBoxData.Height;

                    decimal lowerAspectRatio = MinAspectRatioValue ?? 0M;
                    decimal upperAspectRatio = MaxAspectRatioValue ?? decimal.MaxValue;

                    if (aspectRatio < lowerAspectRatio || aspectRatio > upperAspectRatio)
                    {
                        ContainerData containerData = await CropperComponent.GetContainerDataAsync();
                        decimal targetAspectRatio = aspectRatio < lowerAspectRatio
                            ? lowerAspectRatio
                            : upperAspectRatio;
                        decimal newCropBoxWidth = cropBoxData.Height * targetAspectRatio;
                        decimal left = Math.Max(0, (containerData.Width - newCropBoxWidth) / 2);

                        await CropperComponent.SetCropBoxDataAsync(new SetCropBoxDataOptions
                        {
                            Left = left,
                            Width = newCropBoxWidth,
                        });

                        cropBoxData = await CropperComponent.GetCropBoxDataAsync();
                        if (cropBoxData.Height > 0)
                        {
                            aspectRatio = cropBoxData.Width / cropBoxData.Height;
                        }
                    }

                    SetUpAspectRatio(aspectRatio);
                }
            }
        }

        public async Task ApplyRangeAsync(decimal? min, decimal? max)
        {
            MinAspectRatioValue = min is <= 0 ? 0.01m : min;
            MaxAspectRatioValue = max is <= 0 ? 0.01m : max;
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
