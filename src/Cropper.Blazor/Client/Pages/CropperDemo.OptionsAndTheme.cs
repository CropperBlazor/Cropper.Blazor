using System.Collections.Frozen;
using System.Globalization;
using Cropper.Blazor.Models;

namespace Cropper.Blazor.Client.Pages
{
    public partial class CropperDemo
    {
        private readonly record struct BooleanOptionAccessor(
            string Name,
            Func<Options, bool?> Getter,
            Action<Options, bool?> Setter);

        private static readonly BooleanOptionAccessor[] BooleanOptionProperties =
        [
            new(nameof(Options.AutoCrop), static o => o.AutoCrop, static (o, v) => o.AutoCrop = v),
            new(nameof(Options.Background), static o => o.Background, static (o, v) => o.Background = v),
            new(nameof(Options.Center), static o => o.Center, static (o, v) => o.Center = v),
            new(nameof(Options.CropBoxMovable), static o => o.CropBoxMovable, static (o, v) => o.CropBoxMovable = v),
            new(nameof(Options.CropBoxResizable), static o => o.CropBoxResizable, static (o, v) => o.CropBoxResizable = v),
            new(nameof(Options.Disabled), static o => o.Disabled, static (o, v) => o.Disabled = v),
            new(nameof(Options.Guides), static o => o.Guides, static (o, v) => o.Guides = v),
            new(nameof(Options.Highlight), static o => o.Highlight, static (o, v) => o.Highlight = v),
            new(nameof(Options.Modal), static o => o.Modal, static (o, v) => o.Modal = v),
            new(nameof(Options.Movable), static o => o.Movable, static (o, v) => o.Movable = v),
            new(nameof(Options.Responsive), static o => o.Responsive, static (o, v) => o.Responsive = v),
            new(nameof(Options.Rotatable), static o => o.Rotatable, static (o, v) => o.Rotatable = v),
            new(nameof(Options.Scalable), static o => o.Scalable, static (o, v) => o.Scalable = v),
            new(nameof(Options.Skewable), static o => o.Skewable, static (o, v) => o.Skewable = v),
            new(nameof(Options.Keyboard), static o => o.Keyboard, static (o, v) => o.Keyboard = v),
            new(nameof(Options.Outlined), static o => o.Outlined, static (o, v) => o.Outlined = v),
            new(nameof(Options.ZoomOnTouch), static o => o.ZoomOnTouch, static (o, v) => o.ZoomOnTouch = v),
            new(nameof(Options.ZoomOnWheel), static o => o.ZoomOnWheel, static (o, v) => o.ZoomOnWheel = v),
            new(nameof(Options.Zoomable), static o => o.Zoomable, static (o, v) => o.Zoomable = v),
            new(nameof(Options.CanvasHidden), static o => o.CanvasHidden, static (o, v) => o.CanvasHidden = v),
            new(nameof(Options.ImageHidden), static o => o.ImageHidden, static (o, v) => o.ImageHidden = v),
            new(nameof(Options.ImageZoomAroundCenter), static o => o.ImageZoomAroundCenter, static (o, v) => o.ImageZoomAroundCenter = v),
            new(nameof(Options.ShadeHidden), static o => o.ShadeHidden, static (o, v) => o.ShadeHidden = v),
            new(nameof(Options.HandleHidden), static o => o.HandleHidden, static (o, v) => o.HandleHidden = v),
            new(nameof(Options.HandlePlain), static o => o.HandlePlain, static (o, v) => o.HandlePlain = v),
            new(nameof(Options.SelectionHidden), static o => o.SelectionHidden, static (o, v) => o.SelectionHidden = v),
            new(nameof(Options.SelectionDynamic), static o => o.SelectionDynamic, static (o, v) => o.SelectionDynamic = v),
            new(nameof(Options.SelectionLinked), static o => o.SelectionLinked, static (o, v) => o.SelectionLinked = v),
            new(nameof(Options.SelectionResizeAroundCenter), static o => o.SelectionResizeAroundCenter, static (o, v) => o.SelectionResizeAroundCenter = v),
            new(nameof(Options.SelectionZoomAroundCenter), static o => o.SelectionZoomAroundCenter, static (o, v) => o.SelectionZoomAroundCenter = v),
            new(nameof(Options.SelectionMultiple), static o => o.SelectionMultiple, static (o, v) => o.SelectionMultiple = v),
            new(nameof(Options.SelectionPrecise), static o => o.SelectionPrecise, static (o, v) => o.SelectionPrecise = v),
            new(nameof(Options.GridHidden), static o => o.GridHidden, static (o, v) => o.GridHidden = v),
            new(nameof(Options.GridBordered), static o => o.GridBordered, static (o, v) => o.GridBordered = v),
            new(nameof(Options.GridCovered), static o => o.GridCovered, static (o, v) => o.GridCovered = v),
            new(nameof(Options.CrosshairHidden), static o => o.CrosshairHidden, static (o, v) => o.CrosshairHidden = v),
            new(nameof(Options.CrosshairCentered), static o => o.CrosshairCentered, static (o, v) => o.CrosshairCentered = v),
            new(nameof(Options.MoveHandleHidden), static o => o.MoveHandleHidden, static (o, v) => o.MoveHandleHidden = v),
            new(nameof(Options.ResizeHandleHidden), static o => o.ResizeHandleHidden, static (o, v) => o.ResizeHandleHidden = v)
        ];

