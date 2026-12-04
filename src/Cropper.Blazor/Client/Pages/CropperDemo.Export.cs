using System.Diagnostics;
using Cropper.Blazor.Client.Enums;
using Cropper.Blazor.Client.Extensions;
using Cropper.Blazor.Components;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Microsoft.JSInterop;
using MudBlazor;

namespace Cropper.Blazor.Client.Pages
{
    public partial class CropperDemo
    {
        private async Task<bool> HasActiveVisibleSelectionAsync()
        {
            if (CropperComponent is null)
            {
                return false;
            }

            int selectionCount = await CropperComponent.GetSelectionCountAsync();
            if (selectionCount == 0)
            {
                return false;
            }

            CropBoxData cropBoxData = await CropperComponent.GetCropBoxDataAsync();
            return cropBoxData.Width > 0 && cropBoxData.Height > 0;
        }

        private async Task GetSelectionCanvasDataUrlAsync()
        {
            if (CropperComponent is null)
            {
                return;
            }

            if (!await HasActiveVisibleSelectionAsync())
            {
                Snackbar.Add("No active selection found on the canvas. Draw or reset a selection first.", Severity.Warning);
                return;
            }

            GetCroppedCanvasOptions options = CreateCroppedCanvasOptions(16096, 16096);
            string mimeType = GetCroppedImageMimeType();
            float quality = GetCroppedImageQuality();
            Stopwatch stopwatch = Stopwatch.StartNew();
            IsExportingInBackground = true;

            try
            {
                ImageReceiver imageReceiver = await CropperComponent.GetSelectionCanvasObjectUrlInBackgroundAsync(
                    options,
                    mimeType,
                    quality);

                ProcessAndOpenCroppedCanvasObjectUrlDialog(imageReceiver, mimeType, sourceLabel: "Active selection", stopwatch: stopwatch);
            }
            catch (Exception ex)
            {
                await HandleBackgroundExportErrorAsync(ex);
            }
        }

        private async Task ExportActiveSelectionShapeAwareInBackgroundAsync()
        {
            if (CropperComponent is null)
            {
                return;
            }

            if (!await HasActiveVisibleSelectionAsync())
            {
                Snackbar.Add("No active selection found on the canvas. Draw or reset a selection first.", Severity.Warning);
                return;
            }

            GetCroppedCanvasOptions options = CreateCroppedCanvasOptions(4096, 4096);
            string? activeShape = SelectionItems.FirstOrDefault(item => item.Active)?.Shape;
            CropperFace targetFace = ParseCropperFace(activeShape, CropperFace);
            Stopwatch stopwatch = Stopwatch.StartNew();
            IsExportingInBackground = true;

            try
            {
                if (targetFace == CropperFace.Default)
                {
                    string mimeType = GetCroppedImageMimeType();
                    ImageReceiver imageReceiver = await CropperComponent.GetSelectionCanvasObjectUrlInBackgroundAsync(
                        options,
                        mimeType,
                        GetCroppedImageQuality());

                    ProcessAndOpenCroppedCanvasObjectUrlDialog(imageReceiver, mimeType, sourceLabel: "Active selection", stopwatch: stopwatch);
                    return;
                }

                await CropperComponent.GetSelectionCanvasInBackgroundAsync(
                    options,
                    async (croppedCanvas, ct) =>
                    {
                        await StreamCanvasWithFaceAsync(croppedCanvas, targetFace, "Active selection", stopwatch, ct);
                    },
                    onError: HandleBackgroundExportErrorAsync);
            }
            catch (Exception ex)
            {
                await HandleBackgroundExportErrorAsync(ex);
            }
        }

