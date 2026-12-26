using Cropper.Blazor.Client.Components.Demo;
using Cropper.Blazor.Client.Enums;
using Cropper.Blazor.Client.Services;
using Cropper.Blazor.Models;

namespace Cropper.Blazor.Client.Pages
{
    public partial class CropperDemo
    {
        private async Task ChangeSelectionAsync()
        {
            await ChangeSelectionAsync(160, 90);
        }

        private async Task ChangeSelectionAsync(decimal width, decimal height)
        {
            (width, height) = await ClampGlobalSelectionDimensionsAsync(width, height);

            await CropperComponent!.ChangeSelectionAsync(0, 0, width, height);
            UpdateCurrentAspectRatio(width, height);
        }

        private async Task CreateMultipleSelectionFiguresAsync()
        {
            _selectionLimits.Clear();
            Options.SelectionMultiple = true;
            Options.SelectionMaximumCount = MaximumSelectionCount;
            Options.DragMode = DragMode.Crop;
            Options.HandleAction = null;
            await ReinitializeCropperAsync();

            await ChangeSelectionByIndexAsync(0, 24, 24, 120, 90, CropperFace.Circle);
            await ChangeSelectionByIndexAsync(1, 168, 40, 110, 110, CropperFace.Pentagon);
            await ChangeSelectionByIndexAsync(2, 300, 48, 130, 80, CropperFace.Arrow);
        }

        private async Task CreateAdvancedMultipleSelectionFiguresAsync()
        {
            await AllowAdvancedSelectionFiguresAsync();

            await ChangeSelectionByIndexAsync(0, 24, 24, 120, 90, CropperFace.Circle);
            await ChangeSelectionByIndexAsync(1, 168, 40, 110, 110, CropperFace.Pentagon);
            await ChangeSelectionByIndexAsync(2, 300, 48, 130, 80, CropperFace.Arrow);
        }

        private async Task AllowAdvancedSelectionFiguresAsync()
        {
            _selectionLimits.Clear();
            Options.SelectionMultiple = true;
            Options.SelectionMaximumCount = MaximumSelectionCount;
            Options.DragMode = DragMode.Crop;
            Options.HandleAction = null;
            Options.SelectionOptions = new SelectionElementOptions
            {
                Multiple = true,
                Movable = true,
                Resizable = true,
                Keyboard = true,
                Outlined = true,
                Precise = true
            };

            await ReinitializeCropperAsync();
            await RefreshSelectionItemsAsync();
        }

        private async Task AddSingleSelectionFigureAsync()
        {
            if (!IsAdvancedSelectionFiguresEnabled)
            {
                await AllowAdvancedSelectionFiguresAsync();
            }

            int nextIndex = SelectionItems.Count;
            if (nextIndex >= MaximumSelectionCount)
            {
                return;
            }

            decimal x = 24 + ((nextIndex % 4) * 96);
            decimal y = 24 + ((nextIndex / 4) * 80);
            decimal aspectRatio = GetSelectionAspectRatio(nextIndex, CropperFace.Default);
            (decimal width, decimal height) = await ClampSelectionDimensionsAsync(nextIndex, 120, 90, aspectRatio);

            await CreateSelectionOnCanvasAsync(x, y, width, height);

            int createdCount = await CropperComponent!.GetSelectionCountAsync();
            int createdIndex = createdCount - 1;
            if (createdIndex >= 0)
            {
                decimal createdAspectRatio = GetSelectionAspectRatio(createdIndex, CropperFace.Default);
                (decimal createdWidth, decimal createdHeight) = createdIndex == nextIndex
                    ? (width, height)
                    : await ClampSelectionDimensionsAsync(createdIndex, 120, 90, createdAspectRatio);

                await CropperComponent.ChangeSelectionByIndexAsync(createdIndex, x, y, createdWidth, createdHeight, createdAspectRatio);
                await CropperComponent.SetSelectionShapeByIndexAsync(createdIndex, string.Empty);
            }

            await RefreshSelectionItemsAsync();
        }

        private async Task AddFiveSelectionFiguresAsync()
        {
            await CreateAdvancedMultipleSelectionFiguresAsync();
            await ChangeSelectionByIndexAsync(3, 436, 60, 96, 96, CropperFace.Circle);
            await ChangeSelectionByIndexAsync(4, 560, 72, 96, 72, CropperFace.Pentagon);
        }