        private static readonly FrozenDictionary<string, Action<Options, bool?>> BooleanOptionSetters =
            BooleanOptionProperties.ToFrozenDictionary(
                static entry => entry.Name,
                static entry => entry.Setter,
                StringComparer.Ordinal);

        public async Task OptionsChecked(string property, bool? newValue)
        {
            if (BooleanOptionSetters.TryGetValue(property, out Action<Options, bool?>? setter))
            {
                setter(Options, newValue);
                if (CropperComponent is not null)
                {
                    await CropperComponent.DestroyAsync();
                    await CropperComponent.InitCropperAsync();
                }
            }
        }

        private Task OptionsChecked((string Property, bool? Value) option)
        {
            return OptionsChecked(option.Property, option.Value);
        }

        private void ScheduleReinitializeCropper(int debounceMilliseconds = 120)
        {
            ReinitializeDebounceCts?.Cancel();
            ReinitializeDebounceCts?.Dispose();
            ReinitializeDebounceCts = new CancellationTokenSource();
            _ = DebounceReinitializeAsync(debounceMilliseconds, ReinitializeDebounceCts.Token);
        }

        private async Task DebounceReinitializeAsync(int debounceMilliseconds, CancellationToken token)
        {
            try
            {
                await Task.Delay(debounceMilliseconds, token);
                if (!token.IsCancellationRequested)
                {
                    await InvokeAsync(ReinitializeCropper);
                }
            }
            catch (TaskCanceledException)
            {
            }
        }

        private void SetAutoCropArea(decimal value)
        {
            Options.AutoCropArea = value;
            ScheduleReinitializeCropper();
        }

        private void SetCanvasHidden(bool value)
        {
            Options.CanvasHidden = value;
            ReinitializeCropper();
        }

        private void SetCanvasBackground(bool value)
        {
            Options.Background = value;
            ReinitializeCropper();
        }

        private void SetCanvasResponsive(bool value)
        {
            Options.Responsive = value;
            ReinitializeCropper();
        }

        private void SetCanvasDisabled(bool value)
        {
            Options.Disabled = value;
            ReinitializeCropper();
        }

        private void SetCanvasThemeColor(string value)
        {
            CanvasThemeColor = NormalizeHexColor(value, CanvasThemeColor);
            Options.CanvasThemeColor = CanvasThemeColor;
            ReinitializeCropper();
        }

        private void SetModalVisible(bool value)
        {
            Options.Modal = value;
            ReinitializeCropper();
        }

        private void SetShadeHidden(bool value)
        {
            Options.ShadeHidden = value;
            ReinitializeCropper();
        }

        private void SetShadeThemeColor(string value)
        {
            ShadeThemeColor = NormalizeHexColor(value, ShadeThemeColor);
            Options.ShadeThemeColor = ToRgba(ShadeThemeColor, ShadeThemeAlpha);
            ReinitializeCropper();
        }

        private void SetShadeThemeAlpha(decimal value)
        {
            ShadeThemeAlpha = Math.Clamp(value, 0, 1);
            Options.ShadeThemeColor = ToRgba(ShadeThemeColor, ShadeThemeAlpha);
            ScheduleReinitializeCropper();
        }

        private void SetCrosshairHidden(bool value)
        {
            Options.CrosshairHidden = value;
            ReinitializeCropper();
        }

        private void SetCrosshairCentered(bool value)
        {
            Options.CrosshairCentered = value;
            ReinitializeCropper();
        }

