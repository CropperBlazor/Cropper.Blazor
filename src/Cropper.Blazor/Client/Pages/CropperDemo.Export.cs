using System.Diagnostics;
using System.Text;
using Cropper.Blazor.Client.Enums;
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
        private async Task GetSelectionCanvasDataUrlAsync()
        {
            if (CropperComponent is null)
            {
                return;
            }

            GetCroppedCanvasOptions options = CreateCroppedCanvasOptions(16096, 16096);
            string mimeType = GetCroppedImageMimeType();
            float quality = GetCroppedImageQuality();
            Stopwatch stopwatch = Stopwatch.StartNew();
            IsExportingInBackground = true;
            StateHasChanged();

            await CropperComponent.GetSelectionCanvasInBackgroundAsync(
                options,
                async (croppedCanvas, ct) =>
                {
                    ImageReceiver imageReceiver = await CropperComponent.GetCanvasDataInBackgroundAsync(
                        croppedCanvas,
                        mimeType,
                        quality,
                        cancellationToken: ct);

                    ProcessAndOpenCroppedCanvasDialog(imageReceiver, mimeType, croppedCanvas, "Active selection", stopwatch);
                });
        }

        private async Task ExportActiveSelectionShapeAwareInBackgroundAsync()
        {
            if (CropperComponent is null)
            {
                return;
            }

            int selectionCount = await CropperComponent.GetSelectionCountAsync();
            if (selectionCount == 0)
            {
                Snackbar.Add("No active selection found on the canvas. Draw or reset a selection first.", Severity.Warning);
                return;
            }

            GetCroppedCanvasOptions options = CreateCroppedCanvasOptions(4096, 4096);
            string? activeShape = SelectionItems.FirstOrDefault(item => item.Active)?.Shape;
            CropperFace targetFace = ParseCropperFace(activeShape, CropperFace);
            Stopwatch stopwatch = Stopwatch.StartNew();
            IsExportingInBackground = true;
            StateHasChanged();

            await CropperComponent.GetSelectionCanvasInBackgroundAsync(
                options,
                async (croppedCanvas, ct) =>
                {
                    await StreamCanvasWithFaceAsync(croppedCanvas, targetFace, "Active selection", stopwatch, ct);
                });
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
            Stopwatch stopwatch = Stopwatch.StartNew();
            IsExportingInBackground = true;
            StateHasChanged();

            await CropperComponent.GetSelectionCanvasByIndexInBackgroundAsync(
                request.SelectionIndex,
                options,
                async (croppedCanvas, ct) =>
                {
                    await StreamCanvasWithFaceAsync(croppedCanvas, targetFace, $"Selection #{request.SelectionIndex + 1}", stopwatch, ct);
                });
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
                receiverRef.Dispose();
                croppedCanvas.Dispose();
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

        public async void GetCroppedCanvasData(GetCroppedCanvasOptions getCroppedCanvasOptions)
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
                });
        }

        private void ProcessAndOpenCroppedCanvasDialog(
            ImageReceiver imageReceiver,
            string imageMimeType,
            CroppedCanvas? croppedCanvas = null,
            string sourceLabel = "Cropped canvas",
            Stopwatch? stopwatch = null,
            DotNetObjectReference<ImageReceiver>? receiverRef = null)
        {
            InvokeAsync(async () =>
            {
                try
                {
                    using MemoryStream croppedCanvasDataStream = await imageReceiver.GetImageChunkStreamAsync();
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
                catch (ImageProcessingException ex)
                {
                    Snackbar.Add($"Background image export failed: {ex.Message}", Severity.Error);
                    await JSRuntime!.InvokeVoidAsync("console.log", ex.ToString());
                }
                finally
                {
                    receiverRef?.Dispose();
                    croppedCanvas?.Dispose();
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
            InvokeAsync(async () =>
            {
                try
                {
                    using MemoryStream urlStream = await imageReceiver.GetImageChunkStreamAsync();
                    string croppedObjectUrl = Encoding.UTF8.GetString(urlStream.ToArray());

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
                catch (ImageProcessingException ex)
                {
                    Snackbar.Add($"Background image export failed: {ex.Message}", Severity.Error);
                    await JSRuntime!.InvokeVoidAsync("console.log", ex.ToString());
                }
                finally
                {
                    receiverRef?.Dispose();
                    croppedCanvas?.Dispose();
                    IsExportingInBackground = false;
                    StateHasChanged();
                }
            });
        }

        public async void GetCroppedCanvasDataByPolygonFilterInBackground(GetCroppedCanvasOptions getCroppedCanvasOptions)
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
                }
                else if (CropperFace == CropperFace.Circle)
                {
                    await CropperComponent.GetCroppedCanvasInBackgroundAsync(
                        getCroppedCanvasOptions,
                        async (croppedCanvas, ct) =>
                        {
                            ImageReceiver imageReceiver = new();
                            DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(imageReceiver);

                            try
                            {
                                await JSRuntime!.InvokeVoidAsync(
                                    "window.getEllipseImageObjectUrlInBackground",
                                    croppedCanvas!.JSRuntimeObjectRef,
                                    receiverRef);

                                ProcessAndOpenCroppedCanvasObjectUrlDialog(imageReceiver, "image/png", croppedCanvas, receiverRef: receiverRef);
                            }
                            catch (Exception ex)
                            {
                                receiverRef.Dispose();
                                croppedCanvas?.Dispose();
                                IsExportingInBackground = false;
                                Snackbar.Add($"Background image export failed: {ex.Message}", Severity.Error);
                                await InvokeAsync(StateHasChanged);
                            }
                        });
                }
                else
                {
                    IEnumerable<int> croppedPathToCanvasCropper = GetCroppedPathToCanvasCropper();

                    await CropperComponent.GetCroppedCanvasInBackgroundAsync(
                        getCroppedCanvasOptions,
                        async (croppedCanvas, ct) =>
                        {
                            ImageReceiver imageReceiver = new();
                            DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(imageReceiver);

                            try
                            {
                                await JSRuntime!.InvokeVoidAsync(
                                    "window.getPolygonImageObjectUrlInBackground",
                                    croppedCanvas!.JSRuntimeObjectRef,
                                    croppedPathToCanvasCropper,
                                    receiverRef);

                                ProcessAndOpenCroppedCanvasObjectUrlDialog(imageReceiver, "image/png", croppedCanvas, receiverRef: receiverRef);
                            }
                            catch (Exception ex)
                            {
                                receiverRef.Dispose();
                                croppedCanvas?.Dispose();
                                IsExportingInBackground = false;
                                Snackbar.Add($"Background image export failed: {ex.Message}", Severity.Error);
                                await InvokeAsync(StateHasChanged);
                            }
                        });
                }
            }
            catch (Exception ex)
            {
                IsExportingInBackground = false;
                Snackbar.Add($"Background image export failed: {ex.Message}", Severity.Error);
                StateHasChanged();
            }
        }

        public async void GetCroppedCanvasDataURL(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            string mimeType = GetCroppedImageMimeType();
            ImageReceiver imageReceiver = await CropperComponent!.GetCroppedCanvasDataInBackgroundAsync(
                getCroppedCanvasOptions,
                mimeType,
                GetCroppedImageQuality());

            ProcessAndOpenCroppedCanvasDialog(imageReceiver, mimeType);
        }

        public async void GetCroppedCanvasInBackgroundAsync(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            string mimeType = GetCroppedImageMimeType();
            float quality = GetCroppedImageQuality();

            await CropperComponent!.GetCroppedCanvasInBackgroundAsync(getCroppedCanvasOptions, async (croppedCanvas, ct) =>
            {
                ImageReceiver imageReceiver = await CropperComponent!.GetCanvasDataInBackgroundAsync(
                    croppedCanvas,
                    mimeType,
                    quality,
                    cancellationToken: ct);

                ProcessAndOpenCroppedCanvasDialog(imageReceiver, mimeType, croppedCanvas);
            });
        }

        public async void GetImageChunkStreamAsync(GetCroppedCanvasOptions getCroppedCanvasOptions)
        {
            ImageReceiver imageReceiver = await CropperComponent!.GetCroppedCanvasDataInBackgroundAsync(
                getCroppedCanvasOptions,
                GetCroppedImageMimeType(),
                GetCroppedImageQuality());

            ProcessAndOpenCroppedCanvasDialog(imageReceiver, GetCroppedImageMimeType());
        }

        private GetCroppedCanvasOptions CreateCroppedCanvasOptions(decimal? maxWidth = null, decimal? maxHeight = null)
        {
            decimal? width = GetExplicitCroppedImageDimension(null, CroppedImageMinimumWidth, CroppedImageMaximumWidth ?? maxWidth);
            decimal? height = GetExplicitCroppedImageDimension(null, CroppedImageMinimumHeight, CroppedImageMaximumHeight ?? maxHeight);

            GetCroppedCanvasOptions options = new()
            {
                MinWidth = CroppedImageMinimumWidth,
                MaxWidth = width,
                MinHeight = CroppedImageMinimumHeight,
                MaxHeight = height,
                ImageSmoothingEnabled = true,
                ImageSmoothingQuality = CroppedImageSmoothingQuality.ToEnumString()
            };

            return options;
        }

        private static decimal? GetExplicitCroppedImageDimension(decimal? dimension, decimal? minimum, decimal? maximum)
        {
            if (dimension is not null)
            {
                return Math.Max(minimum ?? dimension.Value, Math.Min(maximum ?? dimension.Value, dimension.Value));
            }

            return maximum ?? minimum;
        }

        private GetCroppedCanvasOptions CreatePresetCroppedCanvasOptions(decimal width, decimal height) =>
            new()
            {
                Width = width,
                Height = height,
                MinWidth = width,
                MaxWidth = width,
                MinHeight = height,
                MaxHeight = height,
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

        private void SetCroppedImageSmoothingQuality(ImageSmoothingQuality value)
        {
            CroppedImageSmoothingQuality = value;
        }

        private float GetCroppedImageQuality() => Convert.ToSingle(Math.Clamp(CroppedImageQuality, 0.1, 1));

        private static string GetCroppedImageMimeType() => "image/jpeg";

        private static string GetTransparentCroppedImageMimeType() => "image/png";

        public IEnumerable<int> GetCroppedPathToCanvasCropper() =>
            CropperFace switch
            {
                // That enumerable is equivalent css like that (the same for another paths) - clip-path: polygon(20% 0%, 0% 20%, 30% 50%, 0% 80%, 20% 100%, 50% 70%, 80% 100%, 100% 80%, 70% 50%, 100% 20%, 80% 0%, 50% 30%);
                CropperFace.Close => [20, 0, 0, 20, 30, 50, 0, 80, 20, 100, 50, 70, 80, 100, 100, 80, 70, 50, 100, 20, 80, 0, 50, 30],
                CropperFace.Pentagon => [50, 0, 100, 38, 82, 100, 18, 100, 0, 38],
                CropperFace.Arrow => [40, 0, 40, 40, 100, 40, 100, 60, 40, 60, 40, 100, 0, 50],
                _ => throw new InvalidOperationException()
            };

        private void GetCroppedCanvasDataByPolygonFilterInBackground()
        {
            GetCroppedCanvasDataByPolygonFilterInBackground(new GetCroppedCanvasOptions
            {
                MaxHeight = 4096,
                MaxWidth = 4096,
                ImageSmoothingQuality = ImageSmoothingQuality.High.ToEnumString()
            });
        }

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
                { "FileExtension", GetFileExtensionForMimeType(imageMimeType) }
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
    }
}
