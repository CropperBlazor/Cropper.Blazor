using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Cropper.Blazor.Components;
using Cropper.Blazor.Exceptions;
using Cropper.Blazor.Testing;
using FluentAssertions;
using Xunit;

namespace Cropper.Blazor.UnitTests.Components
{
    public class ImageReceiver_Should
    {
        [Theory]
        [InlineData(nameof(ImageReceiver.CompleteImageTransfer))]
        [InlineData(nameof(ImageReceiver.CompleteImageTransferWithChunkAsync))]
        [InlineData(nameof(ImageReceiver.HandleImageProcessingError))]
        [InlineData(nameof(ImageReceiver.ReceiveImageChunkAsync))]
        public void Verify_Method_To_Be_Invokable_From_JS(string methodName)
        {
            JsInvokableAssertions.AssertJsInvokable(typeof(ImageReceiver), methodName);
        }

        [Fact]
        public void All_JsInvokable_Methods_In_Library_Should_Not_Return_ValueTask_For_DotNet6_Compatibility()
        {
            // arrange
            System.Reflection.Assembly libraryAssembly = typeof(ImageReceiver).Assembly;
            List<string> invalidMethods = new();

            // act
            foreach (Type type in libraryAssembly.GetTypes())
            {
                foreach (System.Reflection.MethodInfo method in type.GetMethods(
                    System.Reflection.BindingFlags.Public
                    | System.Reflection.BindingFlags.NonPublic
                    | System.Reflection.BindingFlags.Instance
                    | System.Reflection.BindingFlags.Static
                    | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    if (!Attribute.IsDefined(method, typeof(Microsoft.JSInterop.JSInvokableAttribute)))
                    {
                        continue;
                    }

                    Type returnType = method.ReturnType;
                    if (returnType == typeof(ValueTask)
                        || (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(ValueTask<>)))
                    {
                        invalidMethods.Add($"{type.FullName}.{method.Name} -> {returnType.Name}");
                    }
                }
            }

            // assert
            invalidMethods.Should().BeEmpty(
                ".NET 6.0 DotNetDispatcher does not await ValueTask or ValueTask<T> from [JSInvokable] methods.");
        }

        [Fact]
        public async Task ReceiveImageChunkAsync_Should_Write_Chunks_To_Stream()
        {
            // arrange
            using ImageReceiver receiver = new();
            byte[] testChunk1 = new byte[] { 1, 2, 3 };
            byte[] testChunk2 = new byte[] { 4, 5 };

            // act
            await receiver.ReceiveImageChunkAsync(testChunk1);
            await receiver.ReceiveImageChunkAsync(testChunk2);
            receiver.CompleteImageTransfer();

            using MemoryStream resultStream = await receiver.GetImageChunkStreamAsync();

            // assert
            resultStream.ToArray().Should().BeEquivalentTo(testChunk1.Concat(testChunk2));
        }

        [Fact]
        public async Task HandleImageProcessingError_Should_Throw_ImageProcessingException()
        {
            // arrange
            using ImageReceiver receiver = new();
            const string errorMessage = "Simulated JS error";

            // act
            receiver.HandleImageProcessingError(errorMessage);
            Func<Task> act = async () => await receiver.GetImageChunkStreamAsync();

            // assert
            await act.Should().ThrowAsync<ImageProcessingException>().WithMessage(errorMessage);
        }

        [Fact]
        public async Task CompleteImageTransfer_Should_Complete_Stream()
        {
            // arrange
            using ImageReceiver receiver = new();
            byte[] chunk = new byte[] { 9, 9, 9 };

            // act
            await receiver.ReceiveImageChunkAsync(chunk);
            receiver.CompleteImageTransfer();

            List<byte[]> chunks = new();
            await foreach (byte[] receivedChunk in receiver.GetImageStreamAsync())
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
            using ImageReceiver receiver = new();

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
            using ImageReceiver receiver = new();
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
            using ImageReceiver receiver = new();
            using CancellationTokenSource cts = new();
            await receiver.ReceiveImageChunkAsync(new byte[] { 1, 2, 3 });
            cts.Cancel();

            // act & assert
            Func<Task> act = async () => await receiver.GetImageChunkStreamAsync(cts.Token);
            await act.Should().ThrowAsync<OperationCanceledException>();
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

            using var receiver = new ImageReceiver();
            Stopwatch stopwatch = Stopwatch.StartNew();

            // act - stream producer concurrently with consumer to exercise bounded channel backpressure
            Task producerTask = Task.Run(async () =>
            {
                for (int offset = 0; offset < totalSize; offset += chunkSize)
                {
                    int count = Math.Min(chunkSize, totalSize - offset);
                    byte[] chunk = new byte[count];
                    Buffer.BlockCopy(expected, offset, chunk, 0, count);
                    bool accepted = await receiver.ReceiveImageChunkAsync(chunk);
                    accepted.Should().BeTrue();
                }

                receiver.CompleteImageTransfer();
            });

            using MemoryStream stream = await receiver.GetImageChunkStreamAsync();
            await producerTask;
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
            using ImageReceiver receiver = new();

            // act & assert
            Func<Task> act = async () => await receiver.CopyToAsync(null!);
            await act.Should().ThrowAsync<ArgumentNullException>();
        }

        [Fact]
        public async Task CopyToAsync_Should_Throw_ImageProcessingException_When_Js_Reports_Error()
        {
            // arrange
            using ImageReceiver receiver = new();
            using MemoryStream destination = new();
            receiver.HandleImageProcessingError("Stream failed");

            // act & assert
            Func<Task> act = async () => await receiver.CopyToAsync(destination);
            await act.Should().ThrowAsync<ImageProcessingException>().WithMessage("Stream failed");
        }

        [Theory]
        [InlineData(10 * 1024 * 1024, 22848, 32)]
        [InlineData(20 * 1024 * 1024, 22848, 16)]
        public async Task CopyToAsync_Should_Stream_Large_Payload_Incrementally_Under_Bounded_Backpressure(
            int totalSize,
            int chunkSize,
            int capacity)
        {
            // arrange
            using ImageReceiver receiver = new(capacity);
            using var expectedHash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
            using var sink = new HashingSinkStream();

            byte[] chunkTemplate = new byte[chunkSize];
            for (int i = 0; i < chunkSize; i++)
            {
                chunkTemplate[i] = (byte)((i * 17 + 3) & 0xFF);
            }

            // act
            Task producerTask = Task.Run(async () =>
            {
                int remaining = totalSize;
                while (remaining > 0)
                {
                    int current = Math.Min(chunkSize, remaining);
                    byte[] chunk = current == chunkSize ? chunkTemplate : chunkTemplate.AsSpan(0, current).ToArray();
                    expectedHash.AppendData(chunk);
                    (await receiver.ReceiveImageChunkAsync(chunk)).Should().BeTrue();
                    remaining -= current;
                }

                receiver.CompleteImageTransfer();
            });

            long totalWritten = await receiver.CopyToAsync(sink);
            await producerTask;

            // assert
            totalWritten.Should().Be(totalSize);
            sink.BytesWritten.Should().Be(totalSize);
            sink.GetHashHex().Should().Be(Convert.ToHexString(expectedHash.GetHashAndReset()));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-64)]
        public void Constructor_Should_Throw_When_Capacity_Is_Not_Positive(int capacity)
        {
            // act
            Action act = () => new ImageReceiver(capacity);

            // assert
            act.Should().Throw<ArgumentOutOfRangeException>().WithParameterName("capacity");
        }