        private async Task RemoveSelectionByIndexAsync(int selectionIndex)
        {
            int selectionCount = await CropperComponent!.GetSelectionCountAsync();

            if (selectionCount <= MinimumSelectionCount)
            {
                return;
            }

            await CropperComponent!.RemoveSelectionByIndexAsync(selectionIndex);
            ReindexSelectionLimitsAfterRemoval(selectionIndex);
            await Task.Delay(50);
            ActiveSelectionVersion++;
            await CropperState.NotifyCropperInitializedAsync(CropperComponent!);
            await RefreshSelectionItemsAsync();
            if (SelectionItems.Count == 0 || SelectionItems.All(item => item.Width <= 0 || item.Height <= 0))
            {
                LiveSelection?.ClearCropData();
            }
        }

        private async Task SetMinimumSelectionCountAsync(int value)
        {
            MinimumSelectionCount = Math.Clamp(value, 0, MaximumSelectionCount);
            await TrimSelectionsToMaximumAsync();
        }

        private async Task SetMaximumSelectionCountAsync(int value)
        {
            MaximumSelectionCount = Math.Max(value, MinimumSelectionCount);
            Options.SelectionMaximumCount = MaximumSelectionCount;
            await TrimSelectionsToMaximumAsync();
        }

        private async Task TrimSelectionsToMaximumAsync()
        {
            if (CropperComponent is null)
            {
                return;
            }

            int selectionCount = await CropperComponent.GetSelectionCountAsync();

            for (int selectionIndex = selectionCount - 1; selectionIndex >= MaximumSelectionCount; selectionIndex--)
            {
                await CropperComponent.RemoveSelectionByIndexAsync(selectionIndex);
                _selectionLimits.Remove(selectionIndex);
            }

            await Task.Delay(50);
            await RefreshSelectionItemsAsync();
        }

        private async Task ChangeSelectionByIndexAsync(int selectionIndex, decimal x, decimal y, decimal width, decimal height, CropperFace cropperFace)
        {
            if (selectionIndex >= MaximumSelectionCount)
            {
                return;
            }

            if (Options.SelectionMultiple != true)
            {
                Options.SelectionMultiple = true;
                await ReinitializeCropperAsync();
            }

            decimal aspectRatio = GetSelectionAspectRatio(selectionIndex, cropperFace);
            (decimal limitedWidth, decimal limitedHeight) = await ClampSelectionDimensionsAsync(selectionIndex, width, height, aspectRatio);

            while (await CropperComponent!.GetSelectionCountAsync() <= selectionIndex)
            {
                if (await CropperComponent.GetSelectionCountAsync() >= MaximumSelectionCount)
                {
                    return;
                }

                await CreateSelectionOnCanvasAsync(x, y, limitedWidth, limitedHeight);
            }

            await CropperComponent.ChangeSelectionByIndexAsync(selectionIndex, x, y, limitedWidth, limitedHeight, aspectRatio);
            await CropperComponent.SetSelectionShapeByIndexAsync(selectionIndex, GetCropperFaceValue(cropperFace));
            await RefreshSelectionItemsAsync();
        }

        private async Task RefreshSelectionItemsAsync()
        {
            if (CropperComponent is null)
            {
                if (SelectionItems.Count != 0)
                {
                    ActiveSelectionVersion++;
                    SelectionItems = [];
                    await InvokeAsync(StateHasChanged);
                }

                return;
            }

            IReadOnlyList<CropperSelectionData> nextSelectionItems = await CropperComponent.GetSelectionsDataAsync();
            int previousActiveIndex = SelectionItems.FirstOrDefault(item => item.Active)?.Index ?? -1;
            int nextActiveIndex = nextSelectionItems.FirstOrDefault(item => item.Active)?.Index ?? -1;

            bool structureChanged = SelectionItems.Count != nextSelectionItems.Count
                || previousActiveIndex != nextActiveIndex;

            if (!structureChanged && AreSelectionListsEquivalent(SelectionItems, nextSelectionItems))
            {
                return;
            }

            if (structureChanged)
            {
                ActiveSelectionVersion++;
            }

            SelectionItems = nextSelectionItems;
            await InvokeAsync(StateHasChanged);
        }

