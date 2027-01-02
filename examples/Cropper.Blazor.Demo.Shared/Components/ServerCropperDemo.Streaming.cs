using System.Diagnostics;
using System.Text;
using Cropper.Blazor.Components;
using Cropper.Blazor.Demo.Shared.Streams;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Cropper.Blazor.Demo.Shared.Components
{
    public partial class ServerCropperDemo
    {
        public async Task GetCroppedCanvasObjectUrlAsync(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            if (Volatile.Read(ref DisposedState) != 0)
            {
                return;
            }

            BeginOperation("object-url", "Cropped canvas");

            CancellationToken cancellationToken = _disposeCts.Token;
            Stopwatch stopwatch = Stopwatch.StartNew();

            try
            {
                using ImageReceiver imageReceiver = await CropperComponentRef!.GetCroppedCanvasObjectUrlInBackgroundAsync(
                    getCroppedCanvasOptions,
                    type: CropMimeType,
                    cancellationToken: cancellationToken);

                string croppedCanvasObjectUrl = await imageReceiver.GetObjectUrlAsync(cancellationToken);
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

                await UrlImageInterop.RevokeObjectUrlAsync(oldPreview, cancellationToken);
                await InvokeAsync(StateHasChanged);
                await OpenPreviewDialogAsync(croppedCanvasObjectUrl);
            }
            catch (OperationCanceledException) when (Volatile.Read(ref DisposedState) != 0)
            {
                return;
            }
            catch (Exception ex)
            {
                await RecordOperationErrorAsync(stopwatch, ex);
            }
            finally
            {
                if (Volatile.Read(ref DisposedState) == 0)
                {
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        public async Task GetCroppedCanvasSmartChunksAsync(
            GetCroppedCanvasOptions getCroppedCanvasOptions,
            int? maximumReceiveChunkSize,
            string mode)
        {
            if (Volatile.Read(ref DisposedState) != 0)
            {
                return;
            }

            BeginOperation(mode, "Cropped canvas", resetTransferMetrics: true);

            CancellationToken cancellationToken = _disposeCts.Token;
            Stopwatch stopwatch = Stopwatch.StartNew();

            try
            {
                using ImageReceiver imageReceiver = await CropperComponentRef!.GetCroppedCanvasDataInBackgroundAsync(
                    getCroppedCanvasOptions,
                    type: CropMimeType,
                    quality: 1f,
                    maximumReceiveChunkSize: maximumReceiveChunkSize,
                    cancellationToken: cancellationToken);

                using IncrementalHashSinkStream sink = new();
                string previewObjectUrl = await ReceiveChunksAndCreatePreviewAsync(imageReceiver, sink, cancellationToken);

                await CompleteChunkedTransferAsync(stopwatch, sink, sink.TotalBytes, previewObjectUrl, cancellationToken);
            }
            catch (OperationCanceledException) when (Volatile.Read(ref DisposedState) != 0)
            {
                return;
            }
            catch (Exception ex)
            {
                await RecordOperationErrorAsync(stopwatch, ex);
            }
            finally
            {
                if (Volatile.Read(ref DisposedState) == 0)
                {
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        public async Task StreamSelectedFileInSmartChunksAsync(int? maximumReceiveChunkSize, string mode)
        {
            if (Volatile.Read(ref DisposedState) != 0)
            {
                return;
            }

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

            CancellationToken cancellationToken = _disposeCts.Token;
            Stopwatch stopwatch = Stopwatch.StartNew();

            try
            {
                using IncrementalHashSinkStream sink = new();
                long totalBytes;
                string previewObjectUrl;

                if (HasSelectedZeroCopyFile)
                {
                    using ImageReceiver receiver = await UrlImageInterop.ReadInputFileInChunksInBackgroundAsync(
                        inputElement,
                        cancellationToken: cancellationToken,
                        maximumReceiveChunkSize: maximumReceiveChunkSize);

                    totalBytes = await receiver.CopyToAsync(sink, cancellationToken);

                    using ImageReceiver previewReceiver = await UrlImageInterop.GetImageFromInputElementInBackgroundAsync(
                        inputElement,
                        cancellationToken: cancellationToken);
                    previewObjectUrl = await previewReceiver.GetObjectUrlAsync(cancellationToken);
                }
                else
                {
                    using ImageReceiver receiver = await CropperComponentRef!.GetCroppedCanvasDataInBackgroundAsync(
                        CreateExportOptions(),
                        type: CropMimeType,
                        quality: 1f,
                        maximumReceiveChunkSize: maximumReceiveChunkSize,
                        cancellationToken: cancellationToken);

                    previewObjectUrl = await ReceiveChunksAndCreatePreviewAsync(receiver, sink, cancellationToken);
                    totalBytes = sink.TotalBytes;
                }

                await CompleteChunkedTransferAsync(stopwatch, sink, totalBytes, previewObjectUrl, cancellationToken);
            }
            catch (OperationCanceledException) when (Volatile.Read(ref DisposedState) != 0)
            {
                return;
            }
            catch (Exception ex)
            {
                await RecordOperationErrorAsync(stopwatch, ex);
            }
            finally
            {
                if (Volatile.Read(ref DisposedState) == 0)
                {
                    await InvokeAsync(StateHasChanged);
                }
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
                HasSelectedZeroCopyFile = false;
                await LoadImportedImageAsync(imageFile, useZeroCopyInput: false);
            }
        }

        private async Task LoadImportedImageAsync(IBrowserFile imageFile, bool useZeroCopyInput)
        {
            if (Volatile.Read(ref DisposedState) != 0)
            {
                return;
            }

            BeginOperation(useZeroCopyInput ? "import-zero-copy" : "import-stream", imageFile.Name);
            IsCropperReady = false;
            StateHasChanged();

            CancellationToken cancellationToken = _disposeCts.Token;
            Stopwatch stopwatch = Stopwatch.StartNew();
            string oldSrc = Src;

            try
            {
                using ImageReceiver imageReceiver = useZeroCopyInput && InputFileRef?.Element is ElementReference inputElement
                    ? await UrlImageInterop.GetImageFromInputElementInBackgroundAsync(
                        inputElement,
                        cancellationToken: cancellationToken)
                    : await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(
                        imageFile,
                        maxAllowedSize: Math.Max(imageFile.Size, 512000L),
                        cancellationToken: cancellationToken);

                Src = await imageReceiver.GetObjectUrlAsync(cancellationToken);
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
                    await CropperComponentRef.DestroyAsync(cancellationToken);
                }

                await UrlImageInterop.RevokeObjectUrlAsync(oldSrc, cancellationToken);
            }
            catch (OperationCanceledException) when (Volatile.Read(ref DisposedState) != 0)
            {
                return;
            }
            catch (Exception ex)
            {
                await RecordOperationErrorAsync(stopwatch, ex, setErrorLoadImage: true);
            }
            finally
            {
                if (Volatile.Read(ref DisposedState) == 0)
                {
                    await InvokeAsync(StateHasChanged);
                }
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

        private async Task<string> ReceiveChunksAndCreatePreviewAsync(
            ImageReceiver receiver,
            IncrementalHashSinkStream sink,
            CancellationToken cancellationToken)
        {
            using MemoryStream previewStream = new();
            await foreach (byte[] chunk in receiver.GetImageStreamAsync(cancellationToken))
            {
                sink.Write(chunk, 0, chunk.Length);
                await previewStream.WriteAsync(chunk, 0, chunk.Length, cancellationToken);
            }

            if (receiver.ImageProcessingException is not null)
            {
                throw receiver.ImageProcessingException;
            }

            previewStream.Position = 0;

            using ImageReceiver previewReceiver = await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(
                previewStream,
                leaveOpen: true,
                cancellationToken: cancellationToken);

            return await previewReceiver.GetObjectUrlAsync(cancellationToken);
        }

        private async Task CompleteChunkedTransferAsync(
            Stopwatch stopwatch,
            IncrementalHashSinkStream sink,
            long totalBytes,
            string previewObjectUrl,
            CancellationToken cancellationToken)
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

            await UrlImageInterop.RevokeObjectUrlAsync(oldPreview, cancellationToken);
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