        [Fact]
        public async Task CompleteImageTransferWithChunkAsync_And_GetObjectUrlAsync_Should_Deliver_Single_Chunk_Zero_Copy_Url()
        {
            // arrange
            const string expectedUrl = "blob:https://localhost/4f2a8c2e-single-rtt";
            byte[] encoded = System.Text.Encoding.UTF8.GetBytes(expectedUrl);
            using var receiver = new ImageReceiver();

            // act
            bool accepted = await receiver.CompleteImageTransferWithChunkAsync(encoded);
            string actualUrl = await receiver.GetObjectUrlAsync();

            // assert
            accepted.Should().BeTrue();
            actualUrl.Should().Be(expectedUrl);
        }

        [Fact]
        public async Task GetStringAsync_Should_Support_Empty_And_MultiChunk_Utf8_Payloads()
        {
            // arrange - empty
            using var emptyReceiver = new ImageReceiver();
            emptyReceiver.CompleteImageTransfer();

            // act & assert - empty
            (await emptyReceiver.GetStringAsync()).Should().BeEmpty();

            // arrange - multi-chunk with multi-byte UTF-8 character split across chunks
            const string expected = "blob:https://localhost/üñîçødé-日本語-image";
            byte[] fullBytes = System.Text.Encoding.UTF8.GetBytes(expected);
            int splitPoint = fullBytes.Length / 2;
            using var multiReceiver = new ImageReceiver();

            // act
            await multiReceiver.ReceiveImageChunkAsync(fullBytes.AsSpan(0, splitPoint).ToArray());
            await multiReceiver.CompleteImageTransferWithChunkAsync(fullBytes.AsSpan(splitPoint).ToArray());
            string actual = await multiReceiver.GetStringAsync();

            // assert
            actual.Should().Be(expected);
        }