        private void SetCrosshairThemeColor(string value)
        {
            CrosshairThemeColor = NormalizeHexColor(value, CrosshairThemeColor);
            Options.CrosshairThemeColor = ToRgba(CrosshairThemeColor, CrosshairThemeAlpha);
            ReinitializeCropper();
        }

        private void SetCrosshairThemeAlpha(decimal value)
        {
            CrosshairThemeAlpha = Math.Clamp(value, 0, 1);
            Options.CrosshairThemeColor = ToRgba(CrosshairThemeColor, CrosshairThemeAlpha);
            ScheduleReinitializeCropper();
        }

        private void SetCrosshairVisible(bool value)
        {
            Options.Center = value;
            ReinitializeCropper();
        }

        private void SetGridHidden(bool value)
        {
            Options.GridHidden = value;
            ReinitializeCropper();
        }

        private void SetGridRows(decimal value)
        {
            Options.GridRows = value;
            ReinitializeCropper();
        }

        private void SetGridColumns(decimal value)
        {
            Options.GridColumns = value;
            ReinitializeCropper();
        }

        private void SetGridBordered(bool value)
        {
            Options.GridBordered = value;
            ReinitializeCropper();
        }

        private void SetGridCovered(bool value)
        {
            Options.GridCovered = value;
            ReinitializeCropper();
        }

        private void SetGridThemeColor(string value)
        {
            GridThemeColor = NormalizeHexColor(value, GridThemeColor);
            Options.GridThemeColor = ToRgba(GridThemeColor, GridThemeAlpha);
            ReinitializeCropper();
        }

        private void SetGridThemeAlpha(decimal value)
        {
            GridThemeAlpha = Math.Clamp(value, 0, 1);
            Options.GridThemeColor = ToRgba(GridThemeColor, GridThemeAlpha);
            ReinitializeCropper();
        }

        private void SetGridVisible(bool value)
        {
            Options.Guides = value;
            ReinitializeCropper();
        }

        private void SetImageHidden(bool value)
        {
            Options.ImageHidden = value;
            ReinitializeCropper();
        }

        private void SetImageMovable(bool value)
        {
            Options.Movable = value;
            ReinitializeCropper();
        }

        private void SetImageInitialFit(CropperImageFit value)
        {
            Options.ImageInitialFit = value;
            ReinitializeCropper();
        }

        private void SetImageMinFit(CropperImageFit? value)
        {
            Options.ImageMinFit = value;
            ReinitializeCropper();
        }

        private void SetImageMaxFit(CropperImageFit? value)
        {
            Options.ImageMaxFit = value;
            ReinitializeCropper();
        }

        private void SetImageMinInset(string value)
        {
            Options.ImageMinInset = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            ReinitializeCropper();
        }

        private void SetImageMaxInset(string value)
        {
            Options.ImageMaxInset = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            ReinitializeCropper();
        }

        private void SetImageZoomAroundCenter(bool value)
        {
            Options.ImageZoomAroundCenter = value;
            ReinitializeCropper();
        }

        private void SetShadeBorderRadius(string value)
        {
            Options.ShadeBorderRadius = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            ReinitializeCropper();
        }

        private void SetImageAlt(string value)
        {
            Options.ImageAlt = value;
            ReinitializeCropper();
        }

        private void SetImageRotatable(bool value)
        {
            Options.Rotatable = value;
            ReinitializeCropper();
        }

        private void SetImageScalable(bool value)
        {
            Options.Scalable = value;
            ReinitializeCropper();
        }

        private void SetImageSkewable(bool value)
        {
            Options.Skewable = value;
            ReinitializeCropper();
        }

        private void SetHandleHidden(bool value)
        {
            Options.HandleHidden = value;
            ReinitializeCropper();
        }

        private void SetHandleAction(CropperAction value)
        {
            Options.HandleAction = value;
            ReinitializeCropper();
        }

        private void SetHandlePlain(bool value)
        {
            Options.HandlePlain = value;
            ReinitializeCropper();
        }

        private void SetHandleThemeColor(string value)
        {
            HandleThemeColor = NormalizeHexColor(value, HandleThemeColor);
            Options.HandleThemeColor = ToRgba(HandleThemeColor, HandleThemeAlpha);
            ReinitializeCropper();
        }

        private void SetHandleThemeAlpha(decimal value)
        {
            HandleThemeAlpha = Math.Clamp(value, 0, 1);
            Options.HandleThemeColor = ToRgba(HandleThemeColor, HandleThemeAlpha);
            ReinitializeCropper();
        }

