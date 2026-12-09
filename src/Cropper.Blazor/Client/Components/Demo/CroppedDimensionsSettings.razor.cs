using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Components.Demo
{
    public partial class CroppedDimensionsSettings
    {
        private decimal? MinimumWidthValue = null;
        private decimal? MaximumWidthValue = null;
        private decimal? MinimumHeightValue = null;
        private decimal? MaximumHeightValue = null;

        [CascadingParameter(Name = "ResetCropperAction"), Required]
        public Func<Task> ResetCropperAction { get; set; } = null!;

        public decimal? MinimumWidth => MinimumWidthValue;

        public decimal? MaximumWidth => MaximumWidthValue;

        public decimal? MinimumHeight => MinimumHeightValue;

        public decimal? MaximumHeight => MaximumHeightValue;

        public Task SetMinimumWidthAsync(decimal? value)
        {
            MinimumWidthValue = value is < 0 ? 0 : value;
            if (MinimumWidthValue is not null && MaximumWidthValue is not null && MinimumWidthValue > MaximumWidthValue)
            {
                MaximumWidthValue = MinimumWidthValue;
            }

            return InvokeResetCropperAsync();
        }

        public Task SetMaximumWidthAsync(decimal? value)
        {
            MaximumWidthValue = value is < 0 ? 0 : value;
            if (MaximumWidthValue is not null && MinimumWidthValue is not null && MaximumWidthValue < MinimumWidthValue)
            {
                MinimumWidthValue = MaximumWidthValue;
            }

            return InvokeResetCropperAsync();
        }

        public Task SetMinimumHeightAsync(decimal? value)
        {
            MinimumHeightValue = value is < 0 ? 0 : value;
            if (MinimumHeightValue is not null && MaximumHeightValue is not null && MinimumHeightValue > MaximumHeightValue)
            {
                MaximumHeightValue = MinimumHeightValue;
            }

            return InvokeResetCropperAsync();
        }

        public Task SetMaximumHeightAsync(decimal? value)
        {
            MaximumHeightValue = value is < 0 ? 0 : value;
            if (MaximumHeightValue is not null && MinimumHeightValue is not null && MaximumHeightValue < MinimumHeightValue)
            {
                MinimumHeightValue = MaximumHeightValue;
            }

            return InvokeResetCropperAsync();
        }

        public async Task ApplyLimitsAsync(decimal? minWidth, decimal? maxWidth, decimal? minHeight, decimal? maxHeight)
        {
            MinimumWidthValue = minWidth is < 0 ? 0 : minWidth;
            MaximumWidthValue = maxWidth is < 0 ? 0 : maxWidth;
            MinimumHeightValue = minHeight is < 0 ? 0 : minHeight;
            MaximumHeightValue = maxHeight is < 0 ? 0 : maxHeight;
            await InvokeResetCropperAsync();
            StateHasChanged();
        }

        private Task InvokeResetCropperAsync() =>
            ResetCropperAction is not null ? ResetCropperAction.Invoke() : Task.CompletedTask;

        public void Reset()
        {
            MinimumWidthValue = null;
            MaximumWidthValue = null;
            MinimumHeightValue = null;
            MaximumHeightValue = null;

            StateHasChanged();
        }
    }
}
