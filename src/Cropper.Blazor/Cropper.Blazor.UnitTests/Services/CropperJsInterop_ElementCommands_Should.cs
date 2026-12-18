using System;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Xunit;

namespace Cropper.Blazor.UnitTests.Services
{
    public class CropperJsInterop_ElementCommands_Should : CropperJsInteropTestBase
    {
        private static ElementReference CreateElementRef() => new(Guid.NewGuid().ToString());

        [Fact]
        public async Task Verify_ElementAddStylesAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.elementAddStyles",
                () => _cropperJsInterop.ElementAddStylesAsync(element, ":host { border: 1px solid red; }").AsTask(),
                element,
                ":host { border: 1px solid red; }");
        }

        [Fact]
        public async Task Verify_ElementNextTickAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.elementNextTick",
                () => _cropperJsInterop.ElementNextTickAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_SubscribeElementEventAsync()
        {
            ElementReference element = CreateElementRef();
            await using CropperCanvas receiver = new();
            using DotNetObjectReference<CropperCanvas> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                "cropper.subscribeElementEvent",
                () => _cropperJsInterop.SubscribeElementEventAsync(element, "action", receiverRef, "HandleActionAsync").AsTask(),
                element,
                "action",
                receiverRef,
                "HandleActionAsync");
        }

        [Fact]
        public async Task Verify_UnsubscribeElementEventsAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.unsubscribeElementEvent",
                () => _cropperJsInterop.UnsubscribeElementEventsAsync(element, "action").AsTask(),
                element,
                "action");
        }

        [Fact]
        public async Task Verify_CanvasElementSetActionAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.canvasElementSetAction",
                () => _cropperJsInterop.CanvasElementSetActionAsync(element, CropperAction.Move).AsTask(),
                element,
                "move");
        }

        [Fact]
        public async Task Verify_CanvasElementToCanvasInBackgroundAsync()
        {
            ElementReference element = CreateElementRef();
            GetCroppedCanvasOptions options = new() { Width = 320m, Height = 240m };
            using CroppedCanvasReceiver receiver = new();
            using DotNetObjectReference<CroppedCanvasReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                "cropper.canvasElementToCanvasInBackground",
                () => _cropperJsInterop.CanvasElementToCanvasInBackgroundAsync(element, options, receiverRef).AsTask(),
                element,
                options,
                receiverRef);
        }

        [Fact]
        public async Task Verify_CanvasElementToObjectUrlInBackgroundAsync()
        {
            ElementReference element = CreateElementRef();
            GetCroppedCanvasOptions options = new() { Width = 320m, Height = 240m };
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                "cropper.canvasElementToObjectUrlInBackground",
                () => _cropperJsInterop.CanvasElementToObjectUrlInBackgroundAsync(
                    element,
                    options,
                    receiverRef,
                    "image/jpeg",
                    0.85f,
                    maximumReceiveChunkSize: 16384).AsTask(),
                element,
                options,
                receiverRef,
                "image/jpeg",
                0.85f,
                16384);
        }

        [Fact]
        public async Task Verify_ImageElementReadyAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementReady",
                () => _cropperJsInterop.ImageElementReadyAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_ImageElementCenterAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementCenter",
                () => _cropperJsInterop.ImageElementCenterAsync(element, "contain").AsTask(),
                element,
                "contain");
        }

        [Fact]
        public async Task Verify_ImageElementMoveAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementMove",
                () => _cropperJsInterop.ImageElementMoveAsync(element, 10m, -5m).AsTask(),
                element,
                10m,
                -5m);
        }

        [Fact]
        public async Task Verify_ImageElementMoveToAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementMoveTo",
                () => _cropperJsInterop.ImageElementMoveToAsync(element, 20m, 30m).AsTask(),
                element,
                20m,
                30m);
        }

        [Fact]
        public async Task Verify_ImageElementRotateAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementRotate",
                () => _cropperJsInterop.ImageElementRotateAsync(element, "45deg", 50m, 60m).AsTask(),
                element,
                "45deg",
                50m,
                60m);
        }

        [Fact]
        public async Task Verify_ImageElementZoomAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementZoom",
                () => _cropperJsInterop.ImageElementZoomAsync(element, 0.2m, 10m, 20m).AsTask(),
                element,
                0.2m,
                10m,
                20m);
        }

        [Fact]
        public async Task Verify_ImageElementScaleAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementScale",
                () => _cropperJsInterop.ImageElementScaleAsync(element, 1.5m, 2m).AsTask(),
                element,
                1.5m,
                2m);
        }

        [Fact]
        public async Task Verify_ImageElementSkewAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementSkew",
                () => _cropperJsInterop.ImageElementSkewAsync(element, 0.1m, 0.2m).AsTask(),
                element,
                0.1m,
                0.2m);
        }

        [Fact]
        public async Task Verify_ImageElementTranslateAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementTranslate",
                () => _cropperJsInterop.ImageElementTranslateAsync(element, 15m, -10m).AsTask(),
                element,
                15m,
                -10m);
        }

        [Fact]
        public async Task Verify_ImageElementTransformAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementTransform",
                () => _cropperJsInterop.ImageElementTransformAsync(element, 1d, 0d, 0d, 1d, 5d, 6d).AsTask(),
                element,
                1d,
                0d,
                0d,
                1d,
                5d,
                6d);
        }

        [Fact]
        public async Task Verify_ImageElementSetTransformAsync()
        {
            ElementReference element = CreateElementRef();
            double[] matrix = { 1d, 0d, 0d, 1d, 10d, 20d };

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementSetTransform",
                () => _cropperJsInterop.ImageElementSetTransformAsync(element, matrix).AsTask(),
                element,
                matrix);
        }

        [Fact]
        public async Task Verify_ImageElementGetTransformAsync()
        {
            ElementReference element = CreateElementRef();
            double[] expected = { 1d, 0d, 0d, 1d, 10d, 20d };

            double[] actual = await SetupResultAndVerifyAsync(
                "cropper.imageElementGetTransform",
                expected,
                () => _cropperJsInterop.ImageElementGetTransformAsync(element).AsTask(),
                element);

            actual.Should().Equal(expected);
        }

        [Fact]
        public async Task Verify_ImageElementResetTransformAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.imageElementResetTransform",
                () => _cropperJsInterop.ImageElementResetTransformAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_SelectionElementCenterAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementCenter",
                () => _cropperJsInterop.SelectionElementCenterAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_SelectionElementMoveAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementMove",
                () => _cropperJsInterop.SelectionElementMoveAsync(element, 12m, -4m).AsTask(),
                element,
                12m,
                -4m);
        }

        [Fact]
        public async Task Verify_SelectionElementMoveToAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementMoveTo",
                () => _cropperJsInterop.SelectionElementMoveToAsync(element, 30m, 40m).AsTask(),
                element,
                30m,
                40m);
        }

        [Fact]
        public async Task Verify_SelectionElementMoveToAsync_OptionalY()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementMoveTo",
                () => _cropperJsInterop.SelectionElementMoveToAsync(element, 30m).AsTask(),
                element,
                30m,
                null);
        }

        [Fact]
        public async Task Verify_SelectionElementResizeAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementResize",
                () => _cropperJsInterop.SelectionElementResizeAsync(element, CropperAction.ResizeSouthEast, 10m, 15m, 1.5m).AsTask(),
                element,
                "se-resize",
                10m,
                15m,
                1.5m);
        }

        [Fact]
        public async Task Verify_SelectionElementZoomAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementZoom",
                () => _cropperJsInterop.SelectionElementZoomAsync(element, 0.25m, 50m, 60m).AsTask(),
                element,
                0.25m,
                50m,
                60m);
        }

        [Fact]
        public async Task Verify_SelectionElementChangeAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementChange",
                () => _cropperJsInterop.SelectionElementChangeAsync(element, 5m, 10m, 100m, 80m, 1.25m).AsTask(),
                element,
                5m,
                10m,
                100m,
                80m,
                1.25m);
        }

        [Fact]
        public async Task Verify_SelectionElementChangeAsync_OptionalSize()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementChange",
                () => _cropperJsInterop.SelectionElementChangeAsync(element, 5m, 10m).AsTask(),
                element,
                5m,
                10m,
                null,
                null,
                null);
        }

        [Fact]
        public async Task Verify_SelectionElementResetAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementReset",
                () => _cropperJsInterop.SelectionElementResetAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_SelectionElementClearAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementClear",
                () => _cropperJsInterop.SelectionElementClearAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_SelectionElementRenderAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementRender",
                () => _cropperJsInterop.SelectionElementRenderAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_SelectionElementToCanvasInBackgroundAsync()
        {
            ElementReference element = CreateElementRef();
            GetCroppedCanvasOptions options = new() { Width = 200m, Height = 200m };
            using CroppedCanvasReceiver receiver = new();
            using DotNetObjectReference<CroppedCanvasReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementToCanvasInBackground",
                () => _cropperJsInterop.SelectionElementToCanvasInBackgroundAsync(element, options, receiverRef).AsTask(),
                element,
                options,
                receiverRef);
        }

        [Fact]
        public async Task Verify_SelectionElementToObjectUrlInBackgroundAsync()
        {
            ElementReference element = CreateElementRef();
            GetCroppedCanvasOptions options = new() { Width = 200m, Height = 200m };
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                "cropper.selectionElementToObjectUrlInBackground",
                () => _cropperJsInterop.SelectionElementToObjectUrlInBackgroundAsync(
                    element,
                    options,
                    receiverRef,
                    "image/webp",
                    0.9f,
                    maximumReceiveChunkSize: 8192).AsTask(),
                element,
                options,
                receiverRef,
                "image/webp",
                0.9f,
                8192);
        }

        [Fact]
        public async Task Verify_ShadeElementChangeAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.shadeElementChange",
                () => _cropperJsInterop.ShadeElementChangeAsync(element, 10m, 20m, 150m, 120m).AsTask(),
                element,
                10m,
                20m,
                150m,
                120m);
        }

        [Fact]
        public async Task Verify_ShadeElementResetAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.shadeElementReset",
                () => _cropperJsInterop.ShadeElementResetAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_ShadeElementRenderAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                "cropper.shadeElementRender",
                () => _cropperJsInterop.ShadeElementRenderAsync(element).AsTask(),
                element);
        }
    }
}
