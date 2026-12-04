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
        private int CustomChunkSize = 16 * 1024;
        private decimal? CropWidth;
        private decimal? CropHeight;
        private string CropMimeType = "image/png";
        private bool IsErrorLoadImage { get; set; }
        private bool _hasSelectedZeroCopyFile;
        private readonly string _errorLoadImageSrc = "not-found-image.jpg";

        public Dictionary<string, object> InputAttributes { get; set; } =
            new Dictionary<string, object>()
            {
                { "loading", "lazy" },
                { "crossorigin", "anonymous" },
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
            using ImageReceiver imageReceiver = await cropperComponent!.GetCroppedCanvasObjectUrlInBackgroundAsync(
                getCroppedCanvasOptions,
                type: CropMimeType);

            try
            {
                string croppedCanvasObjectUrl = await imageReceiver.GetObjectUrlAsync();
                stopwatch.Stop();

                int urlByteCount = Encoding.UTF8.GetByteCount(croppedCanvasObjectUrl);
                string oldPreview = LastCroppedPreviewSrc;
                LastCroppedPreviewSrc = croppedCanvasObjectUrl;
                LastTotalBytes = urlByteCount;
                LastChunkCount = 1;
                LastMaxChunkBytes = urlByteCount;
                LastElapsedMs = stopwatch.ElapsedMilliseconds;
                LastValidImageHeader = croppedCanvasObjectUrl.StartsWith("blob:", StringComparison.OrdinalIgnoreCase);
                OperationStatus = "success";

                await UrlImageInterop.RevokeObjectUrlAsync(oldPreview);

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
                    DisableBackdropClick = false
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
            using ImageReceiver imageReceiver = await cropperComponent!.GetCroppedCanvasDataInBackgroundAsync(
                getCroppedCanvasOptions,
                type: CropMimeType,
                number: 1f,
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

                using ImageReceiver previewReceiver = await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(
                    assembledStream,
                    leaveOpen: true);

                string previewObjectUrl = await previewReceiver.GetObjectUrlAsync();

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

            try
            {
                using IncrementalHashSinkStream sink = new();
                long totalBytes;

                if (_hasSelectedZeroCopyFile)
                {
                    using ImageReceiver receiver = new();
                    using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

                    await CropperJsInterop.TryLoadModuleAsync();
                    await JSRuntime!.InvokeVoidAsync(
                        "window.cropperUrlImageHelper.readInputFileInChunks",
                        inputElement,
                        receiverRef,
                        0,
                        effectiveChunkLimit);

                    totalBytes = await receiver.CopyToAsync(sink);
                }
                else
                {
                    using ImageReceiver receiver = await cropperComponent!.GetCroppedCanvasDataInBackgroundAsync(
                        CreateExportOptions(),
                        type: CropMimeType,
                        number: 1f,
                        maximumReceiveChunkSize: effectiveChunkLimit);

                    totalBytes = await receiver.CopyToAsync(sink);
                }

                stopwatch.Stop();

                byte[] header = sink.Header;
                int headerFilled = sink.HeaderLength;
                bool isBmp = headerFilled >= 2 && header[0] == 0x42 && header[1] == 0x4D;
                bool isJpeg = headerFilled >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
                bool isPng = headerFilled >= 4 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;

                LastTotalBytes = totalBytes;
                LastChunkCount = sink.ChunkCount;
                LastMaxChunkBytes = sink.MaxChunkBytes;
                LastElapsedMs = stopwatch.ElapsedMilliseconds;
                LastSha256 = sink.GetSha256Hex();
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
                _hasSelectedZeroCopyFile = true;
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

            using ImageReceiver imageReceiver = useZeroCopyInput && inputFile?.Element is ElementReference inputElement
                ? await UrlImageInterop.GetImageFromInputElementInBackgroundAsync(inputElement)
                : await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(
                    imageFile,
                    maxAllowedSize: Math.Max(imageFile.Size, 512000L));

            try
            {
                Src = await imageReceiver.GetObjectUrlAsync();
                stopwatch.Stop();

                IsErrorLoadImage = false;
                LastTotalBytes = imageFile.Size;
                LastChunkCount = 1;
                LastMaxChunkBytes = Encoding.UTF8.GetByteCount(Src);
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
            await UrlImageInterop.RevokeObjectUrlAsync(Src);
            await UrlImageInterop.RevokeObjectUrlAsync(LastCroppedPreviewSrc);
        }

        private sealed class IncrementalHashSinkStream : Stream
        {
            private readonly IncrementalHash _sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

            public byte[] Header { get; } = new byte[4];
            public int HeaderLength { get; private set; }
            public int ChunkCount { get; private set; }
            public int MaxChunkBytes { get; private set; }
            public long TotalBytes { get; private set; }

            public string GetSha256Hex() => Convert.ToHexString(_sha256.GetHashAndReset());

            public override bool CanRead => false;
            public override bool CanSeek => false;
            public override bool CanWrite => true;
            public override long Length => TotalBytes;
            public override long Position { get => TotalBytes; set => throw new NotSupportedException(); }

            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count)
            {
                RecordChunk(buffer, offset, count);
            }

            public override Task WriteAsync(byte[] buffer, int offset, int count, System.Threading.CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                RecordChunk(buffer, offset, count);
                return Task.CompletedTask;
            }

            public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, System.Threading.CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                ChunkCount++;
                TotalBytes += buffer.Length;
                if (buffer.Length > MaxChunkBytes)
                {
                    MaxChunkBytes = buffer.Length;
                }

                if (HeaderLength < Header.Length)
                {
                    int toCopy = Math.Min(Header.Length - HeaderLength, buffer.Length);
                    buffer.Span.Slice(0, toCopy).CopyTo(Header.AsSpan(HeaderLength));
                    HeaderLength += toCopy;
                }

                _sha256.AppendData(buffer.Span);
                return ValueTask.CompletedTask;
            }

            private void RecordChunk(byte[] buffer, int offset, int count)
            {
                ChunkCount++;
                TotalBytes += count;
                if (count > MaxChunkBytes)
                {
                    MaxChunkBytes = count;
                }

                if (HeaderLength < Header.Length)
                {
                    int toCopy = Math.Min(Header.Length - HeaderLength, count);
                    Buffer.BlockCopy(buffer, offset, Header, HeaderLength, toCopy);
                    HeaderLength += toCopy;
                }

                _sha256.AppendData(buffer, offset, count);
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _sha256.Dispose();
                }

                base.Dispose(disposing);
            }
        }
    }
}
