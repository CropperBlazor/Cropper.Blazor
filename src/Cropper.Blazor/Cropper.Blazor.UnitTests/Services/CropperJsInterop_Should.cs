using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Bogus;
using Bunit;
using Cropper.Blazor.Base;
using Cropper.Blazor.Components;
using Cropper.Blazor.Extensions;
using Cropper.Blazor.Models;
using Cropper.Blazor.ModuleOptions;
using Cropper.Blazor.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;
using Xunit;

#if NET8_0_OR_GREATER
using FakeNavigationManager = Bunit.TestDoubles.BunitNavigationManager;
#else
using Bunit.TestDoubles;
#endif

namespace Cropper.Blazor.UnitTests.Services
{
    public class CropperJsInterop_Should : BaseJsInteropService, IDisposable
    {
        private readonly Faker _faker;
        private readonly ICropperJsInterop _cropperJsInterop;
        private const string PathToCropperModule = "_content/Cropper.Blazor/cropperJsInterop.min.js";
        private static string DefaultPathToCropperModule => Path.Combine("http:localhost", PathToCropperModule);

        public CropperJsInterop_Should() : base()
        {
            _faker = new Faker();

            FakeNavigationManager fakeNavigationManager = _testContext.Services.GetRequiredService<FakeNavigationManager>();
            _cropperJsInterop = new Faker<ICropperJsInterop>()
                .CustomInstantiator(f => new CropperJsInterop(
                    _testContext.JSInterop.JSRuntime,
                    fakeNavigationManager,
                    new CropperJsInteropOptions()))
                .Generate();
        }

        [Fact]
        public async Task Verify_InitCropperAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            ElementReference elementReference = new(Guid.NewGuid().ToString());
            Options options = new Faker<Options>().Generate();
            ICropperComponentBase cropperComponentBase = new Mock<ICropperComponentBase>().Object;
            DotNetObjectReference<ICropperComponentBase> refToCropperComponentBase = new Faker<DotNetObjectReference<ICropperComponentBase>>()
                .CustomInstantiator(f => DotNetObjectReference.Create(cropperComponentBase));

            object[] expectedInitCropperMethodArguments = new object[]
            {
                cropperComponentId,
                elementReference,
                options,
                refToCropperComponentBase
            };

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            _testContext.JSInterop
                .SetupVoid("cropper.initCropper", expectedInitCropperMethodArguments)
                .SetVoidResult();

            // act
            await _cropperJsInterop.InitCropperAsync(cropperComponentId, elementReference, options, refToCropperComponentBase);
        }

        [Fact]
        public async Task Verify_ClearAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();