        private async Task ExportSelectionByIndexInBackgroundAsync((int SelectionIndex, string? Shape) request)
        {
            if (CropperComponent is null)
            {
                return;
            }

            int selectionCount = await CropperComponent.GetSelectionCountAsync();
            if (request.SelectionIndex < 0 || request.SelectionIndex >= selectionCount)
            {
                Snackbar.Add($"Selection #{request.SelectionIndex + 1} is no longer available on the canvas.", Severity.Warning);
                await RefreshSelectionItemsAsync();
                return;
            }

            GetCroppedCanvasOptions options = CreateCroppedCanvasOptions(4096, 4096);
            CropperFace targetFace = ParseCropperFace(request.Shape, CropperFace.Default);
            string label = $"Selection #{request.SelectionIndex + 1}";
            Stopwatch stopwatch = Stopwatch.StartNew();
            IsExportingInBackground = true;

            try
            {
                if (targetFace == CropperFace.Default)
                {
                    string mimeType = GetCroppedImageMimeType();
                    ImageReceiver imageReceiver = await CropperComponent.GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
                        request.SelectionIndex,
                        options,
                        mimeType,
                        GetCroppedImageQuality());

                    ProcessAndOpenCroppedCanvasObjectUrlDialog(imageReceiver, mimeType, sourceLabel: label, stopwatch: stopwatch);
                    return;
                }

                await CropperComponent.GetSelectionCanvasByIndexInBackgroundAsync(
                    request.SelectionIndex,
                    options,
                    async (croppedCanvas, ct) =>
                    {
                        await StreamCanvasWithFaceAsync(croppedCanvas, targetFace, label, stopwatch, ct);
                    },
                    onError: HandleBackgroundExportErrorAsync);
            }
            catch (Exception ex)
            {
                await HandleBackgroundExportErrorAsync(ex);
            }
        }

        private async Task HandleBackgroundExportErrorAsync(Exception ex)
        {
            IsExportingInBackground = false;
            Snackbar.Add($"Background image export failed: {ex.Message}", Severity.Error);
            await InvokeAsync(StateHasChanged);
        }

        private async Task StreamCanvasWithFaceAsync(
            CroppedCanvas croppedCanvas,
            CropperFace face,
            string label,
            Stopwatch stopwatch,
            CancellationToken ct)
        {
            if (face == CropperFace.Default)
            {
                string mimeType = GetCroppedImageMimeType();
                ImageReceiver imageReceiver = await CropperComponent!.GetCanvasObjectUrlInBackgroundAsync(
                    croppedCanvas,
                    mimeType,
                    GetCroppedImageQuality(),
                    cancellationToken: ct);

                ProcessAndOpenCroppedCanvasObjectUrlDialog(imageReceiver, mimeType, croppedCanvas, label, stopwatch);
                return;
            }

            ImageReceiver shapeReceiver = new();
            DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(shapeReceiver);

            try
            {
                if (face == CropperFace.Circle)
                {
                    await JSRuntime!.InvokeVoidAsync(
                        "window.getEllipseImageObjectUrlInBackground",
                        croppedCanvas.JSRuntimeObjectRef,
                        receiverRef);
                }
                else
                {
                    await JSRuntime!.InvokeVoidAsync(
                        "window.getPolygonImageObjectUrlInBackground",
                        croppedCanvas.JSRuntimeObjectRef,
                        GetPolygonPathForFace(face),
                        receiverRef);
                }

                ProcessAndOpenCroppedCanvasObjectUrlDialog(shapeReceiver, "image/png", croppedCanvas, $"{label} ({face})", stopwatch, receiverRef);
            }
            catch
            {
                shapeReceiver.Dispose();
                receiverRef.Dispose();
                await croppedCanvas.DisposeAsync();
                IsExportingInBackground = false;
                await InvokeAsync(StateHasChanged);
                throw;
            }
        }

        private static CropperFace ParseCropperFace(string? shape, CropperFace fallback) =>
            shape?.ToLowerInvariant() switch
            {
                "circle" => CropperFace.Circle,
                "pentagon" => CropperFace.Pentagon,
                "arrow" => CropperFace.Arrow,
                "close" => CropperFace.Close,
                "default" => CropperFace.Default,
                _ => fallback
            };