        private static bool AreSelectionListsEquivalent(
            IReadOnlyList<CropperSelectionData> current,
            IReadOnlyList<CropperSelectionData> next)
        {
            if (current.Count != next.Count)
            {
                return false;
            }

            for (int i = 0; i < current.Count; i++)
            {
                CropperSelectionData a = current[i];
                CropperSelectionData b = next[i];

                if (a.Index != b.Index
                    || a.Active != b.Active
                    || a.Zoomable != b.Zoomable
                    || a.AspectRatio != b.AspectRatio
                    || !string.Equals(a.Shape, b.Shape, StringComparison.Ordinal)
                    || Math.Abs(a.X - b.X) >= 0.5m
                    || Math.Abs(a.Y - b.Y) >= 0.5m
                    || Math.Abs(a.Width - b.Width) >= 0.5m
                    || Math.Abs(a.Height - b.Height) >= 0.5m)
                {
                    return false;
                }
            }

            return true;
        }

        private async Task MoveSelectionCardAsync(int selectionIndex, decimal offsetX, decimal offsetY)
        {
            CropperSelectionData? selection = SelectionItems.FirstOrDefault(item => item.Index == selectionIndex);

            if (selection is null)
            {
                return;
            }

            decimal aspectRatio = GetSelectionAspectRatio(selectionIndex, selection.AspectRatio);
            (decimal width, decimal height) = await ClampSelectionDimensionsAsync(selectionIndex, selection.Width, selection.Height, aspectRatio);

            await CropperComponent!.ChangeSelectionByIndexAsync(
                selectionIndex,
                Math.Max(0, selection.X + offsetX),
                Math.Max(0, selection.Y + offsetY),
                width,
                height,
                aspectRatio);

            ActiveSelectionVersion++;
            await RefreshSelectionItemsAsync();
        }

        private async Task MoveSelectionCardAsync((int SelectionIndex, decimal OffsetX, decimal OffsetY) request)
        {
            await MoveSelectionCardAsync(request.SelectionIndex, request.OffsetX, request.OffsetY);
        }

        private async Task ResizeSelectionCardAsync(int selectionIndex, decimal width, decimal height)
        {
            CropperSelectionData? selection = SelectionItems.FirstOrDefault(item => item.Index == selectionIndex);

            if (selection is null)
            {
                return;
            }

            decimal aspectRatio = GetSelectionAspectRatio(selectionIndex, selection.AspectRatio);
            (width, height) = await ClampSelectionDimensionsAsync(selectionIndex, width, height, aspectRatio);

            await CropperComponent!.ChangeSelectionByIndexAsync(
                selectionIndex,
                selection.X,
                selection.Y,
                width,
                height,
                aspectRatio);

            ActiveSelectionVersion++;
            await RefreshSelectionItemsAsync();
        }

        private async Task ResizeSelectionCardAsync((int SelectionIndex, decimal Width, decimal Height) request)
        {
            await ResizeSelectionCardAsync(request.SelectionIndex, request.Width, request.Height);
        }

        private async Task SetSelectionCardFigureAsync(int selectionIndex, string? shape)
        {
            await CropperComponent!.SetSelectionShapeByIndexAsync(selectionIndex, shape ?? GetCropperFaceValue(CropperFace.Default));
            ActiveSelectionVersion++;
            await RefreshSelectionItemsAsync();
        }

        private async Task SetSelectionCardFigureAsync((int SelectionIndex, string? Shape) request)
        {
            await SetSelectionCardFigureAsync(request.SelectionIndex, request.Shape);
        }

        private CropperDemoSelectionLimitSettings GetSelectionLimits(int selectionIndex)
        {
            if (!_selectionLimits.TryGetValue(selectionIndex, out CropperDemoSelectionLimitSettings? limits))
            {
                limits = new CropperDemoSelectionLimitSettings();
                _selectionLimits[selectionIndex] = limits;
            }

            return limits;
        }

        private async Task SetSelectionMinimumWidthAsync(int selectionIndex, decimal? value)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            (limits.MinimumWidth, limits.MaximumWidth) = SelectionConstraintSolver.NormalizeRange(value, limits.MaximumWidth);
            await ApplySelectionLimitsAsync(selectionIndex);
        }

