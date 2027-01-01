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
            if (CropperComponent is null)
            {
                return;
            }

            IReadOnlyList<CropperSelectionData> liveSelections = await CropperComponent.GetSelectionsDataAsync();
            CropperSelectionData? activeSelection = liveSelections.FirstOrDefault(item => item.Active)
                ?? liveSelections.FirstOrDefault();

            if (Options.SelectionMultiple == true && activeSelection is not null)
            {
                int activeIndex = activeSelection.Index;
                decimal aspectRatio = GetSelectionAspectRatio(activeIndex, activeSelection.AspectRatio);
                (width, height) = await ClampSelectionDimensionsAsync(activeIndex, width, height, aspectRatio);
                (decimal clampedX, decimal clampedY) = await ClampSelectionPositionAsync(
                    activeSelection.X,
                    activeSelection.Y,
                    width,
                    height);

                await CropperComponent.ChangeSelectionByIndexAsync(
                    activeIndex,
                    clampedX,
                    clampedY,
                    width,
                    height,
                    aspectRatio);
                UpdateCurrentAspectRatio(width, height);
                ActiveSelectionVersion++;
                await RefreshSelectionItemsAsync();
                return;
            }

            (width, height) = await ClampGlobalSelectionDimensionsAsync(width, height);
            (decimal singleX, decimal singleY) = await ClampSelectionPositionAsync(0m, 0m, width, height);

            await CropperComponent.ChangeSelectionAsync(singleX, singleY, width, height);
            UpdateCurrentAspectRatio(width, height);
            await RefreshSelectionItemsAsync();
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
                _selectionLimits.Remove(createdIndex);
                decimal createdAspectRatio = GetSelectionAspectRatio(createdIndex, CropperFace.Default);
                (decimal createdWidth, decimal createdHeight) = createdIndex == nextIndex
                    ? (width, height)
                    : await ClampSelectionDimensionsAsync(createdIndex, 120, 90, createdAspectRatio);
                (decimal clampedX, decimal clampedY) = await ClampSelectionPositionAsync(
                    x,
                    y,
                    createdWidth,
                    createdHeight);

                await CropperComponent.ChangeSelectionByIndexAsync(createdIndex, clampedX, clampedY, createdWidth, createdHeight, createdAspectRatio);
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
            if (CropperComponent is null)
            {
                return;
            }

            IReadOnlyList<CropperSelectionData> liveSelections = await CropperComponent.GetSelectionsDataAsync();
            CropperSelectionData? selection = liveSelections.FirstOrDefault(item => item.Index == selectionIndex)
                ?? SelectionItems.FirstOrDefault(item => item.Index == selectionIndex);

            if (selection is null)
            {
                return;
            }

            (decimal nextX, decimal nextY) = await ClampSelectionPositionAsync(
                selection.X + offsetX,
                selection.Y + offsetY,
                selection.Width,
                selection.Height);

            await CropperComponent.ChangeSelectionByIndexAsync(
                selectionIndex,
                nextX,
                nextY,
                selection.Width,
                selection.Height,
                selection.AspectRatio);

            ActiveSelectionVersion++;
            await RefreshSelectionItemsAsync();
        }

        private async Task MoveSelectionCardAsync((int SelectionIndex, decimal OffsetX, decimal OffsetY) request)
        {
            await MoveSelectionCardAsync(request.SelectionIndex, request.OffsetX, request.OffsetY);
        }

        private async Task ResizeSelectionCardAsync(int selectionIndex, decimal width, decimal height)
        {
            if (CropperComponent is null)
            {
                return;
            }

            IReadOnlyList<CropperSelectionData> liveSelections = await CropperComponent.GetSelectionsDataAsync();
            CropperSelectionData? selection = liveSelections.FirstOrDefault(item => item.Index == selectionIndex)
                ?? SelectionItems.FirstOrDefault(item => item.Index == selectionIndex);

            if (selection is null)
            {
                return;
            }

            decimal aspectRatio = GetSelectionAspectRatio(selectionIndex, selection.AspectRatio);
            (width, height) = await ClampSelectionDimensionsAsync(selectionIndex, width, height, aspectRatio);
            (decimal nextX, decimal nextY) = await ClampSelectionPositionAsync(
                selection.X,
                selection.Y,
                width,
                height);

            await CropperComponent.ChangeSelectionByIndexAsync(
                selectionIndex,
                nextX,
                nextY,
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

            if (request.AspectRatio is > 0m)
            {
                limits.MinimumAspectRatio = null;
                limits.MaximumAspectRatio = null;
            }

            decimal effectiveRatio = request.AspectRatio
                ?? ((limits.MinimumAspectRatio.HasValue || limits.MaximumAspectRatio.HasValue)
                    ? 0m
                    : (!IsFreeAspectRatioEnabled && Options.AspectRatio is > 0m ? Options.AspectRatio.Value : 0m));

            await CropperComponent!.SetSelectionAspectRatioByIndexAsync(request.SelectionIndex, effectiveRatio);
            await ApplySelectionLimitsAsync(request.SelectionIndex);
        }

        private async Task ZoomSelectionCardAsync((int SelectionIndex, decimal Scale) request)
        {
            await CropperComponent!.ZoomSelectionByIndexAsync(request.SelectionIndex, request.Scale);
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
            await CropperComponent.SetSelectionLimitsByIndexAsync(selectionIndex, null);
            await RefreshSelectionItemsAsync();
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
                    await CropperComponent.SetSelectionLimitsByIndexAsync(index, null);
                }

                await SyncGlobalSelectionLimitsAsync();
            }
        }

        private async Task SetSelectionMinimumAspectRatioAsync(int selectionIndex, decimal? value)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            (limits.MinimumAspectRatio, limits.MaximumAspectRatio) = SelectionConstraintSolver.NormalizeRange(value, limits.MaximumAspectRatio);

            if ((limits.MinimumAspectRatio.HasValue || limits.MaximumAspectRatio.HasValue)
                && CropperComponent is not null
                && GetSelectionAspectRatio(selectionIndex, Options.AspectRatio) > 0m)
            {
                limits.AspectRatioOverride = 0m;
                await CropperComponent.SetSelectionAspectRatioByIndexAsync(selectionIndex, 0m);
            }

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

            if ((limits.MinimumAspectRatio.HasValue || limits.MaximumAspectRatio.HasValue)
                && CropperComponent is not null
                && GetSelectionAspectRatio(selectionIndex, Options.AspectRatio) > 0m)
            {
                limits.AspectRatioOverride = 0m;
                await CropperComponent.SetSelectionAspectRatioByIndexAsync(selectionIndex, 0m);
            }

            await ApplySelectionLimitsAsync(selectionIndex);
        }

        private async Task SetSelectionMaximumAspectRatioAsync((int SelectionIndex, decimal? Value) request)
        {
            await SetSelectionMaximumAspectRatioAsync(request.SelectionIndex, request.Value);
        }

        private SelectionLimits? BuildSelectionLimitsForIndex(int selectionIndex)
        {
            if (!_selectionLimits.TryGetValue(selectionIndex, out CropperDemoSelectionLimitSettings? limits))
            {
                return null;
            }

            if (limits.MinimumWidth is null
                && limits.MaximumWidth is null
                && limits.MinimumHeight is null
                && limits.MaximumHeight is null
                && limits.MinimumAspectRatio is null
                && limits.MaximumAspectRatio is null)
            {
                return null;
            }

            return new SelectionLimits
            {
                MinWidth = limits.MinimumWidth,
                MaxWidth = limits.MaximumWidth,
                MinHeight = limits.MinimumHeight,
                MaxHeight = limits.MaximumHeight,
                MinAspectRatio = limits.MinimumAspectRatio,
                MaxAspectRatio = limits.MaximumAspectRatio
            };
        }

        private async Task SyncAllSelectionIndexLimitsAsync()
        {
            if (CropperComponent is null || _selectionLimits.Count == 0)
            {
                return;
            }

            foreach (int selectionIndex in _selectionLimits.Keys.ToArray())
            {
                await CropperComponent.SetSelectionLimitsByIndexAsync(
                    selectionIndex,
                    BuildSelectionLimitsForIndex(selectionIndex));
            }
        }

        private async Task ApplySelectionLimitsAsync(int selectionIndex)
        {
            if (CropperComponent is null)
            {
                return;
            }

            await CropperComponent.SetSelectionLimitsByIndexAsync(
                selectionIndex,
                BuildSelectionLimitsForIndex(selectionIndex));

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
                return limits.AspectRatioOverride.Value > 0m ? limits.AspectRatioOverride.Value : 0m;
            }

            if (limits.MinimumAspectRatio.HasValue || limits.MaximumAspectRatio.HasValue)
            {
                return 0m;
            }

            decimal baseAspectRatio = cropperFace == CropperFace.Circle
                ? 1m
                : (!IsFreeAspectRatioEnabled && Options.AspectRatio is > 0m ? Options.AspectRatio.Value : 0m);

            return baseAspectRatio > 0m ? baseAspectRatio : 0m;
        }

        private decimal GetSelectionAspectRatio(int selectionIndex, decimal? aspectRatio)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            if (limits.AspectRatioOverride.HasValue)
            {
                return limits.AspectRatioOverride.Value > 0m ? limits.AspectRatioOverride.Value : 0m;
            }

            if (limits.MinimumAspectRatio.HasValue || limits.MaximumAspectRatio.HasValue)
            {
                return 0m;
            }

            return aspectRatio is > 0m ? aspectRatio.Value : 0m;
        }

        private async Task CenterSelectionAsync()
        {
            await CropperComponent!.CenterSelectionAsync();
            await RefreshSelectionItemsIfMultiAsync();
        }

        private async Task ClearSelectionAsync()
        {
            IsSelectionClearing = true;
            LiveSelection?.ClearCropData();
            await CropperComponent!.ClearSelectionAsync();
            await RefreshSelectionItemsIfMultiAsync();
        }

        private async Task MoveSelectionToOriginAsync()
        {
            await CropperComponent!.MoveSelectionToAsync(0, 0);
            await RefreshSelectionItemsIfMultiAsync();
        }

        private async Task RefreshCurrentCropperAsync()
        {
            await CropperState.NotifyCropperInitializedAsync(CropperComponent!);
            await RefreshSelectionItemsIfMultiAsync();
        }

        private async Task ResetSelectionAsync()
        {
            await CropperComponent!.ResetSelectionAsync();
            await RefreshSelectionItemsIfMultiAsync();
        }

        private Task RefreshSelectionItemsIfMultiAsync()
        {
            return Options.SelectionMultiple == true || SelectionItems.Count > 0
                ? RefreshSelectionItemsAsync()
                : Task.CompletedTask;
        }
    }
}
