using Cropper.Blazor.Client.Components.Demo;
using Cropper.Blazor.Client.Enums;
using Cropper.Blazor.Client.Extensions;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events;
using Cropper.Blazor.Events.CropEndEvent;
using Cropper.Blazor.Events.CropEvent;
using Cropper.Blazor.Events.CropMoveEvent;
using Cropper.Blazor.Events.CropReadyEvent;
using Cropper.Blazor.Events.CropStartEvent;
using Cropper.Blazor.Events.ZoomEvent;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Cropper.Blazor.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using MudBlazor;
using ErrorEventArgs = Microsoft.AspNetCore.Components.Web.ErrorEventArgs;

namespace Cropper.Blazor.Client.Pages
{
    public partial class CropperDemo : IAsyncDisposable
    {
        public CropperComponent? CropperComponent = null!;
        private InputFile? ImportInputFile;
        private InputFile? ReplaceInputFile;
        private CancellationTokenSource? ReinitializeDebounceCts;
        private readonly string _errorLoadImageSrc = "not-found-image.jpg";
        private CropperDemoLiveSelection? LiveSelection = null!;
        private CropperFace CropperFace = CropperFace.Default;
        private CropperViewMode ViewMode = CropperViewMode.Vm0;
        private CropperState CropperState = new();
        private GetSetCropperData? GetSetCropperData = null!;
        private bool IsFreeAspectRatioEnabled;
        private Options Options = null!;
        private bool IsSelectionClearing;
        private int ActiveSelectionVersion { get; set; }
        private string CanvasThemeColor { get; set; } = "#3399ff";
        private string ShadeThemeColor { get; set; } = "#000000";
        private decimal ShadeThemeAlpha { get; set; } = 0.65m;
        private string GridThemeColor { get; set; } = "#eeeeee";
        private decimal GridThemeAlpha { get; set; } = 0.5m;
        private string CrosshairThemeColor { get; set; } = "#eeeeee";
        private decimal CrosshairThemeAlpha { get; set; } = 0.5m;
        private string HandleThemeColor { get; set; } = "#3399ff";
        private decimal HandleThemeAlpha { get; set; } = 0.5m;
        private string MoveHandleThemeColor { get; set; } = "#ffffff";
        private decimal MoveHandleThemeAlpha { get; set; } = 0.35m;
        private string ResizeHandleThemeColor { get; set; } = "#3399ff";
        private decimal ResizeHandleThemeAlpha { get; set; } = 0.5m;
        private decimal? ScaleXValue = 1m;
        private decimal? ScaleYValue = 1m;
        private int AdvancedFigureLineWidth { get; set; } = 4;
        private string AdvancedFigureColor { get; set; } = "#3399ff";
        private string AdvancedFigureBackgroundColor { get; set; } = "#3399ff";
        private decimal AdvancedFigureBackgroundAlpha { get; set; } = 0.18m;
        private readonly Dictionary<int, CropperDemoSelectionLimitSettings> _selectionLimits = [];
        private int MinimumSelectionCount { get; set; }
        private int MaximumSelectionCount { get; set; } = 5;
        private double CroppedImageQuality { get; set; } = 0.92;
        private string CroppedImageMimeType { get; set; } = "image/jpeg";
        private string CroppedImageFillColor { get; set; } = "transparent";
        private ImageSmoothingQuality CroppedImageSmoothingQuality { get; set; } = ImageSmoothingQuality.High;
        private decimal? CroppedImageMinimumWidth { get; set; }
        private decimal? CroppedImageMaximumWidth { get; set; }
        private decimal? CroppedImageMinimumHeight { get; set; }
        private decimal? CroppedImageMaximumHeight { get; set; }
        private bool IsExportingInBackground { get; set; }
        private string? LastExportStatus { get; set; }
        private int ActiveInspectorTab { get; set; }
        private StudioDialogKind ActiveStudioDialog { get; set; } = StudioDialogKind.None;

        private bool IsStudioDialogOpen
        {
            get => ActiveStudioDialog != StudioDialogKind.None;
            set
            {
                if (!value)
                {
                    ActiveStudioDialog = StudioDialogKind.None;
                }
            }
        }

        private enum StudioDialogKind
        {
            None,
            CanvasShade,
            ImageElement,
            SelectionElement,
            GuidesHandles,
            ExportQuality,
            MultiSelections,
            LimitsAndData
        }

