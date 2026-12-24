using Cropper.Blazor.Client.Components.Demo;
using Cropper.Blazor.Client.Enums;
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
            (width, height) = ClampSelectionDimensions(width, height);

            await CropperComponent!.ChangeSelectionAsync(0, 0, width, height);
            UpdateCurrentAspectRatio(width, height);
        }

        private async Task CreateMultipleSelectionFiguresAsync()
        {
            Options.SelectionMultiple = true;
            Options.SelectionMaximumCount = MaximumSelectionCount;
            Options.DragMode = DragMode.Crop;
            Options.HandleAction = null;
            ReinitializeCropper();
            await Task.Delay(150);

            await CropperComponent!.ChangeSelectionByIndexAsync(0, 24, 24, 120, 90);
            await CropperComponent.SetSelectionShapeByIndexAsync(0, GetCropperFaceValue(CropperFace.Circle));

            await CreateSelectionOnCanvasAsync(168, 40, 110, 110);
            await CropperComponent.ChangeSelectionByIndexAsync(1, 168, 40, 110, 110);
            await CropperComponent.SetSelectionShapeByIndexAsync(1, GetCropperFaceValue(CropperFace.Pentagon));

            await CreateSelectionOnCanvasAsync(300, 48, 130, 80);
            await CropperComponent.ChangeSelectionByIndexAsync(2, 300, 48, 130, 80);
            await CropperComponent.SetSelectionShapeByIndexAsync(2, GetCropperFaceValue(CropperFace.Arrow));
            await RefreshSelectionItemsAsync();
        }

        private async Task CreateAdvancedMultipleSelectionFiguresAsync()
        {
            await AllowAdvancedSelectionFiguresAsync();

            await ChangeSelectionByIndexAsync(0, 24, 24, 120, 90, CropperFace.Circle);
            await ChangeSelectionByIndexAsync(1, 168, 40, 110, 110, CropperFace.Pentagon);
            await ChangeSelectionByIndexAsync(2, 300, 48, 130, 80, CropperFace.Arrow);
            await RefreshSelectionItemsAsync();
        }

        private async Task AllowAdvancedSelectionFiguresAsync()
        {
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

            ReinitializeCropper();
            await Task.Delay(150);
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
            await CreateSelectionOnCanvasAsync(x, y, 120, 90);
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
                ReinitializeCropper();
                await Task.Delay(150);
            }

            while (await CropperComponent!.GetSelectionCountAsync() <= selectionIndex)
            {
                if (await CropperComponent.GetSelectionCountAsync() >= MaximumSelectionCount)
                {
                    return;
                }

                await CreateSelectionOnCanvasAsync(x, y, width, height);
            }

            (decimal limitedWidth, decimal limitedHeight) = ClampSelectionDimensions(selectionIndex, width, height);

            await CropperComponent.ChangeSelectionByIndexAsync(selectionIndex, x, y, limitedWidth, limitedHeight, GetSelectionAspectRatio(selectionIndex, cropperFace));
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

            (decimal width, decimal height) = ClampSelectionDimensions(selectionIndex, selection.Width, selection.Height, selection.AspectRatio);

            await CropperComponent!.ChangeSelectionByIndexAsync(
                selectionIndex,
                Math.Max(0, selection.X + offsetX),
                Math.Max(0, selection.Y + offsetY),
                width,
                height,
                GetSelectionAspectRatio(selectionIndex, selection.AspectRatio));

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

            (width, height) = ClampSelectionDimensions(selectionIndex, width, height, selection.AspectRatio);

            await CropperComponent!.ChangeSelectionByIndexAsync(
                selectionIndex,
                selection.X,
                selection.Y,
                width,
                height,
                GetSelectionAspectRatio(selectionIndex, selection.AspectRatio));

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
            GetSelectionLimits(selectionIndex).MinimumWidth = value;
            await ApplySelectionLimitsAsync(selectionIndex);
        }

        private async Task SetSelectionMinimumWidthAsync((int SelectionIndex, decimal? Value) request)
        {
            await SetSelectionMinimumWidthAsync(request.SelectionIndex, request.Value);
        }

        private async Task SetSelectionMaximumWidthAsync(int selectionIndex, decimal? value)
        {
            GetSelectionLimits(selectionIndex).MaximumWidth = value;
            await ApplySelectionLimitsAsync(selectionIndex);
        }

        private async Task SetSelectionMaximumWidthAsync((int SelectionIndex, decimal? Value) request)
        {
            await SetSelectionMaximumWidthAsync(request.SelectionIndex, request.Value);
        }

        private async Task SetSelectionMinimumAspectRatioAsync(int selectionIndex, decimal? value)
        {
            GetSelectionLimits(selectionIndex).MinimumAspectRatio = value;
            await ApplySelectionLimitsAsync(selectionIndex);
        }

        private async Task SetSelectionMinimumAspectRatioAsync((int SelectionIndex, decimal? Value) request)
        {
            await SetSelectionMinimumAspectRatioAsync(request.SelectionIndex, request.Value);
        }

        private async Task SetSelectionMaximumAspectRatioAsync(int selectionIndex, decimal? value)
        {
            GetSelectionLimits(selectionIndex).MaximumAspectRatio = value;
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

            (decimal width, decimal height) = ClampSelectionDimensions(selectionIndex, selection.Width, selection.Height, selection.AspectRatio);
            decimal? aspectRatio = GetSelectionConstrainedAspectRatio(selectionIndex, selection.AspectRatio);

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
            if (!IsFreeAspectRatioEnabled || GetSetCropperData?.AspectRatioSettings is null)
            {
                return;
            }

            decimal aspectRatio = height == 0 ? 0 : width / height;
            Options.AspectRatio = aspectRatio;
            GetSetCropperData.AspectRatioSettings.SetUpAspectRatio(aspectRatio);
        }

        private (decimal Width, decimal Height) ClampSelectionDimensions(decimal width, decimal height)
        {
            if (GetSetCropperData?.CroppedDimensionsSettings is null)
            {
                return (width, height);
            }

            decimal minWidth = GetSetCropperData.CroppedDimensionsSettings.MinimumWidth ?? 0M;
            decimal maxWidth = GetSetCropperData.CroppedDimensionsSettings.MaximumWidth ?? decimal.MaxValue;
            decimal minHeight = GetSetCropperData.CroppedDimensionsSettings.MinimumHeight ?? 0M;
            decimal maxHeight = GetSetCropperData.CroppedDimensionsSettings.MaximumHeight ?? decimal.MaxValue;

            return (
                Math.Max(minWidth, Math.Min(maxWidth, width)),
                Math.Max(minHeight, Math.Min(maxHeight, height)));
        }

        private (decimal Width, decimal Height) ClampSelectionDimensions(int selectionIndex, decimal width, decimal height, decimal? aspectRatio = null)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);
            decimal minWidth = limits.MinimumWidth ?? 0M;
            decimal maxWidth = limits.MaximumWidth ?? decimal.MaxValue;
            decimal nextWidth = Math.Max(minWidth, Math.Min(maxWidth, width));
            decimal nextHeight = height;
            decimal? nextAspectRatio = GetSelectionAspectRatio(selectionIndex, aspectRatio ?? (height == 0 ? null : width / height));

            if (nextAspectRatio is > 0)
            {
                nextHeight = nextWidth / nextAspectRatio.Value;
            }

            return (nextWidth, nextHeight);
        }

        private decimal? GetSelectionAspectRatio(int selectionIndex, CropperFace cropperFace)
        {
            decimal? aspectRatio = cropperFace switch
            {
                CropperFace.Circle => 1M,
                _ => null
            };

            return GetSelectionAspectRatio(selectionIndex, aspectRatio);
        }

        private decimal? GetSelectionAspectRatio(int selectionIndex, decimal? aspectRatio)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);

            if (limits.MinimumAspectRatio is null && limits.MaximumAspectRatio is null)
            {
                return aspectRatio;
            }

            decimal nextAspectRatio = aspectRatio is > 0 ? aspectRatio.Value : limits.MinimumAspectRatio ?? limits.MaximumAspectRatio ?? 0M;

            if (limits.MinimumAspectRatio is not null)
            {
                nextAspectRatio = Math.Max(limits.MinimumAspectRatio.Value, nextAspectRatio);
            }

            if (limits.MaximumAspectRatio is not null)
            {
                nextAspectRatio = Math.Min(limits.MaximumAspectRatio.Value, nextAspectRatio);
            }

            return nextAspectRatio > 0 ? nextAspectRatio : aspectRatio;
        }

        private decimal? GetSelectionConstrainedAspectRatio(int selectionIndex, decimal? aspectRatio)
        {
            CropperDemoSelectionLimitSettings limits = GetSelectionLimits(selectionIndex);

            return limits.MinimumAspectRatio is null && limits.MaximumAspectRatio is null
                ? null
                : GetSelectionAspectRatio(selectionIndex, aspectRatio);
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
