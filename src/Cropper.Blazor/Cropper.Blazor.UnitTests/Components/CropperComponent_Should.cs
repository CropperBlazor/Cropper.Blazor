using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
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
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Cropper.Blazor.Services;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;
using Xunit;
using ErrorEventArgs = Microsoft.AspNetCore.Components.Web.ErrorEventArgs;
using Options = Cropper.Blazor.Models.Options;

#if NET8_0_OR_GREATER
using TestContext = Bunit.BunitContext;
#endif

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperComponent_Should : IDisposable
    {
        private readonly TestContext _testContext;
        private readonly Mock<ICropperJsInterop> _mockCropperJsInterop;

        public CropperComponent_Should()
        {
            _testContext = new Faker<TestContext>()
                .Generate();

            _mockCropperJsInterop = new Mock<ICropperJsInterop>();

            _testContext.Services.AddSingleton(_mockCropperJsInterop.Object);
        }

        [Theory]
        [InlineData(-100)]
        [InlineData(-1)]
        [InlineData(-0.99)]
        [InlineData(1.11)]
        [InlineData(111)]
        public async Task Throw_Exception_Because_Of_Invalid_Number_When_GetCanvasDataInBackgroundAsync(float numberImageQuality)
        {
            // arrange
            Faker faker = new();
            CancellationToken cancellationToken = new();
            CroppedCanvas croppedCanvas = new(new Mock<IJSObjectReference>().Object);
            string imageFormatType = faker.Random.Word();
            int? maximumReceiveChunkSize = faker.Random.Int(1, 100);

            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent<CropperComponent>();

            await cropperComponent.InvokeAsync(async () =>
            {
                // act
                Func<Task> func = async () => await cropperComponent.Instance.GetCanvasDataInBackgroundAsync(
                    croppedCanvas,
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken);

                // assert
                await func
                    .Should()
                    .ThrowAsync<ArgumentException>()
                    .WithMessage($"The given number should be between 0 and 1 for indicating the image quality, but found {numberImageQuality}. (Parameter 'number')");

                _mockCropperJsInterop.Verify(c => c.GetCanvasDataInBackgroundAsync(
                    It.IsAny<IJSObjectReference>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    It.IsAny<string>(),
                    It.IsAny<float>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()), Times.Never());
            });
        }

        [Fact]
        public async Task Throw_Exception_When_CroppedCanvas_Is_Null_In_GetCanvasDataInBackgroundAsync()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent<CropperComponent>();

            await cropperComponent.InvokeAsync(async () =>
            {
                // act
                Func<Task> func = async () => await cropperComponent.Instance.GetCanvasDataInBackgroundAsync(null!);

                // assert
                await func
                    .Should()
                    .ThrowAsync<ArgumentNullException>()
                    .WithParameterName("croppedCanvas");
            });
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-1024)]
        public async Task Throw_Exception_Because_Of_Invalid_MaximumReceiveChunkSize_When_GetCanvasDataInBackgroundAsync(int maximumReceiveChunkSize)
        {
            // arrange
            Faker faker = new();
            CancellationToken cancellationToken = new();
            CroppedCanvas croppedCanvas = new(new Mock<IJSObjectReference>().Object);
            string imageFormatType = faker.Random.Word();
            float numberImageQuality = faker.Random.Float(0f, 1f);

            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent<CropperComponent>();

            await cropperComponent.InvokeAsync(async () =>
            {
                // act
                Func<Task> func = async () => await cropperComponent.Instance.GetCanvasDataInBackgroundAsync(
                    croppedCanvas,
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken);

                // assert
                await func
                    .Should()
                    .ThrowAsync<ArgumentOutOfRangeException>()
                    .WithParameterName("maximumReceiveChunkSize")
                    .WithMessage("Chunk size must be greater than 0 bytes when specified.*");
            });
        }

        [Theory]
        [InlineData(-100)]
        [InlineData(-1)]
        [InlineData(-0.99)]
        [InlineData(1.11)]
        [InlineData(111)]
        public async Task Throw_Exception_Because_Of_Invalid_Number_When_GetCroppedCanvasDataInBackgroundAsync(float numberImageQuality)
        {
            // arrange
            Faker faker = new();
            CancellationToken cancellationToken = new();
            GetCroppedCanvasOptions getCroppedCanvasOptions = new Faker<GetCroppedCanvasOptions>()
                .Generate();
            string imageFormatType = faker.Random.Word();
            int? maximumReceiveChunkSize = faker.Random.Int(1, 100);

            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent<CropperComponent>();

            await cropperComponent.InvokeAsync(async () =>
            {
                // act
                Func<Task> func = async () => await cropperComponent.Instance.GetCroppedCanvasDataInBackgroundAsync(
                    getCroppedCanvasOptions,
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken);

                // assert
                await func
                    .Should()
                    .ThrowAsync<ArgumentException>()
                    .WithMessage($"The given number should be between 0 and 1 for indicating the image quality, but found {numberImageQuality}. (Parameter 'number')");

                _mockCropperJsInterop.Verify(c => c.GetCroppedCanvasDataInBackgroundAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<GetCroppedCanvasOptions>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    It.IsAny<string>(),
                    It.IsAny<float>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()), Times.Never());
            });
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-1024)]
        public async Task Throw_Exception_Because_Of_Invalid_MaximumReceiveChunkSize_When_GetCroppedCanvasDataInBackgroundAsync(int maximumReceiveChunkSize)
        {
            // arrange
            Faker faker = new();
            CancellationToken cancellationToken = new();
            GetCroppedCanvasOptions getCroppedCanvasOptions = new Faker<GetCroppedCanvasOptions>()
                .Generate();
            string imageFormatType = faker.Random.Word();
            float numberImageQuality = faker.Random.Float(0f, 1f);

            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent<CropperComponent>();

            await cropperComponent.InvokeAsync(async () =>
            {
                // act
                Func<Task> func = async () => await cropperComponent.Instance.GetCroppedCanvasDataInBackgroundAsync(
                    getCroppedCanvasOptions,
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken);

                // assert
                await func
                    .Should()
                    .ThrowAsync<ArgumentOutOfRangeException>()
                    .WithParameterName("maximumReceiveChunkSize")
                    .WithMessage("Chunk size must be greater than 0 bytes when specified.*");

                _mockCropperJsInterop.Verify(c => c.GetCroppedCanvasDataInBackgroundAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<GetCroppedCanvasOptions>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    It.IsAny<string>(),
                    It.IsAny<float>(),
                    It.IsAny<int?>(),
                    It.IsAny<CancellationToken>()), Times.Never());
            });
        }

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
                errorEventArgs.Should().BeEquivalentTo(e);
            };
            Action<JSEventData<CropEvent>>? onCropEventHandler = (JSEventData<CropEvent> c) =>
            {
                countCallsOnCropEventHandler++;
                cropEvent.Should().BeEquivalentTo(c);
            };
            Action<JSEventData<CropEndEvent>>? onCropEndEventHandler = (JSEventData<CropEndEvent> c) =>
            {
                countCallsOnCropEndEventHandler++;
                cropEndEvent.Should().BeEquivalentTo(c);
            };
            Action<JSEventData<CropMoveEvent>>? onCropMoveEventHandler = (JSEventData<CropMoveEvent> c) =>
            {
                countCallsOnCropMoveEventHandler++;
                cropMoveEvent.Should().BeEquivalentTo(c);
            };
            Action<JSEventData<CropStartEvent>>? onCropStartEventHandler = (JSEventData<CropStartEvent> c) =>
            {
                countCallsOnCropStartEventHandler++;
                cropStartEvent.Should().BeEquivalentTo(c);
            };
            Action<JSEventData<ZoomEvent>>? onZoomEventHandler = (JSEventData<ZoomEvent> z) =>
            {
                countCallsOnZoomEventHandler++;
                zoomEvent.Should().BeEquivalentTo(z);
            };
            Action<JSEventData<CropReadyEvent>>? onCropReadyEventHandler = (JSEventData<CropReadyEvent> c) =>
            {
                countCallsOnCropReadyEventHandler++;
                cropReadyEvent.Should().BeEquivalentTo(c);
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
                .Callback<IJSObjectReference, DotNetObjectReference<ImageReceiver>, string, float, int?, CancellationToken>(
                    async (canvasRef, imageReceiverRef, format, quality, chunkSize, token) =>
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
                .Callback<Guid, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, int?, CancellationToken>(
                    async (id, options, imageReceiverRef, format, quality, maximumReceiveChunkSize, token) =>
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
            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                cropperComponentId,
                elementReference!.Value,
                options,
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                cancellationToken), Times.Once());

            countCallsOnErrorLoadImageHandler.Should().Be(0);
            expectedElement.TriggerEvent("onerror", errorEventArgs);
            countCallsOnErrorLoadImageHandler.Should().Be(1);

            await cropperComponent.InvokeAsync(async () =>
            {
                cropperComponent.Instance.Clear();
                _mockCropperJsInterop.Verify(c => c.ClearAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.Crop();
                _mockCropperJsInterop.Verify(c => c.CropAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.CropperIsCroped(cropEvent);
                countCallsOnCropEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsEnded(cropEndEvent);
                countCallsOnCropEndEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsMoved(cropMoveEvent);
                countCallsOnCropMoveEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsStarted(cropStartEvent);
                countCallsOnCropStartEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsZoomed(zoomEvent);
                countCallsOnZoomEventHandler.Should().Be(1);

                cropperComponent.Instance.Destroy();
                _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.Disable();
                _mockCropperJsInterop.Verify(c => c.DisableAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.Enable();
                _mockCropperJsInterop.Verify(c => c.EnableAsync(cropperComponentId, cancellationToken), Times.Once());

                CanvasData canvasData = await cropperComponent.Instance.GetCanvasDataAsync();
                expectedCanvasData.Should().BeEquivalentTo(canvasData);
                _mockCropperJsInterop.Verify(c => c.GetCanvasDataAsync(cropperComponentId, cancellationToken), Times.Once());

                ContainerData containerData = await cropperComponent.Instance.GetContainerDataAsync();
                expectedContainerData.Should().BeEquivalentTo(containerData);
                _mockCropperJsInterop.Verify(c => c.GetContainerDataAsync(cropperComponentId, cancellationToken), Times.Once());

                CropBoxData cropBoxData = await cropperComponent.Instance.GetCropBoxDataAsync();
                expectedCropBoxData.Should().BeEquivalentTo(cropBoxData);
                _mockCropperJsInterop.Verify(c => c.GetCropBoxDataAsync(cropperComponentId, cancellationToken), Times.Once());

                CroppedCanvasReceiver selectionCanvasReceiver = await cropperComponent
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

                CroppedCanvasReceiver indexedSelectionCanvasReceiver = await cropperComponent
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

                ImageReceiver streamedCanvasReceiver = await cropperComponent.Instance.GetCanvasDataInBackgroundAsync(
                    selectionCanvasReceiver.CroppedCanvas!,
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken);
                MemoryStream streamedCanvasChunkStream = await streamedCanvasReceiver.GetImageChunkStreamAsync();
                streamedCanvasChunkStream.ToArray().Should().BeEquivalentTo(chunksImageReceiver);
                _mockCropperJsInterop.Verify(c => c.GetCanvasDataInBackgroundAsync(
                    mockCroppedCanvasIJSObjectReference.Object,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken), Times.Once());

                ImageReceiver imageReceiver = await cropperComponent.Instance.GetCroppedCanvasDataInBackgroundAsync(getCroppedCanvasOptions, imageFormatType, numberImageQuality, maximumReceiveChunkSize);
                MemoryStream imageChunkStream = await imageReceiver.GetImageChunkStreamAsync();

                imageChunkStream.ToArray().Should().BeEquivalentTo(chunksImageReceiver);
                _mockCropperJsInterop.Verify(c => c.GetCroppedCanvasDataInBackgroundAsync(
                    cropperComponentId,
                    getCroppedCanvasOptions,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken), Times.Once());

                CroppedCanvasReceiver croppedCanvasReceiver = await cropperComponent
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
                expectedCropperData.Should().BeEquivalentTo(cropperData);
                _mockCropperJsInterop.Verify(c => c.GetDataAsync(cropperComponentId, isRounded, cancellationToken), Times.Once());

                ImageData imageData = await cropperComponent.Instance.GetImageDataAsync();
                expectedImageData.Should().Be(imageData);
                _mockCropperJsInterop.Verify(c => c.GetImageDataAsync(cropperComponentId, cancellationToken), Times.Once());

                await cropperComponent.Instance.ReplaceAsync(newUrlImage);
                _mockCropperJsInterop.Verify(c => c.ReplaceAsync(cropperComponentId, newUrlImage, cancellationToken), Times.Once());
                cropperComponent.Instance.Src.Should().BeEquivalentTo(newUrlImage);

                cropperComponent.Instance.IsReady(cropReadyEvent);
                countCallsOnCropReadyEventHandler.Should().Be(1);

                cropperComponent.Instance.Move(offsetX, offsetY);
                _mockCropperJsInterop.Verify(c => c.MoveAsync(cropperComponentId, offsetX, offsetY, cancellationToken), Times.Once());

                cropperComponent.Instance.MoveTo(x, y);
                _mockCropperJsInterop.Verify(c => c.MoveToAsync(cropperComponentId, x, y, cancellationToken), Times.Once());

                cropperComponent.Instance.OnErrorLoadImage(errorEventArgs);
                countCallsOnErrorLoadImageHandler.Should().Be(2);

                cropperComponent.Instance.Reset();
                _mockCropperJsInterop.Verify(c => c.ResetAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.Rotate(degree);
                _mockCropperJsInterop.Verify(c => c.RotateAsync(cropperComponentId, degree, cancellationToken), Times.Once());

                cropperComponent.Instance.Scale(scaleX, scaleY);
                _mockCropperJsInterop.Verify(c => c.ScaleAsync(cropperComponentId, scaleX, scaleY, cancellationToken), Times.Once());

                cropperComponent.Instance.ScaleX(scaleX);
                _mockCropperJsInterop.Verify(c => c.ScaleXAsync(cropperComponentId, scaleX, cancellationToken), Times.Once());

                cropperComponent.Instance.ScaleY(scaleY);
                _mockCropperJsInterop.Verify(c => c.ScaleYAsync(cropperComponentId, scaleY, cancellationToken), Times.Once());

                cropperComponent.Instance.SetAspectRatio(aspectRatio);
                _mockCropperJsInterop.Verify(c => c.SetAspectRatioAsync(cropperComponentId, aspectRatio, cancellationToken), Times.Once());

                cropperComponent.Instance.SetCanvasData(setCanvasDataOptions);
                _mockCropperJsInterop.Verify(c => c.SetCanvasDataAsync(cropperComponentId, setCanvasDataOptions, cancellationToken), Times.Once());

                cropperComponent.Instance.SetCropBoxData(setCropBoxDataOptions);
                _mockCropperJsInterop.Verify(c => c.SetCropBoxDataAsync(cropperComponentId, setCropBoxDataOptions, cancellationToken), Times.Once());

                cropperComponent.Instance.SetData(setDataOptions);
                _mockCropperJsInterop.Verify(c => c.SetDataAsync(cropperComponentId, setDataOptions, cancellationToken), Times.Once());

                cropperComponent.Instance.SetDragMode(dragMode);
                _mockCropperJsInterop.Verify(c => c.SetDragModeAsync(cropperComponentId, dragMode, cancellationToken), Times.Once());

                cropperComponent.Instance.CreateSelection(x, y ?? 0, scaleX, scaleY);
                _mockCropperJsInterop.Verify(c => c.CreateSelectionAsync(cropperComponentId, x, y ?? 0, scaleX, scaleY, cancellationToken), Times.Once());

                cropperComponent.Instance.ChangeSelectionByIndex(selectionIndex, x, y ?? 0, scaleX, scaleY, aspectRatio);
                _mockCropperJsInterop.Verify(c => c.ChangeSelectionByIndexAsync(cropperComponentId, selectionIndex, x, y ?? 0, scaleX, scaleY, aspectRatio, cancellationToken), Times.Once());

                string selectionShape = "circle";
                cropperComponent.Instance.SetSelectionShapeByIndex(selectionIndex, selectionShape);
                _mockCropperJsInterop.Verify(c => c.SetSelectionShapeByIndexAsync(cropperComponentId, selectionIndex, selectionShape, cancellationToken), Times.Once());

                await cropperComponent.Instance.GetSelectionCountAsync();
                _mockCropperJsInterop.Verify(c => c.GetSelectionCountAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.Zoom(ratio);
                _mockCropperJsInterop.Verify(c => c.ZoomAsync(cropperComponentId, ratio, cancellationToken), Times.Once());

                cropperComponent.Instance.ZoomTo(ratio, pivotX, pivotY);
                _mockCropperJsInterop.Verify(c => c.ZoomToAsync(cropperComponentId, ratio, pivotX, pivotY, cancellationToken), Times.Once());

                await cropperComponent.Instance.DisposeAsync();
                _mockCropperJsInterop.Verify(c => c.DisposeAsync(), Times.Never());
                _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Exactly(2));

                cropperComponent.Instance.Dispose();
                _mockCropperJsInterop.Verify(c => c.DisposeAsync(), Times.Never());
                _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Exactly(3));
            });
        }

        [Fact]
        public async Task Should_Render_CropperComponent_From_Canvas_SuccessfulAsync()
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
            int? maximumReceiveChunkSize = faker.Random.Int(1, 100);

            Action<JSEventData<CropEvent>>? onCropEventHandler = (JSEventData<CropEvent> c) =>
            {
                countCallsOnCropEventHandler++;
                cropEvent.Should().BeEquivalentTo(c);
            };
            Action<JSEventData<CropEndEvent>>? onCropEndEventHandler = (JSEventData<CropEndEvent> c) =>
            {
                countCallsOnCropEndEventHandler++;
                cropEndEvent.Should().BeEquivalentTo(c);
            };
            Action<JSEventData<CropMoveEvent>>? onCropMoveEventHandler = (JSEventData<CropMoveEvent> c) =>
            {
                countCallsOnCropMoveEventHandler++;
                cropMoveEvent.Should().BeEquivalentTo(c);
            };
            Action<JSEventData<CropStartEvent>>? onCropStartEventHandler = (JSEventData<CropStartEvent> c) =>
            {
                countCallsOnCropStartEventHandler++;
                cropStartEvent.Should().BeEquivalentTo(c);
            };
            Action<JSEventData<ZoomEvent>>? onZoomEventHandler = (JSEventData<ZoomEvent> z) =>
            {
                countCallsOnZoomEventHandler++;
                zoomEvent.Should().BeEquivalentTo(z);
            };
            Action<JSEventData<CropReadyEvent>>? onCropReadyEventHandler = (JSEventData<CropReadyEvent> c) =>
            {
                countCallsOnCropReadyEventHandler++;
                cropReadyEvent.Should().BeEquivalentTo(c);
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
                        await canvasReceiverRef.Value.ReceiveCanvasReference(mockIJSObjectReference.Object);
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
                .Callback<Guid, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, int?, CancellationToken>(
                    async (id, options, imageReceiverRef, format, quality, maximumReceiveChunkSize, token) =>
                    {
                        await imageReceiverRef.Value.ReceiveImageChunkAsync(chunksImageReceiver);
                        imageReceiverRef.Value.CompleteImageTransfer();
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
                    .Add(p => p.ErrorLoadImageClass, errorLoadImageClass)
                    .Add(p => p.InputAttributes, inputAttributes)
                    .Add(p => p.ErrorLoadImageSrc, errorLoadImageSrcAttributeValue)
                    .Add(p => p.IsErrorLoadImage, false)
                    .Add(p => p.IsAvailableInitCropper, true)
                    .Add(p => p.Src, imageSrcAttributeValue)
                    .Add(p => p.Class, imageClass)
                    .Add(p => p.Options, options)
                    .Add(p => p.OnCropEvent, onCropEventHandler)
                    .Add(p => p.OnCropEndEvent, onCropEndEventHandler)
                    .Add(p => p.OnCropMoveEvent, onCropMoveEventHandler)
                    .Add(p => p.OnCropStartEvent, onCropStartEventHandler)
                    .Add(p => p.OnZoomEvent, onZoomEventHandler)
                    .Add(p => p.OnReadyEvent, onCropReadyEventHandler)
                    .Add(p => p.CropperComponentType, CropperComponentType.Canvas);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent =
                _testContext.GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"canvas.{imageClass}");
            ElementReference? elementReference = cropperComponent.Instance.GetCropperElementReference();
            Guid cropperComponentId = (Guid)cropperComponent.Instance
                .GetInstanceField("CropperComponentId");

            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            elementReference!.Value.Id.Should().NotBeNullOrEmpty();
            expectedElement.ClassName.Should().Be(imageClass);
            expectedElement.GetAttribute("loading").Should().Be(lazyAttributeValue);
            expectedElement.GetAttribute("src").Should().Be(null);
            expectedElement.GetAttribute("blazor:elementreference").Should().Be(elementReference!.Value.Id);

            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                It.IsAny<Guid>(),
                It.IsAny<ElementReference>(),
                It.IsAny<Options>(),
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                It.IsAny<CancellationToken>()), Times.Never());

            expectedElement.HasAttribute("onload").Should().BeFalse();
            expectedElement.HasAttribute("onerror").Should().BeFalse();

            await cropperComponent.InvokeAsync(async () =>
            {
                cropperComponent.Instance.Clear();
                _mockCropperJsInterop.Verify(c => c.ClearAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.Crop();
                _mockCropperJsInterop.Verify(c => c.CropAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.CropperIsCroped(cropEvent);
                countCallsOnCropEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsEnded(cropEndEvent);
                countCallsOnCropEndEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsMoved(cropMoveEvent);
                countCallsOnCropMoveEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsStarted(cropStartEvent);
                countCallsOnCropStartEventHandler.Should().Be(1);

                cropperComponent.Instance.CropperIsZoomed(zoomEvent);
                countCallsOnZoomEventHandler.Should().Be(1);

                cropperComponent.Instance.Destroy();
                _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.Disable();
                _mockCropperJsInterop.Verify(c => c.DisableAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.Enable();
                _mockCropperJsInterop.Verify(c => c.EnableAsync(cropperComponentId, cancellationToken), Times.Once());

                CanvasData canvasData = await cropperComponent.Instance.GetCanvasDataAsync();
                expectedCanvasData.Should().BeEquivalentTo(canvasData);
                _mockCropperJsInterop.Verify(c => c.GetCanvasDataAsync(cropperComponentId, cancellationToken), Times.Once());

                ContainerData containerData = await cropperComponent.Instance.GetContainerDataAsync();
                expectedContainerData.Should().BeEquivalentTo(containerData);
                _mockCropperJsInterop.Verify(c => c.GetContainerDataAsync(cropperComponentId, cancellationToken), Times.Once());

                CropBoxData cropBoxData = await cropperComponent.Instance.GetCropBoxDataAsync();
                expectedCropBoxData.Should().BeEquivalentTo(cropBoxData);
                _mockCropperJsInterop.Verify(c => c.GetCropBoxDataAsync(cropperComponentId, cancellationToken), Times.Once());

                CroppedCanvasReceiver canvasSelectionReceiver = await cropperComponent
                    .Instance
                    .GetSelectionCanvasInBackgroundAsync(getCroppedCanvasOptions, (c, ct) =>
                    {
                        c.JSRuntimeObjectRef.Should().BeEquivalentTo(mockIJSObjectReference.Object);
                        return Task.CompletedTask;
                    });
                canvasSelectionReceiver.CroppedCanvas!.JSRuntimeObjectRef.Should().BeEquivalentTo(mockIJSObjectReference.Object);
                _mockCropperJsInterop.Verify(c => c.GetSelectionCanvasInBackgroundAsync(
                    cropperComponentId,
                    getCroppedCanvasOptions,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    cancellationToken), Times.Once());

                ImageReceiver imageReceiver = await cropperComponent.Instance.GetCroppedCanvasDataInBackgroundAsync(getCroppedCanvasOptions, imageFormatType, numberImageQuality, maximumReceiveChunkSize);
                MemoryStream imageChunkStream = await imageReceiver.GetImageChunkStreamAsync();

                imageChunkStream.ToArray().Should().BeEquivalentTo(chunksImageReceiver);
                _mockCropperJsInterop.Verify(c => c.GetCroppedCanvasDataInBackgroundAsync(
                    cropperComponentId,
                    getCroppedCanvasOptions,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    imageFormatType,
                    numberImageQuality,
                    maximumReceiveChunkSize,
                    cancellationToken), Times.Once());


                CropperData cropperData = await cropperComponent.Instance.GetDataAsync(isRounded);
                expectedCropperData.Should().BeEquivalentTo(cropperData);
                _mockCropperJsInterop.Verify(c => c.GetDataAsync(cropperComponentId, isRounded, cancellationToken), Times.Once());

                ImageData imageData = await cropperComponent.Instance.GetImageDataAsync();
                expectedImageData.Should().Be(imageData);
                _mockCropperJsInterop.Verify(c => c.GetImageDataAsync(cropperComponentId, cancellationToken), Times.Once());

                await cropperComponent.Instance.ReplaceAsync(newUrlImage);
                _mockCropperJsInterop.Verify(c => c.ReplaceAsync(cropperComponentId, newUrlImage, cancellationToken), Times.Once());
                cropperComponent.Instance.Src.Should().BeEquivalentTo(newUrlImage);

                cropperComponent.Instance.IsReady(cropReadyEvent);
                countCallsOnCropReadyEventHandler.Should().Be(1);

                cropperComponent.Instance.Move(offsetX, offsetY);
                _mockCropperJsInterop.Verify(c => c.MoveAsync(cropperComponentId, offsetX, offsetY, cancellationToken), Times.Once());

                cropperComponent.Instance.MoveTo(x, y);
                _mockCropperJsInterop.Verify(c => c.MoveToAsync(cropperComponentId, x, y, cancellationToken), Times.Once());

                cropperComponent.Instance.Reset();
                _mockCropperJsInterop.Verify(c => c.ResetAsync(cropperComponentId, cancellationToken), Times.Once());

                cropperComponent.Instance.Rotate(degree);
                _mockCropperJsInterop.Verify(c => c.RotateAsync(cropperComponentId, degree, cancellationToken), Times.Once());

                cropperComponent.Instance.Scale(scaleX, scaleY);
                _mockCropperJsInterop.Verify(c => c.ScaleAsync(cropperComponentId, scaleX, scaleY, cancellationToken), Times.Once());

                cropperComponent.Instance.ScaleX(scaleX);
                _mockCropperJsInterop.Verify(c => c.ScaleXAsync(cropperComponentId, scaleX, cancellationToken), Times.Once());

                cropperComponent.Instance.ScaleY(scaleY);
                _mockCropperJsInterop.Verify(c => c.ScaleYAsync(cropperComponentId, scaleY, cancellationToken), Times.Once());

                cropperComponent.Instance.SetAspectRatio(aspectRatio);
                _mockCropperJsInterop.Verify(c => c.SetAspectRatioAsync(cropperComponentId, aspectRatio, cancellationToken), Times.Once());

                cropperComponent.Instance.SetCanvasData(setCanvasDataOptions);
                _mockCropperJsInterop.Verify(c => c.SetCanvasDataAsync(cropperComponentId, setCanvasDataOptions, cancellationToken), Times.Once());

                cropperComponent.Instance.SetCropBoxData(setCropBoxDataOptions);
                _mockCropperJsInterop.Verify(c => c.SetCropBoxDataAsync(cropperComponentId, setCropBoxDataOptions, cancellationToken), Times.Once());

                cropperComponent.Instance.SetData(setDataOptions);
                _mockCropperJsInterop.Verify(c => c.SetDataAsync(cropperComponentId, setDataOptions, cancellationToken), Times.Once());

                cropperComponent.Instance.SetDragMode(dragMode);
                _mockCropperJsInterop.Verify(c => c.SetDragModeAsync(cropperComponentId, dragMode, cancellationToken), Times.Once());

                cropperComponent.Instance.Zoom(ratio);
                _mockCropperJsInterop.Verify(c => c.ZoomAsync(cropperComponentId, ratio, cancellationToken), Times.Once());

                cropperComponent.Instance.ZoomTo(ratio, pivotX, pivotY);
                _mockCropperJsInterop.Verify(c => c.ZoomToAsync(cropperComponentId, ratio, pivotX, pivotY, cancellationToken), Times.Once());

                await cropperComponent.Instance.DisposeAsync();
                _mockCropperJsInterop.Verify(c => c.DisposeAsync(), Times.Never());
                _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Exactly(2));

                cropperComponent.Instance.Dispose();
                _mockCropperJsInterop.Verify(c => c.DisposeAsync(), Times.Never());
                _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Exactly(3));
            });
        }

        [Fact]
        public void Should_Render_CropperComponent_With_ErrorLoadImage_Parameter()
        {
            // arrange
            string errorLoadImageClass = "cropper-error-load";
            string lazyAttributeValue = "lazy";
            Dictionary<string, object> inputAttributes = new()
            {
                { "loading", lazyAttributeValue },
                { "Attribute_TEST", "TEST_VALUE" },
                { "src", "new_src" }
            };
            string errorLoadImageSrcAttributeValue = "https://cropper/not-found-image.jpg";

            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.ErrorLoadImageClass, errorLoadImageClass)
                    .Add(p => p.InputAttributes, inputAttributes)
                    .Add(p => p.ErrorLoadImageSrc, errorLoadImageSrcAttributeValue)
                    .Add(p => p.IsErrorLoadImage, true);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent =
                _testContext.GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"img.{errorLoadImageClass}");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();

            elementReference.Should().BeNull();
            expectedElement.ClassName.Should().Be(errorLoadImageClass);
            expectedElement.GetAttribute("loading").Should().Be(lazyAttributeValue);
            expectedElement.GetAttribute("src").Should().Be(errorLoadImageSrcAttributeValue);
            expectedElement.GetAttribute("Attribute_TEST").Should().Be("TEST_VALUE");
            expectedElement.GetAttribute("blazor:elementreference").Should().BeNullOrEmpty();

            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                It.IsAny<Guid>(),
                It.IsAny<ElementReference>(),
                It.IsAny<Options>(),
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                It.IsAny<CancellationToken>()), Times.Never());
        }

        [Fact]
        public void Should_Render_CropperComponent_With_ErrorLoadImageContent_Parameter()
        {
            // arrange
            RenderFragment errorLoadImageContent = builder =>
            {
                builder.OpenElement(0, "div");
                builder.AddAttribute(1, "class", "error-img");
                builder.CloseElement();
            };
            Dictionary<string, object> inputAttributes = new()
            {
                { "loading", "lazy" },
                { "Attribute_TEST", "TEST_VALUE" },
                { "src", "new_src" }
            };

            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.ErrorLoadImageContent, errorLoadImageContent)
                    .Add(p => p.InputAttributes, inputAttributes)
                    .Add(p => p.IsErrorLoadImage, true);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent =
                _testContext.GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find("div.error-img");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();

            elementReference.Should().BeNull();
            expectedElement.ClassName.Should().Be("error-img");

            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                It.IsAny<Guid>(),
                It.IsAny<ElementReference>(),
                It.IsAny<Options>(),
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                It.IsAny<CancellationToken>()), Times.Never());
        }

        [Fact]
        public void Should_Not_Render_CropperComponent_With_IsNotAvaibleInitCropper_Parameter()
        {
            // arrange
            string errorLoadImageClass = "cropper-error-load";
            string lazyAttributeValue = "lazy";
            Dictionary<string, object> inputAttributes = new()
            {
                { "loading", lazyAttributeValue },
                { "Attribute_TEST", "TEST_VALUE" },
                { "src", "new_src" }
            };
            string errorLoadImageSrcAttributeValue = "https://cropper/not-found-image.jpg";

            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.ErrorLoadImageClass, errorLoadImageClass)
                    .Add(p => p.InputAttributes, inputAttributes)
                    .Add(p => p.ErrorLoadImageSrc, errorLoadImageSrcAttributeValue)
                    .Add(p => p.IsErrorLoadImage, true)
                    .Add(p => p.IsAvailableInitCropper, false);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"img.{errorLoadImageClass}");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();

            elementReference.Should().BeNull();
            expectedElement.ClassName.Should().Be(errorLoadImageClass);
            expectedElement.GetAttribute("loading").Should().Be(lazyAttributeValue);
            expectedElement.GetAttribute("src").Should().Be(errorLoadImageSrcAttributeValue);
            expectedElement.GetAttribute("Attribute_TEST").Should().Be("TEST_VALUE");
            expectedElement.GetAttribute("blazor:elementreference").Should().BeNullOrEmpty();

            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                It.IsAny<Guid>(),
                It.IsAny<ElementReference>(),
                It.IsAny<Options>(),
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                It.IsAny<CancellationToken>()), Times.Never());
        }

        [Fact]
        public void Should_Render_CropperComponent_With_IsNotAvaibleInitCropper_Parameter_With_OnLoadImageHandler()
        {
            // arrange
            CancellationToken cancellationToken = new();
            ProgressEventArgs progressEventArgs = new Faker<ProgressEventArgs>()
                .Generate();
            Options options = new Faker<Options>()
                .Generate();
            ErrorEventArgs errorEventArgs = new Faker<ErrorEventArgs>()
                .Generate();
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
            int countCallsOnLoadImageHandler = 0;

            Action? onLoadImageHandler = () =>
            {
                countCallsOnLoadImageHandler++;
            };

            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.Options, options)
                    .Add(p => p.OnLoadImageEvent, onLoadImageHandler)
                    .Add(p => p.IsAvailableInitCropper, false);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"img");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();
            Guid cropperComponentId = (Guid)cropperComponent.Instance
                .GetInstanceField("CropperComponentId");

            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            elementReference!.Value.Id.Should().NotBeNullOrEmpty();
            expectedElement.ClassName.Should().BeNullOrEmpty();
            expectedElement.GetAttribute("src").Should().BeNull();
            expectedElement.GetAttribute("blazor:elementreference").Should().Be(elementReference!.Value.Id);

            countCallsOnLoadImageHandler.Should().Be(0);
            expectedElement.TriggerEvent("onload", progressEventArgs);
            countCallsOnLoadImageHandler.Should().Be(1);
        }

        [Fact]
        public void Should_Render_CropperComponent_With_IsNotAvaibleInitCropper_Parameter_With_Empty_OnLoadImageHandler()
        {
            // arrange
            CancellationToken cancellationToken = new();
            ProgressEventArgs progressEventArgs = new Faker<ProgressEventArgs>()
                .Generate();
            Options options = new Faker<Options>()
                .Generate();
            ErrorEventArgs errorEventArgs = new Faker<ErrorEventArgs>()
                .Generate();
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
            int countCallsOnLoadImageHandler = 0;

            Action? onLoadImageHandler = () =>
            {
                countCallsOnLoadImageHandler++;
            };

            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.Options, options)
                    .Add(p => p.OnLoadImageEvent, null)
                    .Add(p => p.IsAvailableInitCropper, false);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"img");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();
            Guid cropperComponentId = (Guid)cropperComponent.Instance
                .GetInstanceField("CropperComponentId");

            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            elementReference!.Value.Id.Should().NotBeNullOrEmpty();
            expectedElement.ClassName.Should().BeNullOrEmpty();
            expectedElement.GetAttribute("src").Should().BeNull();
            expectedElement.GetAttribute("blazor:elementreference").Should().Be(elementReference!.Value.Id);

            countCallsOnLoadImageHandler.Should().Be(0);
            expectedElement.TriggerEvent("onload", progressEventArgs);
            countCallsOnLoadImageHandler.Should().Be(0);
        }

        [Theory]
        [InlineData(nameof(CropperComponent.CropperIsCroped))]
        [InlineData(nameof(CropperComponent.CropperIsEnded))]
        [InlineData(nameof(CropperComponent.CropperIsMoved))]
        [InlineData(nameof(CropperComponent.CropperIsStarted))]
        [InlineData(nameof(CropperComponent.CropperIsZoomed))]
        [InlineData(nameof(CropperComponent.IsReady))]
        public void Verify_Method_To_Be_Invokable_From_JS<T>(string methodName)
        {
            // act
            MethodInfo? methodInfo = typeof(CropperComponent)
                .GetMethod(methodName);

            JSInvokableAttribute attribute = methodInfo!
                .GetCustomAttribute<JSInvokableAttribute>();

            // assert
            attribute.Should().NotBeNull();
        }

        [Fact]
        public async Task Should_Render_CropperComponent_Without_Action_Parameters_SuccessfulAsync()
        {
            // arrange
            CancellationToken cancellationToken = new();
            ProgressEventArgs progressEventArgs = new Faker<ProgressEventArgs>()
                .Generate();
            Options options = new Faker<Options>()
                .Generate();
            ErrorEventArgs errorEventArgs = new Faker<ErrorEventArgs>()
                .Generate();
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
            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.Options, options)
                    .Add(p => p.OnLoadImageEvent, null)
                    .Add(p => p.OnErrorLoadImageEvent, null);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent =
                _testContext.GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"img");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();
            Guid cropperComponentId = (Guid)cropperComponent.Instance
                .GetInstanceField("CropperComponentId");

            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            elementReference!.Value.Id.Should().NotBeNullOrEmpty();
            expectedElement.ClassName.Should().BeNullOrEmpty();
            expectedElement.GetAttribute("src").Should().BeNull();
            expectedElement.GetAttribute("blazor:elementreference").Should().Be(elementReference!.Value.Id);

            expectedElement.TriggerEvent("onload", progressEventArgs);
            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                cropperComponentId,
                elementReference!.Value,
                options,
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                cancellationToken), Times.Once());

            expectedElement.TriggerEvent("onerror", errorEventArgs);

            await cropperComponent.InvokeAsync(() =>
            {
                cropperComponent.Instance.IsReady(cropReadyEvent);
                cropperComponent.Instance.CropperIsCroped(cropEvent);
                cropperComponent.Instance.CropperIsEnded(cropEndEvent);
                cropperComponent.Instance.CropperIsMoved(cropMoveEvent);
                cropperComponent.Instance.CropperIsStarted(cropStartEvent);
                cropperComponent.Instance.CropperIsZoomed(zoomEvent);
            });
        }

        [Fact]
        public async Task Should_Render_CropperComponent_Without_Options_Parameter_SuccessfulAsync()
        {
            // arrange
            CancellationToken cancellationToken = new();
            ProgressEventArgs progressEventArgs = new Faker<ProgressEventArgs>()
                .Generate();

            Action<ComponentParameterCollectionBuilder<CropperComponent>> actionParameters = builder =>
            {
                builder
                    .Add(p => p.OnLoadImageEvent, null);
            };

            // act
            IRenderedComponent<CropperComponent> cropperComponent =
                _testContext.GetIRenderedComponent(actionParameters);

            // assert
            IElement expectedElement = cropperComponent.Find($"img");
            ElementReference? elementReference = cropperComponent.Instance
                .GetCropperElementReference();
            Guid cropperComponentId = (Guid)cropperComponent.Instance
                .GetInstanceField("CropperComponentId");

            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            elementReference!.Value.Id.Should().NotBeNullOrEmpty();
            expectedElement.ClassName.Should().BeNullOrEmpty();
            expectedElement.GetAttribute("src").Should().BeNull();
            expectedElement.GetAttribute("blazor:elementreference").Should().Be(elementReference!.Value.Id);

            expectedElement.TriggerEvent("onload", progressEventArgs);
            _mockCropperJsInterop.Verify(c => c.InitCropperAsync(
                cropperComponentId,
                elementReference!.Value,
                It.Is<Options>(o => VerifyOptions(o)),
                It.IsAny<DotNetObjectReference<ICropperComponentBase>>(),
                cancellationToken), Times.Once());
        }

        [Fact]
        public void Should_Render_Custom_Input_Attributes()
        {
            // arrange
            bool clicked = false;
            bool changed = false;
            bool inputed = false;

            var customAttributes = new Dictionary<string, object>
            {
                { "id", "custom-input" },
                { "data-test", "123" },
                { "class", "custom-class" },
                { "onclick", EventCallback.Factory.Create(this, () => clicked = true) },
                { "onchange", EventCallback.Factory.Create(this, () => changed = true) },
                { "oninput", EventCallback.Factory.Create(this, () => inputed = true) }
            };

            // act
            var renderedComponent = _testContext.GetIRenderedComponent<CropperComponent>(parameters => parameters
                .Add(p => p.InputAttributes, customAttributes)
            );

            // assert
            var input = renderedComponent.Find("img");
            input.GetAttribute("id").Should().Be("custom-input");
            input.GetAttribute("data-test").Should().Be("123");
            input.GetAttribute("class").Should().Contain("custom-class");

            input.Click();
            input.Change(new ChangeEventArgs { Value = "new value" });
            input.Input(new ChangeEventArgs { Value = "typed value" });

            clicked.Should().BeTrue();
            changed.Should().BeTrue();
            inputed.Should().BeTrue();
        }

        [Fact]
        public async Task Should_ReplaceInBackgroundAsync_And_ReplaceFromInputElementInBackgroundAsync_Via_ImageReceiver()
        {
            // arrange
            string expectedBlobUrl = "blob:https://localhost/replaced-image";
            byte[] encodedUrl = Encoding.UTF8.GetBytes(expectedBlobUrl);
            Mock<IBrowserFile> mockImageFile = new();
            mockImageFile
                .Setup(f => f.OpenReadStream(1024L, It.IsAny<CancellationToken>()))
                .Returns(() => new MemoryStream(new byte[] { 1, 2, 3, 4 }));

            _mockCropperJsInterop
                .Setup(c => c.ReplaceImageInBackgroundAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<DotNetStreamReference>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>(),
                    It.IsAny<bool>()))
                .Callback<Guid, DotNetStreamReference, DotNetObjectReference<ImageReceiver>, CancellationToken, int?, bool>(
                    async (_, _, receiverRef, _, _, _) =>
                    {
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(encodedUrl);
                    });

            _mockCropperJsInterop
                .Setup(c => c.ReplaceImageFromInputElementInBackgroundAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<ElementReference>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    0,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>(),
                    It.IsAny<bool>()))
                .Callback<Guid, ElementReference, DotNetObjectReference<ImageReceiver>, int, CancellationToken, int?, bool>(
                    async (_, _, receiverRef, _, _, _, _) =>
                    {
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(encodedUrl);
                    });

            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent<CropperComponent>();

            await cropperComponent.InvokeAsync(async () =>
            {
                // act & assert: IBrowserFile (default revokePreviousBlobUrl = false)
                using ImageReceiver fileReceiver = await cropperComponent.Instance.ReplaceInBackgroundAsync(
                    mockImageFile.Object,
                    maxAllowedSize: 1024L);
                (await fileReceiver.GetObjectUrlAsync()).Should().Be(expectedBlobUrl);

                // act & assert: Stream (opt-in revokePreviousBlobUrl = true)
                using MemoryStream rawStream = new(new byte[] { 5, 6, 7 });
                using ImageReceiver streamReceiver = await cropperComponent.Instance.ReplaceInBackgroundAsync(
                    rawStream,
                    leaveOpen: true,
                    revokePreviousBlobUrl: true);
                (await streamReceiver.GetObjectUrlAsync()).Should().Be(expectedBlobUrl);

                // act & assert: Zero-copy ElementReference (opt-in revokePreviousBlobUrl = true)
                ElementReference inputElement = new(Guid.NewGuid().ToString());
                using ImageReceiver inputReceiver = await cropperComponent.Instance.ReplaceFromInputElementInBackgroundAsync(
                    inputElement,
                    fileIndex: 0,
                    revokePreviousBlobUrl: true);
                (await inputReceiver.GetObjectUrlAsync()).Should().Be(expectedBlobUrl);

                _mockCropperJsInterop.Verify(c => c.ReplaceImageInBackgroundAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<DotNetStreamReference>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>(),
                    false), Times.Once());
                _mockCropperJsInterop.Verify(c => c.ReplaceImageInBackgroundAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<DotNetStreamReference>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>(),
                    true), Times.Once());
                _mockCropperJsInterop.Verify(c => c.ReplaceImageFromInputElementInBackgroundAsync(
                    It.IsAny<Guid>(),
                    inputElement,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    0,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>(),
                    true), Times.Once());

                // act & assert: Argument validation
                Func<Task> nullFileAct = async () => await cropperComponent.Instance.ReplaceInBackgroundAsync((IBrowserFile)null!);
                Func<Task> nullStreamAct = async () => await cropperComponent.Instance.ReplaceInBackgroundAsync((Stream)null!);
                Func<Task> negativeIndexAct = async () => await cropperComponent.Instance.ReplaceFromInputElementInBackgroundAsync(inputElement, fileIndex: -1);

                await nullFileAct.Should().ThrowAsync<ArgumentNullException>().WithParameterName("imageFile");
                await nullStreamAct.Should().ThrowAsync<ArgumentNullException>().WithParameterName("imageStream");
                await negativeIndexAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("fileIndex");
            });
        }

        [Fact]
        public async Task Should_GetCroppedCanvasObjectUrlInBackgroundAsync_And_PullBased_CanvasReceivers()
        {
            // arrange
            string expectedBlobUrl = "blob:https://localhost/cropped-output";
            byte[] encodedUrl = Encoding.UTF8.GetBytes(expectedBlobUrl);
            GetCroppedCanvasOptions options = new();
            Mock<IJSObjectReference> mockCanvasRef = new();
            CroppedCanvas existingCanvas = new(mockCanvasRef.Object);

            _mockCropperJsInterop
                .Setup(c => c.GetCroppedCanvasObjectUrlInBackgroundAsync(
                    It.IsAny<Guid>(),
                    options,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    "image/png",
                    1f,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>()))
                .Callback<Guid, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, _, receiverRef, _, _, _, _) =>
                    {
                        await receiverRef.Value.ReceiveImageChunkAsync(encodedUrl);
                        receiverRef.Value.CompleteImageTransfer();
                    });

            _mockCropperJsInterop
                .Setup(c => c.GetCanvasObjectUrlInBackgroundAsync(
                    mockCanvasRef.Object,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    "image/webp",
                    0.8f,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>()))
                .Callback<IJSObjectReference, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, receiverRef, _, _, _, _) =>
                    {
                        await receiverRef.Value.ReceiveImageChunkAsync(encodedUrl);
                        receiverRef.Value.CompleteImageTransfer();
                    });

            _mockCropperJsInterop
                .Setup(c => c.GetCroppedCanvasInBackgroundAsync(
                    It.IsAny<Guid>(),
                    options,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<Guid, GetCroppedCanvasOptions, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    (_, _, receiverRef, _) =>
                    {
                        _ = receiverRef.Value.ReceiveCanvasReference(mockCanvasRef.Object);
                    });

            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent<CropperComponent>();

            await cropperComponent.InvokeAsync(async () =>
            {
                // act & assert: zero-copy cropped object URL
                ImageReceiver croppedUrlReceiver = await cropperComponent.Instance.GetCroppedCanvasObjectUrlInBackgroundAsync(options);
                using MemoryStream croppedUrlStream = await croppedUrlReceiver.GetImageChunkStreamAsync();
                Encoding.UTF8.GetString(croppedUrlStream.ToArray()).Should().Be(expectedBlobUrl);

                // act & assert: zero-copy existing canvas object URL
                ImageReceiver canvasUrlReceiver = await cropperComponent.Instance.GetCanvasObjectUrlInBackgroundAsync(existingCanvas, "image/webp", 0.8f);
                using MemoryStream canvasUrlStream = await canvasUrlReceiver.GetImageChunkStreamAsync();
                Encoding.UTF8.GetString(canvasUrlStream.ToArray()).Should().Be(expectedBlobUrl);

                // act & assert: pull-based CroppedCanvasReceiver
                CroppedCanvasReceiver pullReceiver = await cropperComponent.Instance.GetCroppedCanvasInBackgroundAsync(options);
                CroppedCanvas receivedCanvas = await pullReceiver.GetCroppedCanvasAsync();
                receivedCanvas.JSRuntimeObjectRef.Should().BeSameAs(mockCanvasRef.Object);

                // act & assert: validation
                Func<Task> nullCanvasAct = async () => await cropperComponent.Instance.GetCanvasObjectUrlInBackgroundAsync(null!);
                Func<Task> invalidQualityAct = async () => await cropperComponent.Instance.GetCroppedCanvasObjectUrlInBackgroundAsync(options, number: 1.5f);
                Func<Task> invalidCanvasQualityAct = async () => await cropperComponent.Instance.GetCanvasObjectUrlInBackgroundAsync(existingCanvas, number: -0.1f);

                await nullCanvasAct.Should().ThrowAsync<ArgumentNullException>().WithParameterName("croppedCanvas");
                await invalidQualityAct.Should().ThrowAsync<ArgumentException>().WithParameterName("number");
                await invalidCanvasQualityAct.Should().ThrowAsync<ArgumentException>().WithParameterName("number");
            });
        }

        [Fact]
        public async Task Should_GetSelectionCanvasObjectUrlInBackgroundAsync_And_Invoke_OnError_Callback()
        {
            // arrange
            string expectedBlobUrl = "blob:https://localhost/selection-direct-url";
            byte[] encodedUrl = Encoding.UTF8.GetBytes(expectedBlobUrl);
            GetCroppedCanvasOptions options = new();
            string? capturedErrorMessage = null;

            _mockCropperJsInterop
                .Setup(c => c.GetSelectionCanvasObjectUrlInBackgroundAsync(
                    It.IsAny<Guid>(),
                    options,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    "image/png",
                    1f,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>()))
                .Callback<Guid, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, _, receiverRef, _, _, _, _) =>
                    {
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(encodedUrl);
                    });

            _mockCropperJsInterop
                .Setup(c => c.GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
                    It.IsAny<Guid>(),
                    1,
                    options,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    "image/webp",
                    0.9f,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>()))
                .Callback<Guid, int, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, _, _, receiverRef, _, _, _, _) =>
                    {
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(encodedUrl);
                    });

            _mockCropperJsInterop
                .Setup(c => c.GetSelectionCanvasInBackgroundAsync(
                    It.IsAny<Guid>(),
                    options,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    It.IsAny<CancellationToken>()))
                .Callback<Guid, GetCroppedCanvasOptions, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    async (_, _, receiverRef, _) =>
                    {
                        await receiverRef.Value.HandleCanvasProcessingError("Selection failed");
                    });

            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent<CropperComponent>();

            await cropperComponent.InvokeAsync(async () =>
            {
                // act & assert: single-hop selection Object URL
                using ImageReceiver activeReceiver = await cropperComponent.Instance.GetSelectionCanvasObjectUrlInBackgroundAsync(options);
                (await activeReceiver.GetObjectUrlAsync()).Should().Be(expectedBlobUrl);

                using ImageReceiver indexedReceiver = await cropperComponent.Instance.GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(1, options, "image/webp", 0.9f);
                (await indexedReceiver.GetObjectUrlAsync()).Should().Be(expectedBlobUrl);

                // act & assert: onError callback receives JS error cleanly
                using CroppedCanvasReceiver errorReceiver = await cropperComponent.Instance.GetSelectionCanvasInBackgroundAsync(
                    options,
                    onReceive: (_, _) => Task.CompletedTask,
                    onError: ex =>
                    {
                        capturedErrorMessage = ex.Message;
                        return Task.CompletedTask;
                    });
                capturedErrorMessage.Should().Be("Selection failed");

                // act & assert: validation
                Func<Task> negativeIndexAct = async () => await cropperComponent.Instance.GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(-1, options);
                Func<Task> invalidQualityAct = async () => await cropperComponent.Instance.GetSelectionCanvasObjectUrlInBackgroundAsync(options, number: 2f);
                Func<Task> invalidChunkAct = async () => await cropperComponent.Instance.GetSelectionCanvasObjectUrlInBackgroundAsync(options, maximumReceiveChunkSize: 0);

                await negativeIndexAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
                await invalidQualityAct.Should().ThrowAsync<ArgumentException>().WithParameterName("number");
                await invalidChunkAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
            });
        }

        [Fact]
        public async Task DisposeAsync_Should_Ignore_JSDisconnectedException_And_TaskCanceledException()
        {
            // arrange
            _mockCropperJsInterop
                .SetupSequence(c => c.DestroyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new JSDisconnectedException("Circuit disconnected"))
                .ThrowsAsync(new TaskCanceledException("Circuit canceled"));

            IRenderedComponent<CropperComponent> cropperComponent = _testContext
                .GetIRenderedComponent<CropperComponent>();

            // act & assert
            Func<Task> actDisconnected = async () => await cropperComponent.Instance.DisposeAsync();
            Func<Task> actCanceled = async () => await cropperComponent.Instance.DisposeAsync();

            await actDisconnected.Should().NotThrowAsync();
            await actCanceled.Should().NotThrowAsync();
        }

        private bool VerifyOptions(Options options) =>
            options.DragMode == DragMode.Crop
            && options.InitialAspectRatio == null
            && options.AspectRatio == null
            && options.SetDataOptions == null
            && options.Preview == null
            && options.Modal == true
            && options.Guides == true
            && options.Center == true
            && options.Highlight == true
            && options.Background == true
            && options.AutoCrop == true
            && options.AutoCropArea == 0.5m
            && options.Movable == true
            && options.Rotatable == true
            && options.Scalable == true
            && options.Zoomable == false
            && options.ZoomOnTouch == true
            && options.ZoomOnWheel == true
            && options.WheelZoomRatio == 0.1m
            && options.CropBoxMovable == true
            && options.CropBoxResizable == true
            && options.MinCanvasWidth == 0
            && options.MinCanvasHeight == 0
            && options.MinCropBoxWidth == 0
            && options.MinCropBoxHeight == 0
            && options.CorrelationId == "Cropper.Blazor";

        public void Dispose()
        {
            _testContext.DisposeTestContext();
            GC.SuppressFinalize(this);
        }
    }
}
