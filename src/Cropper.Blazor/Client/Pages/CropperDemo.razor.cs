using System.Reflection;
using System.Text;
using Cropper.Blazor.Client.Components;
using Cropper.Blazor.Client.Enums;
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
using MudBlazor.Services;
using ErrorEventArgs = Microsoft.AspNetCore.Components.Web.ErrorEventArgs;

namespace Cropper.Blazor.Client.Pages
{
    public partial class CropperDemo : IDisposable, IAsyncDisposable
    {
        private static readonly PropertyInfo[] BooleanOptionProperties =
            typeof(Options).GetProperties().Where(p => p.PropertyType == typeof(bool?)).ToArray();

        public CropperComponent? CropperComponent = null!;
        private InputFile? _importInputFile;
        private InputFile? _replaceInputFile;
        private CancellationTokenSource? _reinitializeDebounceCts;
        private readonly string _errorLoadImageSrc = "not-found-image.jpg";
        private CropperDemoLiveSelection? LiveSelection = null!;
        private CropperFace CropperFace = CropperFace.Default;
        private CropperViewMode ViewMode = CropperViewMode.Vm0;
        private CropperState CropperState = new();
        private GetSetCropperData? GetSetCropperData = null!;
        private bool IsFreeAspectRatioEnabled;
        private Options Options = null!;
        private bool _isSelectionClearing;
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
        private readonly Dictionary<int, CropperDemoSelectionLimitSettings> SelectionLimits = [];
        private int MinimumSelectionCount { get; set; }
        private int MaximumSelectionCount { get; set; } = 5;
        private double CroppedImageQuality { get; set; } = 0.92;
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
        private readonly IReadOnlyList<string> RelatedImageSources = new[]
        {
            "https://fengyuanchen.github.io/cropperjs/v2/picture.jpg",
            "https://fengyuanchen.github.io/cropperjs/images/picture.jpg"
        };
        private Breakpoint Start;

        public Dictionary<string, object> InputAttributes { get; set; } =
            new Dictionary<string, object>()
            {
                { "loading", "lazy" },
                { "test-Attribute", "123-test" },
                { "crossorigin", "anonymous" },
                { "alt", "Cropper.Blazor demo image" }
            };

        [Inject] private IBrowserViewportService BrowserViewportService { get; set; } = null!;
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
            StateHasChanged();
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
            CropperComponent?.Reset();
        }

        private async Task CenterContain()
        {
            await CenterFitAsync(CropperImageFit.Contain);
        }

        private async Task CenterCover()
        {
            await CenterFitAsync(CropperImageFit.Cover);
        }

