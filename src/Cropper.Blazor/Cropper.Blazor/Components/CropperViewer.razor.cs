using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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
    public partial class CropperViewer : IAsyncDisposable, IDisposable
    {
        [Inject]
        private ICropperJsInterop CropperJsInterop { get; set; } = null!;

        private CropperState? SubscribedCropperState;
        private Guid? InitializedCropperComponentId;
        private int InitializedCropperStateVersion = -1;
        private int InitializedActiveSelectionVersion = -1;
        private int? InitializedSelectionIndex;
        private CropperViewerResize? InitializedResize;
        private bool? InitializedSlottable;
        private string? InitializedThemeColor;
        private bool? InitializedHidden;
        private string? InitializedShadowRootMode;

        /// <summary>
        /// User class names, separated by space.
        /// </summary>
        [Parameter]
        public string Class { get; set; } = null!;

        /// <summary>
        /// Captures all additional attributes passed to the component that do not match declared [Parameter] properties.
        /// These attributes can be applied ("splatted") onto a rendered HTML element using the Razor `@attributes` directive.
        /// You can pass standard Blazor event handlers (like `@onclick`, `@oninput`, etc.) in this dictionary as well.
        /// The supported DOM events are defined in <see cref="Microsoft.AspNetCore.Components.Web.EventHandlers"/> via <see cref="EventHandlerAttribute"/>.
        /// The dictionary key should match the event name (e.g., `onclick`, `oninput`) or any valid HTML attribute.
        /// </summary>
        [Parameter(CaptureUnmatchedValues = true)]
        public Dictionary<string, object> InputAttributes { get; set; } = null!;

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

        /// <summary>
        /// Enables or disables the default slot on the <c>&lt;cropper-viewer&gt;</c> element.
        /// </summary>
        [Parameter]
        public bool? Slottable { get; set; }

        /// <summary>
        /// Sets the theme color of the <c>&lt;cropper-viewer&gt;</c> element.
        /// </summary>
        [Parameter]
        public string? ThemeColor { get; set; }

        /// <summary>
        /// Hides the <c>&lt;cropper-viewer&gt;</c> element when set to <see langword="true"/>.
        /// </summary>
        [Parameter]
        public bool? Hidden { get; set; }

        /// <summary>
        /// Sets the shadow root mode of the <c>&lt;cropper-viewer&gt;</c> element (for example <c>"open"</c> or <c>"closed"</c>).
        /// </summary>
        [Parameter]
        public string? ShadowRootMode { get; set; }

        private ElementReference? CropperViewerReference;

        private bool IsStandalone => CropperState is null && !string.IsNullOrWhiteSpace(Selection);

        private string? ResizeAttribute => Resize?.ToEnumString();

        private object? SlottableAttribute => Slottable.HasValue ? (Slottable.Value ? true : "false") : null;

        /// <inheritdoc />
        protected override void OnParametersSet()
        {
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
                InitializedCropperStateVersion = -1;
            }
        }

        /// <inheritdoc />
        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (IsStandalone)
            {
                if (firstRender && CropperJsInterop is not null)
                {
                    await SafeJsInterop.TryIgnoreDisconnectAsync(() => CropperJsInterop.TryLoadModuleAsync());
                }

                return;
            }

            if (CropperState?.CropperComponent is not null)
            {
                await OnCropperInitializedAsync(CropperState.CropperComponent);
            }
        }

        /// <summary>
        /// Detaches this viewer from <see cref="CropperState"/> initialization notifications.
        /// </summary>
        public void Dispose()
        {
            if (SubscribedCropperState is not null)
            {
                SubscribedCropperState.CropperInitialized -= OnCropperInitializedAsync;
                SubscribedCropperState = null;
            }

            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Asynchronously detaches this viewer from <see cref="CropperState"/> initialization notifications.
        /// </summary>
        public ValueTask DisposeAsync()
        {
            Dispose();
            GC.SuppressFinalize(this);
            return ValueTask.CompletedTask;
        }

        private bool HasViewerOptions =>
            Resize.HasValue
            || Slottable.HasValue
            || !string.IsNullOrEmpty(ThemeColor)
            || Hidden.HasValue
            || !string.IsNullOrEmpty(ShadowRootMode);

        private ViewerElementOptions? BuildViewerOptions()
        {
            if (!HasViewerOptions)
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

        private bool ShouldReinitialize(CropperComponent cropperComponent)
        {
            return InitializedCropperComponentId != cropperComponent.CropperComponentId
                || InitializedCropperStateVersion != CropperState?.Version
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
            if (!CropperViewerReference.HasValue || !ShouldReinitialize(cropperComponent))
            {
                return;
            }

            await SafeJsInterop.TryIgnoreDisconnectAsync(async ValueTask () =>
            {
                ViewerElementOptions? viewerOptions = BuildViewerOptions();

                if (viewerOptions is null)
                {
                    await CropperJsInterop.InitializeViewerAsync(
                        cropperComponent.CropperComponentId,
                        CropperViewerReference.Value,
                        selectionIndex: SelectionIndex);
                }
                else
                {
                    await CropperJsInterop.InitializeViewerAsync(
                        cropperComponent.CropperComponentId,
                        CropperViewerReference.Value,
                        viewerOptions,
                        selectionIndex: SelectionIndex);
                }

                InitializedCropperComponentId = cropperComponent.CropperComponentId;
                InitializedCropperStateVersion = CropperState?.Version ?? InitializedCropperStateVersion;
                InitializedActiveSelectionVersion = ActiveSelectionVersion;
                InitializedSelectionIndex = SelectionIndex;
                InitializedResize = Resize;
                InitializedSlottable = Slottable;
                InitializedThemeColor = ThemeColor;
                InitializedHidden = Hidden;
                InitializedShadowRootMode = ShadowRootMode;
            });
        }
    }
}