        private static int[] GetPolygonPathForFace(CropperFace face) =>
            face switch
            {
                CropperFace.Close => [20, 0, 0, 20, 30, 50, 0, 80, 20, 100, 50, 70, 80, 100, 100, 80, 70, 50, 100, 20, 80, 0, 50, 30],
                CropperFace.Pentagon => [50, 0, 100, 38, 82, 100, 18, 100, 0, 38],
                CropperFace.Arrow => [40, 0, 40, 40, 100, 40, 100, 60, 40, 60, 40, 100, 0, 50],
                _ => [0, 0, 100, 0, 100, 100, 0, 100]
            };

        public async Task GetCroppedCanvasData(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            string mimeType = GetCroppedImageMimeType();
            float quality = GetCroppedImageQuality();

            await CropperComponent!.GetCroppedCanvasInBackgroundAsync(
                getCroppedCanvasOptions,
                async (croppedCanvas, ct) =>
                {
                    ImageReceiver imageReceiver = await CropperComponent!.GetCanvasDataInBackgroundAsync(
                        croppedCanvas,
                        mimeType,
                        quality,
                        cancellationToken: ct);

                    ProcessAndOpenCroppedCanvasDialog(imageReceiver, mimeType, croppedCanvas);
                },
                onError: HandleBackgroundExportErrorAsync);
        }

        private void ProcessAndOpenCroppedCanvasDialog(
            ImageReceiver imageReceiver,
            string imageMimeType,
            CroppedCanvas? croppedCanvas = null,
            string sourceLabel = "Cropped canvas",
            Stopwatch? stopwatch = null,
            DotNetObjectReference<ImageReceiver>? receiverRef = null)
        {
            _ = InvokeAsync(async () =>
            {
                try
                {
                    using (imageReceiver)
                    using (MemoryStream croppedCanvasDataStream = await imageReceiver.GetImageChunkStreamAsync())
                    {
                        byte[] croppedCanvasData = croppedCanvasDataStream.ToArray();

                        if (croppedCanvasData.Length == 0)
                        {
                            Snackbar.Add("Export returned empty image data. Ensure the selection is visible inside the canvas.", Severity.Warning);
                            return;
                        }

                        string croppedCanvasDataURL = $"data:{imageMimeType};base64," + Convert.ToBase64String(croppedCanvasData);
                        string shortFormat = imageMimeType.Replace("image/", string.Empty, StringComparison.OrdinalIgnoreCase).ToUpperInvariant();
                        string elapsedPart = stopwatch is not null ? $" · {stopwatch.ElapsedMilliseconds} ms" : string.Empty;
                        LastExportStatus = $"{sourceLabel} · {shortFormat} · {croppedCanvasData.Length / 1024.0:0.0} KB{elapsedPart}";

                        OpenCroppedCanvasDialog(croppedCanvasDataURL, imageMimeType);
                    }
                }
                catch (ImageProcessingException ex)
                {
                    Snackbar.Add($"Background image export failed: {ex.Message}", Severity.Error);
                    await SafeLogErrorAsync(ex);
                }
                catch (OperationCanceledException)
                {
                }
                catch (JSDisconnectedException)
                {
                }
                finally
                {
                    receiverRef?.Dispose();
                    if (croppedCanvas is not null)
                    {
                        await croppedCanvas.DisposeAsync();
                    }
                    IsExportingInBackground = false;
                    StateHasChanged();
                }
            });
        }

