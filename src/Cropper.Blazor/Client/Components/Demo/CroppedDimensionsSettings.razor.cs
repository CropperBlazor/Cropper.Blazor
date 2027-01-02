using System.ComponentModel.DataAnnotations;
using Cropper.Blazor.Client.Services;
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
            (MinimumWidthValue, MaximumWidthValue) = SelectionConstraintSolver.NormalizeRange(value, MaximumWidthValue);
            return InvokeResetCropperAsync();
        }

        public Task SetMaximumWidthAsync(decimal? value)
        {
            (MinimumWidthValue, MaximumWidthValue) = SelectionConstraintSolver.NormalizeRange(MinimumWidthValue, value);
            return InvokeResetCropperAsync();
        }

        public Task SetMinimumHeightAsync(decimal? value)
        {
            (MinimumHeightValue, MaximumHeightValue) = SelectionConstraintSolver.NormalizeRange(value, MaximumHeightValue);
            return InvokeResetCropperAsync();
        }

        public Task SetMaximumHeightAsync(decimal? value)
        {
            (MinimumHeightValue, MaximumHeightValue) = SelectionConstraintSolver.NormalizeRange(MinimumHeightValue, value);
            return InvokeResetCropperAsync();
        }

        public async Task ApplyLimitsAsync(decimal? minWidth, decimal? maxWidth, decimal? minHeight, decimal? maxHeight)
        {
            (MinimumWidthValue, MaximumWidthValue) = SelectionConstraintSolver.NormalizeRange(minWidth, maxWidth);
            (MinimumHeightValue, MaximumHeightValue) = SelectionConstraintSolver.NormalizeRange(minHeight, maxHeight);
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
