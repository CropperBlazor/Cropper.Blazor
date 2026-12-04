using System.ComponentModel.DataAnnotations;
using Cropper.Blazor.Client.Extensions;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events.ZoomEvent;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Client.Components.Demo
{
    public partial class ZoomRatioSettings
    {
        private decimal? minZoomRatio = null;
        private decimal? maxZoomRatio = null;

        private decimal? MinZoomRatio
        {
            get => minZoomRatio;
            set
            {
                minZoomRatio = value is <= 0 ? 0.01m : value;
                if (minZoomRatio is not null && maxZoomRatio is not null && minZoomRatio > maxZoomRatio)
                {
                    maxZoomRatio = minZoomRatio;
                }

                InvokeAsync(ApplyZoomRulesForCropperAsync);
            }
        }

        private decimal? MaxZoomRatio
        {
            get => maxZoomRatio;
            set
            {
                maxZoomRatio = value is <= 0 ? 0.01m : value;
                if (maxZoomRatio is not null && minZoomRatio is not null && maxZoomRatio < minZoomRatio)
                {
                    minZoomRatio = maxZoomRatio;
                }

                InvokeAsync(ApplyZoomRulesForCropperAsync);
            }
        }

        [Inject] private IJSRuntime? JSRuntime { get; set; }

        private decimal? OldRatio { get; set; } = null;

        private decimal? CurrentRatio { get; set; } = null;

        [CascadingParameter(Name = "CropperComponent"), Required]
        private CropperComponent CropperComponent { get; set; } = null!;

        public void OnZoomEvent(ZoomEvent? zoomEvent)
        {
            OldRatio = zoomEvent?.OldRatio;
            CurrentRatio = zoomEvent?.Ratio;

            StateHasChanged();
        }

        public void SetRatio(decimal? ratio)
        {
            CurrentRatio = ratio;

            StateHasChanged();
        }

        public async Task ApplyLimitsAsync(decimal? min, decimal? max)
        {
            minZoomRatio = min is <= 0 ? 0.01m : min;
            maxZoomRatio = max is <= 0 ? 0.01m : max;
            await ApplyZoomRulesForCropperAsync();
            StateHasChanged();
        }

        public async Task ResetAsync()
        {
            minZoomRatio = null;
            maxZoomRatio = null;
            OldRatio = null;
            CurrentRatio = null;

            if (CropperComponent is not null)
            {
                await SafeSetZoomLimitsAsync(null, null);
            }

            StateHasChanged();
        }

        public async Task ApplyZoomRulesForCropperAsync()
        {
            if (CropperComponent is null)
            {
                return;
            }

            await SafeSetZoomLimitsAsync(MinZoomRatio, MaxZoomRatio);

            ImageData currentImageData = await CropperComponent.GetImageDataAsync();
            if (currentImageData.NaturalWidth <= 0)
            {
                return;
            }

            decimal currentZoomRatio = currentImageData.Width / currentImageData.NaturalWidth;

            if (MinZoomRatio is not null && MinZoomRatio > currentZoomRatio)
            {
                ContainerData containerData = await CropperComponent.GetContainerDataAsync();
                CropperComponent.ZoomTo((decimal)MinZoomRatio, containerData.Width / 2, containerData.Height / 2);
            }
            else if (MaxZoomRatio is not null && currentZoomRatio > MaxZoomRatio)
            {
                ContainerData containerData = await CropperComponent.GetContainerDataAsync();
                CropperComponent.ZoomTo((decimal)MaxZoomRatio, containerData.Width / 2, containerData.Height / 2);
            }
        }

        private Task SafeSetZoomLimitsAsync(decimal? min, decimal? max)
        {
            return JSRuntime.TryInvokeVoidAsync("cropper.setZoomLimits", CropperComponent.CropperComponentId, min, max).AsTask();
        }
    }
}
