using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events;
using Cropper.Blazor.Events.CropEndEvent;
using Cropper.Blazor.Events.CropEvent;
using Cropper.Blazor.Events.CropMoveEvent;
using Cropper.Blazor.Events.CropReadyEvent;
using Cropper.Blazor.Events.CropStartEvent;
using Cropper.Blazor.Events.ZoomEvent;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;
using Cropper.Blazor.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using MudBlazor;
using ErrorEventArgs = Microsoft.AspNetCore.Components.Web.ErrorEventArgs;

namespace Cropper.Blazor.MAUI.Net11.Components.Pages
{
    public partial class Home : IAsyncDisposable
    {
        [Inject] private IJSRuntime? JSRuntime { get; set; }
        [Inject] private IUrlImageInterop UrlImageInterop { get; set; } = null!;

        private CropperComponent? cropperComponent = null!;
        private InputFile? inputFile;
        private Options options = null!;
        private decimal? scaleX;
        private decimal? scaleY;

        private string Src = "https://fengyuanchen.github.io/cropperjs/images/picture.jpg";
        private bool IsErrorLoadImage { get; set; } = false;
        private readonly string _errorLoadImageSrc = "not-found-image.jpg";
        public Dictionary<string, object> InputAttributes { get; set; } =
            new Dictionary<string, object>()
            {
                { "loading", "lazy" },
                { "test-Attribute", "123-test" }
            };

        protected override void OnInitialized()
        {
            options = new Options
            {
                SelectionOptions = new SelectionElementOptions
                {
                    AspectRatio = 16m / 9m,
                    InitialCoverage = 0.8m
                }
            };
        }

        public void OnCropEvent(JSEventData<CropEvent> cropEvent)
        {
            scaleX = cropEvent.Detail?.ScaleX;
            scaleY = cropEvent.Detail?.ScaleY;
        }

        public void OnCropEndEvent(JSEventData<CropEndEvent> cropEndEvent)
        {
            _ = LogEventAsync($"CropEndEvent, {cropEndEvent.Detail?.ActionEvent}");
        }

        public void OnCropStartEvent(JSEventData<CropStartEvent> cropStartEvent)
        {
            _ = LogEventAsync($"CropStartEvent, {cropStartEvent.Detail?.ActionEvent}");
        }

        public void OnZoomEvent(JSEventData<ZoomEvent> zoomEvent)
        {
            _ = LogEventAsync($"ZoomEvent, OldRatio: {zoomEvent.Detail?.OldRatio}, Ratio: {zoomEvent.Detail?.Ratio}");
        }

        public void OnCropMoveEvent(JSEventData<CropMoveEvent> cropMoveEvent)
        {
            _ = LogEventAsync($"CropMoveEvent, {cropMoveEvent.Detail?.ActionEvent}");
        }

        public void OnCropReadyEvent(JSEventData<CropReadyEvent> cropReadyEvent)
        {
            _ = LogEventAsync("Cropper Is Ready");
        }

        public void OnLoadImageEvent()
        {
            _ = LogEventAsync("Image Is loaded");
        }

        private async Task LogEventAsync(string message)
        {
            try
            {
                await JSRuntime!.InvokeVoidAsync("console.log", message);
            }
            catch (JSDisconnectedException)
            {
            }
        }

        public void OnErrorLoadImageEvent(ErrorEventArgs errorEventArgs)
        {
            IsErrorLoadImage = true;
            Destroy();
            StateHasChanged();
        }

        public async Task GetCroppedCanvasDataURL(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            // Zero-copy, non-blocking Object URL export (1-RTT via GetObjectUrlAsync; safe under Blazor Server's 32 KB SignalR limit).
            using ImageReceiver imageReceiver = await cropperComponent!.GetCroppedCanvasObjectUrlInBackgroundAsync(
                getCroppedCanvasOptions);

            try
            {
                string croppedCanvasObjectUrl = await imageReceiver.GetObjectUrlAsync();

                DialogParameters parameters = new()
                {
                    { "Src", croppedCanvasObjectUrl }
                };
                DialogOptions dialogOptions = new()
                {
                    CloseButton = true,
                    MaxWidth = MaxWidth.Medium,
                    FullWidth = true,
                    BackdropClick = true
                };
                await _dialogService!.ShowAsync<Shared.CroppedCanvasDialog>("CroppedCanvasDialog", parameters, dialogOptions);
            }
            catch (ImageProcessingException ex)
            {
                await JSRuntime!.InvokeVoidAsync("console.log", ex.ToString());
            }
        }

        public async Task InputFileChange(InputFileChangeEventArgs inputFileChangeEventArgs)
        {
            IBrowserFile? imageFile = inputFileChangeEventArgs.File;
            if (imageFile != null)
            {
                string oldSrc = Src;

                // Zero-copy background Object URL import (falls back to chunked streaming when ElementReference is unavailable).
                using ImageReceiver imageReceiver = inputFile?.Element is ElementReference inputElement
                    ? await UrlImageInterop.GetImageFromInputElementInBackgroundAsync(inputElement)
                    : await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(imageFile, maxAllowedSize: imageFile.Size);

                try
                {
                    Src = await imageReceiver.GetObjectUrlAsync();
                    IsErrorLoadImage = false;
                    cropperComponent?.Destroy();
                    await UrlImageInterop.RevokeObjectUrlAsync(oldSrc);
                }
                catch (ImageProcessingException ex)
                {
                    IsErrorLoadImage = true;
                    await JSRuntime!.InvokeVoidAsync("console.log", ex.ToString());
                }
            }
        }

        private void Destroy()
        {
            cropperComponent?.Destroy();
            _ = UrlImageInterop.RevokeObjectUrlAsync(Src);
        }

        public async ValueTask DisposeAsync()
        {
            cropperComponent?.Destroy();
            await UrlImageInterop.RevokeObjectUrlAsync(Src);
            if (cropperComponent != null)
            {
                await cropperComponent.DisposeAsync();
            }
        }
    }
}
