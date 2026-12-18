using System.Buffers.Binary;
using System.Security.Cryptography;

namespace Cropper.Blazor.IntegrationTests;

/// <summary>
/// Generates a valid, browser-decodable ~100 MiB 24-bit uncompressed BMP image in the OS temp folder
/// and removes it automatically on disposal so large binary test files are never committed to Git.
/// </summary>
internal sealed class TempLargeBmpImage : IDisposable
{
    // 6000 * 5825 * 3 = 104,850,000 pixel bytes (+ 54 byte BMP header = 104,850,054 bytes ~= 100.00 MiB).
    // Row stride = 6000 * 3 = 18,000 bytes (divisible by 4, zero BMP row padding).
    private const int Width = 6000;
    private const int Height = 5825;
    private const int HeaderSize = 54;
    private const int RowStrideBytes = Width * 3;
    private const long ExpectedFileSize = HeaderSize + (long)RowStrideBytes * Height;

    private TempLargeBmpImage(string filePath, long byteLength, string sha256Hex, uint crc32)
    {
        FilePath = filePath;
        ByteLength = byteLength;
        Sha256Hex = sha256Hex;
        Crc32 = crc32;
    }

    public string FilePath { get; }

    public long ByteLength { get; }

    public string Sha256Hex { get; }

    public uint Crc32 { get; }

    public static TempLargeBmpImage Create()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "CropperBlazorE2ELargeImages");
        Directory.CreateDirectory(tempDir);
        string filePath = Path.Combine(tempDir, $"cropper-100mb-{Guid.NewGuid():N}.bmp");

        byte[] header = BuildBmpHeader(Width, Height, (uint)ExpectedFileSize, (uint)(ExpectedFileSize - HeaderSize));
        byte[] rowTemplate = new byte[RowStrideBytes];
        for (int x = 0; x < Width; x++)
        {
            int idx = x * 3;
            rowTemplate[idx] = (byte)(x & 0xFF);           // Blue gradient
            rowTemplate[idx + 1] = (byte)((x * 3) & 0xFF); // Green stripe
            rowTemplate[idx + 2] = (byte)((x >> 4) & 0xFF); // Red gradient
        }

        const int rowsPerWriteBatch = 64; // ~1.15 MB per write buffer
        byte[] batchBuffer = new byte[RowStrideBytes * rowsPerWriteBatch];

        using IncrementalHash sha256 = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        uint crc = 0xFFFFFFFFu;
        uint[] crcTable = BuildCrc32Table();

        using (FileStream fs = new(filePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read, bufferSize: 1024 * 1024))
        {
            fs.Write(header, 0, header.Length);
            sha256.AppendData(header);
            crc = UpdateCrc32(crc, header, header.Length, crcTable);

            int rowsRemaining = Height;
            int rowIndex = 0;
            while (rowsRemaining > 0)
            {
                int batchRows = Math.Min(rowsPerWriteBatch, rowsRemaining);
                int batchBytes = batchRows * RowStrideBytes;

                for (int r = 0; r < batchRows; r++)
                {
                    int offset = r * RowStrideBytes;
                    Buffer.BlockCopy(rowTemplate, 0, batchBuffer, offset, RowStrideBytes);
                    // Stamp row-dependent bytes so every row has unique content (prevents accidental duplicate-chunk aliasing)
                    byte rowSalt = (byte)((rowIndex + r) & 0xFF);
                    batchBuffer[offset] ^= rowSalt;
                    batchBuffer[offset + RowStrideBytes - 1] ^= (byte)(~rowSalt);
                }

                fs.Write(batchBuffer, 0, batchBytes);
                sha256.AppendData(batchBuffer, 0, batchBytes);
                crc = UpdateCrc32(crc, batchBuffer, batchBytes, crcTable);

                rowsRemaining -= batchRows;
                rowIndex += batchRows;
            }
        }

        string sha256Hex = Convert.ToHexString(sha256.GetHashAndReset());
        uint finalCrc = ~crc;
        return new TempLargeBmpImage(filePath, ExpectedFileSize, sha256Hex, finalCrc);
    }

    private static byte[] BuildBmpHeader(int width, int height, uint fileSize, uint pixelDataSize)
    {
        byte[] header = new byte[HeaderSize];
        // BITMAPFILEHEADER (14 bytes)
        header[0] = (byte)'B';
        header[1] = (byte)'M';
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(2, 4), fileSize);
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(10, 4), HeaderSize);

        // BITMAPINFOHEADER (40 bytes)
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(14, 4), 40);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(18, 4), width);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(22, 4), height);
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(26, 2), 1);  // Planes
        BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(28, 2), 24); // Bits per pixel (RGB)
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(30, 4), 0);  // BI_RGB (uncompressed)
        BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(34, 4), pixelDataSize);
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(38, 4), 2835); // 72 DPI X
        BinaryPrimitives.WriteInt32LittleEndian(header.AsSpan(42, 4), 2835); // 72 DPI Y

        return header;
    }

    private static uint[] BuildCrc32Table()
    {
        uint[] table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int k = 0; k < 8; k++)
            {
                c = (c & 1) != 0 ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
            }

            table[i] = c;
        }

        return table;
    }

    private static uint UpdateCrc32(uint crc, byte[] buffer, int length, uint[] table)
    {
        for (int i = 0; i < length; i++)
        {
            crc = table[(crc ^ buffer[i]) & 0xFF] ^ (crc >> 8);
        }

        return crc;
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                File.Delete(FilePath);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
