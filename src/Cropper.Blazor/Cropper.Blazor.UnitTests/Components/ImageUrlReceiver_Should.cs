using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using FluentAssertions;
using Xunit;

namespace Cropper.Blazor.UnitTests.Components
{
    public class ImageUrlReceiver_Should
    {
        [Fact]
        public async Task ReceiveImageUrlAsync_Should_StoreUrl_InvokeCallback_And_RunCompleted()
        {
            // arrange
            string? receivedUrl = null;
            bool completedCalled = false;
            CancellationToken expectedToken = new CancellationTokenSource().Token;
            ImageUrlReceiver receiver = new(
                (url, ct) =>
                {
                    receivedUrl = url;
                    ct.Should().Be(expectedToken);
                    return Task.CompletedTask;
                },
                expectedToken,
                onCompleted: () => completedCalled = true);

            // act
            await receiver.ReceiveImageUrlAsync("blob:https://localhost/1234");

            // assert
            receiver.ObjectUrl.Should().Be("blob:https://localhost/1234");
            receivedUrl.Should().Be("blob:https://localhost/1234");
            completedCalled.Should().BeTrue();
        }

        [Fact]
        public async Task ReceiveImageUrlErrorAsync_Should_StoreError_InvokeErrorCallback_And_RunCompleted()
        {
            // arrange
            string? receivedError = null;
            bool completedCalled = false;
            ImageUrlReceiver receiver = new(
                (_, _) => Task.CompletedTask,
                onError: (err, _) =>
                {
                    receivedError = err;
                    return Task.CompletedTask;
                },
                onCompleted: () => completedCalled = true);

            // act
            await receiver.ReceiveImageUrlErrorAsync("Stream failed");

            // assert
            receiver.ErrorMessage.Should().Be("Stream failed");
            receivedError.Should().Be("Stream failed");
            completedCalled.Should().BeTrue();
        }
    }
}