        private void ProcessAndOpenCroppedCanvasObjectUrlDialog(
            ImageReceiver imageReceiver,
            string imageMimeType,
            CroppedCanvas? croppedCanvas = null,
            string sourceLabel = "Cropped canvas",
            Stopwatch? stopwatch = null,
            DotNetObjectReference<ImageReceiver>? receiverRef = null)
        {
            _ = InvokeAsync(async () =>
            {
                try
                {
                    using (imageReceiver)
                    {
                        string croppedObjectUrl = await imageReceiver.GetObjectUrlAsync();

                        if (string.IsNullOrWhiteSpace(croppedObjectUrl))
                        {
                            Snackbar.Add("Export returned empty image data. Ensure the selection is visible inside the canvas.", Severity.Warning);
                            return;
                        }

                        string shortFormat = imageMimeType.Replace("image/", string.Empty, StringComparison.OrdinalIgnoreCase).ToUpperInvariant();
                        string elapsedPart = stopwatch is not null ? $" · {stopwatch.ElapsedMilliseconds} ms" : string.Empty;
                        LastExportStatus = $"{sourceLabel} · {shortFormat} · zero-copy blob{elapsedPart}";

                        OpenCroppedCanvasDialog(croppedObjectUrl, imageMimeType);
                    }
                }
                catch (ImageProcessingException ex)
                {
                    Snackbar.Add($"Background image export failed: {ex.Message}", Severity.Error);
                    await SafeLogErrorAsync(ex);
                }
                catch (OperationCanceledException)
                {
                }
                catch (JSDisconnectedException)
                {
                }
                finally
                {
                    receiverRef?.Dispose();
                    if (croppedCanvas is not null)
                    {
                        await croppedCanvas.DisposeAsync();
                    }
                    IsExportingInBackground = false;
                    StateHasChanged();
                }
            });
        }

        public async Task GetCroppedCanvasDataByPolygonFilterInBackground(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            if (IsExportingInBackground || CropperComponent is null)
            {
                return;
            }

            IsExportingInBackground = true;
            StateHasChanged();

            try
            {
                if (CropperFace == CropperFace.Default)
                {
                    string mimeType = GetTransparentCroppedImageMimeType();
                    ImageReceiver imageReceiver = await CropperComponent.GetCroppedCanvasObjectUrlInBackgroundAsync(
                        getCroppedCanvasOptions,
                        mimeType);

                    ProcessAndOpenCroppedCanvasObjectUrlDialog(imageReceiver, mimeType);
                    return;
                }

                Stopwatch stopwatch = Stopwatch.StartNew();
                await CropperComponent.GetCroppedCanvasInBackgroundAsync(
                    getCroppedCanvasOptions,
                    async (croppedCanvas, ct) =>
                    {
                        await StreamCanvasWithFaceAsync(croppedCanvas, CropperFace, "Cropped canvas", stopwatch, ct);
                    },
                    onError: HandleBackgroundExportErrorAsync);
            }
            catch (Exception ex)
            {
                await HandleBackgroundExportErrorAsync(ex);
            }
        }

        public async Task GetCroppedCanvasDataURL(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            string mimeType = GetCroppedImageMimeType();
            ImageReceiver imageReceiver = await CropperComponent!.GetCroppedCanvasDataInBackgroundAsync(
                getCroppedCanvasOptions,
                mimeType,
                GetCroppedImageQuality());

            ProcessAndOpenCroppedCanvasDialog(imageReceiver, mimeType);
        }

        public Task GetCroppedCanvasInBackgroundAsync(GetCroppedCanvasOptions getCroppedCanvasOptions) =>
            GetCroppedCanvasData(getCroppedCanvasOptions);

        public Task GetImageChunkStreamAsync(GetCroppedCanvasOptions getCroppedCanvasOptions) =>
            GetCroppedCanvasDataURL(getCroppedCanvasOptions);

        private GetCroppedCanvasOptions CreateCroppedCanvasOptions(decimal? maxWidth = null, decimal? maxHeight = null) =>
            new()
            {
                MinWidth = CroppedImageMinimumWidth,
                MaxWidth = CroppedImageMaximumWidth ?? maxWidth,
                MinHeight = CroppedImageMinimumHeight,
                MaxHeight = CroppedImageMaximumHeight ?? maxHeight,
                FillColor = CroppedImageFillColor,
                ImageSmoothingEnabled = true,
                ImageSmoothingQuality = CroppedImageSmoothingQuality.ToEnumString()
            };

        private GetCroppedCanvasOptions CreatePresetCroppedCanvasOptions(decimal width, decimal height) =>
            new()
            {
                Width = width,
                Height = height,
                MinWidth = width,
                MaxWidth = width,
                MinHeight = height,
                MaxHeight = height,
                FillColor = CroppedImageFillColor,
                ImageSmoothingEnabled = true,
                ImageSmoothingQuality = CroppedImageSmoothingQuality.ToEnumString()
            };

