using System.ComponentModel.DataAnnotations;
using Cropper.Blazor.Events.ZoomEvent;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Components.Demo
{
    public partial class GetSetCropperData
    {
        [Parameter]
        public EventCallback EnableFreeAspectRatio { get; set; }

        [Parameter, Required]
        public Func<SetCropBoxDataOptions, Task> SetCropBoxDataOptions { get; set; } = null!;
        [Parameter, Required]
        public Func<SetDataOptions, Task> SetDataOptions { get; set; } = null!;
        [Parameter, Required]
        public Func<SetCanvasDataOptions, Task> SetCanvasDataOptions { get; set; } = null!;
        [Parameter, Required]
        public Func<ValueTask<CropBoxData>> GetCropBoxData { get; set; } = null!;
        [Parameter, Required]
        public Func<bool, ValueTask<CropperData>> GetData { get; set; } = null!;
        [Parameter, Required]
        public Func<ValueTask<ContainerData>> GetContainerData { get; set; } = null!;
        [Parameter, Required]
        public Func<ValueTask<ImageData>> GetImageData { get; set; } = null!;
        [Parameter, Required]
        public Func<ValueTask<CanvasData>> GetCanvasData { get; set; } = null!;

        public AspectRatioSettings AspectRatioSettings = null!;

        private CropBoxData CropBoxData = null!;
        private CropperData CropperData = null!;
        private ContainerData ContainerData = null!;
        private ImageData ImageData = null!;
        private CanvasData CanvasData = null!;
        public ZoomRatioSettings ZoomRatioSettings = null!;
        public CroppedDimensionsSettings CroppedDimensionsSettings = null!;

        protected override void OnInitialized()
        {
            CropBoxData = new CropBoxData();
            CropperData = new CropperData();
            ContainerData = new ContainerData();
            ImageData = new ImageData();
            CanvasData = new CanvasData();
        }

        public void OnZoomEvent(ZoomEvent? zoomEvent)
        {
            ZoomRatioSettings!.OnZoomEvent(zoomEvent);
        }

        public void SetRatio(decimal? ratio)
        {
            ZoomRatioSettings!.SetRatio(ratio);
        }

        public Task ReapplyZoomLimitsAsync()
        {
            return ZoomRatioSettings is not null
                ? ZoomRatioSettings.ApplyZoomRulesForCropperAsync()
                : Task.CompletedTask;
        }

        public async Task ResetSettingsAsync()
        {
            CroppedDimensionsSettings.Reset();
            AspectRatioSettings.Reset();
            await ZoomRatioSettings.ResetAsync();
        }

        public Task SetCropBoxData(SetCropBoxDataOptions cropBoxDataOptions)
        {
            return SetCropBoxDataOptions.Invoke(cropBoxDataOptions);
        }

        public Task SetData(SetDataOptions setDataOptions)
        {
            return SetDataOptions.Invoke(setDataOptions);
        }

        public Task SetCanvasData(SetCanvasDataOptions setCanvasDataOptions)
        {
            return SetCanvasDataOptions.Invoke(setCanvasDataOptions);
        }

        public async Task GetCropBoxDataAsync()
        {
            CropBoxData = await GetCropBoxData.Invoke();
        }

        public async Task GetDataAsync(bool rounded)
        {
            CropperData = await GetData.Invoke(rounded);
        }

        public async Task GetContainerDataAsync()
        {
            ContainerData = await GetContainerData.Invoke();
        }

        public async Task GetImageDataAsync()
        {
            ImageData = await GetImageData.Invoke();
        }

        public async Task GetCanvasDataAsync()
        {
            CanvasData = await GetCanvasData.Invoke();
        }
    }
}
