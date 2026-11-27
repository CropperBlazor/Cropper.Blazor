using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Components
{
    public partial class CroppedDimensionsSettings
    {
        private decimal? minimumWidth = null;
        private decimal? maximumWidth = null;
        private decimal? minimumHeight = null;
        private decimal? maximumHeight = null;

        [CascadingParameter(Name = "ResetCropperAction"), Required]
        public Action ResetCropperAction { get; set; } = null!;

        public decimal? MinimumWidth
        {
            get => minimumWidth;
            set
            {
                minimumWidth = value is < 0 ? 0 : value;
                if (minimumWidth is not null && maximumWidth is not null && minimumWidth > maximumWidth)
                {
                    maximumWidth = minimumWidth;
                }

                ResetCropperAction.Invoke();
            }
        }

        public decimal? MaximumWidth
        {
            get => maximumWidth;
            set
            {
                maximumWidth = value is < 0 ? 0 : value;
                if (maximumWidth is not null && minimumWidth is not null && maximumWidth < minimumWidth)
                {
                    minimumWidth = maximumWidth;
                }

                ResetCropperAction.Invoke();
            }
        }

        public decimal? MinimumHeight
        {
            get => minimumHeight;
            set
            {
                minimumHeight = value is < 0 ? 0 : value;
                if (minimumHeight is not null && maximumHeight is not null && minimumHeight > maximumHeight)
                {
                    maximumHeight = minimumHeight;
                }

                ResetCropperAction.Invoke();
            }
        }

        public decimal? MaximumHeight
        {
            get => maximumHeight;
            set
            {
                maximumHeight = value is < 0 ? 0 : value;
                if (maximumHeight is not null && minimumHeight is not null && maximumHeight < minimumHeight)
                {
                    minimumHeight = maximumHeight;
                }

                ResetCropperAction.Invoke();
            }
        }

        public void Reset()
        {
            minimumWidth = null;
            maximumWidth = null;
            minimumHeight = null;
            maximumHeight = null;

            StateHasChanged();
        }
    }
}
