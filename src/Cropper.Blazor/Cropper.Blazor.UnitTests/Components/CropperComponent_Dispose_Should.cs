using System;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Cropper.Blazor.Components;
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
    }
}
