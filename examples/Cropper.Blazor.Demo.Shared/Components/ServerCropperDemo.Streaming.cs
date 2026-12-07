using System.Diagnostics;
using System.Text;
using Cropper.Blazor.Components;
using Cropper.Blazor.Demo.Shared.Streams;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;

namespace Cropper.Blazor.Demo.Shared.Components
{
    public partial class ServerCropperDemo
    {
        public async Task GetCroppedCanvasObjectUrlAsync(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            BeginOperation("object-url", "Cropped canvas");

            Stopwatch stopwatch = Stopwatch.StartNew();
            using ImageReceiver imageReceiver = await CropperComponentRef!.GetCroppedCanvasObjectUrlInBackgroundAsync(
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
                LastDetectedFormat = LastValidImageHeader ? "Blob URL" : string.Empty;
                OperationStatus = "success";

                await TryRevokeObjectUrlAsync(oldPreview);
                await InvokeAsync(StateHasChanged);
                await OpenPreviewDialogAsync(croppedCanvasObjectUrl);
            }
            catch (ImageProcessingException ex)
            {
                await RecordOperationErrorAsync(stopwatch, ex);
                await InvokeAsync(StateHasChanged);
            }
        }

        public async Task GetCroppedCanvasSmartChunksAsync(
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            int? maximumReceiveChunkSize,
            string mode)
        {
            BeginOperation(mode, "Cropped canvas", resetTransferMetrics: true);

            Stopwatch stopwatch = Stopwatch.StartNew();
            using ImageReceiver imageReceiver = await CropperComponentRef!.GetCroppedCanvasDataInBackgroundAsync(
                getCroppedCanvasOptions,
                type: CropMimeType,
                number: 1f,
                maximumReceiveChunkSize: maximumReceiveChunkSize);

            try
            {
                using IncrementalHashSinkStream sink = new();
                string previewObjectUrl = await ReceiveChunksAndCreatePreviewAsync(imageReceiver, sink);

                await CompleteChunkedTransferAsync(stopwatch, sink, sink.TotalBytes, previewObjectUrl);
            }
            catch (Exception ex)
            {
                await RecordOperationErrorAsync(stopwatch, ex);
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
            }
        }

        public async Task StreamSelectedFileInSmartChunksAsync(int? maximumReceiveChunkSize, string mode)
        {
            BeginOperation(
                mode,
                HasSelectedZeroCopyFile ? "Selected file" : "Cropped canvas fallback",
                resetTransferMetrics: true);

            if (InputFileRef?.Element is not ElementReference inputElement)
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
                string previewObjectUrl;

                if (HasSelectedZeroCopyFile)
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

                    using ImageReceiver previewReceiver = await UrlImageInterop.GetImageFromInputElementInBackgroundAsync(inputElement);
                    previewObjectUrl = await previewReceiver.GetObjectUrlAsync();
                }
                else
                {
                    using ImageReceiver receiver = await CropperComponentRef!.GetCroppedCanvasDataInBackgroundAsync(
                        CreateExportOptions(),
                        type: CropMimeType,
                        number: 1f,
                        maximumReceiveChunkSize: effectiveChunkLimit);

                    previewObjectUrl = await ReceiveChunksAndCreatePreviewAsync(receiver, sink);
                    totalBytes = sink.TotalBytes;
                }

