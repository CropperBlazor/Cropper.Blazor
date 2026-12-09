using System;
using System.Threading.Tasks;
using Cropper.Blazor.Models;
using FluentAssertions;
using Microsoft.JSInterop;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Models
{
    public class CroppedCanvas_Should
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Verify_Dispose(bool hasReference)
        {
            // arrange
            Mock<IJSObjectReference> mockJsObjectReference = new();
            IJSObjectReference? jsObjectReference = hasReference ? mockJsObjectReference.Object : null;
            Times expectedTimes = hasReference ? Times.Once() : Times.Never();

            CroppedCanvas croppedCanvas = new(jsObjectReference!);

            // act
            croppedCanvas.Dispose();
            croppedCanvas.Dispose();

            // assert
            mockJsObjectReference.Verify(c => c.DisposeAsync(), expectedTimes);
        }

        [Fact]
        public async Task Verify_DisposeAsync_Is_Idempotent_And_Ignores_Teardown_Exceptions()
        {
            // arrange
            Mock<IJSObjectReference> mockDisconnected = new();
            mockDisconnected.Setup(c => c.DisposeAsync()).ThrowsAsync(new JSDisconnectedException("Disconnected"));

            Mock<IJSObjectReference> mockCanceled = new();
            mockCanceled.Setup(c => c.DisposeAsync()).ThrowsAsync(new TaskCanceledException("Canceled"));

            Mock<IJSObjectReference> mockDisposed = new();
            mockDisposed.Setup(c => c.DisposeAsync()).ThrowsAsync(new ObjectDisposedException("Canvas"));

            CroppedCanvas disconnectedCanvas = new(mockDisconnected.Object);
            CroppedCanvas canceledCanvas = new(mockCanceled.Object);
            CroppedCanvas disposedCanvas = new(mockDisposed.Object);

            // act & assert
            Func<Task> actDisconnected = async () =>
            {
                await disconnectedCanvas.DisposeAsync();
                await disconnectedCanvas.DisposeAsync();
            };
            Func<Task> actCanceled = async () => await canceledCanvas.DisposeAsync();
            Func<Task> actDisposed = async () => await disposedCanvas.DisposeAsync();

            await actDisconnected.Should().NotThrowAsync();
            await actCanceled.Should().NotThrowAsync();
            await actDisposed.Should().NotThrowAsync();

            mockDisconnected.Verify(c => c.DisposeAsync(), Times.Once());
            mockCanceled.Verify(c => c.DisposeAsync(), Times.Once());
            mockDisposed.Verify(c => c.DisposeAsync(), Times.Once());
        }

        [Fact]
        public void Dispose_Should_Observe_Faulted_Disposal_Safely()
        {
            // arrange
            Mock<IJSObjectReference> mockFaulting = new();
            mockFaulting.Setup(c => c.DisposeAsync()).ThrowsAsync(new JSException("Dispose failure"));
            CroppedCanvas croppedCanvas = new(mockFaulting.Object);

            // act
            Action act = () => croppedCanvas.Dispose();

            // assert
            act.Should().NotThrow();
            mockFaulting.Verify(c => c.DisposeAsync(), Times.Once());
        }
    }
}
