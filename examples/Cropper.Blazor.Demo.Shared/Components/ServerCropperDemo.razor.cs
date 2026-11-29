using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Demo.Shared.Shared;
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

namespace Cropper.Blazor.Demo.Shared.Components
{
    public partial class ServerCropperDemo : IAsyncDisposable
    {
        [Inject] private IJSRuntime? JSRuntime { get; set; }
        [Inject] private IUrlImageInterop UrlImageInterop { get; set; } = null!;
        [Inject] private ICropperJsInterop CropperJsInterop { get; set; } = null!;
        [Inject] private IDialogService DialogService { get; set; } = null!;
        [Inject] private NavigationManager NavigationManager { get; set; } = null!;

        private CropperComponent? cropperComponent = null!;
        private InputFile? inputFile;
        private Options options = null!;
        private decimal? scaleX;
        private decimal? scaleY;

        private string Src = "https://fengyuanchen.github.io/cropperjs/images/picture.jpg";
        private string LastCroppedPreviewSrc = string.Empty;
        private string OperationStatus = "ready";
        private string OperationMode = "none";
        private long LastTotalBytes;
        private int LastChunkCount;
        private int LastMaxChunkBytes;
        private long LastElapsedMs;
        private string LastSha256 = string.Empty;
        private bool LastValidImageHeader;
        private bool IsInteractiveReady;
        private bool IsCropperReady;
        private string LastError = string.Empty;
        private int CustomChunkSize = 512 * 1024;
        private decimal? CropWidth;
        private decimal? CropHeight;
        private string CropMimeType = "image/jpeg";
        private bool IsErrorLoadImage { get; set; }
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