                await CompleteChunkedTransferAsync(stopwatch, sink, totalBytes, previewObjectUrl);
            }
            catch (Exception ex)
            {
                await RecordOperationErrorAsync(stopwatch, ex);
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
            }
        }

        public async Task InputFileChange(InputFileChangeEventArgs inputFileChangeEventArgs)
        {
            IBrowserFile? imageFile = inputFileChangeEventArgs.File;
            if (imageFile is not null)
            {
                HasSelectedZeroCopyFile = true;
                await LoadImportedImageAsync(imageFile, useZeroCopyInput: true);
            }
        }

        public async Task StreamedInputFileChange(InputFileChangeEventArgs inputFileChangeEventArgs)
        {
            IBrowserFile? imageFile = inputFileChangeEventArgs.File;
            if (imageFile is not null)
            {
                await LoadImportedImageAsync(imageFile, useZeroCopyInput: false);
            }
        }

        private async Task LoadImportedImageAsync(IBrowserFile imageFile, bool useZeroCopyInput)
        {
            BeginOperation(useZeroCopyInput ? "import-zero-copy" : "import-stream", imageFile.Name);
            IsCropperReady = false;
            StateHasChanged();

            Stopwatch stopwatch = Stopwatch.StartNew();
            string oldSrc = Src;

            using ImageReceiver imageReceiver = useZeroCopyInput && InputFileRef?.Element is ElementReference inputElement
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
                LastDetectedFormat = LastValidImageHeader ? "Blob URL" : string.Empty;
                OperationStatus = "success";

                if (CropperComponentRef is not null)
                {
                    await CropperComponentRef.DestroyAsync();
                }

                await TryRevokeObjectUrlAsync(oldSrc);
            }
            catch (Exception ex)
            {
                await RecordOperationErrorAsync(stopwatch, ex, setErrorLoadImage: true);
            }
            finally
            {
                await InvokeAsync(StateHasChanged);
            }
        }

        private void BeginOperation(string mode, string transferSource, bool resetTransferMetrics = false)
        {
            OperationStatus = "working";
            OperationMode = mode;
            LastError = string.Empty;
            LastSha256 = string.Empty;
            LastDetectedFormat = string.Empty;
            LastTransferSource = transferSource;

            if (resetTransferMetrics)
            {
                LastTotalBytes = 0;
                LastChunkCount = 0;
                LastMaxChunkBytes = 0;
                LastValidImageHeader = false;
            }

            StateHasChanged();
        }

        private async Task<string> ReceiveChunksAndCreatePreviewAsync(ImageReceiver receiver, IncrementalHashSinkStream sink)
        {
            using MemoryStream previewStream = new();
            await foreach (byte[] chunk in receiver.GetImageStreamAsync())
            {
                sink.Write(chunk, 0, chunk.Length);
                await previewStream.WriteAsync(chunk, 0, chunk.Length);
            }

            if (receiver.ImageProcessingException is not null)
            {
                throw receiver.ImageProcessingException;
            }

            previewStream.Position = 0;

            using ImageReceiver previewReceiver = await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(
                previewStream,
                leaveOpen: true);

            return await previewReceiver.GetObjectUrlAsync();
        }

        private async Task CompleteChunkedTransferAsync(
            Stopwatch stopwatch,
            IncrementalHashSinkStream sink,
            long totalBytes,
            string previewObjectUrl)
        {
            stopwatch.Stop();

            string detectedFormat = DetectImageHeaderFormat(sink.Header, sink.HeaderLength);
            string oldPreview = LastCroppedPreviewSrc;

            LastCroppedPreviewSrc = previewObjectUrl;
            LastTotalBytes = totalBytes;
            LastChunkCount = sink.ChunkCount;
            LastMaxChunkBytes = sink.MaxChunkBytes;
            LastElapsedMs = stopwatch.ElapsedMilliseconds;
            LastSha256 = sink.GetSha256Hex();
            LastDetectedFormat = detectedFormat;
            LastValidImageHeader = !string.IsNullOrEmpty(detectedFormat);
            OperationStatus = "success";

            await TryRevokeObjectUrlAsync(oldPreview);
        }

        private async Task RecordOperationErrorAsync(Stopwatch stopwatch, Exception ex, bool setErrorLoadImage = false)
        {
            stopwatch.Stop();
            LastElapsedMs = stopwatch.ElapsedMilliseconds;
            if (setErrorLoadImage)
            {
                IsErrorLoadImage = true;
            }

            LastError = ex.Message;
            OperationStatus = "error";
            await SafeConsoleLogAsync(ex.ToString());
        }
    }
}

