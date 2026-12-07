using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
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
                    .Add(e => e.InitialCenterSize, "contain")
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
                .AddChildContent<CropperResizeHandleElement>(p => p.Add(e => e.ShadowRootMode, "open"))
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
                        && o.ImageOptions.InitialCenterSize == "contain"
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
            ElementReference inputElement = new(Guid.NewGuid().ToString());
            Mock<IJSObjectReference> mockCanvasRef = new();
            byte[] expectedBytes = { 137, 80, 78, 71 };

            _mockCropperJsInterop
                .Setup(c => c.GetCroppedCanvasObjectUrlInBackgroundAsync(
                    cropperId,
                    It.IsAny<GetCroppedCanvasOptions>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    "image/png",
                    1f,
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
                    "image/png",
                    1f,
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
                    "image/png",
                    1f,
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
                    "image/png",
                    1f,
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
                    "image/png",
                    1f,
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
    }
}

