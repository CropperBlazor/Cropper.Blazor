using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Xunit;

namespace Cropper.Blazor.UnitTests.Services
{
    public class CropperJsInterop_V2Parity_Should : CropperJsInteropTestBase
    {
        [Fact]
        public async Task Verify_SetActionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.setAction",
                () => _cropperJsInterop.SetActionAsync(cropperComponentId, CropperAction.Rotate).AsTask(),
                cropperComponentId,
                "rotate");
        }

        [Fact]
        public async Task Verify_ChangeShadeAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.changeShade",
                () => _cropperJsInterop.ChangeShadeAsync(cropperComponentId, 10m, 20m, 100m, 80m).AsTask(),
                cropperComponentId,
                10m,
                20m,
                100m,
                80m);
        }

        [Fact]
        public async Task Verify_ResetShadeAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.resetShade",
                () => _cropperJsInterop.ResetShadeAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_RenderShadeAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.renderShade",
                () => _cropperJsInterop.RenderShadeAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_RenderSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.renderSelection",
                () => _cropperJsInterop.RenderSelectionAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_RotateAsync_With_Pivot()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.rotate",
                () => _cropperJsInterop.RotateAsync(cropperComponentId, 45m, x: 100m, y: 200m).AsTask(),
                cropperComponentId,
                45m,
                100m,
                200m);
        }

        [Fact]
        public async Task Verify_ZoomAsync_With_Pivot()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.zoom",
                () => _cropperJsInterop.ZoomAsync(cropperComponentId, 0.25m, x: 50m, y: 60m).AsTask(),
                cropperComponentId,
                0.25m,
                50m,
                60m);
        }

        [Fact]
        public async Task Verify_GetCanvasInBackgroundAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            GetCroppedCanvasOptions options = new() { Width = 320m, Height = 240m };
            using CroppedCanvasReceiver receiver = new();
            using DotNetObjectReference<CroppedCanvasReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                "cropper.getCanvasInBackground",
                () => _cropperJsInterop.GetCanvasInBackgroundAsync(cropperComponentId, options, receiverRef).AsTask(),
                cropperComponentId,
                options,
                receiverRef);
        }

        [Fact]
        public async Task Verify_CenterAsync_Typed_Overload()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.center",
                () => _cropperJsInterop.CenterAsync(cropperComponentId, CropperImageFit.Cover).AsTask(),
                cropperComponentId,
                "cover");
        }

        [Fact]
        public async Task Verify_SetZoomLimitsAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.setZoomLimits",
                () => _cropperJsInterop.SetZoomLimitsAsync(cropperComponentId, 0.5m, 3.0m).AsTask(),
                cropperComponentId,
                0.5m,
                3.0m);
        }

        [Fact]
        public async Task Verify_SkewAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.skew",
                () => _cropperJsInterop.SkewAsync(cropperComponentId, 0.15m, 0.25m).AsTask(),
                cropperComponentId,
                0.15m,
                0.25m);
        }

        [Fact]
        public async Task Verify_TranslateAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.translate",
                () => _cropperJsInterop.TranslateAsync(cropperComponentId, 12m, -8m).AsTask(),
                cropperComponentId,
                12m,
                -8m);
        }

        [Fact]
        public async Task Verify_TransformAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.transform",
                () => _cropperJsInterop.TransformAsync(cropperComponentId, 1m, 0m, 0m, 1m, 10m, 20m).AsTask(),
                cropperComponentId,
                1m,
                0m,
                0m,
                1m,
                10m,
                20m);
        }

        [Fact]
        public async Task Verify_SetTransformAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal[] matrix = { 1m, 0m, 0m, 1m, 5m, 6m };

            await SetupVoidAndVerifyAsync(
                "cropper.setTransform",
                () => _cropperJsInterop.SetTransformAsync(cropperComponentId, matrix).AsTask(),
                cropperComponentId,
                matrix);
        }

        [Fact]
        public async Task Verify_GetTransformAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal[] expected = { 1m, 0m, 0m, 1m, 10m, 20m };

            decimal[] actual = await SetupResultAndVerifyAsync(
                "cropper.getTransform",
                expected,
                () => _cropperJsInterop.GetTransformAsync(cropperComponentId).AsTask(),
                cropperComponentId);

            actual.Should().Equal(expected);
        }

        [Fact]
        public async Task Verify_ResetTransformAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.resetTransform",
                () => _cropperJsInterop.ResetTransformAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_MoveSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.moveSelection",
                () => _cropperJsInterop.MoveSelectionAsync(cropperComponentId, 15m, -5m).AsTask(),
                cropperComponentId,
                15m,
                -5m);
        }

        [Fact]
        public async Task Verify_ResizeSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.resizeSelection",
                () => _cropperJsInterop.ResizeSelectionAsync(cropperComponentId, CropperAction.ResizeNorthEast, 20m, -10m, 1.5m).AsTask(),
                cropperComponentId,
                "ne-resize",
                20m,
                -10m,
                1.5m);
        }

        [Fact]
        public async Task Verify_ZoomSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.zoomSelection",
                () => _cropperJsInterop.ZoomSelectionAsync(cropperComponentId, 0.25m, 50m, 60m).AsTask(),
                cropperComponentId,
                0.25m,
                50m,
                60m);
        }

        [Fact]
        public async Task Verify_SetSelectionShapeAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.setSelectionShape",
                () => _cropperJsInterop.SetSelectionShapeAsync(cropperComponentId, "circle").AsTask(),
                cropperComponentId,
                "circle");
        }

        [Fact]
        public async Task Verify_InitializeViewerAsync_With_Options()
        {
            Guid cropperComponentId = Guid.NewGuid();
            ElementReference viewerElement = new(Guid.NewGuid().ToString());
            ViewerElementOptions viewerOptions = new()
            {
                Resize = CropperViewerResize.Both,
                ThemeColor = "#39f"
            };

            await SetupVoidAndVerifyAsync(
                "cropper.initializeViewer",
                () => _cropperJsInterop.InitializeViewerAsync(cropperComponentId, viewerElement, viewerOptions, selectionIndex: 0).AsTask(),
                cropperComponentId,
                viewerElement,
                0,
                viewerOptions);
        }

        [Fact]
        public async Task Verify_InitializeViewerAsync_Without_Options()
        {
            Guid cropperComponentId = Guid.NewGuid();
            ElementReference viewerElement = new(Guid.NewGuid().ToString());

            await SetupVoidAndVerifyAsync(
                "cropper.initializeViewer",
                () => _cropperJsInterop.InitializeViewerAsync(cropperComponentId, viewerElement, selectionIndex: 1).AsTask(),
                cropperComponentId,
                viewerElement,
                1);
        }

        [Fact]
        public async Task Verify_SyncStandaloneViewerAsync()
        {
            ElementReference viewerElement = new(Guid.NewGuid().ToString());

            bool actual = await SetupResultAndVerifyAsync(
                "cropper.syncStandaloneViewer",
                true,
                () => _cropperJsInterop.SyncStandaloneViewerAsync(viewerElement).AsTask(),
                viewerElement);

            actual.Should().BeTrue();
        }

        [Fact]
        public async Task Verify_GetSelectionsDataAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            IReadOnlyList<CropperSelectionData> expected = new[]
            {
                new CropperSelectionData { X = 10m, Y = 20m, Width = 100m, Height = 80m, Active = true }
            };

            IReadOnlyList<CropperSelectionData> actual = await SetupResultAndVerifyAsync(
                "cropper.getSelectionsData",
                expected,
                () => _cropperJsInterop.GetSelectionsDataAsync(cropperComponentId).AsTask(),
                cropperComponentId);

            actual.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public async Task Verify_ResetSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.resetSelection",
                () => _cropperJsInterop.ResetSelectionAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_CenterSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.centerSelection",
                () => _cropperJsInterop.CenterSelectionAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_ClearSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.clearSelection",
                () => _cropperJsInterop.ClearSelectionAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_MoveSelectionToAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.moveSelectionTo",
                () => _cropperJsInterop.MoveSelectionToAsync(cropperComponentId, 25m, 35m).AsTask(),
                cropperComponentId,
                25m,
                35m);
        }

        [Fact]
        public async Task Verify_ChangeSelectionByIndexAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.changeSelectionByIndex",
                () => _cropperJsInterop.ChangeSelectionByIndexAsync(cropperComponentId, 2, 10m, 20m, 120m, 90m, 1.33m).AsTask(),
                cropperComponentId,
                2,
                10m,
                20m,
                120m,
                90m,
                1.33m);
        }

        [Fact]
        public async Task Verify_ChangeSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.changeSelection",
                () => _cropperJsInterop.ChangeSelectionAsync(cropperComponentId, 10m, 20m, 120m, 90m, 1.33m).AsTask(),
                cropperComponentId,
                10m,
                20m,
                120m,
                90m,
                1.33m);
        }

        [Fact]
        public async Task Verify_Optional_Nullable_Image_And_Selection_Command_Parameters()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.move",
                () => _cropperJsInterop.MoveAsync(cropperComponentId, 10m).AsTask(),
                cropperComponentId,
                10m,
                null);

            await SetupVoidAndVerifyAsync(
                "cropper.moveTo",
                () => _cropperJsInterop.MoveToAsync(cropperComponentId, 20m).AsTask(),
                cropperComponentId,
                20m,
                null);

            await SetupVoidAndVerifyAsync(
                "cropper.scale",
                () => _cropperJsInterop.ScaleAsync(cropperComponentId, 2m).AsTask(),
                cropperComponentId,
                2m,
                null);

            await SetupVoidAndVerifyAsync(
                "cropper.moveSelectionTo",
                () => _cropperJsInterop.MoveSelectionToAsync(cropperComponentId, 25m).AsTask(),
                cropperComponentId,
                25m,
                null);

            await SetupVoidAndVerifyAsync(
                "cropper.changeSelection",
                () => _cropperJsInterop.ChangeSelectionAsync(cropperComponentId, 10m, 20m).AsTask(),
                cropperComponentId,
                10m,
                20m,
                null,
                null,
                null);

            await SetupVoidAndVerifyAsync(
                "cropper.changeSelectionByIndex",
                () => _cropperJsInterop.ChangeSelectionByIndexAsync(cropperComponentId, 2, 10m, 20m).AsTask(),
                cropperComponentId,
                2,
                10m,
                20m,
                null,
                null,
                null);
        }

        [Fact]
        public async Task TryLoadModuleAsync_Should_Return_Immediately_After_DisposeAsync()
        {
            // arrange
            await _cropperJsInterop.DisposeAsync();

            // act
            await _cropperJsInterop.TryLoadModuleAsync();

            // assert
            _testContext.JSInterop.Invocations.Should().BeEmpty();
        }
    }
}