        private async Task SetSelectionMinimumWidthAsync((int SelectionIndex, decimal? Value) request)
        {
            await SetSelectionMinimumWidthAsync(request.SelectionIndex, request.Value);
        }

        private async Task SetSelectionMaximumWidthAsync(int selectionIndex, decimal? value)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            (limits.MinimumWidth, limits.MaximumWidth) = SelectionConstraintSolver.NormalizeRange(limits.MinimumWidth, value);
            await ApplySelectionLimitsAsync(selectionIndex);
        }

        private async Task SetSelectionMaximumWidthAsync((int SelectionIndex, decimal? Value) request)
        {
            await SetSelectionMaximumWidthAsync(request.SelectionIndex, request.Value);
        }

        private void ReindexSelectionLimitsAfterRemoval(int removedIndex)
        {
            if (_selectionLimits.Count == 0)
            {
                return;
            }

            Dictionary<int, CropperDemoSelectionLimitSettings> updated = new(_selectionLimits.Count);
            foreach ((int index, CropperDemoSelectionLimitSettings settings) in _selectionLimits)
            {
                if (index < removedIndex)
                {
                    updated[index] = settings;
                }
                else if (index > removedIndex)
                {
                    updated[index - 1] = settings;
                }
            }

            _selectionLimits.Clear();
            foreach ((int index, CropperDemoSelectionLimitSettings settings) in updated)
            {
                _selectionLimits[index] = settings;
            }
        }

        private bool HasAnySelectionOverrides => _selectionLimits.Values.Any(item => item.HasAnyOverride);

        private async Task SetSelectionMinimumHeightAsync(int selectionIndex, decimal? value)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            (limits.MinimumHeight, limits.MaximumHeight) = SelectionConstraintSolver.NormalizeRange(value, limits.MaximumHeight);
            await ApplySelectionLimitsAsync(selectionIndex);
        }

        private async Task SetSelectionMinimumHeightAsync((int SelectionIndex, decimal? Value) request)
        {
            await SetSelectionMinimumHeightAsync(request.SelectionIndex, request.Value);
        }

        private async Task SetSelectionMaximumHeightAsync(int selectionIndex, decimal? value)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            (limits.MinimumHeight, limits.MaximumHeight) = SelectionConstraintSolver.NormalizeRange(limits.MinimumHeight, value);
            await ApplySelectionLimitsAsync(selectionIndex);
        }

        private async Task SetSelectionMaximumHeightAsync((int SelectionIndex, decimal? Value) request)
        {
            await SetSelectionMaximumHeightAsync(request.SelectionIndex, request.Value);
        }

        private async Task SetSelectionAspectRatioOverrideAsync((int SelectionIndex, decimal? AspectRatio) request)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(request.SelectionIndex);
            limits.AspectRatioOverride = request.AspectRatio;

            decimal effectiveRatio = request.AspectRatio
                ?? (!IsFreeAspectRatioEnabled && Options.AspectRatio is > 0m ? Options.AspectRatio.Value : 0m);

            await CropperComponent!.SetSelectionAspectRatioByIndexAsync(request.SelectionIndex, effectiveRatio);
            await RefreshSelectionItemsAsync();
            await ApplySelectionLimitsAsync(request.SelectionIndex);
        }

        private async Task ZoomSelectionCardAsync((int SelectionIndex, decimal Scale) request)
        {
            await CropperComponent!.ZoomSelectionByIndexAsync(request.SelectionIndex, request.Scale);
            await RefreshSelectionItemsAsync();
            await ApplySelectionLimitsAsync(request.SelectionIndex);
        }

        private async Task SetSelectionZoomableOverrideAsync((int SelectionIndex, bool Zoomable) request)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(request.SelectionIndex);
            limits.ZoomableOverride = request.Zoomable;

            await CropperComponent!.SetSelectionZoomableByIndexAsync(request.SelectionIndex, request.Zoomable);
            await RefreshSelectionItemsAsync();
        }

        private async Task ResetSelectionOverridesAsync(int selectionIndex)
        {
            if (_selectionLimits.TryGetValue(selectionIndex, out CropperDemoSelectionLimitSettings? limits))
            {
                limits.Reset();
            }

            decimal globalRatio = !IsFreeAspectRatioEnabled && Options.AspectRatio is > 0m
                ? Options.AspectRatio.Value
                : 0m;
            bool globalZoomable = Options.Zoomable == true;

            await CropperComponent!.SetSelectionAspectRatioByIndexAsync(selectionIndex, globalRatio);
            await CropperComponent.SetSelectionZoomableByIndexAsync(selectionIndex, globalZoomable);
            await RefreshSelectionItemsAsync();
            await ApplySelectionLimitsAsync(selectionIndex);
        }

        private async Task ResetAllSelectionOverridesAsync()
        {
            decimal globalRatio = !IsFreeAspectRatioEnabled && Options.AspectRatio is > 0m
                ? Options.AspectRatio.Value
                : 0m;
            bool globalZoomable = Options.Zoomable == true;

            _selectionLimits.Clear();

            if (CropperComponent is not null)
            {
                await CropperComponent.SetAspectRatioAsync(globalRatio);

                int selectionCount = await CropperComponent.GetSelectionCountAsync();
                for (int index = 0; index < selectionCount; index++)
                {
                    await CropperComponent.SetSelectionZoomableByIndexAsync(index, globalZoomable);
                }

                await RefreshSelectionItemsAsync();
                await ApplySelectionConstraintsAsync();
            }
        }

        private async Task SetSelectionMinimumAspectRatioAsync(int selectionIndex, decimal? value)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            (limits.MinimumAspectRatio, limits.MaximumAspectRatio) = SelectionConstraintSolver.NormalizeRange(value, limits.MaximumAspectRatio);
            await ApplySelectionLimitsAsync(selectionIndex);
        }

        private async Task SetSelectionMinimumAspectRatioAsync((int SelectionIndex, decimal? Value) request)
        {
            await SetSelectionMinimumAspectRatioAsync(request.SelectionIndex, request.Value);
        }

        private async Task SetSelectionMaximumAspectRatioAsync(int selectionIndex, decimal? value)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            (limits.MinimumAspectRatio, limits.MaximumAspectRatio) = SelectionConstraintSolver.NormalizeRange(limits.MinimumAspectRatio, value);
            await ApplySelectionLimitsAsync(selectionIndex);
        }

        private async Task SetSelectionMaximumAspectRatioAsync((int SelectionIndex, decimal? Value) request)
        {
            await SetSelectionMaximumAspectRatioAsync(request.SelectionIndex, request.Value);
        }

        private async Task ApplySelectionLimitsAsync(int selectionIndex)
        {
            CropperSelectionData? selection = SelectionItems.FirstOrDefault(item => item.Index == selectionIndex);

            if (selection is null)
            {
                return;
            }

            decimal aspectRatio = GetSelectionAspectRatio(selectionIndex, selection.AspectRatio);
            (decimal width, decimal height) = await ClampSelectionDimensionsAsync(selectionIndex, selection.Width, selection.Height, aspectRatio);

            await CropperComponent!.ChangeSelectionByIndexAsync(selectionIndex, selection.X, selection.Y, width, height, aspectRatio);
            ActiveSelectionVersion++;
            await RefreshSelectionItemsAsync();
        }

        private async Task CreateSelectionOnCanvasAsync(decimal x, decimal y, decimal width, decimal height)
        {
            await CropperComponent!.CreateSelectionAsync(x, y, width, height);
            ActiveSelectionVersion++;
            await Task.Delay(50);
        }

        private void UpdateCurrentAspectRatio(decimal width, decimal height)
        {
            decimal aspectRatio = height == 0m ? 0m : width / height;
            CurrentAspectRatio = aspectRatio;

            if (IsFreeAspectRatioEnabled && GetSetCropperData?.AspectRatioSettings is not null)
            {
                GetSetCropperData.AspectRatioSettings.SetUpAspectRatio(aspectRatio);
            }
        }

        private async Task<(decimal Width, decimal Height)> ClampGlobalSelectionDimensionsAsync(decimal width, decimal height)
        {
            CroppedDimensionsSettings? dimensions = GetSetCropperData?.CroppedDimensionsSettings;
            AspectRatioSettings? aspectSettings = GetSetCropperData?.AspectRatioSettings;
            decimal? fixedAspectRatio = !IsFreeAspectRatioEnabled && Options.AspectRatio is > 0m
                ? Options.AspectRatio
                : null;
            (decimal? availableWidth, decimal? availableHeight) = await GetAvailableSelectionBoundsAsync();

            return SelectionConstraintSolver.ResolveDimensions(
                width,
                height,
                dimensions?.MinimumWidth,
                dimensions?.MaximumWidth,
                dimensions?.MinimumHeight,
                dimensions?.MaximumHeight,
                fixedAspectRatio,
                fixedAspectRatio is null ? aspectSettings?.MinAspectRatio : null,
                fixedAspectRatio is null ? aspectSettings?.MaxAspectRatio : null,
                availableWidth,
                availableHeight);
        }

        private async Task<(decimal Width, decimal Height)> ClampSelectionDimensionsAsync(int selectionIndex, decimal width, decimal height, decimal? aspectRatio = null)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            CroppedDimensionsSettings? globalDimensions = GetSetCropperData?.CroppedDimensionsSettings;
            AspectRatioSettings? globalAspect = GetSetCropperData?.AspectRatioSettings;
            decimal resolvedAspectRatio = GetSelectionAspectRatio(selectionIndex, aspectRatio);
            decimal? fixedAspectRatio = resolvedAspectRatio > 0m ? resolvedAspectRatio : null;
            (decimal? availableWidth, decimal? availableHeight) = await GetAvailableSelectionBoundsAsync();

            return SelectionConstraintSolver.ResolveDimensions(
                width,
                height,
                limits.MinimumWidth ?? globalDimensions?.MinimumWidth,
                limits.MaximumWidth ?? globalDimensions?.MaximumWidth,
                limits.MinimumHeight ?? globalDimensions?.MinimumHeight,
                limits.MaximumHeight ?? globalDimensions?.MaximumHeight,
                fixedAspectRatio,
                fixedAspectRatio is null ? limits.MinimumAspectRatio ?? globalAspect?.MinAspectRatio : null,
                fixedAspectRatio is null ? limits.MaximumAspectRatio ?? globalAspect?.MaxAspectRatio : null,
                availableWidth,
                availableHeight);
        }

        private decimal GetSelectionAspectRatio(int selectionIndex, CropperFace cropperFace)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            if (limits.AspectRatioOverride.HasValue)
            {
                return GetSelectionAspectRatio(selectionIndex, limits.AspectRatioOverride.Value);
            }

            decimal baseAspectRatio = cropperFace == CropperFace.Circle
                ? 1m
                : (!IsFreeAspectRatioEnabled && Options.AspectRatio is > 0m ? Options.AspectRatio.Value : 0m);

            return GetSelectionAspectRatio(selectionIndex, baseAspectRatio);
        }

        private decimal GetSelectionAspectRatio(int selectionIndex, decimal? aspectRatio)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            decimal? effectiveRatio = limits.AspectRatioOverride ?? aspectRatio;
            if (effectiveRatio is not > 0m)
            {
                return 0m;
            }

            (decimal? minRatio, decimal? maxRatio) = SelectionConstraintSolver.NormalizeRange(
                limits.MinimumAspectRatio,
                limits.MaximumAspectRatio);

            decimal nextAspectRatio = effectiveRatio.Value;

            if (minRatio.HasValue)
            {
                nextAspectRatio = Math.Max(minRatio.Value, nextAspectRatio);
            }

            if (maxRatio.HasValue)
            {
                nextAspectRatio = Math.Min(maxRatio.Value, nextAspectRatio);
            }

            return nextAspectRatio;
        }

        private async Task CenterSelectionAsync()
        {
            await CropperComponent!.CenterSelectionAsync();
        }

        private async Task ClearSelectionAsync()
        {
            IsSelectionClearing = true;
            LiveSelection?.ClearCropData();
            await CropperComponent!.ClearSelectionAsync();
        }

        private async Task MoveSelectionToOriginAsync()
        {
            await CropperComponent!.MoveSelectionToAsync(0, 0);
        }

        private async Task RefreshCurrentCropperAsync()
        {
            await CropperState.NotifyCropperInitializedAsync(CropperComponent!);
        }

        private async Task ResetSelectionAsync()
        {
            await CropperComponent!.ResetSelectionAsync();
        }
    }
}
