using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Models;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperComponent_V2Parity_Should : CropperComponentTestBase
    {
        [Fact]
        public async Task Should_Delegate_V231_Image_Selection_Canvas_And_Shade_Commands()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();
            CropperComponent instance = cropperComponent.Instance;
            Guid cropperId = GetCropperId(cropperComponent);
            decimal[] matrix = { 1m, 0m, 0m, 1m, 10m, 20m };

            _mockCropperJsInterop
                .Setup(c => c.GetTransformAsync(cropperId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(matrix);

            // act
            await instance.RotateToAsync(45m);
            await instance.SetZoomLimitsAsync(0.5m, 4.0m);
            await instance.CenterAsync(CropperImageFit.Cover);
            await instance.SkewAsync(0.1m, 0.2m);
            await instance.TranslateAsync(5m, 10m);
            await instance.TransformAsync(1m, 0m, 0m, 1m, 2m, 3m);
            await instance.SetTransformAsync(matrix);
            decimal[] actualTransform = await instance.GetTransformAsync();
            await instance.ResetTransformAsync();

            await instance.SetActionAsync(CropperAction.Transform);
            await instance.ChangeShadeAsync(1m, 2m, 100m, 80m);
            await instance.ResetShadeAsync();
            await instance.RenderShadeAsync();

            await instance.MoveSelectionAsync(4m, 6m);
            await instance.ResizeSelectionAsync(CropperAction.ResizeSouthEast, 12m, 14m, 1.5m);
            await instance.ZoomSelectionAsync(0.2m, 50m, 60m);
            await instance.SetSelectionShapeAsync("circle");
            await instance.RenderSelectionAsync();
            await instance.RotateAsync(30m, x: 100m, y: 200m);
            await instance.ZoomAsync(0.15m, x: 50m, y: 60m);

            // assert
            actualTransform.Should().Equal(matrix);
            _mockCropperJsInterop.Verify(c => c.RotateToAsync(cropperId, 45m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.SetZoomLimitsAsync(cropperId, 0.5m, 4.0m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.CenterAsync(cropperId, CropperImageFit.Cover, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.SkewAsync(cropperId, 0.1m, 0.2m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.TranslateAsync(cropperId, 5m, 10m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.TransformAsync(cropperId, 1m, 0m, 0m, 1m, 2m, 3m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.SetTransformAsync(cropperId, matrix, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.GetTransformAsync(cropperId, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ResetTransformAsync(cropperId, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.SetActionAsync(cropperId, CropperAction.Transform, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ChangeShadeAsync(cropperId, 1m, 2m, 100m, 80m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ResetShadeAsync(cropperId, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.RenderShadeAsync(cropperId, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.MoveSelectionAsync(cropperId, 4m, 6m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ResizeSelectionAsync(cropperId, CropperAction.ResizeSouthEast, 12m, 14m, 1.5m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ZoomSelectionAsync(cropperId, 0.2m, 50m, 60m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.SetSelectionShapeAsync(cropperId, "circle", default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.RenderSelectionAsync(cropperId, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.RotateAsync(cropperId, 30m, default, 100m, 200m), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ZoomAsync(cropperId, 0.15m, default, 50m, 60m), Times.Once());
        }

        [Fact]
        public async Task Should_Support_GetCanvasInBackgroundAsync_Pull_And_Callback_Overloads()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();
            Guid cropperId = GetCropperId(cropperComponent);
            GetCroppedCanvasOptions options = new() { Width = 400m };
            Mock<IJSObjectReference> mockCanvasRef = new();
            bool callbackInvoked = false;

            _mockCropperJsInterop
                .Setup(c => c.GetCanvasInBackgroundAsync(
                    cropperId,
                    options,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    It.IsAny<CancellationToken>()))
                .Returns<Guid, GetCroppedCanvasOptions?, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    async (_, _, receiverRef, _) =>
                    {
                        await receiverRef.Value.ReceiveCanvasReference(mockCanvasRef.Object);
                    });

            // act
            using CroppedCanvasReceiver pullReceiver = await cropperComponent.Instance.GetCanvasInBackgroundAsync(options);
            using CroppedCanvas pullCanvas = await pullReceiver.GetCroppedCanvasAsync();

            using CroppedCanvasReceiver callbackReceiver = await cropperComponent.Instance.GetCanvasInBackgroundAsync(
                options,
                (canvas, _) =>
                {
                    callbackInvoked = true;
                    canvas.Dispose();
                    return Task.CompletedTask;
                });

            // assert
            pullCanvas.JSRuntimeObjectRef.Should().BeSameAs(mockCanvasRef.Object);
            callbackInvoked.Should().BeTrue();
            _mockCropperJsInterop.Verify(
                c => c.GetCanvasInBackgroundAsync(
                    cropperId,
                    options,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    It.IsAny<CancellationToken>()),
                Times.Exactly(2));
        }

        [Fact]
        public async Task Should_Apply_New_V231_Declarative_Element_Options()
        {
            // arrange & act
            Options callerOptions = new();
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper(parameters => parameters
                .Add(c => c.Options, callerOptions)
                .AddChildContent<CropperCanvasElement>(p => p.Add(e => e.ShadowRootMode, "open"))
                .AddChildContent<CropperImageElement>(p => p
                    .Add(e => e.CrossOrigin, "anonymous")
                    .Add(e => e.Loading, "lazy")
                    .Add(e => e.Decoding, "async")
                    .Add(e => e.ElementTiming, "hero-img")
                    .Add(e => e.InitialFit, CropperImageFit.Contain)
                    .Add(e => e.FetchPriority, "high")
                    .Add(e => e.ReferrerPolicy, "no-referrer")
                    .Add(e => e.SrcSet, "a.jpg 1x")
                    .Add(e => e.Sizes, "100vw")
                    .Add(e => e.ThemeColor, "#111")
                    .Add(e => e.ShadowRootMode, "open"))
                .AddChildContent<CropperSelectionElement>(p => p
                    .Add(e => e.Active, true)
                    .Add(e => e.ThemeColor, "#222")
                    .Add(e => e.ShadowRootMode, "open"))
                .AddChildContent<CropperShadeElement>(p => p.Add(e => e.ShadowRootMode, "open"))
                .AddChildContent<CropperHandleElement>(p => p.Add(e => e.ShadowRootMode, "open"))
                .AddChildContent<CropperResizeHandleElement>(p => p
                    .Add(e => e.Plain, true)
                    .Add(e => e.ShadowRootMode, "open"))
                .AddChildContent<CropperGridElement>(p => p.Add(e => e.ShadowRootMode, "open"))
                .AddChildContent<CropperCrosshairElement>(p => p.Add(e => e.ShadowRootMode, "open")));

            await cropperComponent.Instance.InitCropperAsync();

            // assert
            callerOptions.CanvasOptions.Should().BeNull();
            callerOptions.ImageOptions.Should().BeNull();
            Guid cropperId = GetCropperId(cropperComponent);
            _mockCropperJsInterop.Verify(
                c => c.InitCropperAsync(
                    cropperId,
                    It.IsAny<Microsoft.AspNetCore.Components.ElementReference>(),
                    It.Is<Options>(o =>
                        o.CanvasOptions != null
                        && o.CanvasOptions.ShadowRootMode == "open"
                        && o.ImageOptions != null
                        && o.ImageOptions.CrossOrigin == "anonymous"
                        && o.ImageOptions.Loading == "lazy"
                        && o.ImageOptions.Decoding == "async"
                        && o.ImageOptions.ElementTiming == "hero-img"
                        && o.ImageOptions.InitialFit == CropperImageFit.Contain
                        && o.ImageOptions.FetchPriority == "high"
                        && o.ImageOptions.ReferrerPolicy == "no-referrer"
                        && o.ImageOptions.SrcSet == "a.jpg 1x"
                        && o.ImageOptions.Sizes == "100vw"
                        && o.ImageOptions.ThemeColor == "#111"
                        && o.ImageOptions.ShadowRootMode == "open"
                        && o.SelectionOptions != null
                        && o.SelectionOptions.Active == true
                        && o.SelectionOptions.ThemeColor == "#222"
                        && o.SelectionOptions.ShadowRootMode == "open"
                        && o.ShadeOptions != null
                        && o.ShadeOptions.ShadowRootMode == "open"
                        && o.HandleOptions != null
                        && o.HandleOptions.ShadowRootMode == "open"
                        && o.ResizeHandleOptions != null
                        && o.ResizeHandleOptions.Plain == true
                        && o.ResizeHandleOptions.ShadowRootMode == "open"
                        && o.GridOptions != null
                        && o.GridOptions.ShadowRootMode == "open"
                        && o.CrosshairOptions != null
                        && o.CrosshairOptions.ShadowRootMode == "open"),
                    It.IsAny<DotNetObjectReference<Cropper.Blazor.Base.ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Should_Support_OneLine_ObjectUrl_Bytes_And_Replace_Helpers()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();
            CropperComponent instance = cropperComponent.Instance;
            Guid cropperId = GetCropperId(cropperComponent);
            ElementReference inputElement = CreateElementRef();
            Mock<IJSObjectReference> mockCanvasRef = new();
            byte[] expectedBytes = { 137, 80, 78, 71 };

            _mockCropperJsInterop
                .Setup(c => c.GetCroppedCanvasObjectUrlInBackgroundAsync(
                    cropperId,
                    It.IsAny<GetCroppedCanvasOptions>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    CropperInteropDefaults.DefaultImageMimeType,
                    CropperInteropDefaults.DefaultImageQuality,
                    It.IsAny<CancellationToken>(),
                    null))
                .Returns<Guid, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, _, receiverRef, _, _, _, _) =>
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(Encoding.UTF8.GetBytes("blob:cropped")));

            _mockCropperJsInterop
                .Setup(c => c.GetSelectionCanvasObjectUrlInBackgroundAsync(
                    cropperId,
                    It.IsAny<GetCroppedCanvasOptions>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    CropperInteropDefaults.DefaultImageMimeType,
                    CropperInteropDefaults.DefaultImageQuality,
                    It.IsAny<CancellationToken>(),
                    null))
                .Returns<Guid, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, _, receiverRef, _, _, _, _) =>
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(Encoding.UTF8.GetBytes("blob:selection")));

            _mockCropperJsInterop
                .Setup(c => c.GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
                    cropperId,
                    1,
                    It.IsAny<GetCroppedCanvasOptions>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    CropperInteropDefaults.DefaultImageMimeType,
                    CropperInteropDefaults.DefaultImageQuality,
                    It.IsAny<CancellationToken>(),
                    null))
                .Returns<Guid, int, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, _, _, receiverRef, _, _, _, _) =>
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(Encoding.UTF8.GetBytes("blob:selection-1")));

            _mockCropperJsInterop
                .Setup(c => c.GetCanvasInBackgroundAsync(
                    cropperId,
                    It.IsAny<GetCroppedCanvasOptions?>(),
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    It.IsAny<CancellationToken>()))
                .Returns<Guid, GetCroppedCanvasOptions?, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    async (_, _, receiverRef, _) =>
                        await receiverRef.Value.ReceiveCanvasReference(mockCanvasRef.Object));

            _mockCropperJsInterop
                .Setup(c => c.GetCanvasObjectUrlInBackgroundAsync(
                    mockCanvasRef.Object,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    CropperInteropDefaults.DefaultImageMimeType,
                    CropperInteropDefaults.DefaultImageQuality,
                    It.IsAny<CancellationToken>(),
                    null))
                .Returns<IJSObjectReference, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, receiverRef, _, _, _, _) =>
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(Encoding.UTF8.GetBytes("blob:canvas")));

            _mockCropperJsInterop
                .Setup(c => c.GetCroppedCanvasDataInBackgroundAsync(
                    cropperId,
                    It.IsAny<GetCroppedCanvasOptions>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    CropperInteropDefaults.DefaultImageMimeType,
                    CropperInteropDefaults.DefaultImageQuality,
                    null,
                    It.IsAny<CancellationToken>()))
                .Returns<Guid, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, int?, CancellationToken>(
                    async (_, _, receiverRef, _, _, _, _) =>
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(expectedBytes));

            _mockCropperJsInterop
                .Setup(c => c.ReplaceImageFromInputElementInBackgroundAsync(
                    cropperId,
                    inputElement,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    0,
                    It.IsAny<CancellationToken>(),
                    null,
                    true))
                .Returns<Guid, ElementReference, DotNetObjectReference<ImageReceiver>, int, CancellationToken, int?, bool>(
                    async (_, _, receiverRef, _, _, _, _) =>
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(Encoding.UTF8.GetBytes("blob:replaced")));

            // act
            string croppedUrl = await instance.GetCroppedCanvasObjectUrlAsync();
            string selectionUrl = await instance.GetSelectionCanvasObjectUrlAsync();
            string indexedSelectionUrl = await instance.GetSelectionCanvasObjectUrlByIndexAsync(1);
            string canvasUrl = await instance.GetCanvasObjectUrlAsync();
            using CroppedCanvas existingCanvas = new(mockCanvasRef.Object);
            string existingCanvasUrl = await instance.GetCanvasObjectUrlAsync(existingCanvas);
            byte[] croppedBytes = await instance.GetCroppedCanvasBytesAsync();
            string replacedUrl = await instance.ReplaceFromInputElementAsync(inputElement, revokePreviousBlobUrl: true);

            // assert
            croppedUrl.Should().Be("blob:cropped");
            selectionUrl.Should().Be("blob:selection");
            indexedSelectionUrl.Should().Be("blob:selection-1");
            canvasUrl.Should().Be("blob:canvas");
            existingCanvasUrl.Should().Be("blob:canvas");
            croppedBytes.Should().Equal(expectedBytes);
            replacedUrl.Should().Be("blob:replaced");
        }

        [Fact]
        public async Task Should_Delegate_Remaining_Selection_And_Image_Commands()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();
            CropperComponent instance = cropperComponent.Instance;
            Guid cropperId = GetCropperId(cropperComponent);
            IReadOnlyList<CropperSelectionData> expectedSelections = new[]
            {
                new CropperSelectionData { X = 1m, Y = 2m, Width = 50m, Height = 60m, Active = true, Zoomable = true }
            };

            _mockCropperJsInterop
                .Setup(c => c.GetSelectionsDataAsync(cropperId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(expectedSelections);

            // act
            await instance.ResetSelectionAsync();
            await instance.CenterSelectionAsync();
            await instance.ClearSelectionAsync();
            await instance.MoveSelectionToAsync(10m, 20m);
            await instance.MoveSelectionToAsync(15m);
            await instance.ChangeSelectionAsync(5m, 10m, 100m, 80m, 1.25m);
            await instance.ChangeSelectionAsync(6m, 12m);
            await instance.ChangeSelectionByIndexAsync(1, 7m, 14m);
            await instance.ZoomSelectionByIndexAsync(1, 0.25m, 50m, 60m);
            await instance.ZoomSelectionByIndexAsync(1, 0.1m);
            await instance.SetSelectionAspectRatioByIndexAsync(1, 1.5m);
            await instance.SetSelectionZoomableByIndexAsync(1, true);
            await instance.MoveAsync(8m);
            await instance.MoveToAsync(9m);
            await instance.ScaleAsync(2m);
            await instance.RemoveSelectionByIndexAsync(1);
            IReadOnlyList<CropperSelectionData> actualSelections = await instance.GetSelectionsDataAsync();
            await instance.CenterAsync("contain");

            // assert
            actualSelections.Should().BeEquivalentTo(expectedSelections);
            actualSelections[0].Zoomable.Should().BeTrue();
            _mockCropperJsInterop.Verify(c => c.ResetSelectionAsync(cropperId, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.CenterSelectionAsync(cropperId, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ClearSelectionAsync(cropperId, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.MoveSelectionToAsync(cropperId, 10m, 20m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.MoveSelectionToAsync(cropperId, 15m, null, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ChangeSelectionAsync(cropperId, 5m, 10m, 100m, 80m, 1.25m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ChangeSelectionAsync(cropperId, 6m, 12m, null, null, null, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ChangeSelectionByIndexAsync(cropperId, 1, 7m, 14m, null, null, null, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ZoomSelectionByIndexAsync(cropperId, 1, 0.25m, 50m, 60m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ZoomSelectionByIndexAsync(cropperId, 1, 0.1m, null, null, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.SetSelectionAspectRatioByIndexAsync(cropperId, 1, 1.5m, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.SetSelectionZoomableByIndexAsync(cropperId, 1, true, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.MoveAsync(cropperId, 8m, null, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.MoveToAsync(cropperId, 9m, null, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.ScaleAsync(cropperId, 2m, null, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.RemoveSelectionByIndexAsync(cropperId, 1, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.GetSelectionsDataAsync(cropperId, default), Times.Once());
            _mockCropperJsInterop.Verify(c => c.CenterAsync(cropperId, "contain", default), Times.Once());
        }

        [Fact]
        public async Task Should_Delegate_SelectionCanvas_InBackground_Pull_Overloads_And_Cancel_On_Error()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();
            CropperComponent instance = cropperComponent.Instance;
            Guid cropperId = GetCropperId(cropperComponent);
            GetCroppedCanvasOptions options = new() { Width = 200m };
            Mock<IJSObjectReference> mockCanvasRef = new();

            _mockCropperJsInterop
                .Setup(c => c.GetSelectionCanvasInBackgroundAsync(
                    cropperId,
                    options,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    It.IsAny<CancellationToken>()))
                .Returns<Guid, GetCroppedCanvasOptions, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    async (_, _, receiverRef, _) => await receiverRef.Value.ReceiveCanvasReference(mockCanvasRef.Object));

            _mockCropperJsInterop
                .Setup(c => c.GetSelectionCanvasByIndexInBackgroundAsync(
                    cropperId,
                    1,
                    options,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    It.IsAny<CancellationToken>()))
                .Returns<Guid, int, GetCroppedCanvasOptions, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    async (_, _, _, receiverRef, _) => await receiverRef.Value.ReceiveCanvasReference(mockCanvasRef.Object));

            _mockCropperJsInterop
                .Setup(c => c.GetCanvasInBackgroundAsync(
                    cropperId,
                    options,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new InvalidOperationException("JS interop failed"));

            // act
            using CroppedCanvasReceiver selectionReceiver = await instance.GetSelectionCanvasInBackgroundAsync(options);
            CroppedCanvas selectionCanvas = await selectionReceiver.GetCroppedCanvasAsync();

            using CroppedCanvasReceiver indexedReceiver = await instance.GetSelectionCanvasByIndexInBackgroundAsync(1, options);
            CroppedCanvas indexedCanvas = await indexedReceiver.GetCroppedCanvasAsync();

            using CancellationTokenSource cts = new();
            Func<Task> failedAct = async () => await instance.GetCanvasInBackgroundAsync(options, cts.Token);

            // assert
            selectionCanvas.JSRuntimeObjectRef.Should().BeSameAs(mockCanvasRef.Object);
            indexedCanvas.JSRuntimeObjectRef.Should().BeSameAs(mockCanvasRef.Object);
            await failedAct.Should().ThrowAsync<InvalidOperationException>().WithMessage("JS interop failed");
        }

        [Fact]
        public async Task Should_Handle_InitCropper_NullElement_And_CropperState_Notification()
        {
            // arrange
            IRenderedComponent<CropperComponent> errorCropper = _testContext.GetIRenderedComponent<CropperComponent>(p => p
                .Add(c => c.IsErrorLoadImage, true));

            CropperState cropperState = new();
            bool notified = false;
            cropperState.CropperInitialized += _ =>
            {
                notified = true;
                return ValueTask.CompletedTask;
            };

            // act
            await errorCropper.Instance.InitCropperAsync();
            IRenderedComponent<CropperComponent> statefulCropper = _testContext.GetIRenderedComponent<CropperComponent>(p => p
                .Add(c => c.Src, "test.png")
                .Add(c => c.CropperState, cropperState));
            await statefulCropper.Instance.InitCropperAsync();

            // assert
            notified.Should().BeTrue();
            cropperState.CropperComponent.Should().BeSameAs(statefulCropper.Instance);
        }

        [Fact]
        public async Task Should_Cancel_ImageReceiver_When_Background_Replace_Invocation_Throws()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();
            CropperComponent instance = cropperComponent.Instance;
            Guid cropperId = GetCropperId(cropperComponent);
            ElementReference inputElement = CreateElementRef();
            using MemoryStream stream = new(new byte[] { 1, 2, 3 });

            _mockCropperJsInterop
                .Setup(c => c.ReplaceImageFromInputElementInBackgroundAsync(
                    cropperId,
                    inputElement,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    0,
                    It.IsAny<CancellationToken>(),
                    null,
                    false))
                .ThrowsAsync(new InvalidOperationException("Input replace failed"));

            _mockCropperJsInterop
                .Setup(c => c.ReplaceImageInBackgroundAsync(
                    cropperId,
                    It.IsAny<DotNetStreamReference>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    It.IsAny<CancellationToken>(),
                    null,
                    false))
                .ThrowsAsync(new InvalidOperationException("Stream replace failed"));

            // act
            Func<Task> inputAct = async () => await instance.ReplaceFromInputElementInBackgroundAsync(inputElement);
            Func<Task> streamAct = async () => await instance.ReplaceInBackgroundAsync(stream);

            // assert
            await inputAct.Should().ThrowAsync<InvalidOperationException>().WithMessage("Input replace failed");
            await streamAct.Should().ThrowAsync<InvalidOperationException>().WithMessage("Stream replace failed");
        }
    }
}

