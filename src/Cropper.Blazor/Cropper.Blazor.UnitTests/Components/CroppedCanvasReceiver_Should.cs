using System;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Microsoft.JSInterop;
using Moq;
using Xunit;

namespace Cropper.Blazor.UnitTests.Components
{
    public class CroppedCanvasReceiver_Should
    {
        [Theory]
        [InlineData(nameof(CroppedCanvasReceiver.ReceiveCanvasReference))]
        [InlineData(nameof(CroppedCanvasReceiver.HandleCanvasProcessingError))]
        public void Verify_Method_To_Be_Invokable_From_JS(string methodName)
        {
            JsInvokableAssertions.AssertJsInvokable(typeof(CroppedCanvasReceiver), methodName);
        }

        [Fact]
        public async Task ReceiveCanvasReference_Should_Set_CroppedCanvas_Property()
        {
            // arrange
            Mock<IJSObjectReference> mockJsRef = new();
            TaskCompletionSource<CroppedCanvas> tcs = new();
            CancellationToken cancellationToken = new();

            using CroppedCanvasReceiver receiver = new(
                (canvas, token) =>
                {
                    tcs.TrySetResult(canvas);
                    token.Should().BeEquivalentTo(cancellationToken);
                    return Task.CompletedTask;
                },
                cancellationToken);

            // act
            await receiver.ReceiveCanvasReference(mockJsRef.Object);

            // assert
            CroppedCanvas completedCanvas = await tcs.Task;
            receiver.CroppedCanvas!.JSRuntimeObjectRef.Should().BeSameAs(mockJsRef.Object);
            completedCanvas.Should().BeSameAs(receiver.CroppedCanvas);
        }

        [Fact]
        public async Task ReceiveCanvasReference_Should_Pass_Filled_JSObjectReference_To_Callback()
        {
            // arrange
            Mock<IJSObjectReference> mockJsRef = new();
            CroppedCanvas? receivedCanvas = null;

            using CroppedCanvasReceiver receiver = new(
                (canvas, _) =>
                {
                    receivedCanvas = canvas;
                    return Task.CompletedTask;
                },
                CancellationToken.None);

            // act
            await receiver.ReceiveCanvasReference(mockJsRef.Object);

            // assert
            receivedCanvas.Should().NotBeNull();
            receivedCanvas!.JSRuntimeObjectRef.Should().BeSameAs(mockJsRef.Object);
            receiver.CroppedCanvas!.JSRuntimeObjectRef.Should().BeSameAs(mockJsRef.Object);
        }

        [Fact]
        public async Task ReceiveCanvasReference_Should_Handle_Null_Callback_Gracefully()
        {
            // arrange
            Mock<IJSObjectReference> mockJsRef = new();
            using CroppedCanvasReceiver receiver = new(null!, CancellationToken.None);

            // act
            await receiver.ReceiveCanvasReference(mockJsRef.Object);

            // assert
            receiver.CroppedCanvas.Should().NotBeNull();
            receiver.CroppedCanvas!.JSRuntimeObjectRef.Should().BeSameAs(mockJsRef.Object);
        }

        [Fact]
        public async Task GetCroppedCanvasAsync_Should_Resolve_Pull_Based_Receiver()
        {
            // arrange
            Mock<IJSObjectReference> mockJsRef = new();
            using CroppedCanvasReceiver receiver = new();

            // act
            await receiver.ReceiveCanvasReference(mockJsRef.Object);
            CroppedCanvas result = await receiver.GetCroppedCanvasAsync();

            // assert
            result.JSRuntimeObjectRef.Should().BeSameAs(mockJsRef.Object);
            receiver.ImageProcessingException.Should().BeNull();
        }

        [Fact]
        public async Task HandleCanvasProcessingError_Should_Fault_GetCroppedCanvasAsync_With_ImageProcessingException()
        {
            // arrange
            using CroppedCanvasReceiver receiver = new();

            // act
            await receiver.HandleCanvasProcessingError("Canvas creation failed");
            Func<Task> act = async () => await receiver.GetCroppedCanvasAsync();

            // assert
            receiver.ImageProcessingException.Should().NotBeNull();
            receiver.ImageProcessingException!.Message.Should().Be("Canvas creation failed");
            await act.Should().ThrowAsync<ImageProcessingException>().WithMessage("Canvas creation failed");
        }

        [Fact]
        public async Task ReceiveCanvasReference_Should_Immediately_Dispose_Late_Arriving_JsRef_After_Cancel_Or_Dispose()
        {
            // arrange
            Mock<IJSObjectReference> mockJsRef = new();
            mockJsRef.Setup(r => r.DisposeAsync()).Returns(ValueTask.CompletedTask);
            using CroppedCanvasReceiver receiver = new();

            // act
            receiver.Cancel();
            receiver.Dispose();
            receiver.Dispose(); // idempotent
            await receiver.ReceiveCanvasReference(mockJsRef.Object);

            // assert
            receiver.IsCanceled.Should().BeTrue();
            receiver.CroppedCanvas.Should().BeNull();
            mockJsRef.Verify(r => r.DisposeAsync(), Times.Once);
        }

        [Theory]
        [InlineData(typeof(JSDisconnectedException))]
        [InlineData(typeof(ObjectDisposedException))]
        public async Task ReceiveCanvasReference_Should_Swallow_Disposal_Errors_For_Late_Arriving_JsRef(Type exceptionType)
        {
            // arrange
            Mock<IJSObjectReference> mockJsRef = new();
            Exception ex = exceptionType == typeof(JSDisconnectedException)
                ? new JSDisconnectedException("disconnected")
                : new ObjectDisposedException("jsRef");
            mockJsRef.Setup(r => r.DisposeAsync()).ThrowsAsync(ex);

            using CroppedCanvasReceiver receiver = new();
            receiver.Cancel();

            // act
            Func<Task> act = async () => await receiver.ReceiveCanvasReference(mockJsRef.Object);

            // assert
            await act.Should().NotThrowAsync();
            mockJsRef.Verify(r => r.DisposeAsync(), Times.Once);
        }

        [Fact]
        public async Task GetCroppedCanvasAsync_Should_Cancel_Receiver_And_Dispose_Late_JsRef_When_Token_Canceled()
        {
            // arrange
            Mock<IJSObjectReference> mockJsRef = new();
            mockJsRef.Setup(r => r.DisposeAsync()).Returns(ValueTask.CompletedTask);
            using CroppedCanvasReceiver receiver = new();
            using CancellationTokenSource cts = new();
            cts.Cancel();

            // act & assert
            Func<Task> act = async () => await receiver.GetCroppedCanvasAsync(cts.Token);
            await act.Should().ThrowAsync<OperationCanceledException>();
            receiver.IsCanceled.Should().BeTrue();

            await receiver.ReceiveCanvasReference(mockJsRef.Object);
            mockJsRef.Verify(r => r.DisposeAsync(), Times.Once);
        }

        [Fact]
        public void Internal_Constructor_Should_Register_Cancellation_Callback_When_Token_CanBeCanceled()
        {
            // arrange
            using CancellationTokenSource cts = new();
            bool completed = false;
            using CroppedCanvasReceiver receiver = new(
                onReceive: null,
                cts.Token,
                onCompleted: () => completed = true);

            // act
            cts.Cancel();

            // assert
            receiver.IsCanceled.Should().BeTrue();
            completed.Should().BeTrue();
        }
    }
}
