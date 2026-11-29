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

namespace Cropper.MVC.With.Blazor.Server.Net7.Pages.Blazor
{
    public partial class Index : IAsyncDisposable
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

        public async void OnCropEndEvent(JSEventData<CropEndEvent> cropEndEvent)
        {
            await JSRuntime!.InvokeVoidAsync("console.log", $"CropEndEvent, {cropEndEvent.Detail?.ActionEvent}");
        }

        public async void OnCropStartEvent(JSEventData<CropStartEvent> cropStartEvent)
        {
            await JSRuntime!.InvokeVoidAsync("console.log", $"CropStartEvent, {cropStartEvent.Detail?.ActionEvent}");
        }

        public async void OnZoomEvent(JSEventData<ZoomEvent> zoomEvent)
        {
            await JSRuntime!.InvokeVoidAsync("console.log", $"ZoomEvent, OldRatio: {zoomEvent.Detail?.OldRatio}, Ratio: {zoomEvent.Detail?.Ratio}");
        }

        public async void OnCropMoveEvent(JSEventData<CropMoveEvent> cropMoveEvent)
        {
            await JSRuntime!.InvokeVoidAsync("console.log", $"CropMoveEvent, {cropMoveEvent.Detail?.ActionEvent}");
        }

        public async void OnCropReadyEvent(JSEventData<CropReadyEvent> cropReadyEvent)
        {
            await JSRuntime!.InvokeVoidAsync("console.log", "Cropper Is Ready");
        }

        public async void OnLoadImageEvent()
        {
            await JSRuntime!.InvokeVoidAsync("console.log", "Image Is loaded");
        }

        public void OnErrorLoadImageEvent(ErrorEventArgs errorEventArgs)
        {
            IsErrorLoadImage = true;
            Destroy();
            StateHasChanged();
        }

        public async Task GetCroppedCanvasDataURL(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            // Zero-copy, non-blocking Object URL export (safe even under Blazor Server's default 32 KB SignalR limit).
            ImageReceiver imageReceiver = await cropperComponent!.GetCroppedCanvasObjectUrlInBackgroundAsync(
                getCroppedCanvasOptions);

            try
            {
                using MemoryStream urlStream = await imageReceiver.GetImageChunkStreamAsync();
                string croppedCanvasObjectUrl = Encoding.UTF8.GetString(urlStream.ToArray());

                DialogParameters parameters = new()
                {
                    { "Src", croppedCanvasObjectUrl }
                };
                DialogOptions dialogOptions = new()
                {
                    CloseButton = true,
                    MaxWidth = MaxWidth.Medium,
                    FullWidth = true,
                    DisableBackdropClick = true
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
                ImageReceiver imageReceiver = inputFile?.Element is ElementReference inputElement
                    ? await UrlImageInterop.GetImageFromInputElementInBackgroundAsync(inputElement)
                    : await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(imageFile, maxAllowedSize: imageFile.Size);

                try
                {
                    using MemoryStream urlStream = await imageReceiver.GetImageChunkStreamAsync();
                    Src = Encoding.UTF8.GetString(urlStream.ToArray());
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