        [Fact]
        public async Task GetObjectUrlAsync_Should_Allocate_Less_Than_MemoryStream_ToArray_For_Single_Chunk_Urls()
        {
            // arrange
            byte[] encodedUrl = System.Text.Encoding.UTF8.GetBytes("blob:https://localhost/01234567-89ab-cdef-0123-456789abcdef");
            const int iterations = 200;

            // Warm up JIT & caches
            using (var warmup = new ImageReceiver())
            {
                await warmup.CompleteImageTransferWithChunkAsync(encodedUrl);
                await warmup.GetObjectUrlAsync();
            }

            // act - measure GetObjectUrlAsync fast-path
            long beforeFastPath = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < iterations; i++)
            {
                using var receiver = new ImageReceiver();
                await receiver.CompleteImageTransferWithChunkAsync(encodedUrl);
                string url = await receiver.GetObjectUrlAsync();
                url.Length.Should().Be(encodedUrl.Length);
            }
            long fastPathBytes = GC.GetAllocatedBytesForCurrentThread() - beforeFastPath;

            // act - measure legacy MemoryStream + ToArray path
            long beforeLegacy = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < iterations; i++)
            {
                using var receiver = new ImageReceiver();
                await receiver.CompleteImageTransferWithChunkAsync(encodedUrl);
                using MemoryStream ms = await receiver.GetImageChunkStreamAsync();
                string url = System.Text.Encoding.UTF8.GetString(ms.ToArray());
                url.Length.Should().Be(encodedUrl.Length);
            }
            long legacyBytes = GC.GetAllocatedBytesForCurrentThread() - beforeLegacy;

