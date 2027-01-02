using System;
using System.IO;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Base;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Services
{
    public class CropperJsInterop_Should : CropperJsInteropTestBase
    {
        [Fact]
        public async Task Verify_InitCropperAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            ElementReference elementReference = CreateElementRef();
            Options options = new();
            ICropperComponentBase cropperComponentBase = new Mock<ICropperComponentBase>().Object;
            using DotNetObjectReference<ICropperComponentBase> refToCropperComponentBase = DotNetObjectReference.Create(cropperComponentBase);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.InitCropper,
                () => _cropperJsInterop.InitCropperAsync(cropperComponentId, elementReference, options, refToCropperComponentBase).AsTask(),
                cropperComponentId,
                elementReference,
                options,
                refToCropperComponentBase);
        }

        [Fact]
        public async Task Verify_InitCropperAsync_With_ActiveEvents()
        {
            Guid cropperComponentId = Guid.NewGuid();
            ElementReference elementReference = CreateElementRef();
            CropperActiveEvents activeEvents = new() { Ready = true, Crop = true };
            Options options = new() { ActiveEvents = activeEvents };
            ICropperComponentBase cropperComponentBase = new Mock<ICropperComponentBase>().Object;
            using DotNetObjectReference<ICropperComponentBase> refToCropperComponentBase = DotNetObjectReference.Create(cropperComponentBase);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.InitCropper,
                () => _cropperJsInterop.InitCropperAsync(cropperComponentId, elementReference, options, refToCropperComponentBase).AsTask(),
                cropperComponentId,
                elementReference,
                options,
                refToCropperComponentBase,
                activeEvents);
        }

        [Fact]
        public async Task Verify_ClearAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Clear,
                () => _cropperJsInterop.ClearAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_CropAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Crop,
                () => _cropperJsInterop.CropAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_DestroyAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Destroy,
                () => _cropperJsInterop.DestroyAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_DisableAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Disable,
                () => _cropperJsInterop.DisableAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_EnableAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.Enable,
                () => _cropperJsInterop.EnableAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_GetCanvasDataAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            CanvasData expected = new();

            CanvasData actual = await SetupResultAndVerifyAsync(
                CropperJsInteropMethods.GetCanvasData,
                expected,
                () => _cropperJsInterop.GetCanvasDataAsync(cropperComponentId).AsTask(),
                cropperComponentId);

            actual.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public async Task Verify_GetContainerDataAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            ContainerData expected = new();

            ContainerData actual = await SetupResultAndVerifyAsync(
                CropperJsInteropMethods.GetContainerData,
                expected,
                () => _cropperJsInterop.GetContainerDataAsync(cropperComponentId).AsTask(),
                cropperComponentId);

            actual.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public async Task Verify_GetCropBoxDataAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            CropBoxData expected = new();

            CropBoxData actual = await SetupResultAndVerifyAsync(
                CropperJsInteropMethods.GetCropBoxData,
                expected,
                () => _cropperJsInterop.GetCropBoxDataAsync(cropperComponentId).AsTask(),
                cropperComponentId);

            actual.Should().BeEquivalentTo(expected);
        }

        [Fact]
        public async Task Verify_GetSelectionCanvasInBackground_Async()
        {
            Guid cropperComponentId = Guid.NewGuid();
            GetCroppedCanvasOptions options = new();
            using CroppedCanvasReceiver receiver = new((_, _) => Task.CompletedTask, default);
            using DotNetObjectReference<CroppedCanvasReceiver> refToCanvasReceiver = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.GetSelectionCanvasInBackground,
                () => _cropperJsInterop.GetSelectionCanvasInBackgroundAsync(cropperComponentId, options, refToCanvasReceiver).AsTask(),
                cropperComponentId,
                options,
                refToCanvasReceiver);
        }

        [Fact]
        public async Task Verify_GetSelectionCanvasByIndexInBackground_Async()
        {
            Guid cropperComponentId = Guid.NewGuid();
            int selectionIndex = _faker.Random.Int(0, 3);
            GetCroppedCanvasOptions options = new();
            using CroppedCanvasReceiver receiver = new((_, _) => Task.CompletedTask, default);
            using DotNetObjectReference<CroppedCanvasReceiver> refToCanvasReceiver = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.GetSelectionCanvasByIndexInBackground,
                () => _cropperJsInterop.GetSelectionCanvasByIndexInBackgroundAsync(cropperComponentId, selectionIndex, options, refToCanvasReceiver).AsTask(),
                cropperComponentId,
                selectionIndex,
                options,
                refToCanvasReceiver);
        }

        [Fact]
        public async Task Verify_ReplaceImageInBackgroundAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            using MemoryStream stream = new(new byte[] { 1, 2, 3, 4 });
            using DotNetStreamReference streamRef = new(stream);
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ReplaceImageInBackground,
                () => _cropperJsInterop.ReplaceImageInBackgroundAsync(cropperComponentId, streamRef, receiverRef).AsTask(),
                cropperComponentId,
                streamRef,
                receiverRef,
                (int?)null);
        }

        [Fact]
        public async Task Verify_ReplaceImageFromInputElementInBackgroundAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            ElementReference inputElement = CreateElementRef();
            const int fileIndex = 0;
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ReplaceImageFromInputElementInBackground,
                () => _cropperJsInterop.ReplaceImageFromInputElementInBackgroundAsync(cropperComponentId, inputElement, receiverRef, fileIndex).AsTask(),
                cropperComponentId,
                inputElement,
                receiverRef,
                fileIndex,
                (int?)null);
        }

        [Fact]
        public async Task Throw_ArgumentOutOfRangeException_When_ReplaceImageFromInputElementInBackgroundAsync_Has_Negative_FileIndex()
        {
            Guid cropperComponentId = Guid.NewGuid();
            ElementReference inputElement = CreateElementRef();
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            Func<Task> act = async () => await _cropperJsInterop.ReplaceImageFromInputElementInBackgroundAsync(
                cropperComponentId,
                inputElement,
                receiverRef,
                fileIndex: -1);

            await act.Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("fileIndex");
            _testContext.JSInterop.Invocations.Should().BeEmpty();
        }

        [Fact]
        public async Task Verify_ReplaceImage_With_OptIn_RevokePreviousBlobUrl_True()
        {
            Guid cropperComponentId = Guid.NewGuid();
            using MemoryStream stream = new(new byte[] { 1, 2, 3, 4 });
            using DotNetStreamReference streamRef = new(stream);
            ElementReference inputElement = CreateElementRef();
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.ReplaceImageInBackground, cropperComponentId, streamRef, receiverRef, (int?)null, true)
                .SetVoidResult();

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.ReplaceImageFromInputElementInBackground, cropperComponentId, inputElement, receiverRef, 0, (int?)null, true)
                .SetVoidResult();

            SetupCropperModule();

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

            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.ReplaceImageInBackground, 1);
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.ReplaceImageFromInputElementInBackground, 1);
        }

        [Fact]
        public async Task Verify_GetSelectionCanvasObjectUrlInBackground_And_ByIndex_Async()
        {
            Guid cropperComponentId = Guid.NewGuid();
            const int selectionIndex = 2;
            GetCroppedCanvasOptions options = new();
            const string type = "image/webp";
            const float quality = 0.8f;
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(receiver);

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.SendSelectionCanvasObjectUrlInBackground, cropperComponentId, options, refToImageReceiver, type, quality, (int?)null)
                .SetVoidResult();

            _testContext.JSInterop
                .SetupVoid(CropperJsInteropMethods.SendSelectionCanvasObjectUrlByIndexInBackground, cropperComponentId, selectionIndex, options, refToImageReceiver, type, quality, (int?)null)
                .SetVoidResult();

            SetupCropperModule();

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

            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.SendSelectionCanvasObjectUrlInBackground, 1);
            _testContext.JSInterop.VerifyInvoke(CropperJsInteropMethods.SendSelectionCanvasObjectUrlByIndexInBackground, 1);
        }

        [Fact]
        public async Task Verify_GetCanvasObjectUrlInBackground_Async()
        {
            Mock<IJSObjectReference> mockCanvasRef = new();
            const string type = CropperInteropDefaults.DefaultImageMimeType;
            const float quality = 0.9f;
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SendCanvasObjectUrlInBackground,
                () => _cropperJsInterop.GetCanvasObjectUrlInBackgroundAsync(mockCanvasRef.Object, refToImageReceiver, type, quality).AsTask(),
                mockCanvasRef.Object,
                refToImageReceiver,
                type,
                quality,
                (int?)null);
        }

        [Fact]
        public async Task Verify_GetCroppedCanvasObjectUrlInBackground_Async()
        {
            Guid cropperComponentId = Guid.NewGuid();
            GetCroppedCanvasOptions options = new();
            const string type = "image/webp";
            const float quality = 0.85f;
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SendCroppedCanvasObjectUrlInBackground,
                () => _cropperJsInterop.GetCroppedCanvasObjectUrlInBackgroundAsync(cropperComponentId, options, refToImageReceiver, type, quality).AsTask(),
                cropperComponentId,
                options,
                refToImageReceiver,
                type,
                quality,
                (int?)null);
        }

        [Fact]
        public async Task Verify_GetCanvasDataInBackground_Async()
        {
            Mock<IJSObjectReference> mockCanvasRef = new();
            string type = _faker.Random.Word();
            float quality = _faker.Random.Float(0f, 1f);
            int? maximumReceiveChunkSize = _faker.Random.Int(1, 100);
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SendCanvasInChunks,
                () => _cropperJsInterop.GetCanvasDataInBackgroundAsync(mockCanvasRef.Object, refToImageReceiver, type, quality, maximumReceiveChunkSize).AsTask(),
                mockCanvasRef.Object,
                refToImageReceiver,
                type,
                quality,
                maximumReceiveChunkSize);
        }

        [Fact]
        public async Task Verify_GetCroppedCanvasInBackground_Async()
        {
            Guid cropperComponentId = Guid.NewGuid();
            GetCroppedCanvasOptions options = new();
            using CroppedCanvasReceiver receiver = new((_, _) => Task.CompletedTask, default);
            using DotNetObjectReference<CroppedCanvasReceiver> refToCanvasReceiver = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.GetCroppedCanvasInBackground,
                () => _cropperJsInterop.GetCroppedCanvasInBackgroundAsync(cropperComponentId, options, refToCanvasReceiver).AsTask(),
                cropperComponentId,
                options,
                refToCanvasReceiver);
        }

        [Fact]
        public async Task Verify_GetCroppedCanvasDataBackground_Async()
        {
            Guid cropperComponentId = Guid.NewGuid();
            string type = _faker.Random.Word();
            float quality = _faker.Random.Float();
            int? maximumReceiveChunkSize = _faker.Random.Int(1, 100);
            GetCroppedCanvasOptions options = new();
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SendImageInChunks,
                () => _cropperJsInterop.GetCroppedCanvasDataInBackgroundAsync(cropperComponentId, options, refToImageReceiver, type, quality, maximumReceiveChunkSize).AsTask(),
                cropperComponentId,
                options,
                refToImageReceiver,
                type,
                quality,
                maximumReceiveChunkSize);
        }
    }
}
