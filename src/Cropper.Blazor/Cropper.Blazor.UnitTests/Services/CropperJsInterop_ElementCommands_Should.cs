using System;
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
    public class CropperJsInterop_ElementCommands_Should : CropperJsInteropTestBase
    {
        [Fact]
        public async Task Verify_ElementAddStylesAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ElementAddStyles,
                () => _cropperJsInterop.ElementAddStylesAsync(element, ":host { border: 1px solid red; }").AsTask(),
                element,
                ":host { border: 1px solid red; }");
        }

        [Fact]
        public async Task Verify_ElementNextTickAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ElementNextTick,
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
                CropperJsInteropMethods.SubscribeElementEvent,
                () => _cropperJsInterop.SubscribeElementEventAsync(element, CropperDomEvents.Action, receiverRef, "HandleActionAsync").AsTask(),
                element,
                CropperDomEvents.Action,
                receiverRef,
                "HandleActionAsync");
        }

        [Fact]
        public async Task Verify_UnsubscribeElementEventsAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.UnsubscribeElementEvent,
                () => _cropperJsInterop.UnsubscribeElementEventsAsync(element, CropperDomEvents.Action).AsTask(),
                element,
                CropperDomEvents.Action);
        }

        [Fact]
        public async Task Verify_CanvasElementObserveResizeAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.CanvasElementObserveResize,
                () => _cropperJsInterop.CanvasElementObserveResizeAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_CanvasElementUnobserveResizeAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.CanvasElementUnobserveResize,
                () => _cropperJsInterop.CanvasElementUnobserveResizeAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_CanvasElementSetActionAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.CanvasElementSetAction,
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
                CropperJsInteropMethods.CanvasElementToCanvasInBackground,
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
                CropperJsInteropMethods.CanvasElementToObjectUrlInBackground,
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
                CropperJsInteropMethods.ImageElementReady,
                () => _cropperJsInterop.ImageElementReadyAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_ImageElementCenterAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ImageElementCenter,
                () => _cropperJsInterop.ImageElementCenterAsync(element, "contain").AsTask(),
                element,
                "contain");
        }

        [Fact]
        public async Task Verify_ImageElementMoveAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ImageElementMove,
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
                CropperJsInteropMethods.ImageElementMoveTo,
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
                CropperJsInteropMethods.ImageElementRotate,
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
                CropperJsInteropMethods.ImageElementZoom,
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
                CropperJsInteropMethods.ImageElementScale,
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
                CropperJsInteropMethods.ImageElementSkew,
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
                CropperJsInteropMethods.ImageElementTranslate,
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
                CropperJsInteropMethods.ImageElementTransform,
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
                CropperJsInteropMethods.ImageElementSetTransform,
                () => _cropperJsInterop.ImageElementSetTransformAsync(element, matrix).AsTask(),
                element,
                matrix);
        }

        [Fact]
        public async Task Verify_ImageElementTransform_And_SetTransform_Validation()
        {
            ElementReference element = CreateElementRef();

            await FluentActions.Awaiting(() => _cropperJsInterop.ImageElementTransformAsync(element, double.NaN, 0d, 0d, 1d, 0d, 0d).AsTask())
                .Should().ThrowAsync<ArgumentException>();
            await FluentActions.Awaiting(() => _cropperJsInterop.ImageElementTransformAsync(element, 1d, double.PositiveInfinity, 0d, 1d, 0d, 0d).AsTask())
                .Should().ThrowAsync<ArgumentException>();
            await FluentActions.Awaiting(() => _cropperJsInterop.ImageElementTransformAsync(element, 1d, 0d, double.NegativeInfinity, 1d, 0d, 0d).AsTask())
                .Should().ThrowAsync<ArgumentException>();
            await FluentActions.Awaiting(() => _cropperJsInterop.ImageElementTransformAsync(element, 1d, 0d, 0d, double.NaN, 0d, 0d).AsTask())
                .Should().ThrowAsync<ArgumentException>();
            await FluentActions.Awaiting(() => _cropperJsInterop.ImageElementTransformAsync(element, 1d, 0d, 0d, 1d, double.PositiveInfinity, 0d).AsTask())
                .Should().ThrowAsync<ArgumentException>();
            await FluentActions.Awaiting(() => _cropperJsInterop.ImageElementTransformAsync(element, 1d, 0d, 0d, 1d, 0d, double.NaN).AsTask())
                .Should().ThrowAsync<ArgumentException>();
            await FluentActions.Awaiting(() => _cropperJsInterop.ImageElementSetTransformAsync(element, null!).AsTask())
                .Should().ThrowAsync<ArgumentNullException>().WithParameterName("matrix");
            await FluentActions.Awaiting(() => _cropperJsInterop.ImageElementSetTransformAsync(element, new double[] { 1d, 0d }).AsTask())
                .Should().ThrowAsync<ArgumentException>().WithParameterName("matrix");
            await FluentActions.Awaiting(() => _cropperJsInterop.ImageElementSetTransformAsync(element, new double[] { 1d, 0d, 0d, 1d, 0d, double.NaN }).AsTask())
                .Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task Verify_ImageElementGetTransformAsync()
        {
            ElementReference element = CreateElementRef();
            double[] expected = { 1d, 0d, 0d, 1d, 10d, 20d };

            double[] actual = await SetupResultAndVerifyAsync(
                CropperJsInteropMethods.ImageElementGetTransform,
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
                CropperJsInteropMethods.ImageElementResetTransform,
                () => _cropperJsInterop.ImageElementResetTransformAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_SelectionElementCenterAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SelectionElementCenter,
                () => _cropperJsInterop.SelectionElementCenterAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_SelectionElementMoveAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SelectionElementMove,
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
                CropperJsInteropMethods.SelectionElementMoveTo,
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
                CropperJsInteropMethods.SelectionElementMoveTo,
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
                CropperJsInteropMethods.SelectionElementResize,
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
                CropperJsInteropMethods.SelectionElementZoom,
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
                CropperJsInteropMethods.SelectionElementChange,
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
                CropperJsInteropMethods.SelectionElementChange,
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
                CropperJsInteropMethods.SelectionElementReset,
                () => _cropperJsInterop.SelectionElementResetAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_SelectionElementClearAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SelectionElementClear,
                () => _cropperJsInterop.SelectionElementClearAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_SelectionElementRenderAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SelectionElementRender,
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
                CropperJsInteropMethods.SelectionElementToCanvasInBackground,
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
                CropperJsInteropMethods.SelectionElementToObjectUrlInBackground,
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
                CropperJsInteropMethods.ShadeElementChange,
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
                CropperJsInteropMethods.ShadeElementReset,
                () => _cropperJsInterop.ShadeElementResetAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_ShadeElementRenderAsync()
        {
            ElementReference element = CreateElementRef();

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.ShadeElementRender,
                () => _cropperJsInterop.ShadeElementRenderAsync(element).AsTask(),
                element);
        }

        [Fact]
        public async Task Verify_CanvasElementToDataInBackgroundAsync()
        {
            ElementReference element = CreateElementRef();
            GetCroppedCanvasOptions options = new() { Width = 300m, Height = 200m };
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.CanvasElementToDataInBackground,
                () => _cropperJsInterop.CanvasElementToDataInBackgroundAsync(
                    element,
                    options,
                    receiverRef,
                    "image/webp",
                    0.8f,
                    maximumReceiveChunkSize: 4096).AsTask(),
                element,
                options,
                receiverRef,
                "image/webp",
                0.8f,
                4096);
        }

        [Fact]
        public async Task Verify_SelectionElementToDataInBackgroundAsync()
        {
            ElementReference element = CreateElementRef();
            GetCroppedCanvasOptions options = new() { Width = 200m, Height = 200m };
            using ImageReceiver receiver = new();
            using DotNetObjectReference<ImageReceiver> receiverRef = DotNetObjectReference.Create(receiver);

            await SetupVoidAndVerifyAsync(
                CropperJsInteropMethods.SelectionElementToDataInBackground,
                () => _cropperJsInterop.SelectionElementToDataInBackgroundAsync(
                    element,
                    options,
                    receiverRef,
                    "image/png",
                    1f,
                    maximumReceiveChunkSize: 8192).AsTask(),
                element,
                options,
                receiverRef,
                "image/png",
                1f,
                8192);
        }
    }
}