            // assert - single-chunk GetObjectUrlAsync avoids MemoryStream + buffer + ToArray allocations
            fastPathBytes.Should().BeLessThan(legacyBytes);
        }

        [Fact]
        public async Task Bounded_Channel_Should_Apply_Backpressure_And_Preserve_Sha256_Parity_Under_Stress()
        {
            // arrange
            const int capacity = 4;
            const int totalChunks = 256;
            const int chunkSize = 8192;
            using var receiver = new ImageReceiver(capacity);
            using var expectedHash = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
            using var sink = new HashingSinkStream();
            int producedCount = 0;
            int consumedCount = 0;
            int maxObservedInFlight = 0;

            // act
            Task producerTask = Task.Run(async () =>
            {
                for (int i = 0; i < totalChunks; i++)
                {
                    byte[] chunk = new byte[chunkSize];
                    chunk[0] = (byte)(i & 0xFF);
                    chunk[chunkSize - 1] = (byte)((i * 7) & 0xFF);
                    expectedHash.AppendData(chunk);

                    bool accepted = await receiver.ReceiveImageChunkAsync(chunk);
                    accepted.Should().BeTrue();

                    int currentProduced = Interlocked.Increment(ref producedCount);
                    int inFlight = currentProduced - Volatile.Read(ref consumedCount);
                    int prevMax;
                    while (inFlight > (prevMax = Volatile.Read(ref maxObservedInFlight)))
                    {
                        Interlocked.CompareExchange(ref maxObservedInFlight, inFlight, prevMax);
                    }
                }

                receiver.CompleteImageTransfer();
            });

            await foreach (byte[] chunk in receiver.GetImageStreamAsync())
            {
                await sink.WriteAsync(chunk, 0, chunk.Length);
                Interlocked.Increment(ref consumedCount);
                if (consumedCount % 32 == 0)
                {
                    await Task.Delay(1);
                }
            }

            await producerTask;

            // assert
            sink.BytesWritten.Should().Be((long)totalChunks * chunkSize);
            sink.GetHashHex().Should().Be(Convert.ToHexString(expectedHash.GetHashAndReset()));
            // Bounded capacity=4 keeps in-flight chunks strictly bounded (at most capacity + 2 due to concurrent scheduling)
            maxObservedInFlight.Should().BeLessThanOrEqualTo(capacity + 2);
        }

        [Fact]
        public async Task Cancel_And_Dispose_Should_Abort_Blocked_Producer_And_Be_Idempotent()
        {
            // arrange - fill a tiny bounded channel (capacity 2) so the 3rd write blocks
            using var receiver = new ImageReceiver(capacity: 2);
            (await receiver.ReceiveImageChunkAsync(new byte[] { 1 })).Should().BeTrue();
            (await receiver.ReceiveImageChunkAsync(new byte[] { 2 })).Should().BeTrue();

            Task<bool> blockedWrite = receiver.ReceiveImageChunkAsync(new byte[] { 3 });

            // act - cancel while producer is blocked on full channel
            receiver.Cancel();
            bool blockedResult = await blockedWrite;
            bool subsequentChunkResult = await receiver.ReceiveImageChunkAsync(new byte[] { 4 });
            bool subsequentSingleRttResult = await receiver.CompleteImageTransferWithChunkAsync(new byte[] { 5 });

            // idempotent cancel + dispose
            receiver.Cancel();
            receiver.Dispose();
            receiver.Dispose();

            // assert
            receiver.IsCanceled.Should().BeTrue();
            blockedResult.Should().BeFalse();
            subsequentChunkResult.Should().BeFalse();
            subsequentSingleRttResult.Should().BeFalse();
        }

        [Fact]
        public async Task ReceiveImageChunkAsync_Should_Return_False_After_CompleteImageTransfer()
        {
            // arrange
            using var receiver = new ImageReceiver();
            receiver.CompleteImageTransfer();

            // act
            bool accepted = await receiver.ReceiveImageChunkAsync(new byte[] { 1, 2, 3 });

            // assert
            accepted.Should().BeFalse();
        }

        [Fact]
        public async Task GetObjectUrlAsync_Should_Throw_OperationCanceledException_When_Canceled_Before_Read()
        {
            // arrange
            using var receiver = new ImageReceiver();
            receiver.Cancel();

            // act & assert
            Func<Task> act = async () => await receiver.GetObjectUrlAsync();
            await act.Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public void Constructor_Should_Register_Cancellation_Callback_When_Token_CanBeCanceled()
        {
            // arrange
            using CancellationTokenSource cts = new();
            using ImageReceiver receiver = new(onCompleted: null, cts.Token);

            // act
            cts.Cancel();

            // assert
            receiver.IsCanceled.Should().BeTrue();
        }

        [Fact]
        public void Cancel_After_CompleteImageTransfer_Should_Swallow_ObjectDisposedException()
        {
            // arrange
            using ImageReceiver receiver = new();
            receiver.CompleteImageTransfer();

            // act
            Action act = () => receiver.Cancel();

            // assert
            act.Should().NotThrow();
            receiver.IsCanceled.Should().BeTrue();
        }

        [Fact]
        public async Task GetBytesAsync_Should_Combine_Multiple_Chunks()
        {
            // arrange
            using var receiver = new ImageReceiver();
            byte[] firstChunk = { 1, 2, 3 };
            byte[] secondChunk = { 4, 5 };

            await receiver.ReceiveImageChunkAsync(firstChunk);
            await receiver.CompleteImageTransferWithChunkAsync(secondChunk);

            // act
            byte[] combined = await receiver.GetBytesAsync();

            // assert
            combined.Should().Equal(1, 2, 3, 4, 5);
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