        private void SetMoveHandleHidden(bool value)
        {
            Options.MoveHandleHidden = value;
            ReinitializeCropper();
        }

        private void SetMoveHandleAction(CropperAction value)
        {
            Options.MoveHandleAction = value;
            ReinitializeCropper();
        }

        private void SetMoveHandleThemeColor(string value)
        {
            MoveHandleThemeColor = NormalizeHexColor(value, MoveHandleThemeColor);
            Options.MoveHandleThemeColor = ToRgba(MoveHandleThemeColor, MoveHandleThemeAlpha);
            ReinitializeCropper();
        }

        private void SetMoveHandleThemeAlpha(decimal value)
        {
            MoveHandleThemeAlpha = Math.Clamp(value, 0, 1);
            Options.MoveHandleThemeColor = ToRgba(MoveHandleThemeColor, MoveHandleThemeAlpha);
            ReinitializeCropper();
        }

        private void SetResizeHandleHidden(bool value)
        {
            Options.ResizeHandleHidden = value;
            ReinitializeCropper();
        }

        private void SetResizeHandleThemeColor(string value)
        {
            ResizeHandleThemeColor = NormalizeHexColor(value, ResizeHandleThemeColor);
            Options.ResizeHandleThemeColor = ToRgba(ResizeHandleThemeColor, ResizeHandleThemeAlpha);
            ReinitializeCropper();
        }

        private void SetResizeHandleThemeAlpha(decimal value)
        {
            ResizeHandleThemeAlpha = Math.Clamp(value, 0, 1);
            Options.ResizeHandleThemeColor = ToRgba(ResizeHandleThemeColor, ResizeHandleThemeAlpha);
            ReinitializeCropper();
        }

        private static string NormalizeHexColor(string? value, string fallback) =>
            string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();

        private static string ToRgba(string hexColor, decimal alpha)
        {
            string color = hexColor.TrimStart('#');

            if (color.Length == 3)
            {
                color = string.Concat(color.Select(character => new string(character, 2)));
            }

            if (color.Length != 6
                || !int.TryParse(color[..2], NumberStyles.HexNumber, null, out int red)
                || !int.TryParse(color[2..4], NumberStyles.HexNumber, null, out int green)
                || !int.TryParse(color[4..6], NumberStyles.HexNumber, null, out int blue))
            {
                return hexColor;
            }

            return $"rgba({red}, {green}, {blue}, {Math.Clamp(alpha, 0, 1).ToString("0.##", CultureInfo.InvariantCulture)})";
        }

        private void SetMoveHandleVisible(bool value)
        {
            Options.Highlight = value;
            ReinitializeCropper();
        }

        private void SetSelectionMovable(bool value)
        {
            Options.CropBoxMovable = value;
            ReinitializeCropper();
        }

        private void SetSelectionHidden(bool value)
        {
            Options.SelectionHidden = value;
            ReinitializeCropper();
        }

        private void SetSelectionDynamic(bool value)
        {
            Options.SelectionDynamic = value;
            ReinitializeCropper();
        }

        private void SetSelectionLinked(bool value)
        {
            Options.SelectionLinked = value;
            ReinitializeCropper();
        }

        private void SetSelectionBorderRadius(string value)
        {
            Options.SelectionBorderRadius = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            ReinitializeCropper();
        }

        private void SetSelectionMinInset(string value)
        {
            Options.SelectionMinInset = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            ReinitializeCropper();
        }

        private void SetSelectionMaxInset(string value)
        {
            Options.SelectionMaxInset = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            ReinitializeCropper();
        }

        private void SetSelectionResizeAroundCenter(bool value)
        {
            Options.SelectionResizeAroundCenter = value;
            ReinitializeCropper();
        }

        private void SetSelectionZoomAroundCenter(bool value)
        {
            Options.SelectionZoomAroundCenter = value;
            ReinitializeCropper();
        }

        private void SetSelectionMultiple(bool value)
        {
            Options.SelectionMultiple = value;
            ReinitializeCropper();
        }

        private void SetSelectionKeyboard(bool value)
        {
            Options.Keyboard = value;
            ReinitializeCropper();
        }

        private void SetSelectionOutlined(bool value)
        {
            Options.Outlined = value;
            ReinitializeCropper();
        }

        private void SetSelectionPrecise(bool value)
        {
            Options.SelectionPrecise = value;
            ReinitializeCropper();
        }

