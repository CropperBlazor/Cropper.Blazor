using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Bogus;
using Bunit;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Models;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperComponent_BackgroundAndValidation_Should : CropperComponentTestBase
    {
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
                    .WithMessage($"The given number should be between 0 and 1 for indicating the image quality, but found {numberImageQuality}. (Parameter 'quality')");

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
        [InlineData(float.NaN)]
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
                    .WithMessage($"The given number should be between 0 and 1 for indicating the image quality, but found {numberImageQuality}. (Parameter 'quality')");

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
                .Returns<Guid, DotNetStreamReference, DotNetObjectReference<ImageReceiver>, CancellationToken, int?, bool>(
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
                .Returns<Guid, ElementReference, DotNetObjectReference<ImageReceiver>, int, CancellationToken, int?, bool>(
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
                ElementReference inputElement = CreateElementRef();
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
                Mock<IBrowserFile> unusedFile = new();
                Func<Task> nullFileAct = async () => await cropperComponent.Instance.ReplaceInBackgroundAsync((IBrowserFile)null!);
                Func<Task> invalidChunkAct = async () => await cropperComponent.Instance.ReplaceInBackgroundAsync(unusedFile.Object, maximumReceiveChunkSize: 0);
                Func<Task> nullStreamAct = async () => await cropperComponent.Instance.ReplaceInBackgroundAsync((Stream)null!);
                Func<Task> invalidStreamChunkAct = async () => await cropperComponent.Instance.ReplaceInBackgroundAsync(rawStream, maximumReceiveChunkSize: 0);
                Func<Task> negativeIndexAct = async () => await cropperComponent.Instance.ReplaceFromInputElementInBackgroundAsync(inputElement, fileIndex: -1);
                Func<Task> invalidInputChunkAct = async () => await cropperComponent.Instance.ReplaceFromInputElementInBackgroundAsync(inputElement, maximumReceiveChunkSize: -1);

                await nullFileAct.Should().ThrowAsync<ArgumentNullException>().WithParameterName("imageFile");
                await invalidChunkAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
                unusedFile.Verify(f => f.OpenReadStream(It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never());
                await nullStreamAct.Should().ThrowAsync<ArgumentNullException>().WithParameterName("imageStream");
                await invalidStreamChunkAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
                await negativeIndexAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("fileIndex");
                await invalidInputChunkAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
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
                    CropperInteropDefaults.DefaultImageMimeType,
                    CropperInteropDefaults.DefaultImageQuality,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>()))
                .Returns<Guid, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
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
                .Returns<IJSObjectReference, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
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
                .Returns<Guid, GetCroppedCanvasOptions, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    async (_, _, receiverRef, _) =>
                    {
                        await receiverRef.Value.ReceiveCanvasReference(mockCanvasRef.Object);
                    });

            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();

            await cropperComponent.InvokeAsync(async () =>
            {
                // act & assert: zero-copy cropped object URL
                using ImageReceiver croppedUrlReceiver = await cropperComponent.Instance.GetCroppedCanvasObjectUrlInBackgroundAsync(options);
                using MemoryStream croppedUrlStream = await croppedUrlReceiver.GetImageChunkStreamAsync();
                Encoding.UTF8.GetString(croppedUrlStream.ToArray()).Should().Be(expectedBlobUrl);

                // act & assert: zero-copy existing canvas object URL
                using ImageReceiver canvasUrlReceiver = await cropperComponent.Instance.GetCanvasObjectUrlInBackgroundAsync(existingCanvas, "image/webp", 0.8f);
                using MemoryStream canvasUrlStream = await canvasUrlReceiver.GetImageChunkStreamAsync();
                Encoding.UTF8.GetString(canvasUrlStream.ToArray()).Should().Be(expectedBlobUrl);

                // act & assert: pull-based CroppedCanvasReceiver
                using CroppedCanvasReceiver pullReceiver = await cropperComponent.Instance.GetCroppedCanvasInBackgroundAsync(options);
                CroppedCanvas receivedCanvas = await pullReceiver.GetCroppedCanvasAsync();
                receivedCanvas.JSRuntimeObjectRef.Should().BeSameAs(mockCanvasRef.Object);

                // act & assert: validation
                Func<Task> nullCanvasAct = async () => await cropperComponent.Instance.GetCanvasObjectUrlInBackgroundAsync(null!);
                Func<Task> invalidQualityAct = async () => await cropperComponent.Instance.GetCroppedCanvasObjectUrlInBackgroundAsync(options, quality: 1.5f);
                Func<Task> invalidCanvasQualityAct = async () => await cropperComponent.Instance.GetCanvasObjectUrlInBackgroundAsync(existingCanvas, quality: -0.1f);

                await nullCanvasAct.Should().ThrowAsync<ArgumentNullException>().WithParameterName("croppedCanvas");
                await invalidQualityAct.Should().ThrowAsync<ArgumentException>().WithParameterName("quality");
                await invalidCanvasQualityAct.Should().ThrowAsync<ArgumentException>().WithParameterName("quality");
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
                    CropperInteropDefaults.DefaultImageMimeType,
                    CropperInteropDefaults.DefaultImageQuality,
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>()))
                .Returns<Guid, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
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
                .Returns<Guid, int, GetCroppedCanvasOptions, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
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
                .Returns<Guid, GetCroppedCanvasOptions, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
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
                Func<Task> negativeCanvasIndexCallbackAct = async () => await cropperComponent.Instance.GetSelectionCanvasByIndexInBackgroundAsync(-1, options, (_, _) => Task.CompletedTask);
                Func<Task> negativeCanvasIndexPullAct = async () => await cropperComponent.Instance.GetSelectionCanvasByIndexInBackgroundAsync(-1, options);
                Func<Task> invalidQualityAct = async () => await cropperComponent.Instance.GetSelectionCanvasObjectUrlInBackgroundAsync(options, quality: 2f);
                Func<Task> invalidChunkAct = async () => await cropperComponent.Instance.GetSelectionCanvasObjectUrlInBackgroundAsync(options, maximumReceiveChunkSize: 0);

                await negativeIndexAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
                await negativeCanvasIndexCallbackAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
                await negativeCanvasIndexPullAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
                await invalidQualityAct.Should().ThrowAsync<ArgumentException>().WithParameterName("quality");
                await invalidChunkAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
            });
        }

        [Fact]
        public async Task Throw_ArgumentOutOfRangeException_For_Negative_SelectionIndex_In_SelectionCommands()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();

            await cropperComponent.InvokeAsync(async () =>
            {
                // act
                Func<Task> changeAct = async () => await cropperComponent.Instance.ChangeSelectionByIndexAsync(-1, 0m, 0m, 10m, 10m);
                Func<Task> removeAct = async () => await cropperComponent.Instance.RemoveSelectionByIndexAsync(-1);
                Func<Task> setShapeAct = async () => await cropperComponent.Instance.SetSelectionShapeByIndexAsync(-1, "circle");
                Func<Task> zoomAct = async () => await cropperComponent.Instance.ZoomSelectionByIndexAsync(-1, 0.1m);
                Func<Task> setAspectRatioAct = async () => await cropperComponent.Instance.SetSelectionAspectRatioByIndexAsync(-1, 1.5m);
                Func<Task> setZoomableAct = async () => await cropperComponent.Instance.SetSelectionZoomableByIndexAsync(-1, true);
                Func<Task> setLimitsAct = async () => await cropperComponent.Instance.SetSelectionLimitsByIndexAsync(-1, new SelectionLimits { MinWidth = 50m });

                // assert
                await changeAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
                await removeAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
                await setShapeAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
                await zoomAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
                await setAspectRatioAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
                await setZoomableAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");
                await setLimitsAct.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("selectionIndex");

                _mockCropperJsInterop.Verify(
                    c => c.ChangeSelectionByIndexAsync(
                        It.IsAny<Guid>(),
                        It.IsAny<int>(),
                        It.IsAny<decimal>(),
                        It.IsAny<decimal>(),
                        It.IsAny<decimal?>(),
                        It.IsAny<decimal?>(),
                        It.IsAny<decimal?>(),
                        It.IsAny<CancellationToken>()),
                    Times.Never());
                _mockCropperJsInterop.Verify(
                    c => c.RemoveSelectionByIndexAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<CancellationToken>()),
                    Times.Never());
                _mockCropperJsInterop.Verify(
                    c => c.SetSelectionShapeByIndexAsync(It.IsAny<Guid>(), It.IsAny<int>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                    Times.Never());
                _mockCropperJsInterop.Verify(
                    c => c.ZoomSelectionByIndexAsync(
                        It.IsAny<Guid>(),
                        It.IsAny<int>(),
                        It.IsAny<decimal>(),
                        It.IsAny<decimal?>(),
                        It.IsAny<decimal?>(),
                        It.IsAny<CancellationToken>()),
                    Times.Never());
                _mockCropperJsInterop.Verify(
                    c => c.SetSelectionAspectRatioByIndexAsync(
                        It.IsAny<Guid>(),
                        It.IsAny<int>(),
                        It.IsAny<decimal>(),
                        It.IsAny<CancellationToken>()),
                    Times.Never());
                _mockCropperJsInterop.Verify(
                    c => c.SetSelectionZoomableByIndexAsync(
                        It.IsAny<Guid>(),
                        It.IsAny<int>(),
                        It.IsAny<bool>(),
                        It.IsAny<CancellationToken>()),
                    Times.Never());
                _mockCropperJsInterop.Verify(
                    c => c.SetSelectionLimitsByIndexAsync(
                        It.IsAny<Guid>(),
                        It.IsAny<int>(),
                        It.IsAny<SelectionLimits?>(),
                        It.IsAny<CancellationToken>()),
                    Times.Never());
            });
        }

        [Fact]
        public async Task Should_ReplaceFromFileAsync_And_ReplaceFromStreamAsync_Return_ObjectUrl_And_Notify_SrcChanged()
        {
            // arrange
            const string fileBlobUrl = "blob:https://localhost/from-file";
            const string streamBlobUrl = "blob:https://localhost/from-stream";
            List<string> notifiedUrls = new();

            Mock<IBrowserFile> mockFile = new();
            mockFile
                .Setup(f => f.OpenReadStream(It.IsAny<long>(), It.IsAny<CancellationToken>()))
                .Returns(() => new MemoryStream(new byte[] { 10, 20 }));

            int invocationIndex = 0;
            _mockCropperJsInterop
                .Setup(c => c.ReplaceImageInBackgroundAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<DotNetStreamReference>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>(),
                    true))
                .Returns<Guid, DotNetStreamReference, DotNetObjectReference<ImageReceiver>, CancellationToken, int?, bool>(
                    async (_, _, receiverRef, _, _, _) =>
                    {
                        string nextUrl = invocationIndex++ == 0 ? fileBlobUrl : streamBlobUrl;
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(Encoding.UTF8.GetBytes(nextUrl));
                    });

            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper(p => p
                .Add(c => c.SrcChanged, EventCallback.Factory.Create<string>(this, url => notifiedUrls.Add(url))));

            await cropperComponent.InvokeAsync(async () =>
            {
                // act
                string resultFromFile = await cropperComponent.Instance.ReplaceFromFileAsync(
                    mockFile.Object,
                    revokePreviousBlobUrl: true);

                using MemoryStream stream = new(new byte[] { 30, 40 });
                string resultFromStream = await cropperComponent.Instance.ReplaceFromStreamAsync(
                    stream,
                    leaveOpen: true,
                    revokePreviousBlobUrl: true);

                // assert
                resultFromFile.Should().Be(fileBlobUrl);
                resultFromStream.Should().Be(streamBlobUrl);
                notifiedUrls.Should().Equal(fileBlobUrl, streamBlobUrl);
            });
        }
    }
}
