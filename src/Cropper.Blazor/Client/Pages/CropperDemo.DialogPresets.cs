using Cropper.Blazor.Models;

namespace Cropper.Blazor.Client.Pages
{
    public partial class CropperDemo
    {
        // =====================================================================
        // Canvas & Shade Presets
        // =====================================================================

        private void ApplyCanvasDarkShadePreset()
        {
            Options.Background = true;
            Options.Modal = true;
            Options.ShadeHidden = false;
            Options.Disabled = false;
            Options.CanvasHidden = false;
            ShadeThemeColor = "#000000";
            ShadeThemeAlpha = 0.65m;
            Options.ShadeThemeColor = ToRgba(ShadeThemeColor, ShadeThemeAlpha);
            Options.ShadeBorderRadius = null;
            ReinitializeCropper();
        }

        private void ApplyCanvasLightShadePreset()
        {
            Options.Background = true;
            Options.Modal = true;
            Options.ShadeHidden = false;
            Options.Disabled = false;
            Options.CanvasHidden = false;
            ShadeThemeColor = "#ffffff";
            ShadeThemeAlpha = 0.55m;
            Options.ShadeThemeColor = ToRgba(ShadeThemeColor, ShadeThemeAlpha);
            Options.ShadeBorderRadius = "16px";
            ReinitializeCropper();
        }

        private void ApplyCanvasTransparentPreset()
        {
            Options.Background = false;
            Options.Modal = false;
            Options.ShadeHidden = true;
            Options.Disabled = false;
            Options.CanvasHidden = false;
            ReinitializeCropper();
        }

        private void ApplyCanvasDisabledPreset()
        {
            Options.Disabled = true;
            ReinitializeCropper();
        }

        // =====================================================================
        // Image (<cropper-image>) Presets
        // =====================================================================

        private void ApplyImageContainPreset()
        {
            Options.ImageHidden = false;
            Options.ImageInitialFit = CropperImageFit.Contain;
            Options.ImageMinFit = null;
            Options.ImageMaxFit = null;
            Options.ImageMinInset = null;
            Options.ImageMaxInset = null;
            ReinitializeCropper();
        }

        private void ApplyImageCoverPreset()
        {
            Options.ImageHidden = false;
            Options.ImageInitialFit = CropperImageFit.Cover;
            Options.ImageMinFit = CropperImageFit.Cover;
            Options.ImageMaxFit = null;
            Options.ImageMinInset = null;
            Options.ImageMaxInset = "0";
            ReinitializeCropper();
        }

        private void ApplyImageLockedPreset()
        {
            Options.Movable = false;
            Options.Rotatable = false;
            Options.Scalable = false;
            Options.Skewable = false;
            ReinitializeCropper();
        }

        private void ApplyImageInsetSafePreset()
        {
            Options.ImageMinInset = "20px";
            Options.ImageMaxInset = null;
            ReinitializeCropper();
        }

        private void ApplyImageZoomCenterPreset()
        {
            Options.ImageZoomAroundCenter = true;
            Options.Scalable = true;
            ReinitializeCropper();
        }

        private void ApplyImageResetPreset()
        {
            Options.ImageHidden = false;
            Options.Movable = true;
            Options.Rotatable = true;
            Options.Scalable = true;
            Options.Skewable = true;
            Options.ImageZoomAroundCenter = false;
            Options.ImageInitialFit = CropperImageFit.Contain;
            Options.ImageMinFit = null;
            Options.ImageMaxFit = null;
            Options.ImageMinInset = null;
            Options.ImageMaxInset = null;
            ReinitializeCropper();
        }

        // =====================================================================
        // Selection (<cropper-selection>) Presets
        // =====================================================================

        private void ApplySelectionCircleAvatarPreset()
        {
            Options.AspectRatio = 1m;
            CurrentAspectRatio = 1m;
            IsFreeAspectRatioEnabled = false;
            Options.AutoCropArea = 0.7m;
            Options.Outlined = true;
            Options.SelectionBorderRadius = "50%";
            Options.ShadeBorderRadius = "50%";
            ReinitializeCropper();
        }

        private void ApplySelectionRoundedCardPreset()
        {
            Options.Outlined = true;
            Options.SelectionBorderRadius = "24px";
            Options.ShadeBorderRadius = "24px";
            ReinitializeCropper();
        }

        private void ApplySelectionOutlinedKeyboardPreset()
        {
            Options.Outlined = true;
            Options.Keyboard = true;
            Options.CropBoxMovable = true;
            Options.CropBoxResizable = true;
            ReinitializeCropper();
        }

        private void ApplySelectionDynamicLinkedPreset()
        {
            Options.SelectionDynamic = true;
            Options.SelectionLinked = true;
            Options.Zoomable = true;
            Options.SelectionZoomAroundCenter = true;
            ReinitializeCropper();
        }

