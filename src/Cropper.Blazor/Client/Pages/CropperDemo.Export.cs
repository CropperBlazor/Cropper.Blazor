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

            await ExportSelectionShapeAwareAsync(
                targetFace,
                options,
                label: "Active selection",
                getObjectUrlAsync: (exportOptions, mimeType, quality) => CropperComponent.GetSelectionCanvasObjectUrlInBackgroundAsync(
                    exportOptions,
                    mimeType,
                    quality));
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

            await ExportSelectionShapeAwareAsync(
                targetFace,
                options,
                label,
                getObjectUrlAsync: (exportOptions, mimeType, quality) => CropperComponent.GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
                    request.SelectionIndex,
                    exportOptions,
                    mimeType,
                    quality));
        }

        private async Task ExportSelectionShapeAwareAsync(
            CropperFace targetFace,
            GetCroppedCanvasOptions options,
            string label,
            Func<GetCroppedCanvasOptions, string, float, ValueTask<ImageReceiver>> getObjectUrlAsync)
        {
            Stopwatch stopwatch = Stopwatch.StartNew();
            IsExportingInBackground = true;

            try
            {
                ApplyCropperFaceExportOptions(options, targetFace);
                bool isShaped = targetFace != CropperFace.Default;
                string mimeType = isShaped ? GetTransparentCroppedImageMimeType() : GetCroppedImageMimeType();
                float quality = isShaped ? 1f : GetCroppedImageQuality();
                string sourceLabel = isShaped ? $"{label} ({targetFace})" : label;

                ImageReceiver imageReceiver = await getObjectUrlAsync(options, mimeType, quality);

                ProcessAndOpenCroppedCanvasObjectUrlDialog(imageReceiver, mimeType, sourceLabel: sourceLabel, stopwatch: stopwatch);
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

        private static void ApplyCropperFaceExportOptions(GetCroppedCanvasOptions options, CropperFace face)
        {
            if (face == CropperFace.Circle)
            {
                options.Rounded = true;
                options.Polygon = null;
            }
            else if (face != CropperFace.Default)
            {
                options.Rounded = null;
                options.Polygon = GetPolygonPathForFace(face);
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

        private static decimal[] GetPolygonPathForFace(CropperFace face) =>
            face switch
            {
                CropperFace.Close => [20m, 0m, 0m, 20m, 30m, 50m, 0m, 80m, 20m, 100m, 50m, 70m, 80m, 100m, 100m, 80m, 70m, 50m, 100m, 20m, 80m, 0m, 50m, 30m],
                CropperFace.Pentagon => [.. CropperShapePresets.Pentagon],
                CropperFace.Arrow => [40m, 0m, 40m, 40m, 100m, 40m, 100m, 60m, 40m, 60m, 40m, 100m, 0m, 50m],
                _ => [0m, 0m, 100m, 0m, 100m, 100m, 0m, 100m]
            };

        public async Task GetCroppedCanvasData(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            if (CropperComponent is null)
            {
                return;
            }

            string mimeType = GetCroppedImageMimeType();
            float quality = GetCroppedImageQuality();
            IsExportingInBackground = true;

            try
            {
                await CropperComponent.GetCroppedCanvasInBackgroundAsync(
                    getCroppedCanvasOptions,
                    async (croppedCanvas, ct) =>
                    {
                        try
                        {
                            ImageReceiver imageReceiver = await CropperComponent.GetCanvasDataInBackgroundAsync(
                                croppedCanvas,
                                mimeType,
                                quality,
                                cancellationToken: ct);

                            ProcessAndOpenCroppedCanvasDialog(imageReceiver, mimeType, croppedCanvas);
                        }
                        catch (Exception ex)
                        {
                            await SafeJsRuntimeExtensions.TryRunAsync(async () => await croppedCanvas.DisposeAsync());
                            await HandleBackgroundExportErrorAsync(ex);
                        }
                    },
                    onError: HandleBackgroundExportErrorAsync);
            }
            catch (Exception ex)
            {
                await HandleBackgroundExportErrorAsync(ex);
            }
        }

        private void ProcessAndOpenCroppedCanvasDialog(
            ImageReceiver imageReceiver,
            string imageMimeType,
            CroppedCanvas? croppedCanvas = null,
            string sourceLabel = "Cropped canvas",
            Stopwatch? stopwatch = null)
        {
            ProcessAndOpenCroppedCanvasExportDialog(
                imageReceiver,
                imageMimeType,
                croppedCanvas,
                sourceLabel,
                stopwatch,
                resolveExportAsync: async receiver =>
                {
                    using MemoryStream croppedCanvasDataStream = await receiver.GetImageChunkStreamAsync();
                    byte[] croppedCanvasData = croppedCanvasDataStream.ToArray();

                    if (croppedCanvasData.Length == 0)
                    {
                        return null;
                    }

                    string croppedCanvasDataURL = $"data:{imageMimeType};base64," + Convert.ToBase64String(croppedCanvasData);
                    string sizeLabel = $"{croppedCanvasData.Length / 1024.0:0.0} KB";
                    return (croppedCanvasDataURL, sizeLabel);
                });
        }

        private void ProcessAndOpenCroppedCanvasObjectUrlDialog(
            ImageReceiver imageReceiver,
            string imageMimeType,
            CroppedCanvas? croppedCanvas = null,
            string sourceLabel = "Cropped canvas",
            Stopwatch? stopwatch = null)
        {
            ProcessAndOpenCroppedCanvasExportDialog(
                imageReceiver,
                imageMimeType,
                croppedCanvas,
                sourceLabel,
                stopwatch,
                resolveExportAsync: async receiver =>
                {
                    string croppedObjectUrl = await receiver.GetObjectUrlAsync();

                    if (string.IsNullOrWhiteSpace(croppedObjectUrl))
                    {
                        return null;
                    }

                    return (croppedObjectUrl, "zero-copy blob");
                });
        }

        private void ProcessAndOpenCroppedCanvasExportDialog(
            ImageReceiver imageReceiver,
            string imageMimeType,
            CroppedCanvas? croppedCanvas,
            string sourceLabel,
            Stopwatch? stopwatch,
            Func<ImageReceiver, Task<(string ExportUrl, string SizeLabel)?>> resolveExportAsync)
        {
            InvokeAsync(async () =>
            {
                try
                {
                    using (imageReceiver)
                    {
                        (string ExportUrl, string SizeLabel)? result = await resolveExportAsync(imageReceiver);

                        if (result is null)
                        {
                            Snackbar.Add("Export returned empty image data. Ensure the selection is visible inside the canvas.", Severity.Warning);
                            return;
                        }

                        string shortFormat = imageMimeType.Replace("image/", string.Empty, StringComparison.OrdinalIgnoreCase).ToUpperInvariant();
                        string elapsedPart = stopwatch is not null ? $" · {stopwatch.ElapsedMilliseconds} ms" : string.Empty;
                        LastExportStatus = $"{sourceLabel} · {shortFormat} · {result.Value.SizeLabel}{elapsedPart}";

                        OpenCroppedCanvasDialog(result.Value.ExportUrl, imageMimeType);
                    }
                }
                catch (ImageProcessingException ex)
                {
                    Snackbar.Add($"Background image export failed: {ex.Message}", Severity.Error);
                    await SafeLogErrorAsync(ex);
                }
                catch (JSException ex)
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
                catch (ObjectDisposedException)
                {
                }
                finally
                {
                    if (croppedCanvas is not null)
                    {
                        await SafeJsRuntimeExtensions.TryRunAsync(async () => await croppedCanvas.DisposeAsync());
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
                Stopwatch stopwatch = Stopwatch.StartNew();
                ApplyCropperFaceExportOptions(getCroppedCanvasOptions, CropperFace);
                string mimeType = GetTransparentCroppedImageMimeType();
                string sourceLabel = CropperFace == CropperFace.Default ? "Cropped canvas" : $"Cropped canvas ({CropperFace})";

                ImageReceiver imageReceiver = await CropperComponent.GetCroppedCanvasObjectUrlInBackgroundAsync(
                    getCroppedCanvasOptions,
                    mimeType);

                ProcessAndOpenCroppedCanvasObjectUrlDialog(imageReceiver, mimeType, sourceLabel: sourceLabel, stopwatch: stopwatch);
            }
            catch (Exception ex)
            {
                await HandleBackgroundExportErrorAsync(ex);
            }
        }

        public async Task GetCroppedCanvasDataURL(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            if (CropperComponent is null)
            {
                return;
            }

            string mimeType = GetCroppedImageMimeType();
            IsExportingInBackground = true;

            try
            {
                ImageReceiver imageReceiver = await CropperComponent.GetCroppedCanvasDataInBackgroundAsync(
                    getCroppedCanvasOptions,
                    mimeType,
                    GetCroppedImageQuality());

                ProcessAndOpenCroppedCanvasDialog(imageReceiver, mimeType);
            }
            catch (Exception ex)
            {
                await HandleBackgroundExportErrorAsync(ex);
            }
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

            _dialogService.ShowAsync<Shared.CroppedCanvasDialog>("CroppedCanvasDialog", parameters, options);
        }

        private Task SafeLogErrorAsync(Exception ex)
        {
            return JSRuntime.TryInvokeVoidAsync("console.error", ex.ToString()).AsTask();
        }
    }
}
