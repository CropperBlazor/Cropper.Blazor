using Cropper.Blazor.Client.Components.Demo;
using Cropper.Blazor.Client.Enums;
using Cropper.Blazor.Client.Extensions;
using Cropper.Blazor.Client.Services;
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
        private CropperState CropperState { get; } = new();
        private GetSetCropperData? GetSetCropperData = null!;
        private bool IsFreeAspectRatioEnabled;
        private decimal? CurrentAspectRatio { get; set; } = 16m / 9m;
        private bool IsApplyingSelectionConstraints;
        private bool IsUserInteracting;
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
            IsUserInteracting = false;
            ResetMainCropperOptionsState();
            _selectionLimits.Clear();
            SelectionItems = [];
            CropperFace = CropperFace.Default;
            ViewMode = CropperViewMode.Vm0;
            IsFreeAspectRatioEnabled = false;
            Options.AspectRatio = 16m / 9m;
            CurrentAspectRatio = 16m / 9m;
            await ReinitializeCropperAsync();
            await ApplyViewModeAsync();
            await GetSetCropperData!.ResetSettingsAsync();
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
            IsUserInteracting = false;
            _ = InvokeAsync(HandleCropEndAsync);
        }

        private async Task HandleCropEndAsync()
        {
            if (HasActiveSelectionConstraints())
            {
                await ApplySelectionConstraintsAsync();
            }

            await RefreshSelectionItemsAsync();
        }

        public void OnCropEvent(JSEventData<CropEvent> cropJSEvent)
        {
            if (cropJSEvent?.Detail is null)
            {
                return;
            }

            decimal width = cropJSEvent.Detail.Width ?? 0m;
            decimal height = cropJSEvent.Detail.Height ?? 0m;

            if (IsSelectionClearing || (Math.Round(width) == 0m && Math.Round(height) == 0m))
            {
                IsSelectionClearing = Math.Round(width) != 0m || Math.Round(height) != 0m;
                LiveSelection?.ClearCropData();
                return;
            }

            LiveSelection?.OnCropEvent(cropJSEvent.Detail);
            UpdateCurrentAspectRatio(width, height);

            if (IsUserInteracting || IsApplyingSelectionConstraints || CropperComponent is null || !HasActiveSelectionConstraints())
            {
                return;
            }

            _ = InvokeAsync(() => EnforceSelectionConstraintsAsync(width, height));
        }

        private bool HasActiveSelectionConstraints()
        {
            if (Options.SelectionMultiple == true && _selectionLimits.Values.Any(HasCardLimits))
            {
                return true;
            }

            CroppedDimensionsSettings? dimensions = GetSetCropperData?.CroppedDimensionsSettings;
            if (dimensions is not null
                && (dimensions.MinimumWidth is > 0m
                    || dimensions.MaximumWidth is > 0m
                    || dimensions.MinimumHeight is > 0m
                    || dimensions.MaximumHeight is > 0m))
            {
                return true;
            }

            AspectRatioSettings? aspectSettings = GetSetCropperData?.AspectRatioSettings;
            return IsFreeAspectRatioEnabled
                && aspectSettings is not null
                && (aspectSettings.MinAspectRatio is > 0m || aspectSettings.MaxAspectRatio is > 0m);
        }

        private static bool HasCardLimits(CropperDemoSelectionLimitSettings limits) =>
            limits.HasAnyOverride;

        private Task ApplySelectionConstraintsAsync()
        {
            if (IsApplyingSelectionConstraints || CropperComponent is null)
            {
                return Task.CompletedTask;
            }

            return SafeJsRuntimeExtensions.TryRunAsync(async () =>
            {
                CropBoxData cropBoxData = await CropperComponent.GetCropBoxDataAsync();
                if (cropBoxData.Width <= 0m || cropBoxData.Height <= 0m)
                {
                    return;
                }

                await EnforceSelectionConstraintsAsync(cropBoxData.Width, cropBoxData.Height);
            });
        }

        private async Task EnforceSelectionConstraintsAsync(decimal currentWidth, decimal currentHeight)
        {
            if (IsApplyingSelectionConstraints || CropperComponent is null || currentWidth <= 0m || currentHeight <= 0m)
            {
                return;
            }

            IsApplyingSelectionConstraints = true;
            try
            {
                CroppedDimensionsSettings? dimensions = GetSetCropperData?.CroppedDimensionsSettings;
                AspectRatioSettings? aspectSettings = GetSetCropperData?.AspectRatioSettings;
                decimal? minWidth = dimensions?.MinimumWidth;
                decimal? maxWidth = dimensions?.MaximumWidth;
                decimal? minHeight = dimensions?.MinimumHeight;
                decimal? maxHeight = dimensions?.MaximumHeight;
                decimal? fixedAspectRatio = !IsFreeAspectRatioEnabled && Options.AspectRatio is > 0m
                    ? Options.AspectRatio
                    : null;
                decimal? minAspectRatio = null;
                decimal? maxAspectRatio = null;

                if (Options.SelectionMultiple == true)
                {
                    IReadOnlyList<CropperSelectionData> liveSelections = await CropperComponent.GetSelectionsDataAsync();
                    CropperSelectionData? activeSelection = liveSelections.FirstOrDefault(item => item.Active);
                    if (activeSelection is not null)
                    {
                        fixedAspectRatio = activeSelection.AspectRatio is > 0m ? activeSelection.AspectRatio : null;

                        if (_selectionLimits.TryGetValue(activeSelection.Index, out CropperDemoSelectionLimitSettings? cardLimits)
                            && cardLimits.HasAnyOverride)
                        {
                            if (cardLimits.AspectRatioOverride.HasValue)
                            {
                                fixedAspectRatio = cardLimits.AspectRatioOverride.Value > 0m
                                    ? cardLimits.AspectRatioOverride.Value
                                    : null;
                            }

                            minWidth = cardLimits.MinimumWidth ?? minWidth;
                            maxWidth = cardLimits.MaximumWidth ?? maxWidth;
                            minHeight = cardLimits.MinimumHeight ?? minHeight;
                            maxHeight = cardLimits.MaximumHeight ?? maxHeight;
                            minAspectRatio = cardLimits.MinimumAspectRatio;
                            maxAspectRatio = cardLimits.MaximumAspectRatio;
                        }
                    }
                }

                if (fixedAspectRatio is null)
                {
                    minAspectRatio ??= aspectSettings?.MinAspectRatio;
                    maxAspectRatio ??= aspectSettings?.MaxAspectRatio;
                }

                (decimal? availableWidth, decimal? availableHeight) = await GetAvailableSelectionBoundsAsync();

                (decimal resolvedWidth, decimal resolvedHeight) = SelectionConstraintSolver.ResolveDimensions(
                    currentWidth,
                    currentHeight,
                    minWidth,
                    maxWidth,
                    minHeight,
                    maxHeight,
                    fixedAspectRatio,
                    minAspectRatio,
                    maxAspectRatio,
                    availableWidth,
                    availableHeight);

                if (Math.Abs(resolvedWidth - currentWidth) <= SelectionConstraintSolver.DefaultDimensionTolerance
                    && Math.Abs(resolvedHeight - currentHeight) <= SelectionConstraintSolver.DefaultDimensionTolerance)
                {
                    return;
                }

                await CropperComponent.SetCropBoxDataAsync(new SetCropBoxDataOptions
                {
                    Width = resolvedWidth,
                    Height = resolvedHeight
                });

                UpdateCurrentAspectRatio(resolvedWidth, resolvedHeight);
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
            finally
            {
                IsApplyingSelectionConstraints = false;
            }
        }

        private async Task<(decimal? AvailableWidth, decimal? AvailableHeight)> GetAvailableSelectionBoundsAsync()
        {
            if (CropperComponent is null)
            {
                return (null, null);
            }

            try
            {
                CanvasData canvasData = await CropperComponent.GetCanvasDataAsync();
                decimal canvasWidth = canvasData.Width;
                decimal canvasHeight = canvasData.Height;

                if (canvasWidth <= 0m || canvasHeight <= 0m)
                {
                    ContainerData containerData = await CropperComponent.GetContainerDataAsync();
                    canvasWidth = containerData.Width;
                    canvasHeight = containerData.Height;
                }

                decimal? availableWidth = canvasWidth > 0m ? canvasWidth : null;
                decimal? availableHeight = canvasHeight > 0m ? canvasHeight : null;

                if (ViewMode is CropperViewMode.Vm1 or CropperViewMode.Vm2 && canvasData.Width > 0m && canvasData.Height > 0m)
                {
                    ImageData imageData = await CropperComponent.GetImageDataAsync();
                    if (imageData.Width > 0m && imageData.Height > 0m)
                    {
                        decimal left = Math.Max(canvasData.Left, imageData.Left);
                        decimal top = Math.Max(canvasData.Top, imageData.Top);
                        decimal right = Math.Min(canvasData.Left + canvasData.Width, imageData.Left + imageData.Width);
                        decimal bottom = Math.Min(canvasData.Top + canvasData.Height, imageData.Top + imageData.Height);

                        if (right - left > 1m && bottom - top > 1m)
                        {
                            availableWidth = right - left;
                            availableHeight = bottom - top;
                        }
                    }
                }

                return (availableWidth, availableHeight);
            }
            catch (JSException)
            {
                return (null, null);
            }
            catch (JSDisconnectedException)
            {
                return (null, null);
            }
            catch (TaskCanceledException)
            {
                return (null, null);
            }
            catch (ObjectDisposedException)
            {
                return (null, null);
            }
        }

        public void OnCropMoveEvent(JSEventData<CropMoveEvent> cropMoveJSEvent)
        {
        }

        public void OnCropReadyEvent(JSEventData<CropReadyEvent> jSEventData)
        {
            IsUserInteracting = false;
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
            // Defer C# constraint clamping until OnCropEndEvent so async JS interop
            // never fights live pointer drags and causes selection blinking/jumping.
            IsUserInteracting = true;
        }

        public void OnErrorLoadImageEvent(ErrorEventArgs errorEventArgs)
        {
            IsUserInteracting = false;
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
            if (aspectRatio > 0m)
            {
                CurrentAspectRatio = aspectRatio;
            }

            if (CropperComponent is not null)
            {
                if (Options.SelectionMultiple == true && _selectionLimits.Values.Any(item => item.AspectRatioOverride.HasValue))
                {
                    int selectionCount = await CropperComponent.GetSelectionCountAsync();
                    for (int index = 0; index < selectionCount; index++)
                    {
                        if (!_selectionLimits.TryGetValue(index, out CropperDemoSelectionLimitSettings? limits)
                            || !limits.AspectRatioOverride.HasValue)
                        {
                            await CropperComponent.SetSelectionAspectRatioByIndexAsync(index, aspectRatio);
                        }
                    }

                    await RefreshSelectionItemsAsync();
                }
                else
                {
                    await CropperComponent.SetAspectRatioAsync(aspectRatio);
                }

                await ApplySelectionConstraintsAsync();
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

            await JSRuntime.TryInvokeVoidAsync("window.cropperViewMode.detach", CropperContainer);
            await UrlImageInterop.RevokeObjectUrlAsync(Src);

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
            IsUserInteracting = false;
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

        private Task ResetCropperSelection()
        {
            return ApplySelectionConstraintsAsync();
        }

        private async Task ReinitializeCropperAsync()
        {
            IsUserInteracting = false;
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
            Options.DragMode = DragMode.Crop;
            Options.HandleAction = null;

            if (CropperComponent is not null)
            {
                await CropperComponent.SetDragModeAsync(DragMode.Crop);
            }
        }

        private async Task SetMoveDragMode()
        {
            Options.DragMode = DragMode.Move;
            Options.HandleAction = null;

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
