using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Exceptions;
using FluentAssertions;
using Microsoft.JSInterop;
using Xunit;

namespace Cropper.Blazor.UnitTests.Components
{
    public class ImageReceiver_Should
    {
        [Theory]
        [InlineData(nameof(ImageReceiver.CompleteImageTransfer))]
        [InlineData(nameof(ImageReceiver.HandleImageProcessingError))]
        [InlineData(nameof(ImageReceiver.ReceiveImageChunkAsync))]
        public void Verify_Method_To_Be_Invokable_From_JS<T>(string methodName)
        {
            // act
            MethodInfo? methodInfo = typeof(ImageReceiver)
                .GetMethod(methodName);

            JSInvokableAttribute attribute = methodInfo!
                .GetCustomAttribute<JSInvokableAttribute>();

            // assert
            attribute.Should().NotBeNull();
        }

        [Fact]
        public async Task ReceiveImageChunkAsync_Should_Write_Chunks_To_Stream()
        {
            // arrange
            var receiver = new ImageReceiver();
            var testChunk1 = new byte[] { 1, 2, 3 };
            var testChunk2 = new byte[] { 4, 5 };

            // act
            await receiver.ReceiveImageChunkAsync(testChunk1);
            await receiver.ReceiveImageChunkAsync(testChunk2);
            receiver.CompleteImageTransfer();

            var resultStream = await receiver.GetImageChunkStreamAsync();

            // assert
            resultStream.ToArray().Should().BeEquivalentTo(testChunk1.Concat(testChunk2));
        }

        [Fact]
        public async Task HandleImageProcessingError_Should_Throw_ImageProcessingException()
        {
            // arrange
            var receiver = new ImageReceiver();
            string errorMessage = "Simulated JS error";

            // act
            receiver.HandleImageProcessingError(errorMessage);

            // assert
            var ex = await Assert.ThrowsAsync<ImageProcessingException>(() =>
                receiver.GetImageChunkStreamAsync());

            ex.Message.Should().BeEquivalentTo(errorMessage);
        }

        [Fact]
        public async Task CompleteImageTransfer_Should_Complete_Stream()
        {
            // arrange
            var receiver = new ImageReceiver();
            var chunk = new byte[] { 9, 9, 9 };

            // act
            await receiver.ReceiveImageChunkAsync(chunk);
            receiver.CompleteImageTransfer();

            var chunks = new List<byte[]>();
            await foreach (var receivedChunk in receiver.GetImageStreamAsync())
            {
                chunks.Add(receivedChunk);
            }

            // assert
            chunks
                .Should()
                .ContainSingle()
                .Which
                .Should()
                .BeEquivalentTo(chunk);
        }

        [Fact]
        public void CompleteImageTransfer_Should_Be_Idempotent()
        {
            // arrange
            var receiver = new ImageReceiver();

            // act
            receiver.CompleteImageTransfer();
            receiver.CompleteImageTransfer();

            // assert
            receiver.ImageProcessingException.Should().BeNull();
        }

        [Fact]
        public async Task GetImageChunkStreamAsync_Should_Reset_Position_To_Zero_And_Skip_Empty_Chunks()
        {
            // arrange
            var receiver = new ImageReceiver();
            byte[] payload = new byte[] { 10, 20, 30, 40 };

            // act
            await receiver.ReceiveImageChunkAsync(Array.Empty<byte>());
            await receiver.ReceiveImageChunkAsync(null!);
            await receiver.ReceiveImageChunkAsync(payload);
            receiver.CompleteImageTransfer();

            using MemoryStream resultStream = await receiver.GetImageChunkStreamAsync();
            byte[] readViaStream = new byte[payload.Length];
            int bytesRead = await resultStream.ReadAsync(readViaStream, 0, readViaStream.Length);

            // assert
            bytesRead.Should().Be(payload.Length);
            readViaStream.Should().Equal(payload);
        }

        [Fact]
        public async Task GetImageChunkStreamAsync_Should_Throw_OperationCanceledException_When_Canceled()
        {
            // arrange
            var receiver = new ImageReceiver();
            using CancellationTokenSource cts = new();
            await receiver.ReceiveImageChunkAsync(new byte[] { 1, 2, 3 });
            cts.Cancel();

            // act & assert
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                receiver.GetImageChunkStreamAsync(cts.Token));
        }

        [Fact]
        public async Task GetImageChunkStreamAsync_Should_Reassemble_MultiMegabyte_SmartChunked_Payload_Efficiently()
        {
            // arrange - simulate a 10 MB image delivered in 7,679-byte SignalR-safe chunks
            const int totalSize = 10 * 1024 * 1024;
            const int chunkSize = 7679;
            byte[] expected = new byte[totalSize];
            for (int i = 0; i < totalSize; i++)
            {
                expected[i] = (byte)(i & 0xFF);
            }

            var receiver = new ImageReceiver();
            Stopwatch stopwatch = Stopwatch.StartNew();

            // act
            for (int offset = 0; offset < totalSize; offset += chunkSize)
            {
                int count = Math.Min(chunkSize, totalSize - offset);
                byte[] chunk = new byte[count];
                Buffer.BlockCopy(expected, offset, chunk, 0, count);
                await receiver.ReceiveImageChunkAsync(chunk);
            }
            receiver.CompleteImageTransfer();

            using MemoryStream stream = await receiver.GetImageChunkStreamAsync();
            stopwatch.Stop();

            // assert
            stream.Position.Should().Be(0);
            stream.Length.Should().Be(totalSize);
            stream.ToArray().AsSpan().SequenceEqual(expected).Should().BeTrue();
            stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(5));
        }
    }
}