        private IReadOnlyList<CropperSelectionData> SelectionItems { get; set; } = [];
        private bool IsAdvancedSelectionFiguresEnabled => Options?.SelectionMultiple == true;
        private string Src = "https://fengyuanchen.github.io/cropperjs/v2/picture.jpg";
        private readonly IReadOnlyList<string> _relatedImageSources = new[]
        {
            "https://fengyuanchen.github.io/cropperjs/v2/picture.jpg",
            "https://fengyuanchen.github.io/cropperjs/images/picture.jpg"
        };

        public Dictionary<string, object> InputAttributes { get; set; } =
            new Dictionary<string, object>()
            {
                { "loading", "lazy" },
                { "test-Attribute", "123-test" },
                { "crossorigin", "anonymous" },
                { "alt", "Cropper.Blazor demo image" }
            };

        private bool IsAvailableInitCropper { get; set; } = true;
        private bool IsErrorLoadImage { get; set; } = false;
        [Inject] private IJSRuntime? JSRuntime { get; set; }
        [Inject] private IUrlImageInterop UrlImageInterop { get; set; } = null!;
        [Inject] private ISnackbar Snackbar { get; set; } = null!;
        private ElementReference CropperContainer { get; set; }

        private void SelectInspectorTab(int tabIndex)
        {
            if (ActiveInspectorTab == tabIndex)
            {
                return;
            }

            ActiveInspectorTab = tabIndex;

            if (tabIndex == 0 || tabIndex == 1)
            {
                ActiveSelectionVersion++;
            }
        }

        private void OpenStudioDialog(StudioDialogKind dialog)
        {
            ActiveStudioDialog = dialog;
            StateHasChanged();
        }

        private void CloseStudioDialog()
        {
            ActiveStudioDialog = StudioDialogKind.None;
        }

        private string GetStudioDialogTitle() => ActiveStudioDialog switch
        {
            StudioDialogKind.CanvasShade => "Canvas & Shade Settings (<cropper-canvas> · <cropper-shade>)",
            StudioDialogKind.ImageElement => "Image Element Settings (<cropper-image>)",
            StudioDialogKind.SelectionElement => "Selection Element Settings (<cropper-selection>)",
            StudioDialogKind.GuidesHandles => "Guides, Grid, Crosshair & Handles",
            StudioDialogKind.ExportQuality => "Async Background Export & Quality",
            StudioDialogKind.MultiSelections => "Multi-Selection Manager & Figures",
            StudioDialogKind.LimitsAndData => "Limits & Geometry Data Inspector",
            _ => "Studio Settings"
        };

        private async Task ResetAllDemoState()
        {
            ResetMainCropperSettings();
            CropperFace = CropperFace.Default;
            ViewMode = CropperViewMode.Vm0;
            IsFreeAspectRatioEnabled = false;
            Options.AspectRatio = 1.7777777777777777m;
            await ApplyViewModeAsync();
            await GetSetCropperData!.ResetSettingsAsync();
            if (CropperComponent is not null)
            {
                await CropperComponent.ResetAsync();
            }
        }

        private async Task CenterContain()
        {
            await CenterFitAsync(CropperImageFit.Contain);
        }

        private async Task CenterCover()
        {
            await CenterFitAsync(CropperImageFit.Cover);
        }

