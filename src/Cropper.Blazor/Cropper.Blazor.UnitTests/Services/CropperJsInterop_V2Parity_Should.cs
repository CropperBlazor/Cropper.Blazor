using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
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
                CropperJsInteropMethods.SetAction,
                () => _cropperJsInterop.SetActionAsync(cropperComponentId, CropperAction.Rotate).AsTask(),
                cropperComponentId,
                "rotate");
        }

        [Fact]
        public async Task Verify_ChangeShadeAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ChangeShade,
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
                CropperJsInteropMethods.ResetShade,
                () => _cropperJsInterop.ResetShadeAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_RenderShadeAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.RenderShade,
                () => _cropperJsInterop.RenderShadeAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_RenderSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.RenderSelection,
                () => _cropperJsInterop.RenderSelectionAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_RotateAsync_With_Pivot()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Rotate,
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
                CropperJsInteropMethods.Zoom,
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
                CropperJsInteropMethods.GetCanvasInBackground,
                () => _cropperJsInterop.GetCanvasInBackgroundAsync(cropperComponentId, options, receiverRef).AsTask(),
                cropperComponentId,
                options,
                receiverRef);
        }

        [Fact]
        public async Task Verify_GetFullCanvasObjectUrlInBackgroundAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            GetCroppedCanvasOptions options = new() { Width = 320m, Height = 240m };
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SendFullCanvasObjectUrlInBackground,
                () => _cropperJsInterop.GetFullCanvasObjectUrlInBackgroundAsync(
                    cropperComponentId,
                    options,
                    receiverRef,
                    CropperInteropDefaults.DefaultImageMimeType,
                    CropperInteropDefaults.DefaultImageQuality).AsTask(),
                cropperComponentId,
                options,
                receiverRef,
                CropperInteropDefaults.DefaultImageMimeType,
                CropperInteropDefaults.DefaultImageQuality,
                null);
        }

        [Fact]
        public async Task Verify_Validation_For_Negative_SelectionIndex_And_Invalid_TransformMatrix()
        {
            Guid cropperComponentId = Guid.NewGuid();
            GetCroppedCanvasOptions options = new();
            using CroppedCanvasReceiver canvasReceiver = new();
            using DotNetObjectReference<CroppedCanvasReceiver> canvasReceiverRef = DotNetObjectReference.Create(canvasReceiver);
            using ImageReceiver imageReceiver = new();
            using DotNetObjectReference<ImageReceiver> imageReceiverRef = DotNetObjectReference.Create(imageReceiver);

            await FluentActions.Awaiting(() => _cropperJsInterop.GetSelectionCanvasByIndexInBackgroundAsync(cropperComponentId, -1, options, canvasReceiverRef).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
            await FluentActions.Awaiting(() => _cropperJsInterop.GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(cropperComponentId, -1, options, imageReceiverRef, CropperInteropDefaults.DefaultImageMimeType, 1f).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
            await FluentActions.Awaiting(() => _cropperJsInterop.ZoomSelectionByIndexAsync(cropperComponentId, -1, 0.1m).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
            await FluentActions.Awaiting(() => _cropperJsInterop.SetSelectionAspectRatioByIndexAsync(cropperComponentId, -1, 1m).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
            await FluentActions.Awaiting(() => _cropperJsInterop.SetSelectionZoomableByIndexAsync(cropperComponentId, -1, true).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
            await FluentActions.Awaiting(() => _cropperJsInterop.SetSelectionLimitsByIndexAsync(cropperComponentId, -1, null).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
            await FluentActions.Awaiting(() => _cropperJsInterop.RemoveSelectionByIndexAsync(cropperComponentId, -1).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
            await FluentActions.Awaiting(() => _cropperJsInterop.ChangeSelectionByIndexAsync(cropperComponentId, -1, 0m, 0m).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
            await FluentActions.Awaiting(() => _cropperJsInterop.SetSelectionShapeByIndexAsync(cropperComponentId, -1, "circle").AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
            await FluentActions.Awaiting(() => _cropperJsInterop.InitializeViewerAsync(cropperComponentId, new ElementReference("viewer"), selectionIndex: -1).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
            await FluentActions.Awaiting(() => _cropperJsInterop.InitializeViewerAsync(cropperComponentId, new ElementReference("viewer"), new ViewerElementOptions(), selectionIndex: -1).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
            await FluentActions.Awaiting(() => _cropperJsInterop.SetTransformAsync(cropperComponentId, null!).AsTask())
                .Should().ThrowAsync<ArgumentNullException>().WithParameterName("matrix");
            await FluentActions.Awaiting(() => _cropperJsInterop.SetTransformAsync(cropperComponentId, new decimal[] { 1m, 0m, 0m }).AsTask())
                .Should().ThrowAsync<ArgumentException>().WithParameterName("matrix");
        }

        [Fact]
        public async Task Verify_CenterAsync_Typed_Overload()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Center,
                () => _cropperJsInterop.CenterAsync(cropperComponentId, CropperImageFit.Cover).AsTask(),
                cropperComponentId,
                "cover");
        }

        [Fact]
        public async Task Verify_SetZoomLimitsAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetZoomLimits,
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
                CropperJsInteropMethods.Skew,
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
                CropperJsInteropMethods.Translate,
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
                CropperJsInteropMethods.Transform,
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
                CropperJsInteropMethods.SetTransform,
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
                CropperJsInteropMethods.GetTransform,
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
                CropperJsInteropMethods.ResetTransform,
                () => _cropperJsInterop.ResetTransformAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_MoveSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.MoveSelection,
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
                CropperJsInteropMethods.ResizeSelection,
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
                CropperJsInteropMethods.ZoomSelection,
                () => _cropperJsInterop.ZoomSelectionAsync(cropperComponentId, 0.25m, 50m, 60m).AsTask(),
                cropperComponentId,
                0.25m,
                50m,
                60m);
        }

        [Fact]
        public async Task Verify_ZoomSelectionByIndexAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();

            // act & assert
            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ZoomSelectionByIndex,
                () => _cropperJsInterop.ZoomSelectionByIndexAsync(cropperComponentId, 1, 0.25m, 50m, 60m).AsTask(),
                cropperComponentId,
                1,
                0.25m,
                50m,
                60m);
        }

        [Fact]
        public async Task Verify_ZoomSelectionByIndexAsync_WithDefaultCoordinates()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();

            // act & assert
            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ZoomSelectionByIndex,
                () => _cropperJsInterop.ZoomSelectionByIndexAsync(cropperComponentId, 1, 0.1m).AsTask(),
                cropperComponentId,
                1,
                0.1m,
                null,
                null);
        }

        [Fact]
        public async Task Verify_SetSelectionAspectRatioByIndexAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();

            // act & assert
            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetSelectionAspectRatioByIndex,
                () => _cropperJsInterop.SetSelectionAspectRatioByIndexAsync(cropperComponentId, 2, 1.5m).AsTask(),
                cropperComponentId,
                2,
                1.5m);
        }

        [Fact]
        public async Task Verify_SetSelectionZoomableByIndexAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();

            // act & assert
            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetSelectionZoomableByIndex,
                () => _cropperJsInterop.SetSelectionZoomableByIndexAsync(cropperComponentId, 1, true).AsTask(),
                cropperComponentId,
                1,
                true);
        }

        [Fact]
        public async Task Verify_SetSelectionLimitsAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            SelectionLimits limits = new()
            {
                MinWidth = 40m,
                MaxWidth = 300m,
                MinHeight = 30m,
                MaxHeight = 200m,
                MinAspectRatio = 0.5m,
                MaxAspectRatio = 2m
            };

            // act & assert
            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetSelectionLimits,
                () => _cropperJsInterop.SetSelectionLimitsAsync(cropperComponentId, limits).AsTask(),
                cropperComponentId,
                limits);
        }

        [Fact]
        public async Task Verify_ClearSelectionLimitsAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();

            // act & assert
            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetSelectionLimits,
                () => _cropperJsInterop.SetSelectionLimitsAsync(cropperComponentId, null).AsTask(),
                cropperComponentId,
                null);
        }

        [Fact]
        public async Task Verify_SetSelectionLimitsByIndexAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            SelectionLimits limits = new()
            {
                MinWidth = 60m,
                MaxHeight = 180m
            };

            // act & assert
            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetSelectionLimitsByIndex,
                () => _cropperJsInterop.SetSelectionLimitsByIndexAsync(cropperComponentId, 1, limits).AsTask(),
                cropperComponentId,
                1,
                limits);
        }

        [Fact]
        public async Task Verify_ClearSelectionLimitsByIndexAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();

            // act & assert
            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetSelectionLimitsByIndex,
                () => _cropperJsInterop.SetSelectionLimitsByIndexAsync(cropperComponentId, 1, null).AsTask(),
                cropperComponentId,
                1,
                null);
        }

        [Fact]
        public async Task Verify_SetSelectionShapeAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SetSelectionShape,
                () => _cropperJsInterop.SetSelectionShapeAsync(cropperComponentId, "circle").AsTask(),
                cropperComponentId,
                "circle");
        }

        [Theory]
        [InlineData(0)]
        [InlineData(null)]
        public async Task Verify_InitializeViewerAsync_With_Options(int? selectionIndex)
        {
            Guid cropperComponentId = Guid.NewGuid();
            ElementReference viewerElement = CreateElementRef();
            ViewerElementOptions viewerOptions = new()
            {
                Resize = CropperViewerResize.Both,
                ThemeColor = "#39f"
            };

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.InitializeViewer,
                () => _cropperJsInterop.InitializeViewerAsync(cropperComponentId, viewerElement, viewerOptions, selectionIndex: selectionIndex).AsTask(),
                cropperComponentId,
                viewerElement,
                selectionIndex,
                viewerOptions);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(null)]
        public async Task Verify_InitializeViewerAsync_Without_Options(int? selectionIndex)
        {
            Guid cropperComponentId = Guid.NewGuid();
            ElementReference viewerElement = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.InitializeViewer,
                () => _cropperJsInterop.InitializeViewerAsync(cropperComponentId, viewerElement, selectionIndex: selectionIndex).AsTask(),
                cropperComponentId,
                viewerElement,
                selectionIndex);
        }

        [Fact]
        public async Task Verify_SyncStandaloneViewerAsync()
        {
            ElementReference viewerElement = CreateElementRef();

            bool actual = await SetupResultAndVerifyAsync(
                CropperJsInteropMethods.SyncStandaloneViewer,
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
                new CropperSelectionData { X = 10m, Y = 20m, Width = 100m, Height = 80m, Active = true, Zoomable = true }
            };

            IReadOnlyList<CropperSelectionData> actual = await SetupResultAndVerifyAsync(
                CropperJsInteropMethods.GetSelectionsData,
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
                CropperJsInteropMethods.ResetSelection,
                () => _cropperJsInterop.ResetSelectionAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_CenterSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.CenterSelection,
                () => _cropperJsInterop.CenterSelectionAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_ClearSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ClearSelection,
                () => _cropperJsInterop.ClearSelectionAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_MoveSelectionToAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.MoveSelectionTo,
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
                CropperJsInteropMethods.ChangeSelectionByIndex,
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
                CropperJsInteropMethods.ChangeSelection,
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
                CropperJsInteropMethods.Move,
                () => _cropperJsInterop.MoveAsync(cropperComponentId, 10m).AsTask(),
                cropperComponentId,
                10m,
                null);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.MoveTo,
                () => _cropperJsInterop.MoveToAsync(cropperComponentId, 20m).AsTask(),
                cropperComponentId,
                20m,
                null);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Scale,
                () => _cropperJsInterop.ScaleAsync(cropperComponentId, 2m).AsTask(),
                cropperComponentId,
                2m,
                null);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.MoveSelectionTo,
                () => _cropperJsInterop.MoveSelectionToAsync(cropperComponentId, 25m).AsTask(),
                cropperComponentId,
                25m,
                null);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ChangeSelection,
                () => _cropperJsInterop.ChangeSelectionAsync(cropperComponentId, 10m, 20m).AsTask(),
                cropperComponentId,
                10m,
                20m,
                null,
                null,
                null);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Center,
                () => _cropperJsInterop.CenterAsync(cropperComponentId).AsTask(),
                cropperComponentId,
                null);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ChangeSelectionByIndex,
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
        public async Task Verify_UnobserveViewerResizeAsync()
        {
            ElementReference viewerElement = default;

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.UnobserveViewerResize,
                () => _cropperJsInterop.UnobserveViewerResizeAsync(viewerElement).AsTask(),
                viewerElement);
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

