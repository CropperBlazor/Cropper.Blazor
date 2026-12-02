using System;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Models;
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
        public void Verify_Method_To_Be_Invokable_From_JS<T>(string methodName)
        {
            // act
            MethodInfo? methodInfo = typeof(CroppedCanvasReceiver)
                .GetMethod(methodName);

            JSInvokableAttribute? attribute = methodInfo!
                .GetCustomAttribute<JSInvokableAttribute>();

            // assert
            attribute.Should().NotBeNull();
        }

        [Fact]
        public async Task ReceiveCanvasReference_Should_Set_CroppedCanvas_Property()
        {
            // arrange
            Mock<IJSObjectReference> mockJsRef = new Mock<IJSObjectReference>();
            TaskCompletionSource<CroppedCanvas> tcs = new TaskCompletionSource<CroppedCanvas>();
            CancellationToken cancellationToken = new CancellationToken();

            var receiver = new CroppedCanvasReceiver(
                (canvas, token) =>
                {
                    tcs.TrySetResult(canvas);
                    cancellationToken.Should().BeEquivalentTo(token);

                    return Task.CompletedTask;
                },
                cancellationToken);

            // act
            await receiver.ReceiveCanvasReference(mockJsRef.Object);

            // assert
            var completedCroppedCanvasTask = await tcs.Task;

            receiver.CroppedCanvas!.JSRuntimeObjectRef.Should().BeSameAs(mockJsRef.Object);
            completedCroppedCanvasTask.Should().BeSameAs(receiver.CroppedCanvas);
        }

        [Fact]
        public async Task ReceiveCanvasReference_Should_Pass_Filled_JSObjectReference_To_Callback()
        {
            // arrange
            Mock<IJSObjectReference> mockJsRef = new Mock<IJSObjectReference>();
            CroppedCanvas? receivedCanvas = null;

            var receiver = new CroppedCanvasReceiver(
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
            Mock<IJSObjectReference> mockJsRef = new Mock<IJSObjectReference>();
            var receiver = new CroppedCanvasReceiver(null!, CancellationToken.None);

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
            CroppedCanvasReceiver receiver = new();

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
            CroppedCanvasReceiver receiver = new();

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
            CroppedCanvasReceiver receiver = new();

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
            mockJsRef.Setup(r => r.DisposeAsync()).Returns(ValueTask.FromException(ex));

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
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => receiver.GetCroppedCanvasAsync(cts.Token));
            receiver.IsCanceled.Should().BeTrue();

            await receiver.ReceiveCanvasReference(mockJsRef.Object);
            mockJsRef.Verify(r => r.DisposeAsync(), Times.Once);
        }
    }
}
