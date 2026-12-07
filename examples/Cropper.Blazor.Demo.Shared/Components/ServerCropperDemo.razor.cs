using Cropper.Blazor.Components;
using Cropper.Blazor.Demo.Shared.Shared;
using Cropper.Blazor.Events;
using Cropper.Blazor.Events.CropEndEvent;
using Cropper.Blazor.Events.CropEvent;
using Cropper.Blazor.Events.CropMoveEvent;
using Cropper.Blazor.Events.CropReadyEvent;
using Cropper.Blazor.Events.CropStartEvent;
using Cropper.Blazor.Events.ZoomEvent;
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

        private readonly string _errorLoadImageSrc = "not-found-image.jpg";

        private CropperComponent? CropperComponentRef = null!;
        private InputFile? InputFileRef;
        private Options OptionsConfig = null!;

        private string Src = "https://fengyuanchen.github.io/cropperjs/images/picture.jpg";
        private string LastCroppedPreviewSrc = string.Empty;
        private string OperationStatus = "ready";
        private string OperationMode = "none";
        private long LastTotalBytes;
        private int LastChunkCount;
        private int LastMaxChunkBytes;
        private long LastElapsedMs;
        private string LastSha256 = string.Empty;
        private string LastDetectedFormat = string.Empty;
        private string LastTransferSource = string.Empty;
        private bool LastValidImageHeader;
        private bool IsInteractiveReady;
        private bool IsCropperReady;
        private string LastError = string.Empty;
        private int CustomChunkSize = 16 * 1024;
        private decimal? CropWidth;
        private decimal? CropHeight;
        private string CropMimeType = "image/png";
        private bool HasSelectedZeroCopyFile;
        private int DisposedState;

        private bool IsErrorLoadImage { get; set; }

        public Dictionary<string, object> InputAttributes { get; set; } =
            new Dictionary<string, object>()
            {
                { "loading", "lazy" },
                { "crossorigin", "anonymous" },
                { "test-Attribute", "123-test" }
            };

        protected override void OnInitialized()
        {
            OptionsConfig = new Options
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
            CropMimeType = string.IsNullOrWhiteSpace(value) ? "image/png" : value;
        }

        private void OnCustomChunkSizeChanged(ChangeEventArgs args)
        {
            if (int.TryParse(args.Value?.ToString(), out int parsed) && parsed > 0)
            {
                CustomChunkSize = parsed;
            }
        }

        private GetCroppedCanvasOptions CreateExportOptions() => new()
        {
            Width = CropWidth,
            Height = CropHeight,
            MaxWidth = 4096,
            MaxHeight = 4096
        };

        private string GetOperationModeLabel() => OperationMode switch
        {
            "object-url" => "Zero-Copy Object URL",
            "smart-chunks" => "Cropped Chunks (Smart)",
            "custom-chunks" => "Cropped Chunks (Custom)",
            "file-smart-chunks" => "File Chunks (Smart)",
            "file-custom-chunks" => "File Chunks (Custom)",
            "import-zero-copy" => "Import Image (Zero-Copy)",
            "import-stream" => "Import Image (Streamed)",
            _ => "Idle"
        };

        private static string FormatBytes(long bytes)
        {
            if (bytes >= 1024 * 1024)
            {
                return $"{bytes / (1024d * 1024d):F2} MB";
            }

            if (bytes >= 1024)
            {
                return $"{bytes / 1024d:F1} KB";
            }

            return $"{bytes} B";
        }

        private static string DetectImageHeaderFormat(byte[] header, int length)
        {
            if (length >= 4 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47)
            {
                return "PNG";
            }

            if (length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            {
                return "JPEG";
            }

            if (length >= 2 && header[0] == 0x42 && header[1] == 0x4D)
            {
                return "BMP";
            }

            if (length >= 4 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46)
            {
                return "WebP";
            }

            return string.Empty;
        }

        private async Task SafeConsoleLogAsync(string message)
        {
            if (JSRuntime is null)
            {
                return;
            }

            try
            {
                await JSRuntime.InvokeVoidAsync("console.log", message);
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

        public void OnCropEvent(JSEventData<CropEvent> cropEvent)
        {
        }

        public void OnCropEndEvent(JSEventData<CropEndEvent> cropEndEvent)
        {
            _ = SafeConsoleLogAsync($"CropEndEvent, {cropEndEvent.Detail?.ActionEvent}");
        }

        public void OnCropStartEvent(JSEventData<CropStartEvent> cropStartEvent)
        {
            _ = SafeConsoleLogAsync($"CropStartEvent, {cropStartEvent.Detail?.ActionEvent}");
        }

        public void OnZoomEvent(JSEventData<ZoomEvent> zoomEvent)
        {
            _ = SafeConsoleLogAsync($"ZoomEvent, OldRatio: {zoomEvent.Detail?.OldRatio}, Ratio: {zoomEvent.Detail?.Ratio}");
        }

        public void OnCropMoveEvent(JSEventData<CropMoveEvent> cropMoveEvent)
        {
            _ = SafeConsoleLogAsync($"CropMoveEvent, {cropMoveEvent.Detail?.ActionEvent}");
        }

        public void OnCropReadyEvent(JSEventData<CropReadyEvent> cropReadyEvent)
        {
            _ = InvokeAsync(async () =>
            {
                IsCropperReady = true;
                StateHasChanged();
                await SafeConsoleLogAsync("Cropper Is Ready");
            });
        }

        public void OnLoadImageEvent()
        {
            _ = SafeConsoleLogAsync("Image Is loaded");
        }

        public void OnErrorLoadImageEvent(ErrorEventArgs errorEventArgs)
        {
            IsErrorLoadImage = true;
            IsCropperReady = false;
            _ = InvokeAsync(async () =>
            {
                await DestroyAsync();
                StateHasChanged();
            });
        }

        private Task OpenPreviewDialogAsync(string imageSrc)
        {
            if (string.IsNullOrEmpty(imageSrc))
            {
                return Task.CompletedTask;
            }

            DialogParameters parameters = new()
            {
                { "Src", imageSrc }
            };
            DialogOptions dialogOptions = new()
            {
                CloseButton = true,
                MaxWidth = MaxWidth.Medium,
                FullWidth = true,
#if NET8_0_OR_GREATER
                BackdropClick = true
#else
                DisableBackdropClick = false
#endif
            };

            return DialogService.ShowAsync<CroppedCanvasDialog>("CroppedCanvasDialog", parameters, dialogOptions);
        }

        private async Task DestroyAsync()
        {
            if (CropperComponentRef is not null)
            {
                await CropperComponentRef.DestroyAsync();
            }

            await TryRevokeObjectUrlAsync(Src);
        }

        private async ValueTask TryRevokeObjectUrlAsync(string? url)
        {
            if (string.IsNullOrEmpty(url))
            {
                return;
            }

            try
            {
                await UrlImageInterop.RevokeObjectUrlAsync(url);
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

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref DisposedState, 1) != 0)
            {
                return;
            }

            await TryRevokeObjectUrlAsync(Src);
            await TryRevokeObjectUrlAsync(LastCroppedPreviewSrc);
            GC.SuppressFinalize(this);
        }
    }
}