            _testContext.JSInterop
                .SetupVoid("cropper.clear", cropperComponentId)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.ClearAsync(cropperComponentId);
        }

        [Fact]
        public async Task Verify_CropAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();

            _testContext.JSInterop
                .SetupVoid("cropper.crop", cropperComponentId)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.CropAsync(cropperComponentId);
        }

        [Fact]
        public async Task Verify_DestroyAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();

            _testContext.JSInterop
                .SetupVoid("cropper.destroy", cropperComponentId)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.DestroyAsync(cropperComponentId);
        }

        [Fact]
        public async Task Verify_DisableAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();

            _testContext.JSInterop
                .SetupVoid("cropper.disable", cropperComponentId)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.DisableAsync(cropperComponentId);
        }

        [Fact]
        public async Task Verify_EnableAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();

            _testContext.JSInterop
                .SetupVoid("cropper.enable", cropperComponentId)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.EnableAsync(cropperComponentId);
        }

        [Fact]
        public async Task Verify_GetCanvasDataAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            CanvasData expectedCanvasData = new Faker<CanvasData>();

            _testContext.JSInterop
                .Setup<CanvasData>("cropper.getCanvasData", cropperComponentId)
                .SetResult(expectedCanvasData);

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            CanvasData canvasData = await _cropperJsInterop.GetCanvasDataAsync(cropperComponentId);

            // assert
            expectedCanvasData.Should().BeEquivalentTo(canvasData);
        }

        [Fact]
        public async Task Verify_GetContainerDataAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            ContainerData expectedContainerData = new Faker<ContainerData>();

            _testContext.JSInterop
                .Setup<ContainerData>("cropper.getContainerData", cropperComponentId)
                .SetResult(expectedContainerData);

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            ContainerData containerData = await _cropperJsInterop.GetContainerDataAsync(cropperComponentId);

            // assert
            expectedContainerData.Should().BeEquivalentTo(containerData);
        }

        [Fact]
        public async Task Verify_GetCropBoxDataAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            CropBoxData expectedCropBoxData = new Faker<CropBoxData>();

            _testContext.JSInterop
                .Setup<CropBoxData>("cropper.getCropBoxData", cropperComponentId)
                .SetResult(expectedCropBoxData);

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            CropBoxData cropBoxData = await _cropperJsInterop.GetCropBoxDataAsync(cropperComponentId);

            // assert
            expectedCropBoxData.Should().BeEquivalentTo(cropBoxData);
        }

        [Fact]
        public async Task Verify_GetSelectionCanvasInBackground_Async()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            GetCroppedCanvasOptions getCroppedCanvasOptions = new Faker<GetCroppedCanvasOptions>();
            DotNetObjectReference<CroppedCanvasReceiver> refToCanvasReceiver = DotNetObjectReference.Create(
                new CroppedCanvasReceiver((_, _) => Task.CompletedTask, default));

            _testContext.JSInterop
                .SetupVoid("cropper.getSelectionCanvasInBackground", cropperComponentId, getCroppedCanvasOptions, refToCanvasReceiver)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.GetSelectionCanvasInBackgroundAsync(
                cropperComponentId,
                getCroppedCanvasOptions,
                refToCanvasReceiver);
        }

        [Fact]
        public async Task Verify_GetSelectionCanvasByIndexInBackground_Async()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            int selectionIndex = _faker.Random.Int(0, 3);
            GetCroppedCanvasOptions getCroppedCanvasOptions = new Faker<GetCroppedCanvasOptions>();
            DotNetObjectReference<CroppedCanvasReceiver> refToCanvasReceiver = DotNetObjectReference.Create(
                new CroppedCanvasReceiver((_, _) => Task.CompletedTask, default));

            _testContext.JSInterop
                .SetupVoid("cropper.getSelectionCanvasByIndexInBackground", cropperComponentId, selectionIndex, getCroppedCanvasOptions, refToCanvasReceiver)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.GetSelectionCanvasByIndexInBackgroundAsync(
                cropperComponentId,
                selectionIndex,
                getCroppedCanvasOptions,
                refToCanvasReceiver);
        }

        [Fact]
        public async Task Verify_ReplaceImageInBackgroundAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            using MemoryStream stream = new(new byte[] { 1, 2, 3, 4 });
            using DotNetStreamReference streamRef = new(stream);
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(new ImageReceiver());

            _testContext.JSInterop
                .SetupVoid("cropper.replaceImageInBackground", cropperComponentId, streamRef, receiverRef, (int?)null)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.ReplaceImageInBackgroundAsync(
                cropperComponentId,
                streamRef,
                receiverRef);
        }

        [Fact]
        public async Task Verify_ReplaceImageFromInputElementInBackgroundAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            ElementReference inputElement = new(Guid.NewGuid().ToString());
            int fileIndex = 0;
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(new ImageReceiver());

            _testContext.JSInterop
                .SetupVoid("cropper.replaceImageFromInputElementInBackground", cropperComponentId, inputElement, receiverRef, fileIndex, (int?)null)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.ReplaceImageFromInputElementInBackgroundAsync(
                cropperComponentId,
                inputElement,
                receiverRef,
                fileIndex);
        }

        [Fact]
        public async Task Verify_ReplaceImage_With_OptIn_RevokePreviousBlobUrl_True()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            using MemoryStream stream = new(new byte[] { 1, 2, 3, 4 });
            using DotNetStreamReference streamRef = new(stream);
            ElementReference inputElement = new(Guid.NewGuid().ToString());
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(new ImageReceiver());

            _testContext.JSInterop
                .SetupVoid("cropper.replaceImageInBackground", cropperComponentId, streamRef, receiverRef, (int?)null, true)
                .SetVoidResult();

            _testContext.JSInterop
                .SetupVoid("cropper.replaceImageFromInputElementInBackground", cropperComponentId, inputElement, receiverRef, 0, (int?)null, true)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.ReplaceImageInBackgroundAsync(
                cropperComponentId,
                streamRef,
                receiverRef,
                revokePreviousBlobUrl: true);

            await _cropperJsInterop.ReplaceImageFromInputElementInBackgroundAsync(
                cropperComponentId,
                inputElement,
                receiverRef,
                fileIndex: 0,
                revokePreviousBlobUrl: true);
        }

        [Fact]
        public async Task Verify_GetSelectionCanvasObjectUrlInBackground_And_ByIndex_Async()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            int selectionIndex = 2;
            GetCroppedCanvasOptions options = new Faker<GetCroppedCanvasOptions>();
            string type = "image/webp";
            float quality = 0.8f;
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(new ImageReceiver());

            _testContext.JSInterop
                .SetupVoid("cropper.sendSelectionCanvasObjectUrlInBackground", cropperComponentId, options, refToImageReceiver, type, quality, (int?)null)
                .SetVoidResult();

            _testContext.JSInterop
                .SetupVoid("cropper.sendSelectionCanvasObjectUrlByIndexInBackground", cropperComponentId, selectionIndex, options, refToImageReceiver, type, quality, (int?)null)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.GetSelectionCanvasObjectUrlInBackgroundAsync(
                cropperComponentId,
                options,
                refToImageReceiver,
                type,
                quality);

            await _cropperJsInterop.GetSelectionCanvasObjectUrlByIndexInBackgroundAsync(
                cropperComponentId,
                selectionIndex,
                options,
                refToImageReceiver,
                type,
                quality);
        }

        [Fact]
        public async Task Verify_GetCanvasObjectUrlInBackground_Async()
        {
            // arrange
            Mock<IJSObjectReference> mockCanvasRef = new();
            string type = "image/png";
            float number = 0.9f;
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(new ImageReceiver());

            _testContext.JSInterop
                .SetupVoid("cropper.sendCanvasObjectUrlInBackground", mockCanvasRef.Object, refToImageReceiver, type, number, (int?)null)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.GetCanvasObjectUrlInBackgroundAsync(
                mockCanvasRef.Object,
                refToImageReceiver,
                type,
                number);
        }

        [Fact]
        public async Task Verify_GetCroppedCanvasObjectUrlInBackground_Async()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            GetCroppedCanvasOptions options = new Faker<GetCroppedCanvasOptions>();
            string type = "image/webp";
            float number = 0.85f;
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(new ImageReceiver());

            _testContext.JSInterop
                .SetupVoid("cropper.sendCroppedCanvasObjectUrlInBackground", cropperComponentId, options, refToImageReceiver, type, number, (int?)null)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.GetCroppedCanvasObjectUrlInBackgroundAsync(
                cropperComponentId,
                options,
                refToImageReceiver,
                type,
                number);
        }

        [Fact]
        public async Task Verify_GetCanvasDataInBackground_Async()
        {
            // arrange
            Mock<IJSObjectReference> mockCanvasRef = new();
            string type = _faker.Random.Word();
            float number = _faker.Random.Float(0f, 1f);
            int? maximumReceiveChunkSize = _faker.Random.Int(1, 100);
            DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(new ImageReceiver());

            _testContext.JSInterop
                .SetupVoid("cropper.sendCanvasInChunks", mockCanvasRef.Object, refToImageReceiver, type, number, maximumReceiveChunkSize)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.GetCanvasDataInBackgroundAsync(
                mockCanvasRef.Object,
                refToImageReceiver,
                type,
                number,
                maximumReceiveChunkSize);
        }

        [Fact]
        public async Task Verify_GetCroppedCanvasInBackground_Async()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            Mock<IJSObjectReference> mockIJSObjectReference = new();

            CroppedCanvas expectedCroppedCanvas = new Faker<CroppedCanvas>()
                .CustomInstantiator(c => new CroppedCanvas(mockIJSObjectReference.Object));
            GetCroppedCanvasOptions getCroppedCanvasOptions = new Faker<GetCroppedCanvasOptions>();
            DotNetObjectReference<CroppedCanvasReceiver> refToCanvasReceiver = new Faker<DotNetObjectReference<CroppedCanvasReceiver>>()
                .CustomInstantiator(f => DotNetObjectReference.Create(new CroppedCanvasReceiver((c, ct) =>
                {
                    return Task.CompletedTask;
                }, default)));

            _testContext.JSInterop
                .SetupVoid("cropper.getCroppedCanvasInBackground", cropperComponentId, getCroppedCanvasOptions, refToCanvasReceiver)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop
                .GetCroppedCanvasInBackgroundAsync(cropperComponentId, getCroppedCanvasOptions, refToCanvasReceiver);
        }

        [Fact]
        public async Task Verify_GetCroppedCanvasDataBackground_Async()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            string expectedCroppedCanvasURL = _faker.Random.Word();
            string type = _faker.Random.Word();
            float number = _faker.Random.Float();
            int? maximumReceiveChunkSize = _faker.Random.Int(1, 100);
            GetCroppedCanvasOptions getCroppedCanvasOptions = new Faker<GetCroppedCanvasOptions>();
            DotNetObjectReference<ImageReceiver> refToImageReceiver = new Faker<DotNetObjectReference<ImageReceiver>>()
                .CustomInstantiator(f => DotNetObjectReference.Create(new Faker<ImageReceiver>().Generate()));

            _testContext.JSInterop
                .SetupVoid("cropper.sendImageInChunks", cropperComponentId, getCroppedCanvasOptions, refToImageReceiver, type, number, maximumReceiveChunkSize)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.GetCroppedCanvasDataInBackgroundAsync(
                cropperComponentId,
                getCroppedCanvasOptions,
                refToImageReceiver,
                type,
                number,
                maximumReceiveChunkSize);
        }

        [Fact]
        public async Task Verify_GetDataAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            CropperData expectedCropperData = new Faker<CropperData>();
            bool rounded = _faker.Random.Bool();

            _testContext.JSInterop
                .Setup<CropperData>("cropper.getData", cropperComponentId, rounded)
                .SetResult(expectedCropperData);

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            CropperData cropperData = await _cropperJsInterop.GetDataAsync(cropperComponentId, rounded);

            // assert
            expectedCropperData.Should().BeEquivalentTo(cropperData);
        }

        [Fact]
        public async Task Verify_GetImageDataAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            ImageData expectedImageData = new Faker<ImageData>();

            _testContext.JSInterop
                .Setup<ImageData>("cropper.getImageData", cropperComponentId)
                .SetResult(expectedImageData);

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            ImageData imageData = await _cropperJsInterop.GetImageDataAsync(cropperComponentId);

            // assert
            expectedImageData.Should().BeEquivalentTo(imageData);
        }

        [Fact]
        public async Task Verify_MoveAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            decimal offsetX = _faker.Random.Decimal();
            decimal? offsetY = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.move", cropperComponentId, offsetX, offsetY)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.MoveAsync(cropperComponentId, offsetX, offsetY);
        }

        [Fact]
        public async Task Verify_MoveToAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            decimal x = _faker.Random.Decimal();
            decimal? y = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.moveTo", cropperComponentId, x, y)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.MoveToAsync(cropperComponentId, x, y);
        }

        [Fact]
        public async Task Verify_ReplaceAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            string url = _faker.Random.String();

            _testContext.JSInterop
                .SetupVoid("cropper.replace", cropperComponentId, url)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.ReplaceAsync(cropperComponentId, url);
        }

        [Fact]
        public async Task Verify_ResetAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            _testContext.JSInterop
                .SetupVoid("cropper.reset", cropperComponentId)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.ResetAsync(cropperComponentId);
        }

        [Fact]
        public async Task Verify_RotateAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            decimal degree = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.rotate", cropperComponentId, degree)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.RotateAsync(cropperComponentId, degree);
        }

        [Fact]
        public async Task Verify_RotateToAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            decimal degree = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.rotateTo", cropperComponentId, degree)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.RotateToAsync(cropperComponentId, degree);
        }

        [Fact]
        public async Task Verify_ScaleAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            decimal scaleX = _faker.Random.Decimal();
            decimal scaleY = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.scale", cropperComponentId, scaleX, scaleY)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.ScaleAsync(cropperComponentId, scaleX, scaleY);
        }

        [Fact]
        public async Task Verify_ScaleXAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            decimal scaleX = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.scaleX", cropperComponentId, scaleX)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.ScaleXAsync(cropperComponentId, scaleX);
        }

        [Fact]
        public async Task Verify_ScaleYAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            decimal scaleY = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.scaleY", cropperComponentId, scaleY)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.ScaleYAsync(cropperComponentId, scaleY);
        }

        [Fact]
        public async Task Verify_SetAspectRatioAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            decimal aspectRatio = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.setAspectRatio", cropperComponentId, aspectRatio)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.SetAspectRatioAsync(cropperComponentId, aspectRatio);
        }

        [Fact]
        public async Task Verify_SetCanvasDataAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            SetCanvasDataOptions setCanvasDataOptions = new Faker<SetCanvasDataOptions>();

            _testContext.JSInterop
                .SetupVoid("cropper.setCanvasData", cropperComponentId, setCanvasDataOptions)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.SetCanvasDataAsync(cropperComponentId, setCanvasDataOptions);
        }

        [Fact]
        public async Task Verify_SetCropBoxDataAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            SetCropBoxDataOptions setCropBoxDataOptions = new Faker<SetCropBoxDataOptions>();

            _testContext.JSInterop
                .SetupVoid("cropper.setCropBoxData", cropperComponentId, setCropBoxDataOptions)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.SetCropBoxDataAsync(cropperComponentId, setCropBoxDataOptions);
        }

        [Fact]
        public async Task Verify_SetDataAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            SetDataOptions setDataOptions = new Faker<SetDataOptions>();

            _testContext.JSInterop
                .SetupVoid("cropper.setData", cropperComponentId, setDataOptions)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.SetDataAsync(cropperComponentId, setDataOptions);
        }

        [Fact]
        public async Task Verify_SetDragModeAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            DragMode dragMode = _faker.Random.Enum<DragMode>();

            _testContext.JSInterop
                .SetupVoid("cropper.setDragMode", cropperComponentId, dragMode.ToEnumString())
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.SetDragModeAsync(cropperComponentId, dragMode);
        }

        [Fact]
        public async Task Verify_CreateSelectionAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            decimal x = _faker.Random.Decimal();
            decimal y = _faker.Random.Decimal();
            decimal width = _faker.Random.Decimal();
            decimal height = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.createSelection", cropperComponentId, x, y, width, height)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            await _cropperJsInterop.CreateSelectionAsync(cropperComponentId, x, y, width, height);
        }

        [Fact]
        public async Task Verify_RemoveSelectionByIndexAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            int selectionIndex = _faker.Random.Int(0, 3);

            _testContext.JSInterop
                .SetupVoid("cropper.removeSelectionByIndex", cropperComponentId, selectionIndex)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            await _cropperJsInterop.RemoveSelectionByIndexAsync(cropperComponentId, selectionIndex);
        }

        [Fact]
        public async Task Verify_ChangeSelectionByIndexAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            int selectionIndex = _faker.Random.Int(0, 3);
            decimal x = _faker.Random.Decimal();
            decimal y = _faker.Random.Decimal();
            decimal width = _faker.Random.Decimal();
            decimal height = _faker.Random.Decimal();
            decimal aspectRatio = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.changeSelectionByIndex", cropperComponentId, selectionIndex, x, y, width, height, aspectRatio)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            await _cropperJsInterop.ChangeSelectionByIndexAsync(cropperComponentId, selectionIndex, x, y, width, height, aspectRatio);
        }

        [Fact]
        public async Task Verify_SetSelectionShapeByIndexAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            int selectionIndex = _faker.Random.Int(0, 3);
            string shape = "circle";

            _testContext.JSInterop
                .SetupVoid("cropper.setSelectionShapeByIndex", cropperComponentId, selectionIndex, shape)
                .SetVoidResult();

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            await _cropperJsInterop.SetSelectionShapeByIndexAsync(cropperComponentId, selectionIndex, shape);
        }

        [Fact]
        public async Task Verify_GetSelectionCountAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            _testContext.JSInterop
                .Setup<int>("cropper.getSelectionCount", cropperComponentId)
                .SetResult(3);

            VerifyLoadCropperModule(DefaultPathToCropperModule);

            int result = await _cropperJsInterop.GetSelectionCountAsync(cropperComponentId);

            result.Should().Be(3);
        }

        [Fact]
        public async Task Verify_ZoomAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            decimal ratio = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.zoom", cropperComponentId, ratio)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.ZoomAsync(cropperComponentId, ratio);
        }

        [Fact]
        public async Task Verify_ZoomToAsync()
        {
            // arrange
            Guid cropperComponentId = Guid.NewGuid();
            decimal ratio = _faker.Random.Decimal();
            decimal pivotX = _faker.Random.Decimal();
            decimal pivotY = _faker.Random.Decimal();

            _testContext.JSInterop
                .SetupVoid("cropper.zoomTo", cropperComponentId, ratio, pivotX, pivotY)
                .SetVoidResult();

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await _cropperJsInterop.ZoomToAsync(cropperComponentId, ratio, pivotX, pivotY);
        }

        [Fact]
        public async Task Verify_DisposeAsync()
        {
            // arrange
            FakeNavigationManager fakeNavigationManager = _testContext.Services.GetRequiredService<FakeNavigationManager>();
            CropperJsInterop cropperJsInterop = new(_testContext.JSInterop.JSRuntime, fakeNavigationManager, new CropperJsInteropOptions());

            // assert
            VerifyLoadCropperModule(DefaultPathToCropperModule);

            // act
            await cropperJsInterop.TryLoadModuleAsync();
            await cropperJsInterop.DisposeAsync();
        }

        public void Dispose()
        {
            _testContext.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
