using System.ComponentModel.DataAnnotations;
using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Components.Demo
{
    public partial class AspectRatioSettings
    {
        private decimal? maxAspectRatio;
        private decimal? minAspectRatio;
        private bool isEnableAspectRatioSettings;

        public decimal? MaxAspectRatio
        {
            get => maxAspectRatio;
            set
            {
                maxAspectRatio = value is <= 0 ? 0.01m : value;
                if (maxAspectRatio is not null && minAspectRatio is not null && maxAspectRatio < minAspectRatio)
                {
                    minAspectRatio = maxAspectRatio;
                }

                InvokeAsync(ApplyAspectRatioRulesForCropperAsync);
            }
        }

        public decimal? MinAspectRatio
        {
            get => minAspectRatio;
            set
            {
                minAspectRatio = value is <= 0 ? 0.01m : value;
                if (minAspectRatio is not null && maxAspectRatio is not null && minAspectRatio > maxAspectRatio)
                {
                    maxAspectRatio = minAspectRatio;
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
            get => isEnableAspectRatioSettings;
            set
            {
                if (!value)
                {
                    minAspectRatio = null;
                    maxAspectRatio = null;
                }

                isEnableAspectRatioSettings = value;
            }
        }

        public async Task ApplyAspectRatioRulesForCropperAsync()
        {
            if (!IsFreeAspectRatioEnabled || CropperComponent is null)
            {
                return;
            }

            if (minAspectRatio is not null || maxAspectRatio is not null)
            {
                ContainerData containerData = await CropperComponent.GetContainerDataAsync();
                CropBoxData cropBoxData = await CropperComponent.GetCropBoxDataAsync();

                if (cropBoxData.Height > 0)
                {
                    decimal aspectRatio = cropBoxData.Width / cropBoxData.Height;

                    decimal lowerAspectRatio = minAspectRatio ?? 0M;
                    decimal upperAspectRatio = maxAspectRatio ?? decimal.MaxValue;

                    if (aspectRatio < lowerAspectRatio || aspectRatio > upperAspectRatio)
                    {
                        decimal targetAspectRatio = aspectRatio < lowerAspectRatio
                            ? lowerAspectRatio
                            : upperAspectRatio;
                        decimal newCropBoxWidth = cropBoxData.Height * targetAspectRatio;
                        decimal left = Math.Max(0, (containerData.Width - newCropBoxWidth) / 2);

                        CropperComponent.SetCropBoxData(new SetCropBoxDataOptions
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
            minAspectRatio = min is <= 0 ? 0.01m : min;
            maxAspectRatio = max is <= 0 ? 0.01m : max;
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
            minAspectRatio = null;
            maxAspectRatio = null;
            AspectRatio = null;

            StateHasChanged();
        }
    }
}
