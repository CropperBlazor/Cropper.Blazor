using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Components;
using Cropper.Blazor.Constants;
using Cropper.Blazor.Events;
using Cropper.Blazor.Models;
using Cropper.Blazor.Services;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperElements_CommandsAndEvents_Should : BunitTestBase
    {
        private readonly Mock<ICropperJsInterop> _mockInterop;

        public CropperElements_CommandsAndEvents_Should()
        {
            _mockInterop = new Mock<ICropperJsInterop>();
            _testContext.Services.AddSingleton(_mockInterop.Object);
        }

        [Fact]
        public void Render_InputAttributes_Only_When_AdditionalAttributes_Is_Null()
        {
            // arrange
            Dictionary<string, object> inputAttributes = new()
            {
                { "data-only-input", "yes" }
            };

            // act
            IRenderedComponent<CropperShade> shade = _testContext.GetIRenderedComponent<CropperShade>(p => p
                .Add(s => s.InputAttributes, inputAttributes));

            // assert
            shade.MarkupMatches("<cropper-shade data-only-input=\"yes\"></cropper-shade>");

            // Also cover empty InputAttributes dictionary branch
            IRenderedComponent<CropperShade> emptyInputShade = _testContext.GetIRenderedComponent<CropperShade>(p => p
                .Add(s => s.InputAttributes, new Dictionary<string, object>()));
            emptyInputShade.MarkupMatches("<cropper-shade></cropper-shade>");
        }

        [Fact]
        public async Task Invoke_Base_Element_Commands_AddStyles_And_NextTick()
        {
            // arrange
            IRenderedComponent<CropperGrid> grid = _testContext.GetIRenderedComponent<CropperGrid>();

            // act
            await grid.Instance.AddStylesAsync(":host { opacity: 0.5; }");
            await grid.Instance.NextTickAsync();

            // assert
            _mockInterop.Verify(
                i => i.ElementAddStylesAsync(grid.Instance.ElementReference, ":host { opacity: 0.5; }", It.IsAny<CancellationToken>()),
                Times.Once());
            _mockInterop.Verify(
                i => i.ElementNextTickAsync(grid.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Throw_InvalidOperationException_When_Interop_Not_Registered()
        {
            // arrange
            using BunitContextScope contextWithoutDi = new();
            IRenderedComponent<CropperCanvas> canvas = contextWithoutDi.Context.GetIRenderedComponent<CropperCanvas>();

            // act
            Func<Task> act = async () => await canvas.Instance.AddStylesAsync("body {}");

            // assert
            await act.Should().ThrowAsync<InvalidOperationException>();
        }

        [Fact]
        public async Task Validate_Image_Export_Parameters_On_Canvas_And_Selection()
        {
            // arrange
            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>();
            IRenderedComponent<CropperSelection> selection = _testContext.GetIRenderedComponent<CropperSelection>();

            // act
            Func<Task> negativeQuality = async () => await canvas.Instance.GetCanvasObjectUrlAsync(quality: -0.1f);
            Func<Task> highQuality = async () => await canvas.Instance.GetCanvasObjectUrlAsync(quality: 1.5f);
            Func<Task> invalidChunk = async () => await selection.Instance.GetCanvasObjectUrlAsync(maximumReceiveChunkSize: 0);

            // assert
            await negativeQuality.Should().ThrowAsync<ArgumentException>();
            await highQuality.Should().ThrowAsync<ArgumentException>();
            await invalidChunk.Should().ThrowAsync<ArgumentOutOfRangeException>();
        }

        [Fact]
        public async Task Invoke_CropperCanvas_Commands_And_Exports()
        {
            // arrange
            GetCroppedCanvasOptions options = new() { Width = 300m, Height = 200m };
            Mock<IJSObjectReference> mockCanvasRef = new();

            _mockInterop
                .Setup(i => i.CanvasElementToCanvasInBackgroundAsync(
                    It.IsAny<ElementReference>(),
                    options,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    It.IsAny<CancellationToken>()))
                .Returns<ElementReference, GetCroppedCanvasOptions?, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    async (_, _, receiverRef, _) =>
                    {
                        await receiverRef.Value.ReceiveCanvasReference(mockCanvasRef.Object);
                    });

            _mockInterop
                .Setup(i => i.CanvasElementToObjectUrlInBackgroundAsync(
                    It.IsAny<ElementReference>(),
                    options,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    CropperInteropDefaults.DefaultImageMimeType,
                    CropperInteropDefaults.DefaultImageQuality,
                    It.IsAny<CancellationToken>(),
                    null))
                .Returns<ElementReference, GetCroppedCanvasOptions?, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, _, receiverRef, _, _, _, _) =>
                    {
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(Encoding.UTF8.GetBytes("blob:https://localhost/canvas-1"));
                    });

            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>();

            // act
            await canvas.Instance.SetActionAsync(CropperAction.Select);
            using CroppedCanvasReceiver receiver = await canvas.Instance.GetCanvasInBackgroundAsync(options);
            CroppedCanvas croppedCanvas = await receiver.GetCroppedCanvasAsync();
            string objectUrl = await canvas.Instance.GetCanvasObjectUrlAsync(options);

            // assert
            _mockInterop.Verify(
                i => i.CanvasElementSetActionAsync(canvas.Instance.ElementReference, CropperAction.Select, It.IsAny<CancellationToken>()),
                Times.Once());
            croppedCanvas.JSRuntimeObjectRef.Should().BeSameAs(mockCanvasRef.Object);
            objectUrl.Should().Be("blob:https://localhost/canvas-1");
        }

        [Fact]
        public async Task Observe_And_Unobserve_Resize_On_CropperCanvas_Lifecycle()
        {
            // arrange & act: initial render with default Responsive=true observes resize
            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>();
            _mockInterop.Verify(
                i => i.CanvasElementObserveResizeAsync(canvas.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Once());

            // act: toggling Responsive=false unobserves resize
            canvas.ReRender(p => p.Add(c => c.Responsive, false));
            _mockInterop.Verify(
                i => i.CanvasElementUnobserveResizeAsync(canvas.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Once());

            // act: toggling Responsive=true re-observes and DisposeAsync unobserves
            canvas.ReRender(p => p.Add(c => c.Responsive, true));
            await canvas.Instance.DisposeAsync();
            _mockInterop.Verify(
                i => i.CanvasElementObserveResizeAsync(canvas.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Exactly(2));
            _mockInterop.Verify(
                i => i.CanvasElementUnobserveResizeAsync(canvas.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Exactly(2));

            // act: disposing while CanvasElementObserveResizeAsync is in-flight immediately unobserves
            TaskCompletionSource<bool> observeGate = new();
            TaskCompletionSource<bool> unobserveDone = new();
            _mockInterop
                .Setup(i => i.CanvasElementObserveResizeAsync(It.IsAny<ElementReference>(), It.IsAny<CancellationToken>()))
                .Returns(() => new ValueTask(observeGate.Task));
            _mockInterop
                .Setup(i => i.CanvasElementUnobserveResizeAsync(It.IsAny<ElementReference>(), It.IsAny<CancellationToken>()))
                .Callback(() => unobserveDone.TrySetResult(true))
                .Returns(ValueTask.CompletedTask);

            IRenderedComponent<CropperCanvas> raceCanvas = _testContext.GetIRenderedComponent<CropperCanvas>();
            await raceCanvas.Instance.DisposeAsync();
            observeGate.SetResult(true);
            await Task.WhenAny(unobserveDone.Task, Task.Delay(5000));

            unobserveDone.Task.IsCompletedSuccessfully.Should().BeTrue();
            _mockInterop.Verify(
                i => i.CanvasElementUnobserveResizeAsync(raceCanvas.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Unobserve_Resize_When_Responsive_Toggled_False_During_Observe_And_Ignore_Disconnect()
        {
            // arrange: Responsive toggled true -> false while CanvasElementObserveResizeAsync is in-flight
            TaskCompletionSource observeGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource unobserveDone = new(TaskCreationOptions.RunContinuationsAsynchronously);

            _mockInterop
                .Setup(i => i.CanvasElementObserveResizeAsync(It.IsAny<ElementReference>(), It.IsAny<CancellationToken>()))
                .Returns(() => new ValueTask(observeGate.Task));
            _mockInterop
                .Setup(i => i.CanvasElementUnobserveResizeAsync(It.IsAny<ElementReference>(), It.IsAny<CancellationToken>()))
                .Callback(() => unobserveDone.TrySetResult())
                .Returns(ValueTask.CompletedTask);

            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>();

            // act: flip Responsive to false before observe finishes, then complete observe and dispose
            canvas.ReRender(p => p.Add(c => c.Responsive, false));
            observeGate.SetResult();
            await unobserveDone.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await canvas.Instance.DisposeAsync();

            // assert: unobserved exactly once (post-observe rollback only; IsObservingResize did not get stuck true)
            _mockInterop.Verify(
                i => i.CanvasElementUnobserveResizeAsync(canvas.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Once());

            // arrange: disconnect during observe leaves observed=false without calling unobserve and retries on re-render
            _mockInterop
                .SetupSequence(i => i.CanvasElementObserveResizeAsync(It.IsAny<ElementReference>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new JSDisconnectedException("Circuit disconnected"))
                .Returns(ValueTask.CompletedTask);

            IRenderedComponent<CropperCanvas> disconnectedCanvas = _testContext.GetIRenderedComponent<CropperCanvas>();

            // assert: no unobserve when observe disconnected; next re-render retries observe
            _mockInterop.Verify(
                i => i.CanvasElementUnobserveResizeAsync(disconnectedCanvas.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Never());

            disconnectedCanvas.ReRender(p => p.Add(c => c.Class, "retry-observe"));
            _mockInterop.Verify(
                i => i.CanvasElementObserveResizeAsync(disconnectedCanvas.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Exactly(2));

            await disconnectedCanvas.Instance.DisposeAsync();
            _mockInterop.Verify(
                i => i.CanvasElementUnobserveResizeAsync(disconnectedCanvas.Instance.ElementReference, It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Release_Resources_When_ObjectUrl_Export_Fails()
        {
            // arrange
            _mockInterop
                .Setup(i => i.CanvasElementToObjectUrlInBackgroundAsync(
                    It.IsAny<ElementReference>(),
                    It.IsAny<GetCroppedCanvasOptions?>(),
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    It.IsAny<string>(),
                    It.IsAny<float>(),
                    It.IsAny<CancellationToken>(),
                    It.IsAny<int?>()))
                .ThrowsAsync(new JSException("Export failed"));

            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>();

            // act
            Func<Task> act = async () => await canvas.Instance.GetCanvasObjectUrlAsync();

            // assert
            await act.Should().ThrowAsync<JSException>().WithMessage("Export failed");
        }

        [Fact]
        public async Task Subscribe_Invoke_Unsubscribe_And_Dispose_CropperCanvas_Events()
        {
            // arrange
            List<string> received = new();
            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>(p => p
                .Add(c => c.OnActionStart, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => received.Add("start")))
                .Add(c => c.OnActionMove, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => received.Add("move")))
                .Add(c => c.OnAction, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => received.Add("action")))
                .Add(c => c.OnActionEnd, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => received.Add("end"))));

            JSEventData<CropperCanvasActionEvent> eventData = new();

            // act
            await canvas.Instance.HandleActionStartAsync(eventData);
            await canvas.Instance.HandleActionMoveAsync(eventData);
            await canvas.Instance.HandleActionAsync(eventData);
            await canvas.Instance.HandleActionEndAsync(eventData);

            // Re-render removing OnActionMove and OnActionEnd to exercise partial unsubscription & already-subscribed skip
            canvas.ReRender(p => p
                .Add(c => c.OnActionStart, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => received.Add("start")))
                .Add(c => c.OnActionMove, default(EventCallback<JSEventData<CropperCanvasActionEvent>>))
                .Add(c => c.OnAction, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => received.Add("action")))
                .Add(c => c.OnActionEnd, default(EventCallback<JSEventData<CropperCanvasActionEvent>>)));

            // Dispose twice to verify idempotency and full event unsubscription
            await canvas.Instance.DisposeAsync();
            await canvas.Instance.DisposeAsync();

            // assert
            received.Should().Equal("start", "move", "action", "end");
            _mockInterop.Verify(
                i => i.SubscribeElementEventAsync(
                    canvas.Instance.ElementReference,
                    CropperDomEvents.ActionStart,
                    It.IsAny<DotNetObjectReference<CropperElementBase>>(),
                    nameof(CropperCanvas.HandleActionStartAsync),
                    It.IsAny<CancellationToken>()),
                Times.Once());
            _mockInterop.Verify(
                i => i.UnsubscribeElementEventsAsync(canvas.Instance.ElementReference, CropperDomEvents.ActionMove, It.IsAny<CancellationToken>()),
                Times.Once());
            _mockInterop.Verify(
                i => i.UnsubscribeElementEventsAsync(canvas.Instance.ElementReference, CropperDomEvents.ActionEnd, It.IsAny<CancellationToken>()),
                Times.Once());
            _mockInterop.Verify(
                i => i.UnsubscribeElementEventsAsync(canvas.Instance.ElementReference, null, It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Invoke_CropperImage_Commands_And_OnTransform_Event()
        {
            // arrange
            double[] expectedMatrix = { 1d, 0d, 0d, 1d, 10d, 20d };
            _mockInterop
                .Setup(i => i.ImageElementGetTransformAsync(It.IsAny<ElementReference>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(expectedMatrix);

            bool transformReceived = false;
            bool changeReceived = false;
            EventCallback<JSEventData<CropperImageTransformEvent>> transformCallback =
                EventCallback.Factory.Create<JSEventData<CropperImageTransformEvent>>(this, _ => transformReceived = true);
            EventCallback<JSEventData<CropperSelectionChangeEvent>> changeCallback =
                EventCallback.Factory.Create<JSEventData<CropperSelectionChangeEvent>>(this, _ => changeReceived = true);

            IRenderedComponent<CropperImage> image = _testContext.GetIRenderedComponent<CropperImage>(p => p
                .Add(i => i.OnTransform, transformCallback)
                .Add(i => i.OnChange, changeCallback));

            // act
            await image.Instance.ReadyAsync();
            await image.Instance.CenterAsync("cover");
            await image.Instance.CenterAsync(CropperImageFit.Contain);
            await image.Instance.MoveAsync(10m, -5m);
            await image.Instance.MoveToAsync(20m, 30m);
            await image.Instance.RotateAsync(45m, 10m, 20m);
            await image.Instance.ZoomAsync(0.2m, 50m, 60m);
            await image.Instance.ScaleAsync(1.5m, 2m);
            await image.Instance.SkewAsync(0.1m, 0.2m);
            await image.Instance.TranslateAsync(5m, -5m);
            await image.Instance.TransformAsync(1d, 0d, 0d, 1d, 2d, 3d);
            await image.Instance.SetTransformAsync(expectedMatrix);
            double[] actualMatrix = await image.Instance.GetTransformAsync();
            await image.Instance.ResetTransformAsync();
            await image.Instance.HandleTransformAsync(new JSEventData<CropperImageTransformEvent>());
            await image.Instance.HandleChangeAsync(new JSEventData<CropperSelectionChangeEvent>());

            // Re-render with only OnChange, then only OnTransform, then neither to cover every subscription branch
            image.ReRender(p => p
                .Add(i => i.OnTransform, default(EventCallback<JSEventData<CropperImageTransformEvent>>))
                .Add(i => i.OnChange, changeCallback));
            image.ReRender(p => p
                .Add(i => i.OnTransform, transformCallback)
                .Add(i => i.OnChange, default(EventCallback<JSEventData<CropperSelectionChangeEvent>>)));
            image.ReRender(p => p
                .Add(i => i.OnTransform, default(EventCallback<JSEventData<CropperImageTransformEvent>>))
                .Add(i => i.OnChange, default(EventCallback<JSEventData<CropperSelectionChangeEvent>>)));

            // assert
            actualMatrix.Should().Equal(expectedMatrix);
            transformReceived.Should().BeTrue();
            changeReceived.Should().BeTrue();
            _mockInterop.Verify(i => i.ImageElementReadyAsync(image.Instance.ElementReference, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementCenterAsync(image.Instance.ElementReference, "cover", It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementCenterAsync(image.Instance.ElementReference, "contain", It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementMoveAsync(image.Instance.ElementReference, 10m, -5m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementMoveToAsync(image.Instance.ElementReference, 20m, 30m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementRotateAsync(image.Instance.ElementReference, "45deg", 10m, 20m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementZoomAsync(image.Instance.ElementReference, 0.2m, 50m, 60m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementScaleAsync(image.Instance.ElementReference, 1.5m, 2m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementSkewAsync(image.Instance.ElementReference, 0.1m, 0.2m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementTranslateAsync(image.Instance.ElementReference, 5m, -5m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementTransformAsync(image.Instance.ElementReference, 1d, 0d, 0d, 1d, 2d, 3d, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementSetTransformAsync(image.Instance.ElementReference, expectedMatrix, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ImageElementResetTransformAsync(image.Instance.ElementReference, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(
                i => i.SubscribeElementEventAsync(
                    image.Instance.ElementReference,
                    CropperDomEvents.Transform,
                    It.IsAny<DotNetObjectReference<CropperElementBase>>(),
                    nameof(CropperImage.HandleTransformAsync),
                    It.IsAny<CancellationToken>()),
                Times.Exactly(2));
            _mockInterop.Verify(
                i => i.SubscribeElementEventAsync(
                    image.Instance.ElementReference,
                    CropperDomEvents.Change,
                    It.IsAny<DotNetObjectReference<CropperElementBase>>(),
                    nameof(CropperImage.HandleChangeAsync),
                    It.IsAny<CancellationToken>()),
                Times.Once());
            _mockInterop.Verify(
                i => i.UnsubscribeElementEventsAsync(image.Instance.ElementReference, CropperDomEvents.Transform, It.IsAny<CancellationToken>()),
                Times.Exactly(2));
            _mockInterop.Verify(
                i => i.UnsubscribeElementEventsAsync(image.Instance.ElementReference, CropperDomEvents.Change, It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Invoke_CropperSelection_Commands_Exports_And_OnChange_Event()
        {
            // arrange
            GetCroppedCanvasOptions options = new() { Width = 150m, Height = 150m };
            Mock<IJSObjectReference> mockCanvasRef = new();

            _mockInterop
                .Setup(i => i.SelectionElementToCanvasInBackgroundAsync(
                    It.IsAny<ElementReference>(),
                    options,
                    It.IsAny<DotNetObjectReference<CroppedCanvasReceiver>>(),
                    It.IsAny<CancellationToken>()))
                .Returns<ElementReference, GetCroppedCanvasOptions?, DotNetObjectReference<CroppedCanvasReceiver>, CancellationToken>(
                    async (_, _, receiverRef, _) =>
                    {
                        await receiverRef.Value.ReceiveCanvasReference(mockCanvasRef.Object);
                    });

            _mockInterop
                .Setup(i => i.SelectionElementToObjectUrlInBackgroundAsync(
                    It.IsAny<ElementReference>(),
                    options,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    CropperInteropDefaults.DefaultImageMimeType,
                    CropperInteropDefaults.DefaultImageQuality,
                    It.IsAny<CancellationToken>(),
                    null))
                .Returns<ElementReference, GetCroppedCanvasOptions?, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, _, receiverRef, _, _, _, _) =>
                    {
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(Encoding.UTF8.GetBytes("blob:https://localhost/selection-1"));
                    });

            bool changeReceived = false;
            IRenderedComponent<CropperSelection> selection = _testContext.GetIRenderedComponent<CropperSelection>(p => p
                .Add(s => s.OnChange, EventCallback.Factory.Create<JSEventData<CropperSelectionChangeEvent>>(this, _ => changeReceived = true)));

            // act
            await selection.Instance.CenterAsync();
            await selection.Instance.MoveAsync(10m, 20m);
            await selection.Instance.MoveToAsync(30m, 40m);
            await selection.Instance.MoveToAsync(35m);
            await selection.Instance.ResizeAsync(CropperAction.ResizeNorthEast, 5m, -5m, 1m);
            await selection.Instance.ZoomAsync(0.15m, 25m, 35m);
            await selection.Instance.ChangeAsync(1m, 2m, 100m, 80m, 1.25m);
            await selection.Instance.ChangeAsync(3m, 4m);
            await selection.Instance.ResetAsync();
            await selection.Instance.ClearAsync();
            await selection.Instance.RenderAsync();
            using CroppedCanvasReceiver receiver = await selection.Instance.GetCanvasInBackgroundAsync(options);
            CroppedCanvas croppedCanvas = await receiver.GetCroppedCanvasAsync();
            string objectUrl = await selection.Instance.GetCanvasObjectUrlAsync(options);
            await selection.Instance.HandleChangeAsync(new JSEventData<CropperSelectionChangeEvent>());

            // Re-render without OnChange to cover empty subscription branch
            selection.ReRender(p => p.Add(s => s.OnChange, default(EventCallback<JSEventData<CropperSelectionChangeEvent>>)));

            // assert
            changeReceived.Should().BeTrue();
            croppedCanvas.JSRuntimeObjectRef.Should().BeSameAs(mockCanvasRef.Object);
            objectUrl.Should().Be("blob:https://localhost/selection-1");
            _mockInterop.Verify(i => i.SelectionElementCenterAsync(selection.Instance.ElementReference, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.SelectionElementMoveAsync(selection.Instance.ElementReference, 10m, 20m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.SelectionElementMoveToAsync(selection.Instance.ElementReference, 30m, 40m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.SelectionElementMoveToAsync(selection.Instance.ElementReference, 35m, null, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.SelectionElementResizeAsync(selection.Instance.ElementReference, CropperAction.ResizeNorthEast, 5m, -5m, 1m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.SelectionElementZoomAsync(selection.Instance.ElementReference, 0.15m, 25m, 35m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.SelectionElementChangeAsync(selection.Instance.ElementReference, 1m, 2m, 100m, 80m, 1.25m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.SelectionElementChangeAsync(selection.Instance.ElementReference, 3m, 4m, null, null, null, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.SelectionElementResetAsync(selection.Instance.ElementReference, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.SelectionElementClearAsync(selection.Instance.ElementReference, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.SelectionElementRenderAsync(selection.Instance.ElementReference, It.IsAny<CancellationToken>()), Times.Once());
        }

        [Fact]
        public async Task Invoke_CropperShade_Commands()
        {
            // arrange
            IRenderedComponent<CropperShade> shade = _testContext.GetIRenderedComponent<CropperShade>();

            // act
            await shade.Instance.ChangeAsync(10m, 20m, 120m, 90m);
            await shade.Instance.ResetAsync();
            await shade.Instance.RenderAsync();

            // assert
            _mockInterop.Verify(i => i.ShadeElementChangeAsync(shade.Instance.ElementReference, 10m, 20m, 120m, 90m, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ShadeElementResetAsync(shade.Instance.ElementReference, It.IsAny<CancellationToken>()), Times.Once());
            _mockInterop.Verify(i => i.ShadeElementRenderAsync(shade.Instance.ElementReference, It.IsAny<CancellationToken>()), Times.Once());
        }

        [Fact]
        public async Task Cache_Attributes_And_Gate_Event_Sync_Behind_Dirty_Flag()
        {
            // arrange
            Dictionary<string, object> inputAttributes = new() { { "data-cached", "1" } };
            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>(p => p
                .Add(c => c.InputAttributes, inputAttributes)
                .Add(c => c.OnActionStart, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => { })));

            // act: re-render via StateHasChanged without parameter changes (dirty flag stays false),
            // then re-render with the same attribute reference, then clear attributes back to null.
            await canvas.InvokeAsync(() => canvas.Render());
            canvas.ReRender(p => p
                .Add(c => c.InputAttributes, inputAttributes)
                .Add(c => c.OnActionStart, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => { })));
            canvas.ReRender(p => p
                .Add(c => c.InputAttributes, (IReadOnlyDictionary<string, object>?)null)
                .Add(c => c.OnActionStart, default(EventCallback<JSEventData<CropperCanvasActionEvent>>)));

            // assert
            canvas.MarkupMatches("<cropper-canvas></cropper-canvas>");
            _mockInterop.Verify(
                i => i.SubscribeElementEventAsync(
                    canvas.Instance.ElementReference,
                    CropperDomEvents.ActionStart,
                    It.IsAny<DotNetObjectReference<CropperElementBase>>(),
                    nameof(CropperCanvas.HandleActionStartAsync),
                    It.IsAny<CancellationToken>()),
                Times.Once());
            _mockInterop.Verify(
                i => i.UnsubscribeElementEventsAsync(canvas.Instance.ElementReference, CropperDomEvents.ActionStart, It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Subscribe_Only_Single_CropperCanvas_ActionEnd_Event_And_Handle_Null_Options_And_Precanceled_Receiver()
        {
            // arrange
            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>(p => p
                .Add(c => c.OnActionEnd, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => { })));

            IRenderedComponent<CropperComponent> cropper = _testContext.GetIRenderedComponent<CropperComponent>(p => p
                .Add(c => c.Src, "image.png")
                .Add(c => c.Options, null!));

            using CancellationTokenSource canceledCts = new();
            canceledCts.Cancel();

            // act
            await cropper.Instance.InitCropperAsync();
            using ImageReceiver receiver = await ImageReceiver.InvokeWithReceiverAsync(
                _ => ValueTask.CompletedTask,
                canceledCts.Token);

            // assert
            receiver.IsCanceled.Should().BeTrue();
            _mockInterop.Verify(
                i => i.SubscribeElementEventAsync(
                    canvas.Instance.ElementReference,
                    CropperDomEvents.ActionEnd,
                    It.IsAny<DotNetObjectReference<CropperElementBase>>(),
                    nameof(CropperCanvas.HandleActionEndAsync),
                    It.IsAny<CancellationToken>()),
                Times.Once());
            _mockInterop.Verify(
                i => i.InitCropperAsync(
                    cropper.Instance.CropperComponentId,
                    It.IsAny<ElementReference>(),
                    It.Is<Options>(o => o != null),
                    It.IsAny<DotNetObjectReference<Base.ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Unsubscribe_Element_Event_When_Disposed_During_SubscribeElementEventAsync()
        {
            // arrange
            TaskCompletionSource subscribeGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource unsubscribeCalled = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _mockInterop
                .Setup(i => i.SubscribeElementEventAsync(
                    It.IsAny<ElementReference>(),
                    CropperDomEvents.ActionStart,
                    It.IsAny<DotNetObjectReference<CropperElementBase>>(),
                    nameof(CropperCanvas.HandleActionStartAsync),
                    It.IsAny<CancellationToken>()))
                .Returns(() => new ValueTask(subscribeGate.Task));
            _mockInterop
                .Setup(i => i.UnsubscribeElementEventsAsync(
                    It.IsAny<ElementReference>(),
                    CropperDomEvents.ActionStart,
                    It.IsAny<CancellationToken>()))
                .Callback(() => unsubscribeCalled.TrySetResult())
                .Returns(ValueTask.CompletedTask);

            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>(p => p
                .Add(c => c.OnActionStart, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => { })));

            // act: dispose while SubscribeElementEventAsync is in-flight, then complete subscribe
            await canvas.Instance.DisposeAsync();
            subscribeGate.SetResult();
            await unsubscribeCalled.Task.WaitAsync(TimeSpan.FromSeconds(5));

            // assert: post-subscribe disposal guard unsubscribes the newly attached DOM listener
            _mockInterop.Verify(
                i => i.UnsubscribeElementEventsAsync(
                    canvas.Instance.ElementReference,
                    CropperDomEvents.ActionStart,
                    It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Ignore_JSInvokable_Events_After_DisposeAsync_On_Standalone_Elements()
        {
            // arrange
            int invokedCount = 0;
            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>(p => p
                .Add(c => c.OnActionStart, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => invokedCount++))
                .Add(c => c.OnActionMove, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => invokedCount++))
                .Add(c => c.OnAction, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => invokedCount++))
                .Add(c => c.OnActionEnd, EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => invokedCount++)));
            IRenderedComponent<CropperImage> image = _testContext.GetIRenderedComponent<CropperImage>(p => p
                .Add(i => i.OnTransform, EventCallback.Factory.Create<JSEventData<CropperImageTransformEvent>>(this, _ => invokedCount++))
                .Add(i => i.OnChange, EventCallback.Factory.Create<JSEventData<CropperSelectionChangeEvent>>(this, _ => invokedCount++)));
            IRenderedComponent<CropperSelection> selection = _testContext.GetIRenderedComponent<CropperSelection>(p => p
                .Add(s => s.OnChange, EventCallback.Factory.Create<JSEventData<CropperSelectionChangeEvent>>(this, _ => invokedCount++)));

            await canvas.Instance.DisposeAsync();
            await image.Instance.DisposeAsync();
            await selection.Instance.DisposeAsync();

            // act
            JSEventData<CropperCanvasActionEvent> canvasEvent = new();
            await canvas.Instance.HandleActionStartAsync(canvasEvent);
            await canvas.Instance.HandleActionMoveAsync(canvasEvent);
            await canvas.Instance.HandleActionAsync(canvasEvent);
            await canvas.Instance.HandleActionEndAsync(canvasEvent);
            await image.Instance.HandleTransformAsync(new JSEventData<CropperImageTransformEvent>());
            await image.Instance.HandleChangeAsync(new JSEventData<CropperSelectionChangeEvent>());
            await selection.Instance.HandleChangeAsync(new JSEventData<CropperSelectionChangeEvent>());

            // assert
            invokedCount.Should().Be(0);
        }

        [Fact]
        public async Task Not_Mark_Event_Subscribed_When_SubscribeElementEventAsync_Disconnects()
        {
            // arrange
            _mockInterop
                .SetupSequence(i => i.SubscribeElementEventAsync(
                    It.IsAny<ElementReference>(),
                    CropperDomEvents.ActionStart,
                    It.IsAny<DotNetObjectReference<CropperElementBase>>(),
                    nameof(CropperCanvas.HandleActionStartAsync),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new JSDisconnectedException("Circuit disconnected"))
                .Returns(ValueTask.CompletedTask);

            EventCallback<JSEventData<CropperCanvasActionEvent>> handler =
                EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => { });

            // act: initial subscribe disconnects, so next re-render must retry and succeed
            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>(p => p
                .Add(c => c.OnActionStart, handler));
            canvas.ReRender(p => p.Add(c => c.OnActionStart, handler));
            await canvas.Instance.DisposeAsync();

            // assert
            _mockInterop.Verify(
                i => i.SubscribeElementEventAsync(
                    canvas.Instance.ElementReference,
                    CropperDomEvents.ActionStart,
                    It.IsAny<DotNetObjectReference<CropperElementBase>>(),
                    nameof(CropperCanvas.HandleActionStartAsync),
                    It.IsAny<CancellationToken>()),
                Times.Exactly(2));
            _mockInterop.Verify(
                i => i.UnsubscribeElementEventsAsync(
                    canvas.Instance.ElementReference,
                    null,
                    It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Validate_CropperImage_Transform_And_SetTransform_Arguments()
        {
            // arrange
            IRenderedComponent<CropperImage> image = _testContext.GetIRenderedComponent<CropperImage>();

            // act & assert
            await FluentActions.Awaiting(() => image.Instance.TransformAsync(double.NaN, 0d, 0d, 1d, 0d, 0d).AsTask())
                .Should().ThrowAsync<ArgumentException>();
            await FluentActions.Awaiting(() => image.Instance.SetTransformAsync(null!).AsTask())
                .Should().ThrowAsync<ArgumentNullException>().WithParameterName("matrix");
            await FluentActions.Awaiting(() => image.Instance.SetTransformAsync(new double[] { 1d, 0d }).AsTask())
                .Should().ThrowAsync<ArgumentException>().WithParameterName("matrix");
            await FluentActions.Awaiting(() => image.Instance.SetTransformAsync(new double[] { 1d, 0d, 0d, 1d, 0d, double.PositiveInfinity }).AsTask())
                .Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public async Task Unsubscribe_Stale_Event_Even_When_Replacement_Subscription_Fails()
        {
            // arrange: start with ActionStart subscribed; swap to ActionMove (fails) + ActionEnd (succeeds)
            _mockInterop
                .Setup(i => i.SubscribeElementEventAsync(
                    It.IsAny<ElementReference>(),
                    CropperDomEvents.ActionMove,
                    It.IsAny<DotNetObjectReference<CropperElementBase>>(),
                    nameof(CropperCanvas.HandleActionMoveAsync),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new TaskCanceledException("Transient cancel"));

            EventCallback<JSEventData<CropperCanvasActionEvent>> handler =
                EventCallback.Factory.Create<JSEventData<CropperCanvasActionEvent>>(this, _ => { });

            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>(p => p
                .Add(c => c.OnActionStart, handler));

            // act
            canvas.ReRender(p => p
                .Add(c => c.OnActionStart, default(EventCallback<JSEventData<CropperCanvasActionEvent>>))
                .Add(c => c.OnActionMove, handler)
                .Add(c => c.OnActionEnd, handler));

            // assert: stale ActionStart must still be unsubscribed even though subscribed count equals desired count (2)
            _mockInterop.Verify(
                i => i.UnsubscribeElementEventsAsync(
                    canvas.Instance.ElementReference,
                    CropperDomEvents.ActionStart,
                    It.IsAny<CancellationToken>()),
                Times.Once());
            await canvas.Instance.DisposeAsync();
        }

        [Fact]
        public async Task Invoke_Standalone_Canvas_And_Selection_Data_And_Bytes_Exports()
        {
            // arrange
            GetCroppedCanvasOptions options = new() { Width = 128m, Height = 128m };
            byte[] expectedCanvasBytes = { 1, 2, 3, 4 };
            byte[] expectedSelectionBytes = { 5, 6, 7, 8 };

            _mockInterop
                .Setup(i => i.CanvasElementToDataInBackgroundAsync(
                    It.IsAny<ElementReference>(),
                    options,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    "image/webp",
                    0.85f,
                    It.IsAny<CancellationToken>(),
                    4096))
                .Returns<ElementReference, GetCroppedCanvasOptions?, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, _, receiverRef, _, _, _, _) =>
                    {
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(expectedCanvasBytes);
                    });

            _mockInterop
                .Setup(i => i.SelectionElementToDataInBackgroundAsync(
                    It.IsAny<ElementReference>(),
                    options,
                    It.IsAny<DotNetObjectReference<ImageReceiver>>(),
                    "image/png",
                    1f,
                    It.IsAny<CancellationToken>(),
                    null))
                .Returns<ElementReference, GetCroppedCanvasOptions?, DotNetObjectReference<ImageReceiver>, string, float, CancellationToken, int?>(
                    async (_, _, receiverRef, _, _, _, _) =>
                    {
                        await receiverRef.Value.CompleteImageTransferWithChunkAsync(expectedSelectionBytes);
                    });

            IRenderedComponent<CropperCanvas> canvas = _testContext.GetIRenderedComponent<CropperCanvas>();
            IRenderedComponent<CropperSelection> selection = _testContext.GetIRenderedComponent<CropperSelection>();

            // act
            byte[] canvasBytes = await canvas.Instance.GetCanvasBytesAsync(
                options,
                type: "image/webp",
                quality: 0.85f,
                maximumReceiveChunkSize: 4096);
            byte[] selectionBytes = await selection.Instance.GetCanvasBytesAsync(options);

            // assert
            canvasBytes.Should().Equal(expectedCanvasBytes);
            selectionBytes.Should().Equal(expectedSelectionBytes);

            await FluentActions.Awaiting(() => canvas.Instance.GetCanvasDataInBackgroundAsync(quality: -0.1f).AsTask())
                .Should().ThrowAsync<ArgumentException>().WithParameterName("quality");
            await FluentActions.Awaiting(() => canvas.Instance.GetCanvasDataInBackgroundAsync(maximumReceiveChunkSize: 0).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
            await FluentActions.Awaiting(() => selection.Instance.GetCanvasDataInBackgroundAsync(quality: 1.5f).AsTask())
                .Should().ThrowAsync<ArgumentException>().WithParameterName("quality");
            await FluentActions.Awaiting(() => selection.Instance.GetCanvasDataInBackgroundAsync(maximumReceiveChunkSize: 0).AsTask())
                .Should().ThrowAsync<ArgumentOutOfRangeException>().WithParameterName("maximumReceiveChunkSize");
        }
    }
}
