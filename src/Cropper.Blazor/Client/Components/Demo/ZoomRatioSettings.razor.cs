using System.ComponentModel.DataAnnotations;
using Cropper.Blazor.Client.Services;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events.ZoomEvent;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Client.Components.Demo
{
    public partial class ZoomRatioSettings
    {
        private decimal? MinZoomRatioValue = null;
        private decimal? MaxZoomRatioValue = null;

        private decimal? MinZoomRatio => MinZoomRatioValue;

        private decimal? MaxZoomRatio => MaxZoomRatioValue;

        private Task SetMinZoomRatioAsync(decimal? value)
        {
            (MinZoomRatioValue, MaxZoomRatioValue) = SelectionConstraintSolver.NormalizeRange(value, MaxZoomRatioValue);
            return ApplyZoomRulesForCropperAsync();
        }

        private Task SetMaxZoomRatioAsync(decimal? value)
        {
            (MinZoomRatioValue, MaxZoomRatioValue) = SelectionConstraintSolver.NormalizeRange(MinZoomRatioValue, value);
            return ApplyZoomRulesForCropperAsync();
        }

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
            (MinZoomRatioValue, MaxZoomRatioValue) = SelectionConstraintSolver.NormalizeRange(min, max);
            await ApplyZoomRulesForCropperAsync();
            StateHasChanged();
        }

        public async Task ResetAsync()
        {
            MinZoomRatioValue = null;
            MaxZoomRatioValue = null;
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

            decimal? targetZoom = MinZoomRatio is not null && MinZoomRatio > currentZoomRatio
                ? MinZoomRatio
                : MaxZoomRatio is not null && currentZoomRatio > MaxZoomRatio
                    ? MaxZoomRatio
                    : null;

            if (targetZoom is not null)
            {
                ContainerData containerData = await CropperComponent.GetContainerDataAsync();
                await CropperComponent.ZoomToAsync(targetZoom.Value, containerData.Width / 2, containerData.Height / 2);
            }
        }

        private async Task SafeSetZoomLimitsAsync(decimal? min, decimal? max)
        {
            try
            {
                await CropperComponent.SetZoomLimitsAsync(min, max);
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
    }
}
