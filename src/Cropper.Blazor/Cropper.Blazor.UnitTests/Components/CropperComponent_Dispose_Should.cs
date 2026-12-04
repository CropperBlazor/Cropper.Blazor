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
        public void Should_Dispose_CropperComponent_After_Render()
        {
            // arrange
            CancellationToken cancellationToken = new();

            // act
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();
            cropperComponent.Instance.Dispose();

            // assert
            Guid cropperComponentId = GetCropperId(cropperComponent);
            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            _mockCropperJsInterop.Verify(c => c.DisposeAsync(), Times.Never());
            _mockCropperJsInterop.Verify(c => c.DestroyAsync(cropperComponentId, cancellationToken), Times.Once());
            _mockCropperJsInterop.VerifyNoOtherCalls();
        }

        [Fact]
        public void Should_Dispose_CropperComponent_When_BlazorServer_And_Prerender()
        {
            // arrange
            CancellationToken cancellationToken = new();
            _mockCropperJsInterop.Setup(c => c.IsBlazorServer).Returns(true);

            // act
            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();
            SetIsRendered(cropperComponent, false);
            cropperComponent.Instance.Dispose();

            // assert
            _mockCropperJsInterop.Verify(c => c.IsBlazorServer, Times.Once());
            _mockCropperJsInterop.Verify(c => c.TryLoadModuleAsync(cancellationToken), Times.Once());
            _mockCropperJsInterop.Verify(c => c.DisposeAsync(), Times.Never());
            _mockCropperJsInterop.VerifyNoOtherCalls();
        }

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
        public async Task DisposeAsync_Should_Ignore_JSDisconnectedException_And_TaskCanceledException()
        {
            // arrange
            _mockCropperJsInterop
                .SetupSequence(c => c.DestroyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ThrowsAsync(new JSDisconnectedException("Circuit disconnected"))
                .ThrowsAsync(new TaskCanceledException("Circuit canceled"));

            IRenderedComponent<CropperComponent> cropperComponent = RenderCropper();

            // act & assert
            Func<Task> actDisconnected = async () => await cropperComponent.Instance.DisposeAsync();
            Func<Task> actCanceled = async () => await cropperComponent.Instance.DisposeAsync();

            await actDisconnected.Should().NotThrowAsync();
            await actCanceled.Should().NotThrowAsync();
        }
    }
}
