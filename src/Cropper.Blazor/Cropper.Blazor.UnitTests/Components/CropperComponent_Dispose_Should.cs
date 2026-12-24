using System;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Components;
using Cropper.Blazor.Events;
using Cropper.Blazor.Events.CropEndEvent;
using Cropper.Blazor.Events.CropEvent;
using Cropper.Blazor.Events.CropMoveEvent;
using Cropper.Blazor.Events.CropReadyEvent;
using Cropper.Blazor.Events.CropStartEvent;
using Cropper.Blazor.Events.ZoomEvent;
using FluentAssertions;
using Microsoft.JSInterop;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Components
{
    public class CropperComponent_Dispose_Should : CropperComponentTestBase
    {
        [Fact]
        public async Task Should_DisposeAsync_CropperComponent_After_Render()
        {
            // arrange
            CancellationToken cancellationToken = new();

            // act
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();
            await cropperComponent.Instance.DisposeAsync();

            // assert
            Guid cropperComponentId = GetCropperId(cropperComponent);
            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            _mockCropperJsInterop.Verify(c => c.DisposeAsync(), Times.Never());
            _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Once());
            _mockCropperJsInterop.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Should_DisposeAsync_Be_Idempotent()
        {
            // arrange
            CancellationToken cancellationToken = new();
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();
            Guid cropperComponentId = GetCropperId(cropperComponent);

            // act
            await cropperComponent.Instance.DisposeAsync();
            await cropperComponent.Instance.DisposeAsync();

            // assert
            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Once());
            _mockCropperJsInterop.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task Should_DisposeAsync_CropperComponent_When_BlazorServer_And_Prerender()
        {
            // arrange
            CancellationToken cancellationToken = new();
            _mockCropperJsInterop.Setup(c => c.IsBlazorServer).Returns(true);

            // act
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();
            SetIsRendered(cropperComponent, false);
            await cropperComponent.Instance.DisposeAsync();

            // assert
            _mockCropperJsInterop.Verify(c => c.IsBlazorServer, Times.Once());
            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            _mockCropperJsInterop.Verify(c => c.DisposeAsync(), Times.Never());
            _mockCropperJsInterop.VerifyNoOtherCalls();
        }

        [Fact]
        public async Task DisposeAsync_Should_Ignore_JSDisconnectedException_TaskCanceledException_And_ObjectDisposedException()
        {
            // arrange
            _mockCropperJsInterop
                .SetupSequence(c => c.DestroyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new JSDisconnectedException("Circuit disconnected"))
                .ThrowsAsync(new TaskCanceledException("Circuit canceled"))
                .ThrowsAsync(new ObjectDisposedException("Cropper"));

            IRenderedComponent<CropperComponent> disconnectedComponent = RenderCropper();
            IRenderedComponent<CropperComponent> canceledComponent = RenderCropper();
            IRenderedComponent<CropperComponent> disposedComponent = RenderCropper();

            // act & assert
            Func<Task> actDisconnected = async () => await disconnectedComponent.Instance.DisposeAsync();
            Func<Task> actCanceled = async () => await canceledComponent.Instance.DisposeAsync();
            Func<Task> actDisposed = async () => await disposedComponent.Instance.DisposeAsync();

            await actDisconnected.Should().NotThrowAsync();
            await actCanceled.Should().NotThrowAsync();
            await actDisposed.Should().NotThrowAsync();
        }

        [Fact]
        public async Task InitCropperAsync_Should_Ignore_Teardown_Exceptions()
        {
            // arrange
            _mockCropperJsInterop
                .SetupSequence(c => c.InitCropperAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Microsoft.AspNetCore.Components.ElementReference>(),
                    It.IsAny<Cropper.Blazor.Models.Options>(),
                    It.IsAny<DotNetObjectReference<Cropper.Blazor.Base.ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new JSDisconnectedException("Circuit disconnected"))
                .ThrowsAsync(new TaskCanceledException("Circuit canceled"))
                .ThrowsAsync(new ObjectDisposedException("Cropper"));

            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();

            // act & assert
            Func<Task> actInit = async () =>
            {
                await cropperComponent.Instance.InitCropperAsync();
                await cropperComponent.Instance.InitCropperAsync();
                await cropperComponent.Instance.InitCropperAsync();
            };

            await actInit.Should().NotThrowAsync();
        }

        [Fact]
        public async Task InitCropperAsync_Should_Destroy_Js_Instance_When_Disposed_During_Init()
        {
            // arrange
            TaskCompletionSource initGate = new(TaskCreationOptions.RunContinuationsAsynchronously);
            CropperState state = new();

            _mockCropperJsInterop
                .Setup(c => c.InitCropperAsync(
                    It.IsAny<Guid>(),
                    It.IsAny<Microsoft.AspNetCore.Components.ElementReference>(),
                    It.IsAny<Cropper.Blazor.Models.Options>(),
                    It.IsAny<DotNetObjectReference<Cropper.Blazor.Base.ICropperComponentBase>>(),
                    It.IsAny<CancellationToken>()))
                .Returns(() => new ValueTask(initGate.Task));

            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper(p => p
                .Add(c => c.CropperState, state));
            Guid cropperComponentId = GetCropperId(cropperComponent);

            // act: start InitCropperAsync, dispose while in-flight, then allow JS init to finish
            ValueTask initTask = cropperComponent.Instance.InitCropperAsync();
            await cropperComponent.Instance.DisposeAsync();
            initGate.SetResult();
            await initTask;

            // assert: post-init guard destroys the newly created JS instance and skips state notification
            state.CropperComponent.Should().BeNull();
            _mockCropperJsInterop.Verify(
                c => c.DestroyAsync(cropperComponentId, It.IsAny<CancellationToken>()),
                Times.Exactly(2));
        }

        [Fact]
        public async Task Should_DisposeAsync_Call_DestroyAsync_Even_When_IsErrorLoadImage_Is_True()
        {
            // arrange
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper(p => p
                .Add(c => c.IsErrorLoadImage, true));
            Guid cropperComponentId = GetCropperId(cropperComponent);

            // act
            await cropperComponent.Instance.DisposeAsync();

            // assert
            cropperComponent.Instance.GetCropperElementReference().Should().BeNull();
            _mockCropperJsInterop.Verify(
                c => c.DestroyAsync(cropperComponentId, It.IsAny<CancellationToken>()),
                Times.Once());
        }

        [Fact]
        public async Task Should_Clear_CropperState_On_DisposeAsync_Only_When_Component_Matches()
        {
            // arrange
            CropperState state = new();
            IRenderedComponent<CropperComponent> firstCropper = RenderCropper(p => p
                .Add(c => c.CropperState, state));
            IRenderedComponent<CropperComponent> secondCropper = RenderCropper(p => p
                .Add(c => c.CropperState, state));

            await state.NotifyCropperInitializedAsync(firstCropper.Instance);
            state.CropperComponent.Should().BeSameAs(firstCropper.Instance);

            // act: disposing a different component must not clear the active component reference
            await secondCropper.Instance.DisposeAsync();
            state.CropperComponent.Should().BeSameAs(firstCropper.Instance);

            // act: disposing the active component clears the state reference
            await firstCropper.Instance.DisposeAsync();

            // assert
            state.CropperComponent.Should().BeNull();
        }

        [Fact]
        public async Task Should_Ignore_JSInvokable_Events_After_DisposeAsync()
        {
            // arrange
            int invokedCount = 0;
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper(p => p
                .Add(c => c.OnReadyEvent, _ => invokedCount++)
                .Add(c => c.OnCropEvent, _ => invokedCount++)
                .Add(c => c.OnCropStartEvent, _ => invokedCount++)
                .Add(c => c.OnCropMoveEvent, _ => invokedCount++)
                .Add(c => c.OnCropEndEvent, _ => invokedCount++)
                .Add(c => c.OnZoomEvent, _ => invokedCount++));

            await cropperComponent.Instance.DisposeAsync();

            // act
            cropperComponent.Instance.IsReady(new JSEventData<CropReadyEvent>());
            cropperComponent.Instance.CropperIsCropped(new JSEventData<CropEvent>());
            cropperComponent.Instance.CropperIsStarted(new JSEventData<CropStartEvent>());
            cropperComponent.Instance.CropperIsMoved(new JSEventData<CropMoveEvent>());
            cropperComponent.Instance.CropperIsEnded(new JSEventData<CropEndEvent>());
            cropperComponent.Instance.CropperIsZoomed(new JSEventData<ZoomEvent>());

            // assert
            invokedCount.Should().Be(0);
        }
    }
}
