using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bogus;
using Bunit;
using Cropper.Blazor.Base;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events;
using Cropper.Blazor.Events.CropEndEvent;
using Cropper.Blazor.Events.CropEvent;
using Cropper.Blazor.Events.CropMoveEvent;
using Cropper.Blazor.Events.CropReadyEvent;
using Cropper.Blazor.Events.CropStartEvent;
using Cropper.Blazor.Events.ZoomEvent;
using Cropper.Blazor.Models;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Moq;
using Xunit;
using ErrorEventArgs = Microsoft.AspNetCore.Components.Web.ErrorEventArgs;
using Options = Cropper.Blazor.Models.Options;

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperComponent_Should : CropperComponentTestBase
    {
        [Fact]
        public async Task Should_Render_CropperComponent_From_Image_SuccessfulAsync()
        {
            // arrange
            string errorLoadImageClass = "cropper-error-load";
            string imageClass = "cropper";
            string lazyAttributeValue = "lazy";
            Dictionary<string, object> inputAttributes = new()
            {
                { "loading", lazyAttributeValue }
            };
            string imageSrcAttributeValue = "https://.../image.jpg";
            string errorLoadImageSrcAttributeValue = "https://.../not-found-image.jpg";
            int countCallsOnLoadImageHandler = 0;
            int countCallsOnErrorLoadImageHandler = 0;
            int countCallsOnCropEventHandler = 0;
            int countCallsOnCropEndEventHandler = 0;
            int countCallsOnCropMoveEventHandler = 0;
            int countCallsOnCropStartEventHandler = 0;
            int countCallsOnZoomEventHandler = 0;
            int countCallsOnCropReadyEventHandler = 0;

            IBrowserFile imageFile = new Mock<IBrowserFile>().Object;
            CancellationToken cancellationToken = new();
            JSEventData<CropReadyEvent> cropReadyEvent = new Faker<JSEventData<CropReadyEvent>>()
                .Generate();
            JSEventData<ZoomEvent> zoomEvent = new Faker<JSEventData<ZoomEvent>>()
                .Generate();
            JSEventData<CropStartEvent> cropStartEvent = new Faker<JSEventData<CropStartEvent>>()
                .Generate();
            JSEventData<CropMoveEvent> cropMoveEvent = new Faker<JSEventData<CropMoveEvent>>()
                .Generate();
            JSEventData<CropEndEvent> cropEndEvent = new Faker<JSEventData<CropEndEvent>>()
                .Generate();
            JSEventData<CropEvent> cropEvent = new Faker<JSEventData<CropEvent>>()
                .Generate();
            ProgressEventArgs progressEventArgs = new Faker<ProgressEventArgs>()
                .Generate();
            ErrorEventArgs errorEventArgs = new Faker<ErrorEventArgs>()
                .Generate();
            Options options = new Faker<Options>()
                .Generate();
            CanvasData expectedCanvasData = new Faker<CanvasData>()
                .Generate();
            ContainerData expectedContainerData = new Faker<ContainerData>()
                .Generate();
            CropBoxData expectedCropBoxData = new Faker<CropBoxData>()
                .Generate();
            byte[] chunksImageReceiver = new byte[]
            {
                1, 0, 1
            };
            GetCroppedCanvasOptions getCroppedCanvasOptions = new Faker<GetCroppedCanvasOptions>()
                .Generate();
            Mock<IJSObjectReference> mockIJSObjectReference = new();
            Mock<IJSObjectReference> mockCroppedCanvasIJSObjectReference = new();
            CroppedCanvas expectedCroppedCanvas = new Faker<CroppedCanvas>()
                .CustomInstantiator(c => new CroppedCanvas(mockIJSObjectReference.Object));
            CropperData expectedCropperData = new Faker<CropperData>()
                .Generate();
            ImageData expectedImageData = new Faker<ImageData>()
                .Generate();
            SetCanvasDataOptions setCanvasDataOptions = new Faker<SetCanvasDataOptions>()
                .Generate();
            SetCropBoxDataOptions setCropBoxDataOptions = new Faker<SetCropBoxDataOptions>()
                .Generate();
            SetDataOptions setDataOptions = new Faker<SetDataOptions>()
                .Generate();

            Faker faker = new();
            string expectedCroppedCanvasDataURL = faker.Random.Word();
            bool isRounded = faker.Random.Bool();
            decimal degree = faker.Random.Decimal();
            long maxAllowedSize = faker.Random.Long();
            string expectedImage = faker.Random.Word();
            decimal offsetX = faker.Random.Decimal();
            decimal? offsetY = faker.Random.Decimal();
            decimal x = faker.Random.Decimal();
            decimal? y = faker.Random.Decimal();
            string url = faker.Random.Word();
            decimal scaleX = faker.Random.Decimal();
            decimal scaleY = faker.Random.Decimal();
            decimal aspectRatio = faker.Random.Decimal();
            DragMode dragMode = faker.Random.Enum<DragMode>();
            int selectionIndex = faker.Random.Int(0, 3);
            decimal ratio = faker.Random.Decimal();
            decimal pivotX = faker.Random.Decimal();
            decimal pivotY = faker.Random.Decimal();
            string newUrlImage = faker.Random.Word();
            string imageFormatType = faker.Random.Word();
            float numberImageQuality = faker.Random.Float(0, 1);
            int? maximumReceiveChunkSize = null;

            Action? onLoadImageHandler = () =>
            {
                countCallsOnLoadImageHandler++;
            };
            Action<ErrorEventArgs>? onErrorLoadImageHandler = (ErrorEventArgs e) =>
            {
                countCallsOnErrorLoadImageHandler++;
                e.Should().BeEquivalentTo(errorEventArgs);
            };
            Action<JSEventData<CropEvent>>? onCropEventHandler = (JSEventData<CropEvent> c) =>
            {
                countCallsOnCropEventHandler++;
                c.Should().BeEquivalentTo(cropEvent);
            };
            Action<JSEventData<CropEndEvent>>? onCropEndEventHandler = (JSEventData<CropEndEvent> c) =>
            {
                countCallsOnCropEndEventHandler++;
                c.Should().BeEquivalentTo(cropEndEvent);
            };
            Action<JSEventData<CropMoveEvent>>? onCropMoveEventHandler = (JSEventData<CropMoveEvent> c) =>
            {
                countCallsOnCropMoveEventHandler++;
                c.Should().BeEquivalentTo(cropMoveEvent);
            };
            Action<JSEventData<CropStartEvent>>? onCropStartEventHandler = (JSEventData<CropStartEvent> c) =>
            {
                countCallsOnCropStartEventHandler++;
                c.Should().BeEquivalentTo(cropStartEvent);
            };
            Action<JSEventData<ZoomEvent>>? onZoomEventHandler = (JSEventData<ZoomEvent> z) =>
            {
                countCallsOnZoomEventHandler++;
                z.Should().BeEquivalentTo(zoomEvent);
            };
            Action<JSEventData<CropReadyEvent>>? onCropReadyEventHandler = (JSEventData<CropReadyEvent> c) =>
            {
                countCallsOnCropReadyEventHandler++;
                c.Should().BeEquivalentTo(cropReadyEvent);
            };

            _mockCropperJsInterop
                .Setup(c => c.GetCanvasDataAsync(It.IsAny<Guid>(), cancellationToken))
                .ReturnsAsync(expectedCanvasData);

            _mockCropperJsInterop
                .Setup(c => c.GetContainerDataAsync(It.IsAny<Guid>(), cancellationToken))
                .ReturnsAsync(expectedContainerData);

            _mockCropperJsInterop
                .Setup(c => c.GetCropBoxDataAsync(It.IsAny<Guid>(), cancellationToken))
                .ReturnsAsync(expectedCropBoxData);

            _mockCropperJsInterop
                .Setup(c => c.GetSelectionCanvasInBackgroundAsync(
                    It.IsAny<Guid>(),
                    getCroppedCanvasOptions,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    cancellationToken))
                .Returns<Guid, GetCroppedCanvasOptions, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    async (id, options, canvasReceiverRef, token) =>
                    {
                        await canvasReceiverRef.Value.ReceiveCanvasReference(mockCroppedCanvasIJSObjectReference.Object);
                    });

            _mockCropperJsInterop
                .Setup(c => c.GetSelectionCanvasByIndexInBackgroundAsync(
                    It.IsAny<Guid>(),
                    selectionIndex,
                    getCroppedCanvasOptions,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    cancellationToken))
                .Returns<Guid, int, GetCroppedCanvasOptions, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    async (id, index, options, canvasReceiverRef, token) =>
                    {
                        await canvasReceiverRef.Value.ReceiveCanvasReference(mockCroppedCanvasIJSObjectReference.Object);
                    });

            _mockCropperJsInterop
                .Setup(c => c.GetCanvasDataInBackgroundAsync(
                    mockCroppedCanvasIJSObjectReference.Object,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken))
                .Returns<IJSObjectReference, DotNetObjectReference<ImageReceiver>, string, float, int?, CancellationToken>(
                    async (_, imageReceiverRef, _, _, _, _) =>
                    {
                        await imageReceiverRef.Value.ReceiveImageChunkAsync(chunksImageReceiver);
                        imageReceiverRef.Value.CompleteImageTransfer();
                    });

            _mockCropperJsInterop
                .Setup(c => c.GetCroppedCanvasDataInBackgroundAsync(
                    It.IsAny<Guid>(),
                    getCroppedCanvasOptions,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken))
                .Returns<Guid, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, int?, CancellationToken>(
                    async (_, _, imageReceiverRef, _, _, _, _) =>
                    {
                        await imageReceiverRef.Value.ReceiveImageChunkAsync(chunksImageReceiver);
                        imageReceiverRef.Value.CompleteImageTransfer();
                    });

            _mockCropperJsInterop
                .Setup(c => c.GetCroppedCanvasInBackgroundAsync(
                    It.IsAny<Guid>(),
                    getCroppedCanvasOptions,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    cancellationToken))
                .Returns<Guid, GetCroppedCanvasOptions, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    async (id, options, canvasReceiverRef, token) =>
                    {
                        await canvasReceiverRef.Value.ReceiveCanvasReference(mockCroppedCanvasIJSObjectReference.Object);
                    });

            _mockCropperJsInterop
                .Setup(c => c.GetDataAsync(It.IsAny<Guid>(), isRounded, cancellationToken))
                .ReturnsAsync(expectedCropperData);

            _mockCropperJsInterop
                .Setup(c => c.GetImageDataAsync(It.IsAny<Guid>(), cancellationToken))
                .ReturnsAsync(expectedImageData);

            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.Class, imageClass)
                    .Add(p => p.ErrorLoadImageClass, errorLoadImageClass)
                    .Add(p => p.InputAttributes, inputAttributes)
                    .Add(p => p.ErrorLoadImageSrc, errorLoadImageSrcAttributeValue)
                    .Add(p => p.Src, imageSrcAttributeValue)
                    .Add(p => p.IsErrorLoadImage, false)
                    .Add(p => p.IsAvailableInitCropper, true)
                    .Add(p => p.OnLoadImageEvent, onLoadImageHandler)
                    .Add(p => p.OnErrorLoadImageEvent, onErrorLoadImageHandler)
                    .Add(p => p.Options, options)
                    .Add(p => p.OnCropEvent, onCropEventHandler)
                    .Add(p => p.OnCropEndEvent, onCropEndEventHandler)
                    .Add(p => p.OnCropMoveEvent, onCropMoveEventHandler)
                    .Add(p => p.OnCropStartEvent, onCropStartEventHandler)
                    .Add(p => p.OnZoomEvent, onZoomEventHandler)
                    .Add(p => p.OnReadyEvent, onCropReadyEventHandler);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent =
                _testContext.GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"img.{imageClass}");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();
            Guid cropperComponentId = (Guid)cropperComponent.Instance
                .GetInstanceField("CropperComponentId");

            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            elementReference!.Value.Id.Should().NotBeNullOrEmpty();
            expectedElement.ClassName.Should().Be(imageClass);
            expectedElement.GetAttribute("loading").Should().Be(lazyAttributeValue);
            expectedElement.GetAttribute("src").Should().Be(imageSrcAttributeValue);
            expectedElement.GetAttribute("blazor:elementreference").Should().Be(elementReference!.Value.Id);

            countCallsOnLoadImageHandler.Should().Be(0);
            expectedElement.TriggerEvent("onload", progressEventArgs);
            countCallsOnLoadImageHandler.Should().Be(1);
            options.ActiveEvents.Should().BeNull();
            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                cropperComponentId,
                elementReference!.Value,
                It.Is<Options>(o =>
                    !ReferenceEquals(o, options)
                    && o.CorrelationId == options.CorrelationId
                    && o.ActiveEvents != null
                    && o.ActiveEvents.Ready
                    && o.ActiveEvents.CropStart
                    && o.ActiveEvents.CropMove
                    && o.ActiveEvents.CropEnd
                    && o.ActiveEvents.Crop
                    && o.ActiveEvents.Zoom),
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                cancellationToken), Times.Once());

            countCallsOnErrorLoadImageHandler.Should().Be(0);
            expectedElement.TriggerEvent("onerror", errorEventArgs);
            countCallsOnErrorLoadImageHandler.Should().Be(1);

            await cropperComponent.InvokeAsync(async () =>
            {
                await cropperComponent.Instance.ClearAsync();
                _mockCropperJsInterop.Verify(c => c.ClearAsync(cropperComponentId, cancellationToken), Times.Once());

                await cropperComponent.Instance.CropAsync();
                _mockCropperJsInterop.Verify(c => c.CropAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.CropperIsCropped(cropEvent);
                countCallsOnCropEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsEnded(cropEndEvent);
                countCallsOnCropEndEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsMoved(cropMoveEvent);
                countCallsOnCropMoveEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsStarted(cropStartEvent);
                countCallsOnCropStartEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsZoomed(zoomEvent);
                countCallsOnZoomEventHandler.Should().Be(1);

                await cropperComponent.Instance.DestroyAsync();
                _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Once());

                await cropperComponent.Instance.DisableAsync();
                _mockCropperJsInterop.Verify(c => c.DisableAsync(cropperComponentId, cancellationToken), Times.Once());

                await cropperComponent.Instance.EnableAsync();
                _mockCropperJsInterop.Verify(c => c.EnableAsync(cropperComponentId, cancellationToken), Times.Once());

                CanvasData canvasData = await cropperComponent.Instance.GetCanvasDataAsync();
                canvasData.Should().BeEquivalentTo(expectedCanvasData);
                _mockCropperJsInterop.Verify(c => c.GetCanvasDataAsync(cropperComponentId, cancellationToken), Times.Once());

                ContainerData containerData = await cropperComponent.Instance.GetContainerDataAsync();
                containerData.Should().BeEquivalentTo(expectedContainerData);
                _mockCropperJsInterop.Verify(c => c.GetContainerDataAsync(cropperComponentId, cancellationToken), Times.Once());

                CropBoxData cropBoxData = await cropperComponent.Instance.GetCropBoxDataAsync();
                cropBoxData.Should().BeEquivalentTo(expectedCropBoxData);
                _mockCropperJsInterop.Verify(c => c.GetCropBoxDataAsync(cropperComponentId, cancellationToken), Times.Once());

                using CroppedCanvasReceiver selectionCanvasReceiver = await cropperComponent
                    .Instance
                    .GetSelectionCanvasInBackgroundAsync(getCroppedCanvasOptions, (c, ct) =>
                    {
                        c.JSRuntimeObjectRef.Should().BeEquivalentTo(mockCroppedCanvasIJSObjectReference.Object);
                        return Task.CompletedTask;
                    });
                selectionCanvasReceiver.CroppedCanvas!.JSRuntimeObjectRef.Should().BeEquivalentTo(mockCroppedCanvasIJSObjectReference.Object);
                _mockCropperJsInterop.Verify(c => c.GetSelectionCanvasInBackgroundAsync(
                    cropperComponentId,
                    getCroppedCanvasOptions,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    cancellationToken), Times.Once());

                using CroppedCanvasReceiver indexedSelectionCanvasReceiver = await cropperComponent
                    .Instance
                    .GetSelectionCanvasByIndexInBackgroundAsync(selectionIndex, getCroppedCanvasOptions, (c, ct) =>
                    {
                        c.JSRuntimeObjectRef.Should().BeEquivalentTo(mockCroppedCanvasIJSObjectReference.Object);
                        return Task.CompletedTask;
                    });
                indexedSelectionCanvasReceiver.CroppedCanvas!.JSRuntimeObjectRef.Should().BeEquivalentTo(mockCroppedCanvasIJSObjectReference.Object);
                _mockCropperJsInterop.Verify(c => c.GetSelectionCanvasByIndexInBackgroundAsync(
                    cropperComponentId,
                    selectionIndex,
                    getCroppedCanvasOptions,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    cancellationToken), Times.Once());

                using ImageReceiver streamedCanvasReceiver = await cropperComponent.Instance.GetCanvasDataInBackgroundAsync(
                    selectionCanvasReceiver.CroppedCanvas!,
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken);
                using MemoryStream streamedCanvasChunkStream = await streamedCanvasReceiver.GetImageChunkStreamAsync();
                streamedCanvasChunkStream.ToArray().Should().BeEquivalentTo(chunksImageReceiver);
                _mockCropperJsInterop.Verify(c => c.GetCanvasDataInBackgroundAsync(
                    mockCroppedCanvasIJSObjectReference.Object,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken), Times.Once());

                using ImageReceiver imageReceiver = await cropperComponent.Instance.GetCroppedCanvasDataInBackgroundAsync(getCroppedCanvasOptions, imageFormatType, numberImageQuality, maximumReceiveChunkSize);
                using MemoryStream imageChunkStream = await imageReceiver.GetImageChunkStreamAsync();

                imageChunkStream.ToArray().Should().BeEquivalentTo(chunksImageReceiver);
                _mockCropperJsInterop.Verify(c => c.GetCroppedCanvasDataInBackgroundAsync(
                    cropperComponentId,
                    getCroppedCanvasOptions,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken), Times.Once());

                using CroppedCanvasReceiver croppedCanvasReceiver = await cropperComponent
                    .Instance
                    .GetCroppedCanvasInBackgroundAsync(getCroppedCanvasOptions, (c, ct) =>
                    {
                        c.JSRuntimeObjectRef.Should().BeEquivalentTo(mockCroppedCanvasIJSObjectReference.Object);
                        return Task.CompletedTask;
                    });
                croppedCanvasReceiver.CroppedCanvas!.JSRuntimeObjectRef.Should().BeEquivalentTo(mockCroppedCanvasIJSObjectReference.Object);

                _mockCropperJsInterop.Verify(c => c.GetCroppedCanvasInBackgroundAsync(
                    cropperComponentId,
                    getCroppedCanvasOptions,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    cancellationToken), Times.Once());

                CropperData cropperData = await cropperComponent.Instance.GetDataAsync(isRounded);
                cropperData.Should().BeEquivalentTo(expectedCropperData);
                _mockCropperJsInterop.Verify(c => c.GetDataAsync(cropperComponentId, isRounded, cancellationToken), Times.Once());

                ImageData imageData = await cropperComponent.Instance.GetImageDataAsync();
                imageData.Should().Be(expectedImageData);
                _mockCropperJsInterop.Verify(c => c.GetImageDataAsync(cropperComponentId, cancellationToken), Times.Once());

                await cropperComponent.Instance.ReplaceAsync(newUrlImage);
                _mockCropperJsInterop.Verify(c => c.ReplaceAsync(cropperComponentId, newUrlImage, cancellationToken), Times.Once());
                cropperComponent.Instance.Src.Should().BeEquivalentTo(imageSrcAttributeValue);

                cropperComponent.Instance.IsReady(cropReadyEvent);
                countCallsOnCropReadyEventHandler.Should().Be(1);

                await cropperComponent.Instance.MoveAsync(offsetX, offsetY);
                _mockCropperJsInterop.Verify(c => c.MoveAsync(cropperComponentId, offsetX, offsetY, cancellationToken), Times.Once());

                await cropperComponent.Instance.MoveToAsync(x, y);
                _mockCropperJsInterop.Verify(c => c.MoveToAsync(cropperComponentId, x, y, cancellationToken), Times.Once());

                cropperComponent.Instance.OnErrorLoadImage(errorEventArgs);
                countCallsOnErrorLoadImageHandler.Should().Be(2);

                await cropperComponent.Instance.ResetAsync();
                _mockCropperJsInterop.Verify(c => c.ResetAsync(cropperComponentId, cancellationToken), Times.Once());

                await cropperComponent.Instance.RotateAsync(degree);
                _mockCropperJsInterop.Verify(c => c.RotateAsync(cropperComponentId, degree, cancellationToken, null, null), Times.Once());

                await cropperComponent.Instance.ScaleAsync(scaleX, scaleY);
                _mockCropperJsInterop.Verify(c => c.ScaleAsync(cropperComponentId, scaleX, scaleY, cancellationToken), Times.Once());

                await cropperComponent.Instance.ScaleXAsync(scaleX);
                _mockCropperJsInterop.Verify(c => c.ScaleXAsync(cropperComponentId, scaleX, cancellationToken), Times.Once());

                await cropperComponent.Instance.ScaleYAsync(scaleY);
                _mockCropperJsInterop.Verify(c => c.ScaleYAsync(cropperComponentId, scaleY, cancellationToken), Times.Once());

                await cropperComponent.Instance.SetAspectRatioAsync(aspectRatio);
                _mockCropperJsInterop.Verify(c => c.SetAspectRatioAsync(cropperComponentId, aspectRatio, cancellationToken), Times.Once());

                await cropperComponent.Instance.SetCanvasDataAsync(setCanvasDataOptions);
                _mockCropperJsInterop.Verify(c => c.SetCanvasDataAsync(cropperComponentId, setCanvasDataOptions, cancellationToken), Times.Once());

                await cropperComponent.Instance.SetCropBoxDataAsync(setCropBoxDataOptions);
                _mockCropperJsInterop.Verify(c => c.SetCropBoxDataAsync(cropperComponentId, setCropBoxDataOptions, cancellationToken), Times.Once());

                await cropperComponent.Instance.SetDataAsync(setDataOptions);
                _mockCropperJsInterop.Verify(c => c.SetDataAsync(cropperComponentId, setDataOptions, cancellationToken), Times.Once());

                await cropperComponent.Instance.SetDragModeAsync(dragMode);
                _mockCropperJsInterop.Verify(c => c.SetDragModeAsync(cropperComponentId, dragMode, cancellationToken), Times.Once());

                await cropperComponent.Instance.CreateSelectionAsync(x, y ?? 0, scaleX, scaleY);
                _mockCropperJsInterop.Verify(c => c.CreateSelectionAsync(cropperComponentId, x, y ?? 0, scaleX, scaleY, cancellationToken), Times.Once());

                await cropperComponent.Instance.ChangeSelectionByIndexAsync(selectionIndex, x, y ?? 0, scaleX, scaleY, aspectRatio);
                _mockCropperJsInterop.Verify(c => c.ChangeSelectionByIndexAsync(cropperComponentId, selectionIndex, x, y ?? 0, scaleX, scaleY, aspectRatio, cancellationToken), Times.Once());

                string selectionShape = "circle";
                await cropperComponent.Instance.SetSelectionShapeByIndexAsync(selectionIndex, selectionShape);
                _mockCropperJsInterop.Verify(c => c.SetSelectionShapeByIndexAsync(cropperComponentId, selectionIndex, selectionShape, cancellationToken), Times.Once());

                await cropperComponent.Instance.GetSelectionCountAsync();
                _mockCropperJsInterop.Verify(c => c.GetSelectionCountAsync(cropperComponentId, cancellationToken), Times.Once());

                await cropperComponent.Instance.ZoomAsync(ratio);
                _mockCropperJsInterop.Verify(c => c.ZoomAsync(cropperComponentId, ratio, cancellationToken, null, null), Times.Once());

                await cropperComponent.Instance.ZoomToAsync(ratio, pivotX, pivotY);
                _mockCropperJsInterop.Verify(c => c.ZoomToAsync(cropperComponentId, ratio, pivotX, pivotY, cancellationToken), Times.Once());

                await cropperComponent.Instance.DisposeAsync();
                _mockCropperJsInterop.Verify(c => c.DisposeAsync(), Times.Never());
                _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Exactly(2));

                await cropperComponent.Instance.DisposeAsync();
                _mockCropperJsInterop.Verify(c => c.DisposeAsync(), Times.Never());
                _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Exactly(2));
            });
        }
    }
}