            Uri uri = NavigationManager.ToAbsoluteUri(NavigationManager.Uri);
            string query = uri.Query;
            if (!string.IsNullOrEmpty(query))
            {
                foreach (string pair in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] parts = pair.Split('=', 2);
                    if (parts.Length == 2
                        && string.Equals(parts[0], "chunkSize", StringComparison.OrdinalIgnoreCase)
                        && int.TryParse(parts[1], out int parsedChunkSize)
                        && parsedChunkSize > 0)
                    {
                        CustomChunkSize = parsedChunkSize;
                    }
                }
            }
        }

        protected override void OnAfterRender(bool firstRender)
        {
            if (firstRender && !IsInteractiveReady)
            {
                IsInteractiveReady = true;
                StateHasChanged();
            }
        }

        private void OnCropWidthChanged(ChangeEventArgs args)
        {
            CropWidth = decimal.TryParse(args.Value?.ToString(), out decimal parsed) && parsed > 0 ? parsed : null;
        }

        private void OnCropHeightChanged(ChangeEventArgs args)
        {
            CropHeight = decimal.TryParse(args.Value?.ToString(), out decimal parsed) && parsed > 0 ? parsed : null;
        }

        private void OnCropFormatChanged(ChangeEventArgs args)
        {
            string? value = args.Value?.ToString();
            CropMimeType = string.IsNullOrWhiteSpace(value) ? "image/jpeg" : value;
        }

        private GetCroppedCanvasOptions CreateExportOptions() => new()
        {
            Width = CropWidth,
            Height = CropHeight,
            MaxWidth = 4096,
            MaxHeight = 4096
        };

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
            IsCropperReady = true;
            await InvokeAsync(StateHasChanged);
            await JSRuntime!.InvokeVoidAsync("console.log", "Cropper Is Ready");
        }

        public async void OnLoadImageEvent()
        {
            await JSRuntime!.InvokeVoidAsync("console.log", "Image Is loaded");
        }

        public void OnErrorLoadImageEvent(ErrorEventArgs errorEventArgs)
        {
            IsErrorLoadImage = true;
            IsCropperReady = false;
            Destroy();
            StateHasChanged();
        }

        public async Task GetCroppedCanvasDataURL(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            OperationStatus = "working";
            OperationMode = "object-url";
            LastError = string.Empty;
            LastSha256 = string.Empty;
            StateHasChanged();

            Stopwatch stopwatch = Stopwatch.StartNew();
            ImageReceiver imageReceiver = await cropperComponent!.GetCroppedCanvasObjectUrlInBackgroundAsync(
                getCroppedCanvasOptions,
                type: CropMimeType);

            try
            {
                using MemoryStream urlStream = await imageReceiver.GetImageChunkStreamAsync();
                string croppedCanvasObjectUrl = Encoding.UTF8.GetString(urlStream.ToArray());
                stopwatch.Stop();

                string oldPreview = LastCroppedPreviewSrc;
                LastCroppedPreviewSrc = croppedCanvasObjectUrl;
                LastTotalBytes = urlStream.Length;
                LastChunkCount = 1;
                LastMaxChunkBytes = (int)urlStream.Length;
                LastElapsedMs = stopwatch.ElapsedMilliseconds;
                LastValidImageHeader = croppedCanvasObjectUrl.StartsWith("blob:", StringComparison.OrdinalIgnoreCase);
                OperationStatus = "success";

                if (!string.IsNullOrEmpty(oldPreview))
                {
                    await UrlImageInterop.RevokeObjectUrlAsync(oldPreview);
                }

                await InvokeAsync(StateHasChanged);

                DialogParameters parameters = new()
                {
                    { "Src", croppedCanvasObjectUrl }
                };
                DialogOptions dialogOptions = new()
                {
                    CloseButton = true,
                    MaxWidth = MaxWidth.Medium,
                    FullWidth = true,
#if NET8_0_OR_GREATER
                    BackdropClick = true
#else
                    DisableBackdropClick = true
#endif
                };
                await DialogService.ShowAsync<CroppedCanvasDialog>("CroppedCanvasDialog", parameters, dialogOptions);
            }
            catch (ImageProcessingException ex)
            {
                stopwatch.Stop();
                LastElapsedMs = stopwatch.ElapsedMilliseconds;
                LastError = ex.Message;
                OperationStatus = "error";
                await InvokeAsync(StateHasChanged);
                await JSRuntime!.InvokeVoidAsync("console.log", ex.ToString());
            }
        }

        public async Task GetCroppedCanvasSmartChunksAsync(
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            int? maximumReceiveChunkSize,
            string mode)
        {
            OperationStatus = "working";
            OperationMode = mode;
            LastError = string.Empty;
            LastTotalBytes = 0;
            LastChunkCount = 0;
            LastMaxChunkBytes = 0;
            LastSha256 = string.Empty;
            LastValidImageHeader = false;
            StateHasChanged();

            Stopwatch stopwatch = Stopwatch.StartNew();
            ImageReceiver imageReceiver = await cropperComponent!.GetCroppedCanvasDataInBackgroundAsync(
                getCroppedCanvasOptions,
                type: CropMimeType,
                number: 0.92f,
                maximumReceiveChunkSize: maximumReceiveChunkSize);

            try
            {
                using MemoryStream assembledStream = new();
                using IncrementalHash sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                int chunkCount = 0;
                int maxChunkBytes = 0;

                await foreach (byte[] chunk in imageReceiver.GetImageStreamAsync())
                {
                    chunkCount++;
                    if (chunk.Length > maxChunkBytes)
                    {
                        maxChunkBytes = chunk.Length;
                    }

                    sha256.AppendData(chunk);
                    await assembledStream.WriteAsync(chunk, 0, chunk.Length);
                }

                if (imageReceiver.ImageProcessingException is not null)
                {
                    throw imageReceiver.ImageProcessingException;
                }

                assembledStream.Position = 0;
                byte[] header = new byte[Math.Min(4, assembledStream.Length)];
                _ = await assembledStream.ReadAsync(header, 0, header.Length);
                assembledStream.Position = 0;

                bool isJpeg = header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
                bool isPng = header.Length >= 4 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;

                ImageReceiver previewReceiver = await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(
                    assembledStream,
                    leaveOpen: true);

                using MemoryStream previewUrlStream = await previewReceiver.GetImageChunkStreamAsync();
                string previewObjectUrl = Encoding.UTF8.GetString(previewUrlStream.ToArray());

                stopwatch.Stop();

                string oldPreview = LastCroppedPreviewSrc;
                LastCroppedPreviewSrc = previewObjectUrl;
                LastTotalBytes = assembledStream.Length;
                LastChunkCount = chunkCount;
                LastMaxChunkBytes = maxChunkBytes;
                LastElapsedMs = stopwatch.ElapsedMilliseconds;
                LastSha256 = Convert.ToHexString(sha256.GetHashAndReset());
                LastValidImageHeader = isJpeg || isPng;
                OperationStatus = "success";

                if (!string.IsNullOrEmpty(oldPreview))
                {
                    await UrlImageInterop.RevokeObjectUrlAsync(oldPreview);
                }
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                LastElapsedMs = stopwatch.ElapsedMilliseconds;
                LastError = ex.Message;
                OperationStatus = "error";
                await JSRuntime!.InvokeVoidAsync("console.log", ex.ToString());
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
            }
        }

        public async Task StreamSelectedFileInSmartChunksAsync(int? maximumReceiveChunkSize, string mode)
        {
            OperationStatus = "working";
            OperationMode = mode;
            LastError = string.Empty;
            LastTotalBytes = 0;
            LastChunkCount = 0;
            LastMaxChunkBytes = 0;
            LastSha256 = string.Empty;
            LastValidImageHeader = false;
            StateHasChanged();

            if (inputFile?.Element is not ElementReference inputElement)
            {
                LastError = "File input element reference is not available.";
                OperationStatus = "error";
                await InvokeAsync(StateHasChanged);
                return;
            }

            int? effectiveChunkLimit = maximumReceiveChunkSize
                ?? (CropperJsInterop.IsBlazorServer ? 30 * 1024 : null);

            Stopwatch stopwatch = Stopwatch.StartNew();
            ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            try
            {
                await CropperJsInterop.TryLoadModuleAsync();
                await JSRuntime!.InvokeVoidAsync(
                    "cropperDemoStreamFileInChunks",
                    inputElement,
                    receiverRef,
                    effectiveChunkLimit);

                using IncrementalHash sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                long totalBytes = 0;
                int chunkCount = 0;
                int maxChunkBytes = 0;
                byte[] header = new byte[4];
                int headerFilled = 0;

                await foreach (byte[] chunk in receiver.GetImageStreamAsync())
                {
                    chunkCount++;
                    totalBytes += chunk.Length;
                    if (chunk.Length > maxChunkBytes)
                    {
                        maxChunkBytes = chunk.Length;
                    }

                    if (headerFilled < header.Length)
                    {
                        int toCopy = Math.Min(header.Length - headerFilled, chunk.Length);
                        Buffer.BlockCopy(chunk, 0, header, headerFilled, toCopy);
                        headerFilled += toCopy;
                    }

                    sha256.AppendData(chunk);
                }

                if (receiver.ImageProcessingException is not null)
                {
                    throw receiver.ImageProcessingException;
                }

                stopwatch.Stop();

                bool isBmp = headerFilled >= 2 && header[0] == 0x42 && header[1] == 0x4D;
                bool isJpeg = headerFilled >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
                bool isPng = headerFilled >= 4 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;

                LastTotalBytes = totalBytes;
                LastChunkCount = chunkCount;
                LastMaxChunkBytes = maxChunkBytes;
                LastElapsedMs = stopwatch.ElapsedMilliseconds;
                LastSha256 = Convert.ToHexString(sha256.GetHashAndReset());
                LastValidImageHeader = isBmp || isJpeg || isPng;
                OperationStatus = "success";
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                LastElapsedMs = stopwatch.ElapsedMilliseconds;
                LastError = ex.Message;
                OperationStatus = "error";
                await JSRuntime!.InvokeVoidAsync("console.log", ex.ToString());
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
            }
        }

        public async Task InputFileChange(InputFileChangeEventArgs inputFileChangeEventArgs)
        {
            IBrowserFile? imageFile = inputFileChangeEventArgs.File;
            if (imageFile != null)
            {
                await LoadImportedImageAsync(imageFile, useZeroCopyInput: true);
            }
        }

        public async Task StreamedInputFileChange(InputFileChangeEventArgs inputFileChangeEventArgs)
        {
            IBrowserFile? imageFile = inputFileChangeEventArgs.File;
            if (imageFile != null)
            {
                await LoadImportedImageAsync(imageFile, useZeroCopyInput: false);
            }
        }

        private async Task LoadImportedImageAsync(IBrowserFile imageFile, bool useZeroCopyInput)
        {
            OperationStatus = "working";
            OperationMode = useZeroCopyInput ? "import-zero-copy" : "import-stream";
            LastError = string.Empty;
            LastSha256 = string.Empty;
            IsCropperReady = false;
            StateHasChanged();

            Stopwatch stopwatch = Stopwatch.StartNew();
            string oldSrc = Src;

            ImageReceiver imageReceiver = useZeroCopyInput && inputFile?.Element is ElementReference inputElement
                ? await UrlImageInterop.GetImageFromInputElementInBackgroundAsync(inputElement)
                : await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(
                    imageFile,
                    maxAllowedSize: Math.Max(imageFile.Size, 512000L));

            try
            {
                using MemoryStream urlStream = await imageReceiver.GetImageChunkStreamAsync();
                Src = Encoding.UTF8.GetString(urlStream.ToArray());
                stopwatch.Stop();

                IsErrorLoadImage = false;
                LastTotalBytes = imageFile.Size;
                LastChunkCount = 1;
                LastMaxChunkBytes = (int)urlStream.Length;
                LastElapsedMs = stopwatch.ElapsedMilliseconds;
                LastValidImageHeader = Src.StartsWith("blob:", StringComparison.OrdinalIgnoreCase);
                OperationStatus = "success";

                cropperComponent?.Destroy();
                await UrlImageInterop.RevokeObjectUrlAsync(oldSrc);
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                LastElapsedMs = stopwatch.ElapsedMilliseconds;
                IsErrorLoadImage = true;
                LastError = ex.Message;
                OperationStatus = "error";
                await JSRuntime!.InvokeVoidAsync("console.log", ex.ToString());
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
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
            await UrlImageInterop.RevokeObjectUrlAsync(LastCroppedPreviewSrc);
            if (cropperComponent != null)
            {
                await cropperComponent.DisposeAsync();
            }
        }
    }
}
