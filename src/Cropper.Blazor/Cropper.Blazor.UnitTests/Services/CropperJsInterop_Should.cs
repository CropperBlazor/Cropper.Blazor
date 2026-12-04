using System;
using System.IO;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Base;
using Cropper.Blazor.Components;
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
            ElementReference elementReference = new(Guid.NewGuid().ToString());
            Options options = new();
            ICropperComponentBase cropperComponentBase = new Mock<ICropperComponentBase>().Object;
            using DotNetObjectReference<ICropperComponentBase> refToCropperComponentBase = DotNetObjectReference.Create(cropperComponentBase);

            await SetupVoidAndVerifyAsync(
                "cropper.initCropper",
                () => _cropperJsInterop.InitCropperAsync(cropperComponentId, elementReference, options, refToCropperComponentBase).AsTask(),
                cropperComponentId,
                elementReference,
                options,
                refToCropperComponentBase);
        }

        [Fact]
        public async Task Verify_ClearAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.clear",
                () => _cropperJsInterop.ClearAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_CropAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.crop",
                () => _cropperJsInterop.CropAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_DestroyAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.destroy",
                () => _cropperJsInterop.DestroyAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_DisableAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.disable",
                () => _cropperJsInterop.DisableAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_EnableAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();

            await SetupVoidAndVerifyAsync(
                "cropper.enable",
                () => _cropperJsInterop.EnableAsync(cropperComponentId).AsTask(),
                cropperComponentId);
        }

        [Fact]
        public async Task Verify_GetCanvasDataAsync()
        {
            Guid cropperComponentId = Guid.NewGuid();
            CanvasData expected = new();

            CanvasData actual = await SetupResultAndVerifyAsync(
                "cropper.getCanvasData",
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
                "cropper.getContainerData",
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
                "cropper.getCropBoxData",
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
                "cropper.getSelectionCanvasInBackground",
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
                "cropper.getSelectionCanvasByIndexInBackground",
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
                "cropper.replaceImageInBackground",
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
            ElementReference inputElement = new(Guid.NewGuid().ToString());
            const int fileIndex = 0;
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                "cropper.replaceImageFromInputElementInBackground",
                () => _cropperJsInterop.ReplaceImageFromInputElementInBackgroundAsync(cropperComponentId, inputElement, receiverRef, fileIndex).AsTask(),
                cropperComponentId,
                inputElement,
                receiverRef,
                fileIndex,
                (int?)null);
        }

        [Fact]
        public async Task Verify_ReplaceImage_With_OptIn_RevokePreviousBlobUrl_True()
        {
            Guid cropperComponentId = Guid.NewGuid();
            using MemoryStream stream = new(new byte[] { 1, 2, 3, 4 });
            using DotNetStreamReference streamRef = new(stream);
            ElementReference inputElement = new(Guid.NewGuid().ToString());
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            _testContext.JSInterop
                .SetupVoid("cropper.replaceImageInBackground", cropperComponentId, streamRef, receiverRef, (int?)null, true)
                .SetVoidResult();

            _testContext.JSInterop
                .SetupVoid("cropper.replaceImageFromInputElementInBackground", cropperComponentId, inputElement, receiverRef, 0, (int?)null, true)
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

            _testContext.JSInterop.VerifyInvoke("cropper.replaceImageInBackground", 1);
            _testContext.JSInterop.VerifyInvoke("cropper.replaceImageFromInputElementInBackground", 1);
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
                .SetupVoid("cropper.sendSelectionCanvasObjectUrlInBackground", cropperComponentId, options, refToImageReceiver, type, quality, (int?)null)
                .SetVoidResult();

            _testContext.JSInterop
                .SetupVoid("cropper.sendSelectionCanvasObjectUrlByIndexInBackground", cropperComponentId, selectionIndex, options, refToImageReceiver, type, quality, (int?)null)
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

            _testContext.JSInterop.VerifyInvoke("cropper.sendSelectionCanvasObjectUrlInBackground", 1);
            _testContext.JSInterop.VerifyInvoke("cropper.sendSelectionCanvasObjectUrlByIndexInBackground", 1);
        }

        [Fact]
        public async Task Verify_GetCanvasObjectUrlInBackground_Async()
        {
            Mock<IJSObjectReference> mockCanvasRef = new();
            const string type = "image/png";
            const float number = 0.9f;
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                "cropper.sendCanvasObjectUrlInBackground",
                () => _cropperJsInterop.GetCanvasObjectUrlInBackgroundAsync(mockCanvasRef.Object, refToImageReceiver, type, number).AsTask(),
                mockCanvasRef.Object,
                refToImageReceiver,
                type,
                number,
                (int?)null);
        }

        [Fact]
        public async Task Verify_GetCroppedCanvasObjectUrlInBackground_Async()
        {
            Guid cropperComponentId = Guid.NewGuid();
            GetCroppedCanvasOptions options = new();
            const string type = "image/webp";
            const float number = 0.85f;
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                "cropper.sendCroppedCanvasObjectUrlInBackground",
                () => _cropperJsInterop.GetCroppedCanvasObjectUrlInBackgroundAsync(cropperComponentId, options, refToImageReceiver, type, number).AsTask(),
                cropperComponentId,
                options,
                refToImageReceiver,
                type,
                number,
                (int?)null);
        }

        [Fact]
        public async Task Verify_GetCanvasDataInBackground_Async()
        {
            Mock<IJSObjectReference> mockCanvasRef = new();
            string type = _faker.Random.Word();
            float number = _faker.Random.Float(0f, 1f);
            int? maximumReceiveChunkSize = _faker.Random.Int(1, 100);
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                "cropper.sendCanvasInChunks",
                () => _cropperJsInterop.GetCanvasDataInBackgroundAsync(mockCanvasRef.Object, refToImageReceiver, type, number, maximumReceiveChunkSize).AsTask(),
                mockCanvasRef.Object,
                refToImageReceiver,
                type,
                number,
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
                "cropper.getCroppedCanvasInBackground",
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
            float number = _faker.Random.Float();
            int? maximumReceiveChunkSize = _faker.Random.Int(1, 100);
            GetCroppedCanvasOptions options = new();
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> refToImageReceiver = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                "cropper.sendImageInChunks",
                () => _cropperJsInterop.GetCroppedCanvasDataInBackgroundAsync(cropperComponentId, options, refToImageReceiver, type, number, maximumReceiveChunkSize).AsTask(),
                cropperComponentId,
                options,
                refToImageReceiver,
                type,
                number,
                maximumReceiveChunkSize);
        }
    }
}