        private void ApplySelectionFullCoveragePreset()
        {
            Options.AspectRatio = 0m;
            IsFreeAspectRatioEnabled = true;
            Options.AutoCropArea = 1.0m;
            Options.SelectionBorderRadius = null;
            Options.ShadeBorderRadius = null;
            Options.SelectionMinInset = null;
            Options.SelectionMaxInset = null;
            ReinitializeCropper();
        }

        // =====================================================================
        // Guides & Handles Presets
        // =====================================================================

        private void ApplyGuidesThirdsPreset()
        {
            Options.Guides = true;
            Options.GridHidden = false;
            Options.GridRows = 3;
            Options.GridColumns = 3;
            Options.Center = true;
            Options.CrosshairHidden = false;
            Options.Highlight = true;
            Options.MoveHandleHidden = false;
            ReinitializeCropper();
        }

        private void ApplyGuidesFineGridPreset()
        {
            Options.Guides = true;
            Options.GridHidden = false;
            Options.GridRows = 6;
            Options.GridColumns = 6;
            Options.GridBordered = true;
            Options.GridCovered = true;
            ReinitializeCropper();
        }

        private void ApplyGuidesMinimalPreset()
        {
            Options.Guides = false;
            Options.Center = false;
            Options.Highlight = false;
            ReinitializeCropper();
        }

        private void ApplyGuidesHighContrastPreset()
        {
            ResizeHandleThemeColor = "#ff9800";
            ResizeHandleThemeAlpha = 1m;
            Options.ResizeHandleThemeColor = ToRgba(ResizeHandleThemeColor, ResizeHandleThemeAlpha);
            GridThemeColor = "#ffffff";
            GridThemeAlpha = 0.85m;
            Options.GridThemeColor = ToRgba(GridThemeColor, GridThemeAlpha);
            Options.HandlePlain = false;
            ReinitializeCropper();
        }

        // =====================================================================
        // Export & Quality Presets
        // =====================================================================

        private void ApplyExportLosslessPngPreset()
        {
            CroppedImageMimeType = "image/png";
            CroppedImageFillColor = "transparent";
            CroppedImageQuality = 1;
            CroppedImageSmoothingQuality = ImageSmoothingQuality.High;
            CroppedImageMinimumWidth = null;
            CroppedImageMaximumWidth = null;
            CroppedImageMinimumHeight = null;
            CroppedImageMaximumHeight = null;
        }

        private void ApplyExportCompactWebpPreset()
        {
            CroppedImageMimeType = "image/webp";
            CroppedImageFillColor = "transparent";
            CroppedImageQuality = 0.8;
            CroppedImageSmoothingQuality = ImageSmoothingQuality.High;
        }

        private void ApplyExportJpegWhiteFillPreset()
        {
            CroppedImageMimeType = "image/jpeg";
            CroppedImageFillColor = "#ffffff";
            CroppedImageQuality = 0.85;
            CroppedImageSmoothingQuality = ImageSmoothingQuality.High;
        }

        private Task ApplyExportAvatar512PresetAsync() =>
            GetCroppedCanvasDataURL(CreatePresetCroppedCanvasOptions(512, 512));

        // =====================================================================
        // Multi-Selection Manager Presets
        // =====================================================================

        private async Task ApplyMultiSelectionSinglePresetAsync()
        {
            _selectionLimits.Clear();
            Options.SelectionMultiple = false;
            Options.SelectionOptions = null;
            await ReinitializeCropperAsync();
            await RefreshSelectionItemsAsync();
        }

        private async Task ApplyMultiSelectionClearAllPresetAsync()
        {
            _selectionLimits.Clear();
            MinimumSelectionCount = 0;
            if (CropperComponent is null)
            {
                return;
            }

            int count = await CropperComponent.GetSelectionCountAsync();
            for (int index = count - 1; index >= 0; index--)
            {
                await CropperComponent.RemoveSelectionByIndexAsync(index);
            }

            await CropperComponent.ClearSelectionAsync();
            await Task.Delay(50);
            IsSelectionClearing = true;
            LiveSelection?.ClearCropData();
            await RefreshSelectionItemsAsync();
        }

        // =====================================================================
        // Limits & Data Presets
        // =====================================================================

        private Task ApplyLimitsAvatarPresetAsync() =>
            GetSetCropperData?.CroppedDimensionsSettings?.ApplyLimitsAsync(128, 512, 128, 512)
            ?? Task.CompletedTask;

        private async Task ApplyLimitsZoomLockPresetAsync()
        {
            if (GetSetCropperData?.ZoomRatioSettings is not null)
            {
                await GetSetCropperData.ZoomRatioSettings.ApplyLimitsAsync(0.5m, 2.0m);
            }
        }

        private async Task ApplyLimitsFreeRatioRangePresetAsync()
        {
            await SetAspectRatio(0m);
            if (GetSetCropperData?.AspectRatioSettings is not null)
            {
                await GetSetCropperData.AspectRatioSettings.ApplyRangeAsync(0.5m, 2.0m);
            }
        }

        private async Task ApplyLimitsClearPresetAsync()
        {
            if (GetSetCropperData is not null)
            {
                await GetSetCropperData.ResetSettingsAsync();
            }
        }
    }
}