        private decimal? NormalizeMinimumCroppedImageWidth(decimal? value)
        {
            CroppedImageMinimumWidth = value;

            if (value is not null && CroppedImageMaximumWidth is not null && value > CroppedImageMaximumWidth)
            {
                CroppedImageMaximumWidth = value;
            }

            return CroppedImageMinimumWidth;
        }

        private decimal? NormalizeMaximumCroppedImageWidth(decimal? value)
        {
            CroppedImageMaximumWidth = value;

            if (value is not null && CroppedImageMinimumWidth is not null && value < CroppedImageMinimumWidth)
            {
                CroppedImageMinimumWidth = value;
            }

            return CroppedImageMaximumWidth;
        }

        private decimal? NormalizeMinimumCroppedImageHeight(decimal? value)
        {
            CroppedImageMinimumHeight = value;

            if (value is not null && CroppedImageMaximumHeight is not null && value > CroppedImageMaximumHeight)
            {
                CroppedImageMaximumHeight = value;
            }

            return CroppedImageMinimumHeight;
        }

        private decimal? NormalizeMaximumCroppedImageHeight(decimal? value)
        {
            CroppedImageMaximumHeight = value;

            if (value is not null && CroppedImageMinimumHeight is not null && value < CroppedImageMinimumHeight)
            {
                CroppedImageMinimumHeight = value;
            }

            return CroppedImageMaximumHeight;
        }

        private double NormalizeCroppedImageQuality(double value)
        {
            CroppedImageQuality = Math.Clamp(value, 0.1, 1);
            return CroppedImageQuality;
        }

        private void SetCroppedImageMimeType(string value)
        {
            CroppedImageMimeType = string.IsNullOrWhiteSpace(value) ? "image/jpeg" : value;
        }

        private void SetCroppedImageFillColor(string value)
        {
            CroppedImageFillColor = string.IsNullOrWhiteSpace(value) ? "transparent" : value;
        }

        private void SetCroppedImageSmoothingQuality(ImageSmoothingQuality value)
        {
            CroppedImageSmoothingQuality = value;
        }

        private float GetCroppedImageQuality() => Convert.ToSingle(Math.Clamp(CroppedImageQuality, 0.1, 1));

        private string GetCroppedImageMimeType() => CroppedImageMimeType;

        private static string GetTransparentCroppedImageMimeType() => "image/png";

        private Task GetCroppedCanvasDataByPolygonFilterInBackground() =>
            GetCroppedCanvasDataByPolygonFilterInBackground(new GetCroppedCanvasOptions
            {
                MaxHeight = 4096,
                MaxWidth = 4096,
                FillColor = CroppedImageFillColor,
                ImageSmoothingQuality = CroppedImageSmoothingQuality.ToEnumString()
            });

        private static string GetFileExtensionForMimeType(string imageMimeType) =>
            imageMimeType.ToLowerInvariant() switch
            {
                "image/jpeg" or "image/jpg" => "jpg",
                "image/webp" => "webp",
                _ => "png"
            };

        private void OpenCroppedCanvasDialog(string croppedCanvasDataURL, string imageMimeType = "image/png")
        {
            DialogParameters parameters = new()
            {
                { "Src", croppedCanvasDataURL },
                { "FileExtension", GetFileExtensionForMimeType(imageMimeType) },
                { "ExportSummary", LastExportStatus }
            };

            DialogOptions options = new()
            {
                CloseButton = true,
                MaxWidth = MaxWidth.Medium,
                FullWidth = true,
                BackdropClick = false
            };

            _ = _dialogService.ShowAsync<Shared.CroppedCanvasDialog>("CroppedCanvasDialog", parameters, options);
        }

        private Task SafeLogErrorAsync(Exception ex)
        {
            return JSRuntime.TryInvokeVoidAsync("console.error", ex.ToString()).AsTask();
        }
    }
}