        private Task CenterFitAsync(CropperImageFit fit)
        {
            CropperComponent?.Center(fit.ToEnumString());
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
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

            if (oldSrc.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
            {
                await UrlImageInterop.RevokeObjectUrlAsync(oldSrc);
            }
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

                ImageReceiver imageReceiver = _importInputFile?.Element is ElementReference inputElement
                    ? await UrlImageInterop.GetImageFromInputElementInBackgroundAsync(inputElement)
                    : await UrlImageInterop.GetImageUsingStreamingInBackgroundAsync(imageFile, imageFile.Size);

                try
                {
                    using MemoryStream urlStream = await imageReceiver.GetImageChunkStreamAsync();
                    string newSrc = Encoding.UTF8.GetString(urlStream.ToArray());

                    Src = newSrc;
                    IsAvailableInitCropper = true;
                    IsErrorLoadImage = false;

                    CropperComponent?.Destroy();
                    if (oldSrc.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
                    {
                        await UrlImageInterop.RevokeObjectUrlAsync(oldSrc);
                    }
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

        public void MoveTo(decimal x, decimal? y)
        {
            CropperComponent?.MoveTo(x, y);
        }

        public async void OnCropEndEvent(JSEventData<CropEndEvent> cropEndJSEvent)
        {
            await RefreshSelectionItemsAsync();
        }

        public async void OnCropEvent(JSEventData<CropEvent> cropJSEvent)
        {
            if (cropJSEvent?.Detail is not null)
            {
                ScaleXValue = cropJSEvent.Detail.ScaleX;
                ScaleYValue = cropJSEvent.Detail.ScaleY;

                decimal width = Math.Round(cropJSEvent.Detail.Width ?? 0);
                decimal height = Math.Round(cropJSEvent.Detail.Height ?? 0);

                if (_isSelectionClearing || (width == 0 && height == 0))
                {
                    _isSelectionClearing = width != 0 || height != 0;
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

                        CropperComponent!.SetCropBoxData(new SetCropBoxDataOptions
                        {
                            Width = nWidth,
                            Height = nHeight
                        });
                    }
                }
            }
        }

        public async void OnCropMoveEvent(JSEventData<CropMoveEvent> cropMoveJSEvent)
        {
            await Task.CompletedTask;
        }

        public async void OnCropReadyEvent(JSEventData<CropReadyEvent> jSEventData)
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
            Destroy();
            StateHasChanged();
        }

        public void OnLoadImageEvent()
        {
        }

        public async void OnZoomEvent(JSEventData<ZoomEvent> zoomJSEvent)
        {
            if (zoomJSEvent.Detail is not null)
            {
                await InvokeAsync(() => GetSetCropperData?.OnZoomEvent(zoomJSEvent.Detail));
            }
        }

        public async Task ReplaceImageAsync(InputFileChangeEventArgs inputFileChangeEventArgs)
        {
            IBrowserFile? imageFile = inputFileChangeEventArgs.File;

            if (imageFile is not null && CropperComponent is not null)
            {
                string oldSrc = Src;

                if (IsErrorLoadImage)
                {
                    IsAvailableInitCropper = true;
                    IsErrorLoadImage = false;
                }
                else
                {
                    IsAvailableInitCropper = false;
                }

                ImageReceiver imageReceiver = _replaceInputFile?.Element is ElementReference inputElement
                    ? await CropperComponent.ReplaceFromInputElementInBackgroundAsync(inputElement)
                    : await CropperComponent.ReplaceInBackgroundAsync(imageFile, maxAllowedSize: imageFile.Size);

                try
                {
                    using MemoryStream urlStream = await imageReceiver.GetImageChunkStreamAsync();
                    Src = Encoding.UTF8.GetString(urlStream.ToArray());

                    if (oldSrc.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
                    {
                        await UrlImageInterop.RevokeObjectUrlAsync(oldSrc);
                    }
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

        public void Scale(decimal? scaleX, decimal? scaleY)
        {
            CropperComponent?.Scale(scaleX ?? 0, scaleY ?? 0);
        }

        public void SetAspectRatio(decimal aspectRatio)
        {
            Options.AspectRatio = aspectRatio;
            IsFreeAspectRatioEnabled = aspectRatio == 0m;
            CropperComponent?.SetAspectRatio(aspectRatio);
        }

        public void SetCanvasData(SetCanvasDataOptions setCanvasDataOptions)
        {
            CropperComponent?.SetCanvasData(setCanvasDataOptions);
        }

        public void SetCropBoxData(SetCropBoxDataOptions cropBoxDataOptions)
        {
            CropperComponent?.SetCropBoxData(cropBoxDataOptions);
        }

        public void SetCropperFace(CropperFace cropperFace)
        {
            CropperFace = cropperFace;
            JSRuntime!.InvokeVoidAsync("cropper.setSelectionShape", CropperComponent!.CropperComponentId, GetCropperFaceValue(cropperFace));
        }

        private static string GetCropperFaceValue(CropperFace cropperFace) => cropperFace switch
        {
            CropperFace.Close => "close",
            CropperFace.Pentagon => "pentagon",
            CropperFace.Circle => "circle",
            CropperFace.Arrow => "arrow",
            _ => "default"
        };

        public void SetData(SetDataOptions setDataOptions)
        {
            CropperComponent?.SetData(setDataOptions);
        }

        public async Task SetViewMode(CropperViewMode viewMode)
        {
            ViewMode = viewMode;
            await ApplyViewModeAsync();
        }

        private async Task ApplyViewModeAsync()
        {
            await JSRuntime!.InvokeVoidAsync("window.cropperViewMode.attach", CropperContainer, (int)ViewMode);
        }

        public void ZoomTo(decimal ratio, decimal pivotX, decimal pivotY)
        {
            CropperComponent?.ZoomTo(ratio, pivotX, pivotY);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (disposing)
            {
                _reinitializeDebounceCts?.Cancel();
                _reinitializeDebounceCts?.Dispose();
                _reinitializeDebounceCts = null;
                Destroy();
                CropperComponent?.DisposeAsync();
            }
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                await BrowserViewportService.SubscribeAsync(this, fireImmediately: true);

                StateHasChanged();
            }

            await base.OnAfterRenderAsync(firstRender);
        }

        public async ValueTask DisposeAsync()
        {
            _reinitializeDebounceCts?.Cancel();
            _reinitializeDebounceCts?.Dispose();
            _reinitializeDebounceCts = null;

            await BrowserViewportService.UnsubscribeAsync(this);

            try
            {
                if (JSRuntime is not null)
                {
                    await JSRuntime.InvokeVoidAsync("window.cropperViewMode.detach", CropperContainer);
                }

                if (Src.StartsWith("blob:", StringComparison.OrdinalIgnoreCase))
                {
                    await UrlImageInterop.RevokeObjectUrlAsync(Src);
                }
            }
            catch (JSDisconnectedException)
            {
            }
        }

        Guid IBrowserViewportObserver.Id { get; } = Guid.NewGuid();

        ResizeOptions IBrowserViewportObserver.ResizeOptions { get; } = new()
        {
            ReportRate = 250,
            NotifyOnBreakpointOnly = true
        };

        Task IBrowserViewportObserver.NotifyBrowserViewportChangeAsync(BrowserViewportEventArgs browserViewportEventArgs)
        {
            if (browserViewportEventArgs.IsImmediate)
            {
                Start = browserViewportEventArgs.Breakpoint;
            }

            return InvokeAsync(StateHasChanged);
        }

        protected override void OnInitialized()
        {
            Options = new Options()
            {
                AspectRatio = 1.7777777777777777m
            };
        }

        private void Clear()
        {
            CropperComponent?.Clear();
        }

        private void Crop()
        {
            CropperComponent?.Crop();
        }

        private void Destroy()
        {
            CropperComponent?.Destroy();
            UrlImageInterop.RevokeObjectUrlAsync(Src);
        }

        private void Disable()
        {
            CropperComponent?.Disable();
        }

        private void Enable()
        {
            CropperComponent?.Enable();
        }

        private void Move(decimal offsetX, decimal? offsetY)
        {
            CropperComponent?.Move(offsetX, offsetY);
        }

        private void Reset()
        {
            _ = GetSetCropperData?.ResetSettingsAsync();
            SelectionLimits.Clear();
            SelectionItems = [];
            CropperComponent?.Reset();
        }

        private void ResetCropperSelection()
        {
            CropperComponent?.Reset();
        }

        private void ReinitializeCropper()
        {
            Options.SelectionMaximumCount = MaximumSelectionCount;
            CropperComponent?.Destroy();
            CropperComponent?.InitCropper();
        }

        private void Rotate(decimal degree)
        {
            CropperComponent?.Rotate(degree);
        }

        private void ScaleX(decimal? scaleX)
        {
            CropperComponent?.ScaleX(scaleX ?? 0);
        }

        private void ScaleY(decimal? scaleY)
        {
            CropperComponent?.ScaleY(scaleY ?? 0);
        }

        private void SetCropDragMode()
        {
            CropperComponent?.SetDragMode(DragMode.Crop);
        }

        private void SetMoveDragMode()
        {
            CropperComponent?.SetDragMode(DragMode.Move);
        }

        private void Zoom(decimal ratio)
        {
            CropperComponent?.Zoom(ratio);
        }
    }
}
