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

        [Fact]
        public async Task CopyToAsync_Should_Throw_ArgumentNullException_When_Destination_Is_Null()
        {
            // arrange
            var receiver = new ImageReceiver();

            // act & assert
            await Assert.ThrowsAsync<ArgumentNullException>(() => receiver.CopyToAsync(null!));
        }

        [Fact]
        public async Task CopyToAsync_Should_Throw_ImageProcessingException_When_Js_Reports_Error()
        {
            // arrange
            var receiver = new ImageReceiver();
            using MemoryStream destination = new();
            receiver.HandleImageProcessingError("Stream failed");

            // act & assert
            var ex = await Assert.ThrowsAsync<ImageProcessingException>(() => receiver.CopyToAsync(destination));
            ex.Message.Should().Be("Stream failed");
        }

        [Fact]
        public async Task CopyToAsync_Should_Stream_Large_Payload_Incrementally_Without_Intermediate_MemoryStream()
        {
            // arrange - stream 10 MB in 22,848-byte Base64-safe chunks into a non-buffering hash sink
            const int totalSize = 10 * 1024 * 1024;
            const int chunkSize = 22848;
            var receiver = new ImageReceiver();
            using var expectedHash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
            using var sink = new HashingSinkStream();

            byte[] chunkTemplate = new byte[chunkSize];
            for (int i = 0; i < chunkSize; i++)
            {
                chunkTemplate[i] = (byte)((i * 17 + 3) & 0xFF);
            }

            // act
            int remaining = totalSize;
            while (remaining > 0)
            {
                int current = Math.Min(chunkSize, remaining);
                byte[] chunk = current == chunkSize ? chunkTemplate : chunkTemplate.AsSpan(0, current).ToArray();
                expectedHash.AppendData(chunk);
                await receiver.ReceiveImageChunkAsync(chunk);
                remaining -= current;
            }
            receiver.CompleteImageTransfer();

            long totalWritten = await receiver.CopyToAsync(sink);

            // assert
            totalWritten.Should().Be(totalSize);
            sink.BytesWritten.Should().Be(totalSize);
            sink.GetHashHex().Should().Be(Convert.ToHexString(expectedHash.GetHashAndReset()));
        }

        private sealed class HashingSinkStream : Stream
        {
            private readonly System.Security.Cryptography.IncrementalHash _hash =
                System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);

            public long BytesWritten { get; private set; }

            public string GetHashHex() => Convert.ToHexString(_hash.GetHashAndReset());

            public override bool CanRead => false;
            public override bool CanSeek => false;
            public override bool CanWrite => true;
            public override long Length => BytesWritten;
            public override long Position { get => BytesWritten; set => throw new NotSupportedException(); }

            public override void Flush() { }
            public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count)
            {
                _hash.AppendData(buffer, offset, count);
                BytesWritten += count;
            }

            public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _hash.AppendData(buffer.Span);
                BytesWritten += buffer.Length;
                return ValueTask.CompletedTask;
            }

            public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                cancellationToken.ThrowIfCancellationRequested();
                _hash.AppendData(buffer, offset, count);
                BytesWritten += count;
                return Task.CompletedTask;
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    _hash.Dispose();
                }

                base.Dispose(disposing);
            }
        }
    }
}
