using System.ComponentModel.DataAnnotations;
using Cropper.Blazor.Client.Extensions;
using Cropper.Blazor.Client.Services;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events.ZoomEvent;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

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

        public static decimal ComputeZoomRatio(ImageData imageData)
        {
            if (imageData.NaturalWidth <= 0)
            {
                return 0m;
            }

            if (imageData.NaturalHeight <= 0)
            {
                return imageData.Width / imageData.NaturalWidth;
            }

            double radians = (double)imageData.Rotate * Math.PI / 180.0;
            decimal projectedNaturalWidth = (decimal)(
                Math.Abs(Math.Cos(radians)) * (double)imageData.NaturalWidth +
                Math.Abs(Math.Sin(radians)) * (double)imageData.NaturalHeight);

            return projectedNaturalWidth > 0m
                ? imageData.Width / projectedNaturalWidth
                : imageData.Width / imageData.NaturalWidth;
        }

        public Task ApplyZoomRulesForCropperAsync()
        {
            if (CropperComponent is null)
            {
                return Task.CompletedTask;
            }

            return SafeJsRuntimeExtensions.TryRunAsync(async () =>
            {
                await SafeSetZoomLimitsAsync(MinZoomRatio, MaxZoomRatio);

                ImageData currentImageData = await CropperComponent.GetImageDataAsync();
                decimal currentZoomRatio = ComputeZoomRatio(currentImageData);
                if (currentZoomRatio <= 0m)
                {
                    return;
                }

                decimal? targetZoom = MinZoomRatio is not null && MinZoomRatio > currentZoomRatio
                    ? MinZoomRatio
                    : MaxZoomRatio is not null && currentZoomRatio > MaxZoomRatio
                        ? MaxZoomRatio
                        : null;

                if (targetZoom is not null)
                {
                    CanvasData canvasData = await CropperComponent.GetCanvasDataAsync();
                    decimal pivotWidth = canvasData.Width;
                    decimal pivotHeight = canvasData.Height;

                    if (pivotWidth <= 0m || pivotHeight <= 0m)
                    {
                        ContainerData containerData = await CropperComponent.GetContainerDataAsync();
                        pivotWidth = containerData.Width;
                        pivotHeight = containerData.Height;
                    }

                    await CropperComponent.ZoomToAsync(targetZoom.Value, pivotWidth / 2m, pivotHeight / 2m);
                }
            });
        }

        private Task SafeSetZoomLimitsAsync(decimal? min, decimal? max)
        {
            return SafeJsRuntimeExtensions.TryRunAsync(async () => await CropperComponent.SetZoomLimitsAsync(min, max));
        }
    }
}