        private void SetSelectionResizable(bool value)
        {
            Options.CropBoxResizable = value;
            ReinitializeCropper();
        }

        private void SetSelectionZoomable(bool value)
        {
            Options.Zoomable = value;
            ReinitializeCropper();
        }

        private void SetWheelZoomRatio(decimal value)
        {
            Options.WheelZoomRatio = value;
            ReinitializeCropper();
        }

        private void ResetMainCropperOptionsState()
        {
            Options.CanvasHidden = false;
            Options.Background = true;
            Options.Responsive = true;
            Options.Modal = true;
            Options.Disabled = false;
            Options.ZoomOnTouch = true;
            Options.ZoomOnWheel = true;
            Options.WheelZoomRatio = 0.1m;
            CanvasThemeColor = "#3399ff";
            Options.CanvasThemeColor = CanvasThemeColor;
            Options.ImageHidden = false;
            Options.Rotatable = true;
            Options.Scalable = true;
            Options.Skewable = true;
            Options.Movable = true;
            Options.ImageInitialFit = CropperImageFit.Contain;
            Options.ImageMaxFit = null;
            Options.ImageMinFit = null;
            Options.ImageMaxInset = null;
            Options.ImageMinInset = null;
            Options.ImageZoomAroundCenter = false;
            Options.ImageAlt = "Cropper.Blazor demo image";
            Options.ShadeHidden = null;
            Options.ShadeBorderRadius = null;
            ShadeThemeColor = "#000000";
            ShadeThemeAlpha = 0.65m;
            Options.ShadeThemeColor = ToRgba(ShadeThemeColor, ShadeThemeAlpha);
            Options.HandleHidden = false;
            Options.DragMode = DragMode.Crop;
            Options.HandleAction = null;
            Options.HandlePlain = true;
            HandleThemeColor = "#3399ff";
            HandleThemeAlpha = 0.5m;
            Options.HandleThemeColor = ToRgba(HandleThemeColor, HandleThemeAlpha);
            Options.SelectionHidden = false;
            Options.SelectionOptions = null;
            MinimumSelectionCount = 0;
            MaximumSelectionCount = 5;
            Options.SelectionMaximumCount = MaximumSelectionCount;
            Options.AutoCrop = true;
            Options.AutoCropArea = 0.5m;
            Options.SelectionDynamic = false;
            Options.SelectionLinked = false;
            Options.SelectionBorderRadius = null;
            Options.SelectionMaxInset = null;
            Options.SelectionMinInset = null;
            Options.CropBoxMovable = true;
            Options.CropBoxResizable = true;
            Options.SelectionResizeAroundCenter = false;
            Options.Zoomable = false;
            Options.SelectionZoomAroundCenter = false;
            Options.SelectionMultiple = false;
            Options.Keyboard = false;
            Options.Outlined = false;
            Options.SelectionPrecise = false;
            Options.Guides = true;
            Options.GridHidden = false;
            Options.GridRows = 3;
            Options.GridColumns = 3;
            Options.GridBordered = true;
            Options.GridCovered = true;
            GridThemeColor = "#eeeeee";
            GridThemeAlpha = 0.5m;
            Options.GridThemeColor = ToRgba(GridThemeColor, GridThemeAlpha);
            Options.Center = true;
            Options.CrosshairHidden = false;
            Options.CrosshairCentered = true;
            CrosshairThemeColor = "#eeeeee";
            CrosshairThemeAlpha = 0.5m;
            Options.CrosshairThemeColor = ToRgba(CrosshairThemeColor, CrosshairThemeAlpha);
            Options.Highlight = true;
            Options.MoveHandleHidden = false;
            Options.MoveHandleAction = CropperAction.Move;
            MoveHandleThemeColor = "#ffffff";
            MoveHandleThemeAlpha = 0.35m;
            Options.MoveHandleThemeColor = ToRgba(MoveHandleThemeColor, MoveHandleThemeAlpha);
            Options.ResizeHandleHidden = false;
            ResizeHandleThemeColor = "#3399ff";
            ResizeHandleThemeAlpha = 0.5m;
            Options.ResizeHandleThemeColor = ToRgba(ResizeHandleThemeColor, ResizeHandleThemeAlpha);
            _selectionLimits.Clear();
            SelectionItems = [];
        }

        private void ResetMainCropperSettings()
        {
            ResetMainCropperOptionsState();
            ReinitializeCropper();
        }
    }
}