        private async Task CenterFitAsync(CropperImageFit fit)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.CenterAsync(fit.ToEnumString()!);
            }
        }

        public async ValueTask<CanvasData> GetCanvasDataAsync()
        {
            return await CropperComponent!.GetCanvasDataAsync();
        }

        public string GetClassNameCropper() =>
            "img-container" + CropperFace switch
            {
                CropperFace.Default => string.Empty,
                CropperFace.Close => " cropper-face-close",
                CropperFace.Pentagon => " cropper-face-pentagon",
                CropperFace.Circle => " cropper-face-circle",
                CropperFace.Arrow => " cropper-face-arrow",
                _ => string.Empty,
            };

        private string GetAdvancedFigureStyle() =>
            $"--cropper-advanced-selection-color: {AdvancedFigureColor}; --cropper-advanced-selection-background: {ToRgba(AdvancedFigureBackgroundColor, AdvancedFigureBackgroundAlpha)}; --cropper-advanced-selection-line-width: {AdvancedFigureLineWidth}px;";

        public async ValueTask<ContainerData> GetContainerDataAsync()
        {
            return await CropperComponent!.GetContainerDataAsync();
        }

        public async ValueTask<CropBoxData> GetCropBoxDataAsync()
        {
            return await CropperComponent!.GetCropBoxDataAsync();
        }

        private async Task ReplaceImageFromRelatedSectionAsync(string src)
        {
            if (string.Equals(Src, src, StringComparison.Ordinal))
            {
                return;
            }

            string oldSrc = Src;
            IsAvailableInitCropper = false;

            await CropperComponent!.ReplaceAsync(src);

            Src = src;
            IsErrorLoadImage = false;

            await UrlImageInterop.RevokeObjectUrlAsync(oldSrc);
        }

        public async ValueTask<CropperData> GetDataAsync(bool rounded)
        {
            return await CropperComponent!.GetDataAsync(rounded);
        }

        public async ValueTask<ImageData> GetImageDataAsync()
        {
            return await CropperComponent!.GetImageDataAsync();
        }

        public async Task InputFileChangeAsync(InputFileChangeEventArgs inputFileChangeEventArgs)
        {
            IBrowserFile? imageFile = inputFileChangeEventArgs.File;

            if (imageFile is not null)
            {
                string oldSrc = Src;

                using ImageReceiver imageReceiver = ImportInputFile?.Element is ElementReference inputElement
                    ? await UrlImageInterop.GetImageFromInputElementInBackgroundAsync(inputElement)
                    : await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(imageFile, imageFile.Size);

                try
                {
                    string newSrc = await imageReceiver.GetObjectUrlAsync();

                    Src = newSrc;
                    IsAvailableInitCropper = true;
                    IsErrorLoadImage = false;

                    if (CropperComponent is not null)
                    {
                        await CropperComponent.DestroyAsync();
                    }

                    await UrlImageInterop.RevokeObjectUrlAsync(oldSrc);
                }
                catch (ImageProcessingException ex)
                {
                    Snackbar.Add($"Failed to import image in background: {ex.Message}", Severity.Error);
                }
                finally
                {
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        public async Task MoveTo(decimal x, decimal? y)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.MoveToAsync(x, y);
            }
        }

        public void OnCropEndEvent(JSEventData<CropEndEvent> cropEndJSEvent)
        {
            _ = InvokeAsync(RefreshSelectionItemsAsync);
        }

        public void OnCropEvent(JSEventData<CropEvent> cropJSEvent)
        {
            if (cropJSEvent?.Detail is not null)
            {
                ScaleXValue = cropJSEvent.Detail.ScaleX;
                ScaleYValue = cropJSEvent.Detail.ScaleY;

                decimal width = Math.Round(cropJSEvent.Detail.Width ?? 0);
                decimal height = Math.Round(cropJSEvent.Detail.Height ?? 0);

                if (IsSelectionClearing || (width == 0 && height == 0))
                {
                    IsSelectionClearing = width != 0 || height != 0;
                    LiveSelection?.ClearCropData();
                }
                else
                {
                    LiveSelection?.OnCropEvent(cropJSEvent.Detail);

                    if (width < GetSetCropperData!.CroppedDimensionsSettings.MinimumWidth
                    || height < GetSetCropperData!.CroppedDimensionsSettings.MinimumHeight
                    || width > GetSetCropperData!.CroppedDimensionsSettings.MaximumWidth
                    || height > GetSetCropperData!.CroppedDimensionsSettings.MaximumHeight
                    )
                    {
                        decimal minWidth = GetSetCropperData!.CroppedDimensionsSettings.MinimumWidth ?? 0M;
                        decimal maxWidth = GetSetCropperData!.CroppedDimensionsSettings.MaximumWidth ?? decimal.MaxValue;
                        decimal minHeight = GetSetCropperData!.CroppedDimensionsSettings.MinimumHeight ?? 0M;
                        decimal maxHeight = GetSetCropperData!.CroppedDimensionsSettings.MaximumHeight ?? decimal.MaxValue;
                        decimal nWidth = Math.Max(minWidth, Math.Min(maxWidth, width));
                        decimal nHeight = Math.Max(minHeight, Math.Min(maxHeight, height));

                        if (!IsFreeAspectRatioEnabled && Options.AspectRatio is > 0)
                        {
                            if (nWidth == 0)
                            {
                                nWidth = nHeight * Options.AspectRatio.Value;
                            }
                            else if (nHeight == 0)
                            {
                                nHeight = nWidth / Options.AspectRatio.Value;
                            }
                        }

                        if (Math.Abs(nWidth - width) <= 0.5m && Math.Abs(nHeight - height) <= 0.5m)
                        {
                            return;
                        }

                        _ = InvokeAsync(() => CropperComponent!.SetCropBoxDataAsync(new SetCropBoxDataOptions
                        {
                            Width = nWidth,
                            Height = nHeight
                        }).AsTask());
                    }
                }
            }
        }

        public void OnCropMoveEvent(JSEventData<CropMoveEvent> cropMoveJSEvent)
        {
        }

        public void OnCropReadyEvent(JSEventData<CropReadyEvent> jSEventData)
        {
            _ = HandleCropReadyAsync();
        }

        private async Task HandleCropReadyAsync()
        {
            await ApplyViewModeAsync();

            await InvokeAsync(async () =>
            {
                if (CropperComponent is null)
                {
                    return;
                }

                ImageData imageData = await CropperComponent.GetImageDataAsync();
                if (imageData.NaturalWidth > 0)
                {
                    decimal initZoomRatio = imageData.Width / imageData.NaturalWidth;
                    GetSetCropperData?.SetRatio(initZoomRatio);
                }

                if (GetSetCropperData is not null)
                {
                    await GetSetCropperData.ReapplyZoomLimitsAsync();
                }

                await CropperState.NotifyCropperInitializedAsync(CropperComponent);
                await RefreshSelectionItemsAsync();
            });
        }

        public void OnCropStartEvent(JSEventData<CropStartEvent> cropStartJSEvent)
        {
            // Avoid re-rendering viewers or polling selection data on every pointer-down;
            // selection geometry syncs on OnCropEndEvent when the interaction settles.
        }

        public void OnErrorLoadImageEvent(ErrorEventArgs errorEventArgs)
        {
            IsErrorLoadImage = true;
            _ = InvokeAsync(async () =>
            {
                await Destroy();
                StateHasChanged();
            });
        }

        public void OnLoadImageEvent()
        {
        }

        public void OnZoomEvent(JSEventData<ZoomEvent> zoomJSEvent)
        {
            if (zoomJSEvent.Detail is not null)
            {
                _ = InvokeAsync(() => GetSetCropperData?.OnZoomEvent(zoomJSEvent.Detail));
            }
        }

        public async Task ReplaceImageAsync(InputFileChangeEventArgs inputFileChangeEventArgs)
        {
            IBrowserFile? imageFile = inputFileChangeEventArgs.File;

            if (imageFile is not null && CropperComponent is not null)
            {
                if (IsErrorLoadImage)
                {
                    IsAvailableInitCropper = true;
                    IsErrorLoadImage = false;
                }
                else
                {
                    IsAvailableInitCropper = false;
                }

                using ImageReceiver imageReceiver = ReplaceInputFile?.Element is ElementReference inputElement
                    ? await CropperComponent.ReplaceFromInputElementInBackgroundAsync(inputElement, revokePreviousBlobUrl: true)
                    : await CropperComponent.ReplaceInBackgroundAsync(imageFile, maxAllowedSize: imageFile.Size, revokePreviousBlobUrl: true);

                try
                {
                    Src = await imageReceiver.GetObjectUrlAsync();
                }
                catch (ImageProcessingException ex)
                {
                    Snackbar.Add($"Failed to replace image in background: {ex.Message}", Severity.Error);
                }
                finally
                {
                    await InvokeAsync(StateHasChanged);
                }
            }
        }

        public async Task Scale(decimal? scaleX, decimal? scaleY)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.ScaleAsync(scaleX ?? 0, scaleY ?? 0);
            }
        }

        public async Task SetAspectRatio(decimal aspectRatio)
        {
            Options.AspectRatio = aspectRatio;
            IsFreeAspectRatioEnabled = aspectRatio == 0m;
            if (CropperComponent is not null)
            {
                await CropperComponent.SetAspectRatioAsync(aspectRatio);
            }
        }

        public async Task SetCanvasData(SetCanvasDataOptions setCanvasDataOptions)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.SetCanvasDataAsync(setCanvasDataOptions);
            }
        }

        public async Task SetCropBoxData(SetCropBoxDataOptions cropBoxDataOptions)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.SetCropBoxDataAsync(cropBoxDataOptions);
            }
        }

        public async Task SetCropperFace(CropperFace cropperFace)
        {
            CropperFace = cropperFace;
            if (CropperComponent is null)
            {
                return;
            }

            try
            {
                await CropperComponent.SetSelectionShapeAsync(GetCropperFaceValue(cropperFace));
            }
            catch (JSException)
            {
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

        private static string GetCropperFaceValue(CropperFace cropperFace) => cropperFace switch
        {
            CropperFace.Close => "close",
            CropperFace.Pentagon => "pentagon",
            CropperFace.Circle => "circle",
            CropperFace.Arrow => "arrow",
            _ => "default"
        };

        public async Task SetData(SetDataOptions setDataOptions)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.SetDataAsync(setDataOptions);
            }
        }

        public async Task SetViewMode(CropperViewMode viewMode)
        {
            ViewMode = viewMode;
            await ApplyViewModeAsync();
        }

        private Task ApplyViewModeAsync()
        {
            return JSRuntime.TryInvokeVoidAsync("window.cropperViewMode.attach", CropperContainer, (int)ViewMode).AsTask();
        }

        public async Task ZoomTo(decimal ratio, decimal pivotX, decimal pivotY)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.ZoomToAsync(ratio, pivotX, pivotY);
            }
        }

        public async ValueTask DisposeAsync()
        {
            ReinitializeDebounceCts?.Cancel();
            ReinitializeDebounceCts?.Dispose();
            ReinitializeDebounceCts = null;

            try
            {
                if (JSRuntime is not null)
                {
                    await JSRuntime.InvokeVoidAsync("window.cropperViewMode.detach", CropperContainer);
                }

                await UrlImageInterop.RevokeObjectUrlAsync(Src);
            }
            catch (JSDisconnectedException)
            {
            }

            GC.SuppressFinalize(this);
        }

        protected override void OnInitialized()
        {
            Options = new Options()
            {
                AspectRatio = 1.7777777777777777m
            };
        }

        private async Task Clear()
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.ClearAsync();
            }
        }

        private async Task Crop()
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.CropAsync();
            }
        }

        private async Task Destroy()
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.DestroyAsync();
            }

            await UrlImageInterop.RevokeObjectUrlAsync(Src);
        }

        private async Task Disable()
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.DisableAsync();
            }
        }

        private async Task Enable()
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.EnableAsync();
            }
        }

        private async Task Move(decimal offsetX, decimal? offsetY)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.MoveAsync(offsetX, offsetY);
            }
        }

        private async Task Reset()
        {
            if (GetSetCropperData is not null)
            {
                await GetSetCropperData.ResetSettingsAsync();
            }

            _selectionLimits.Clear();
            SelectionItems = [];
            if (CropperComponent is not null)
            {
                await CropperComponent.ResetAsync();
            }
        }

        private async Task ResetCropperSelection()
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.ResetAsync();
            }
        }

        private async Task ReinitializeCropperAsync()
        {
            Options.SelectionMaximumCount = MaximumSelectionCount;
            if (CropperComponent is not null)
            {
                await CropperComponent.DestroyAsync();
                await CropperComponent.InitCropperAsync();
            }
        }

        private void ReinitializeCropper()
        {
            _ = InvokeAsync(ReinitializeCropperAsync);
        }

        private async Task Rotate(decimal degree)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.RotateAsync(degree);
            }
        }

        private async Task ScaleX(decimal? scaleX)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.ScaleXAsync(scaleX ?? 0);
            }
        }

        private async Task ScaleY(decimal? scaleY)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.ScaleYAsync(scaleY ?? 0);
            }
        }

        private async Task SetCropDragMode()
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.SetDragModeAsync(DragMode.Crop);
            }
        }

        private async Task SetMoveDragMode()
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.SetDragModeAsync(DragMode.Move);
            }
        }

        private async Task Zoom(decimal ratio)
        {
            if (CropperComponent is not null)
            {
                await CropperComponent.ZoomAsync(ratio);
            }
        }
    }
}
