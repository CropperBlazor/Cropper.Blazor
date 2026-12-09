using System.Security.Cryptography;

namespace Cropper.Blazor.Demo.Shared.Streams
{
    internal sealed class IncrementalHashSinkStream : Stream
    {
        private readonly IncrementalHash _sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        public byte[] Header { get; } = new byte[4];
        public int HeaderLength { get; private set; }
        public int ChunkCount { get; private set; }
        public int MaxChunkBytes { get; private set; }
        public long TotalBytes { get; private set; }

        public string GetSha256Hex() => Convert.ToHexString(_sha256.GetHashAndReset());

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => TotalBytes;
        public override long Position { get => TotalBytes; set => throw new NotSupportedException(); }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count)
        {
            RecordChunk(buffer.AsSpan(offset, count));
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RecordChunk(buffer.AsSpan(offset, count));
            return Task.CompletedTask;
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RecordChunk(buffer.Span);
            return ValueTask.CompletedTask;
        }

        private void RecordChunk(ReadOnlySpan<byte> data)
        {
            ChunkCount++;
            TotalBytes += data.Length;
            if (data.Length > MaxChunkBytes)
            {
                MaxChunkBytes = data.Length;
            }

            if (HeaderLength < Header.Length)
            {
                int toCopy = Math.Min(Header.Length - HeaderLength, data.Length);
                data.Slice(0, toCopy).CopyTo(Header.AsSpan(HeaderLength));
                HeaderLength += toCopy;
            }

            _sha256.AppendData(data);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _sha256.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}

