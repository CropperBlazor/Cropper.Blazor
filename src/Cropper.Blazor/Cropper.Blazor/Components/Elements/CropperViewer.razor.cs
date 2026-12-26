using System;
using System.Threading.Tasks;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Cropper.Blazor.Services;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Renders a live Cropper.js v2 <c>&lt;cropper-viewer&gt;</c> preview synchronized with an active or indexed selection via <see cref="CropperState"/>,
    /// or as a standalone custom element bound to a CSS selector via <see cref="Selection"/>.
    /// </summary>
    public partial class CropperViewer : CropperElementBase
    {
        private CropperState? SubscribedCropperState;
        private Guid? InitializedCropperComponentId;
        private int InitializedCropperStateVersion = CropperInteropDefaults.UninitializedVersion;
        private int InitializedActiveSelectionVersion = CropperInteropDefaults.UninitializedVersion;
        private int? InitializedSelectionIndex;
        private CropperViewerResize? InitializedResize;
        private bool? InitializedSlottable;
        private string? InitializedThemeColor;
        private bool? InitializedHidden;
        private string? InitializedShadowRootMode;
        private bool IsElementRendered;
        private bool HasAppliedViewerOptions;
        private bool HasSyncedStandaloneViewer;
        private string? SyncedStandaloneSelection;
        private CropperViewerResize? SyncedStandaloneResize;
        private bool HasRenderedResize;

        /// <summary>
        /// Provides shared synchronization state between the cropper component and this viewer.
        /// </summary>
        [Parameter]
        public CropperState? CropperState { get; set; }

        /// <summary>
        /// Changes when the viewer should rebind to the currently active selection.
        /// </summary>
        [Parameter]
        public int ActiveSelectionVersion { get; set; }

        /// <summary>
        /// Selection index to preview. When unset, the viewer follows the active selection.
        /// </summary>
        [Parameter]
        public int? SelectionIndex { get; set; }

        /// <summary>
        /// Controls how the <c>&lt;cropper-viewer&gt;</c> element resizes to match the selection aspect ratio.
        /// </summary>
        [Parameter]
        public CropperViewerResize? Resize { get; set; }

        /// <summary>
        /// CSS selector targeting a <c>&lt;cropper-selection&gt;</c> element for standalone usage when <see cref="CropperState"/> is not supplied.
        /// </summary>
        [Parameter]
        public string? Selection { get; set; }

        private bool IsStandalone => CropperState is null;

        private string? ResizeAttribute =>
            FormatResettableEnumAttribute(Resize, ref HasRenderedResize, CropperViewerResize.Vertical);

        private object? SlottableAttribute => FormatBooleanAttribute(Slottable);

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
            base.OnParametersSet();

            if (!ReferenceEquals(SubscribedCropperState, CropperState))
            {
                if (SubscribedCropperState is not null)
                {
                    SubscribedCropperState.CropperInitialized -= OnCropperInitializedAsync;
                }

                SubscribedCropperState = CropperState;

                if (SubscribedCropperState is not null)
                {
                    SubscribedCropperState.CropperInitialized += OnCropperInitializedAsync;
                }

                InitializedCropperComponentId = null;
                InitializedCropperStateVersion = CropperInteropDefaults.UninitializedVersion;
            }
        }

        /// <inheritdoc />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);
            IsElementRendered = true;

            if (IsStandalone)
            {
                ICropperJsInterop? cropperJsInterop = CropperJsInterop;

                if (cropperJsInterop is not null && ShouldSyncStandaloneViewer())
                {
                    bool synced = false;

                    await SafeJsInterop.TryIgnoreDisconnectAsync(async ValueTask () =>
                    {
                        synced = await cropperJsInterop.SyncStandaloneViewerAsync(ElementReference);
                    });

                    if (await TryUnobserveIfDisposedAsync(cropperJsInterop))
                    {
                        return;
                    }

                    if (synced)
                    {
                        HasSyncedStandaloneViewer = true;
                        SyncedStandaloneSelection = Selection;
                        SyncedStandaloneResize = Resize;
                    }
                }

                return;
            }

            HasSyncedStandaloneViewer = false;
            SyncedStandaloneSelection = null;
            SyncedStandaloneResize = null;

            if (CropperState!.CropperComponent is not null)
            {
                await OnCropperInitializedAsync(CropperState.CropperComponent);
            }
        }

        /// <inheritdoc />
        public override async ValueTask DisposeAsync()
        {
            if (SubscribedCropperState is not null)
            {
                SubscribedCropperState.CropperInitialized -= OnCropperInitializedAsync;
                SubscribedCropperState = null;
            }

            bool shouldUnobserve = IsElementRendered;
            IsElementRendered = false;

            await base.DisposeAsync();

            ICropperJsInterop? cropperJsInterop = CropperJsInterop;

            if (shouldUnobserve && cropperJsInterop is not null)
            {
                await SafeJsInterop.TryIgnoreDisconnectAsync(
                    () => cropperJsInterop.UnobserveViewerResizeAsync(ElementReference));
            }

            GC.SuppressFinalize(this);
        }

        private bool HasViewerOptions =>
            Resize.HasValue
            || Slottable.HasValue
            || !string.IsNullOrEmpty(ThemeColor)
            || Hidden.HasValue
            || !string.IsNullOrEmpty(ShadowRootMode);

        private ViewerElementOptions? BuildViewerOptions()
        {
            if (!HasViewerOptions && !HasAppliedViewerOptions)
            {
                return null;
            }

            return new ViewerElementOptions
            {
                Resize = Resize,
                Slottable = Slottable,
                ThemeColor = ThemeColor,
                Hidden = Hidden,
                ShadowRootMode = ShadowRootMode
            };
        }

        private bool ShouldSyncStandaloneViewer()
        {
            return !HasSyncedStandaloneViewer
                || !string.Equals(SyncedStandaloneSelection, Selection, StringComparison.Ordinal)
                || SyncedStandaloneResize != Resize;
        }

        private bool ShouldReinitialize(CropperComponent cropperComponent)
        {
            return InitializedCropperComponentId != cropperComponent.CropperComponentId
                || InitializedCropperStateVersion != CropperState!.Version
                || InitializedActiveSelectionVersion != ActiveSelectionVersion
                || InitializedSelectionIndex != SelectionIndex
                || InitializedResize != Resize
                || InitializedSlottable != Slottable
                || !string.Equals(InitializedThemeColor, ThemeColor, StringComparison.Ordinal)
                || InitializedHidden != Hidden
                || !string.Equals(InitializedShadowRootMode, ShadowRootMode, StringComparison.Ordinal);
        }

        private async ValueTask OnCropperInitializedAsync(CropperComponent cropperComponent)
        {
            ICropperJsInterop? cropperJsInterop = CropperJsInterop;

            if (IsDisposed
                || !IsElementRendered
                || cropperJsInterop is null
                || CropperState is null
                || !ShouldReinitialize(cropperComponent))
            {
                return;
            }

            int targetStateVersion = CropperState.Version;
            bool initialized = false;

            await SafeJsInterop.TryIgnoreDisconnectAsync(async ValueTask () =>
            {
                ViewerElementOptions? viewerOptions = BuildViewerOptions();

                if (viewerOptions is null)
                {
                    await cropperJsInterop.InitializeViewerAsync(
                        cropperComponent.CropperComponentId,
                        ElementReference,
                        selectionIndex: SelectionIndex);
                }
                else
                {
                    await cropperJsInterop.InitializeViewerAsync(
                        cropperComponent.CropperComponentId,
                        ElementReference,
                        viewerOptions,
                        selectionIndex: SelectionIndex);
                }

                initialized = true;
            });

            if (await TryUnobserveIfDisposedAsync(cropperJsInterop))
            {
                return;
            }

            if (initialized)
            {
                InitializedCropperComponentId = cropperComponent.CropperComponentId;
                InitializedCropperStateVersion = targetStateVersion;
                InitializedActiveSelectionVersion = ActiveSelectionVersion;
                InitializedSelectionIndex = SelectionIndex;
                InitializedResize = Resize;
                InitializedSlottable = Slottable;
                InitializedThemeColor = ThemeColor;
                InitializedHidden = Hidden;
                InitializedShadowRootMode = ShadowRootMode;
                HasAppliedViewerOptions = HasViewerOptions;
            }
        }

        private async ValueTask<bool> TryUnobserveIfDisposedAsync(ICropperJsInterop cropperJsInterop)
        {
            if (!IsDisposed)
            {
                return false;
            }

            await SafeJsInterop.TryIgnoreDisconnectAsync(
                () => cropperJsInterop.UnobserveViewerResizeAsync(ElementReference));
            return true;
        }
    }
}
