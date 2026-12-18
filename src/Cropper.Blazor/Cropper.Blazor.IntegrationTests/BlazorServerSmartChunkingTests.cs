using Cropper.Blazor.IntegrationTests.Pages;
using Xunit;
using Xunit.Abstractions;

namespace Cropper.Blazor.IntegrationTests;

public sealed class BlazorServerSmartChunkingTests_Net6_Net7(ITestOutputHelper output) : BlazorServerSmartChunkingTestsBase(output)
{
    [Theory]
    [InlineData("Net6")]
    [InlineData("Net7")]
    public void BlazorServer_SmartChunking_And_ZeroCopy_Work_Under_Default32KbSignalRLimit(string targetVersion) =>
        RunDefault32KbSmartChunking(targetVersion);

    [Theory]
    [InlineData("Net6")]
    [InlineData("Net7")]
    public void BlazorServer_100MbImage_Works_With_ZeroCopy_And_SmartChunking_Across_Net6_To_Net11(string targetVersion) =>
        Run100MbSmartChunking(targetVersion);
}

public sealed class BlazorServerSmartChunkingTests_Net8_Net9(ITestOutputHelper output) : BlazorServerSmartChunkingTestsBase(output)
{
    [Theory]
    [InlineData("Net8")]
    [InlineData("Net9")]
    public void BlazorServer_SmartChunking_And_ZeroCopy_Work_Under_Default32KbSignalRLimit(string targetVersion) =>
        RunDefault32KbSmartChunking(targetVersion);

    [Theory]
    [InlineData("Net8")]
    [InlineData("Net9")]
    public void BlazorServer_100MbImage_Works_With_ZeroCopy_And_SmartChunking_Across_Net6_To_Net11(string targetVersion) =>
        Run100MbSmartChunking(targetVersion);
}

public sealed class BlazorServerSmartChunkingTests_Net10_Net11(ITestOutputHelper output) : BlazorServerSmartChunkingTestsBase(output)
{
    [Theory]
    [InlineData("Net10")]
    [InlineData("Net11")]
    public void BlazorServer_SmartChunking_And_ZeroCopy_Work_Under_Default32KbSignalRLimit(string targetVersion) =>
        RunDefault32KbSmartChunking(targetVersion);

    [Theory]
    [InlineData("Net10")]
    [InlineData("Net11")]
    public void BlazorServer_100MbImage_Works_With_ZeroCopy_And_SmartChunking_Across_Net6_To_Net11(string targetVersion) =>
        Run100MbSmartChunking(targetVersion);

    [Fact]
    public void BlazorServer_MultiMegabyteImages_Work_With_Default32Kb_And_IncreasedSignalRLimits_And_Scale_Chunking() =>
        RunMultiMegabyteScaling();

    [Fact]
    public void BlazorServer_100MbImage_Scales_Up_To_4Mb_SignalR_Limit_With_2Mb_ChunkBudget() =>
        Run100Mb4MbSignalRScaling();
}

public abstract class BlazorServerSmartChunkingTestsBase
{
    private const int DefaultSignalRLimitBytes = 32 * 1024;
    private const int IncreasedSignalRLimitBytes = 2 * 1024 * 1024;
    private const int LargeSignalRLimitBytes = 4 * 1024 * 1024;
    private const int CustomIncreasedChunkSizeBytes = 512 * 1024;
    private const int LargeCustomChunkSizeBytes = 2 * 1024 * 1024;
    private static readonly int MaxSmartBytesFor30KbLimit = CalculateBase64MaxSafeBytes(30 * 1024);            // 22,848 bytes
    private static readonly int MaxSmartBytesFor512KbLimit = CalculateBase64MaxSafeBytes(CustomIncreasedChunkSizeBytes); // 393,024 bytes
    private static readonly int MaxSmartBytesFor2MbLimit = CalculateBase64MaxSafeBytes(LargeCustomChunkSizeBytes);       // 1,572,672 bytes

    private static int CalculateBase64MaxSafeBytes(int limitBytes)
    {
        int envelopeReserve = Math.Min(256, limitBytes / 8);
        return Math.Max(((limitBytes - envelopeReserve) / 4) * 3, 1);
    }

    private readonly ITestOutputHelper _output;

    protected BlazorServerSmartChunkingTestsBase(ITestOutputHelper output)
    {
        _output = output;
    }

    protected void RunDefault32KbSmartChunking(string targetVersion)
    {
        using ExampleWebHost host = StartBlazorServerHost(targetVersion, DefaultSignalRLimitBytes);
        using ChromeDriverSession session = CreateDriver();
        ServerCropperPage page = new(session.Driver);

        string smallImage = ExampleTestHarness.GetProjectImagePath("error300px.png");      // ~26.8 KB (< 32 KB default SignalR limit)
        string mediumImage = ExampleTestHarness.GetProjectImagePath("Mushrooms.jpg");      // ~202 KB (> 32 KB default SignalR limit)
        string largeImage = ExampleTestHarness.GetProjectImagePath("Landscape-Color.jpg"); // ~1.37 MB (multi-chunk)

        page.Open(host.BaseUrl);
        page.WaitForCircuitReady();

        // 1. Small image (< 32 KB default SignalR limit): zero-copy upload + small smart-chunked export
        page.ConfigureExport(width: null, height: null, mimeType: "image/jpeg");
        page.UploadImageAndWaitReady("server-file-input", smallImage);
        ServerOperationMetrics smallSmart = page.TriggerAndWaitOperation("btn-crop-smart-chunks", "smart-chunks");
        page.AssertSuccessfulBinaryExport(smallSmart, MaxSmartBytesFor30KbLimit, minChunks: 1, maxElapsedMs: 20_000);
        Assert.Equal(1, smallSmart.Chunks);
        _output.WriteLine($"[{targetVersion}][32KB][error300px.png] smart-chunks: {smallSmart}");

        // 2. Small image via explicit IBrowserFile stream import (GetImageUsingStreamingInBackgroundAsync)
        page.UploadImageAndWaitReady("server-stream-file-input", smallImage);
        ServerOperationMetrics smallStreamImport = page.ReadMetrics();
        Assert.Equal("success", smallStreamImport.Status);
        Assert.Equal("import-stream", smallStreamImport.Mode);
        Assert.True(smallStreamImport.ValidHeader, "Streamed import did not return a valid blob: Object URL.");
        _output.WriteLine($"[{targetVersion}][32KB][error300px.png] import-stream: {smallStreamImport}");

        // 3. Medium image (> 32 KB default SignalR limit): 1280x720 JPEG export forces multi-chunk transfer <= 22,848 B/chunk
        page.ConfigureExport(width: 1280, height: 720, mimeType: "image/jpeg");
        page.UploadImageAndWaitReady("server-file-input", mediumImage);
        ServerOperationMetrics mediumSmart = page.TriggerAndWaitOperation("btn-crop-smart-chunks", "smart-chunks");
        page.AssertSuccessfulBinaryExport(mediumSmart, MaxSmartBytesFor30KbLimit, minChunks: 5, maxElapsedMs: 25_000);
        Assert.True(mediumSmart.TotalBytes > DefaultSignalRLimitBytes, $"Expected medium export > 32 KB, got {mediumSmart.TotalBytes} B.");
        _output.WriteLine($"[{targetVersion}][32KB][Mushrooms.jpg 1280x720] smart-chunks: {mediumSmart}");

        // 4. Large image (~1.37 MB): zero-copy Object URL export + 1920x1080 PNG multi-MB smart-chunked streaming under strict 32 KB limit
        page.ConfigureExport(width: 1920, height: 1080, mimeType: "image/png");
        page.UploadImageAndWaitReady("server-file-input", largeImage);
        ServerOperationMetrics largeObjectUrl = page.TriggerAndWaitOperation("btn-crop-object-url", "object-url");
        Assert.Equal("success", largeObjectUrl.Status);
        Assert.True(largeObjectUrl.ValidHeader, "Zero-copy Object URL export did not return a blob: URL.");
        page.AssertPreviewImageRendered();
        page.DismissMudDialogIfPresent();
        _output.WriteLine($"[{targetVersion}][32KB][Landscape-Color.jpg] object-url: {largeObjectUrl}");

        ServerOperationMetrics largeSmart = page.TriggerAndWaitOperation("btn-crop-smart-chunks", "smart-chunks");
        page.AssertSuccessfulBinaryExport(largeSmart, MaxSmartBytesFor30KbLimit, minChunks: 50, maxElapsedMs: 35_000);
        Assert.True(largeSmart.TotalBytes > 512 * 1024, $"Expected large PNG export > 512 KB, got {largeSmart.TotalBytes} B.");
        _output.WriteLine($"[{targetVersion}][32KB][Landscape-Color.jpg 1920x1080 PNG] smart-chunks: {largeSmart}");

        page.AssertCircuitHealthyAndNoSevereConsoleErrors();
    }

    protected void RunMultiMegabyteScaling()
    {
        string smallImage = ExampleTestHarness.GetProjectImagePath("error300px.png");                                        // ~26.8 KB
        string largeImage = ExampleTestHarness.GetProjectImagePath("Landscape-Color.jpg");                                   // ~1.37 MB
        string hugeImage = ExampleTestHarness.GetProjectImagePath("beautiful-sunset-view-with-snow-covered-mountains.jpg");  // ~10.28 MB

        ServerOperationMetrics defaultLimitLargeSmart;
        ServerOperationMetrics defaultLimitHugeSmart;

        // Phase A: Strict default 32 KB SignalR limit (auto 30 KB smart chunking)
        using (ExampleWebHost defaultHost = StartBlazorServerHost("Net11", DefaultSignalRLimitBytes))
        using (ChromeDriverSession session = CreateDriver())
        {
            ServerCropperPage page = new(session.Driver);
            page.Open(defaultHost.BaseUrl);
            page.WaitForCircuitReady();

            page.ConfigureExport(width: 1920, height: 1080, mimeType: "image/png");
            page.UploadImageAndWaitReady("server-file-input", largeImage);
            defaultLimitLargeSmart = page.TriggerAndWaitOperation("btn-crop-smart-chunks", "smart-chunks");
            page.AssertSuccessfulBinaryExport(defaultLimitLargeSmart, MaxSmartBytesFor30KbLimit, minChunks: 50, maxElapsedMs: 35_000);
            _output.WriteLine($"[Net11][32KB][Landscape-Color.jpg 1920x1080 PNG] smart-chunks: {defaultLimitLargeSmart}");

            // Huge 10.28 MB image: zero-copy Object URL + 2560x1440 PNG multi-MB smart chunked binary streaming under strict 32 KB limit
            page.ConfigureExport(width: 2560, height: 1440, mimeType: "image/png");
            page.UploadImageAndWaitReady("server-file-input", hugeImage);
            ServerOperationMetrics hugeObjectUrl = page.TriggerAndWaitOperation("btn-crop-object-url", "object-url");
            Assert.Equal("success", hugeObjectUrl.Status);
            Assert.True(hugeObjectUrl.ValidHeader);
            page.AssertPreviewImageRendered();
            page.DismissMudDialogIfPresent();
            _output.WriteLine($"[Net11][32KB][10.28MB sunset 2560x1440 PNG] object-url: {hugeObjectUrl}");

            defaultLimitHugeSmart = page.TriggerAndWaitOperation("btn-crop-smart-chunks", "smart-chunks");
            page.AssertSuccessfulBinaryExport(defaultLimitHugeSmart, MaxSmartBytesFor30KbLimit, minChunks: 150, maxElapsedMs: 45_000);
            Assert.True(defaultLimitHugeSmart.TotalBytes > 1024 * 1024, $"Expected multi-MB PNG export (>1 MB), got {defaultLimitHugeSmart.TotalBytes} B.");
            _output.WriteLine($"[Net11][32KB][10.28MB sunset 2560x1440 PNG] smart-chunks: {defaultLimitHugeSmart}");

            page.AssertCircuitHealthyAndNoSevereConsoleErrors();
        }

        // Phase B: Increased 2 MB SignalR limit with explicit 512 KB maximumReceiveChunkSize
        using (ExampleWebHost increasedHost = StartBlazorServerHost("Net11", IncreasedSignalRLimitBytes))
        using (ChromeDriverSession session = CreateDriver())
        {
            ServerCropperPage page = new(session.Driver);
            page.Open($"{increasedHost.BaseUrl}/?chunkSize={CustomIncreasedChunkSizeBytes}");
            page.WaitForCircuitReady();

            // Small 26.8 KB image transfers in 1 single chunk when chunk limit is 512 KB
            page.ConfigureExport(width: null, height: null, mimeType: "image/jpeg");
            page.UploadImageAndWaitReady("server-file-input", smallImage);
            ServerOperationMetrics smallCustom = page.TriggerAndWaitOperation("btn-crop-custom-chunks", "custom-chunks");
            page.AssertSuccessfulBinaryExport(smallCustom, MaxSmartBytesFor512KbLimit, minChunks: 1, maxElapsedMs: 20_000);
            Assert.Equal(1, smallCustom.Chunks);
            _output.WriteLine($"[Net11][2MB][error300px.png] custom-512KB: {smallCustom}");

            // Large 1.37 MB image (1920x1080 PNG) uses ~17x fewer chunks with 512 KB limit than 30 KB limit
            page.ConfigureExport(width: 1920, height: 1080, mimeType: "image/png");
            page.UploadImageAndWaitReady("server-file-input", largeImage);
            ServerOperationMetrics increasedLargeCustom = page.TriggerAndWaitOperation("btn-crop-custom-chunks", "custom-chunks");
            page.AssertSuccessfulBinaryExport(increasedLargeCustom, MaxSmartBytesFor512KbLimit, minChunks: 2, maxElapsedMs: 30_000);
            Assert.True(
                increasedLargeCustom.Chunks < defaultLimitLargeSmart.Chunks / 5,
                $"Expected far fewer chunks with 512 KB limit ({increasedLargeCustom.Chunks}) than default 30 KB limit ({defaultLimitLargeSmart.Chunks}).");
            _output.WriteLine($"[Net11][2MB][Landscape-Color.jpg 1920x1080 PNG] custom-512KB: {increasedLargeCustom}");

            // Huge 10.28 MB image (2560x1440 PNG) transfers with dramatically fewer SignalR frames
            page.ConfigureExport(width: 2560, height: 1440, mimeType: "image/png");
            page.UploadImageAndWaitReady("server-file-input", hugeImage);
            ServerOperationMetrics increasedHugeCustom = page.TriggerAndWaitOperation("btn-crop-custom-chunks", "custom-chunks");
            page.AssertSuccessfulBinaryExport(increasedHugeCustom, MaxSmartBytesFor512KbLimit, minChunks: 5, maxElapsedMs: 45_000);
            Assert.True(
                increasedHugeCustom.Chunks < defaultLimitHugeSmart.Chunks / 5,
                $"Expected far fewer chunks for 10.28 MB image with 512 KB limit ({increasedHugeCustom.Chunks}) than 30 KB limit ({defaultLimitHugeSmart.Chunks}).");
            _output.WriteLine($"[Net11][2MB][10.28MB sunset 2560x1440 PNG] custom-512KB: {increasedHugeCustom}");

            page.AssertCircuitHealthyAndNoSevereConsoleErrors();
        }
    }

    protected void Run100MbSmartChunking(string targetVersion)
    {
        using TempLargeBmpImage large100Mb = TempLargeBmpImage.Create();
        ServerOperationMetrics phaseAFileStream;

        // Phase A: Default 32 KB SignalR limit (zero-copy 100 MiB import/export + full 100 MiB auto 30 KB smart-chunked stream)
        using (ExampleWebHost defaultHost = StartBlazorServerHost(targetVersion, DefaultSignalRLimitBytes))
        using (ChromeDriverSession session = CreateDriver())
        {
            ServerCropperPage page = new(session.Driver);
            page.Open(defaultHost.BaseUrl);
            page.WaitForCircuitReady();

            page.ConfigureExport(width: 1280, height: 720, mimeType: "image/jpeg");
            page.UploadImageAndWaitReady("server-file-input", large100Mb.FilePath, timeoutSeconds: 90);
            ServerOperationMetrics importMetrics = page.ReadMetrics();
            Assert.Equal("success", importMetrics.Status);
            Assert.Equal(large100Mb.ByteLength, importMetrics.TotalBytes);
            _output.WriteLine($"[{targetVersion}][32KB][100MiB BMP] zero-copy import: {importMetrics}");

            // Zero-copy Object URL crop export on 100 MiB image
            ServerOperationMetrics objectUrlExport = page.TriggerAndWaitOperation("btn-crop-object-url", "object-url", timeoutSeconds: 60);
            Assert.Equal("success", objectUrlExport.Status);
            Assert.True(objectUrlExport.ValidHeader, "Zero-copy Object URL export on 100 MiB image did not return a blob: URL.");
            page.AssertPreviewImageRendered();
            page.DismissMudDialogIfPresent();
            _output.WriteLine($"[{targetVersion}][32KB][100MiB BMP] object-url crop: {objectUrlExport}");

            // Smart-chunked cropped export on 100 MiB image under strict 32 KB SignalR limit
            ServerOperationMetrics smartCropExport = page.TriggerAndWaitOperation("btn-crop-smart-chunks", "smart-chunks", timeoutSeconds: 60);
            page.AssertSuccessfulBinaryExport(smartCropExport, MaxSmartBytesFor30KbLimit, minChunks: 2, maxElapsedMs: 45_000);
            _output.WriteLine($"[{targetVersion}][32KB][100MiB BMP] smart-chunks crop: {smartCropExport}");

            // Full ~100 MiB lossless binary streaming via readBlobInChunks under strict 32 KB SignalR limit (auto 30 KB Base64 smart chunks)
            phaseAFileStream = page.TriggerAndWaitOperation("btn-file-smart-chunks", "file-smart-chunks", timeoutSeconds: 180);
            Assert.True(
                string.Equals(phaseAFileStream.Status, "success", StringComparison.Ordinal),
                $"[{targetVersion}] 100 MiB smart-chunk stream failed: {phaseAFileStream.Error}");
            Assert.Equal(large100Mb.ByteLength, phaseAFileStream.TotalBytes);
            Assert.Equal(large100Mb.Sha256Hex, phaseAFileStream.Sha256);
            Assert.True(phaseAFileStream.ValidHeader, "Streamed 100 MiB BMP did not preserve BM header.");
            Assert.InRange(phaseAFileStream.MaxChunkBytes, 1, MaxSmartBytesFor30KbLimit);
            Assert.True(phaseAFileStream.Chunks >= 4_500, $"Expected >= 4,500 chunks for 100 MiB at 30 KB Base64 limit, got {phaseAFileStream.Chunks}.");
            double throughputA = CalculateThroughputMiBPerSec(phaseAFileStream);
            _output.WriteLine($"[{targetVersion}][32KB][100MiB BMP] full-file smart-chunks: {phaseAFileStream} ({throughputA:F2} MiB/s)");

            page.AssertCircuitHealthyAndNoSevereConsoleErrors();
        }

        // Phase B: Increased 2 MB SignalR limit + custom chunk size (full 100 MiB lossless SHA-256 stream).
        // Note: ASP.NET Core .NET 6 RemoteJSRuntime.ReceiveByteArray enforces a hardcoded 32,768 B incoming byte[] ceiling
        // (lifted in .NET 7+ to honor HubOptions.MaximumReceiveMessageSize), so .NET 6 scales up to 42 KB (maxSafeBytes = 32,064 B),
        // while .NET 7-.NET 11 scale up to 512 KB (maxSafeBytes = 393,024 B).
        bool isNet6 = string.Equals(targetVersion, "Net6", StringComparison.OrdinalIgnoreCase);
        int phaseBChunkSize = isNet6 ? 42 * 1024 : CustomIncreasedChunkSizeBytes;
        int phaseBMaxAllowedChunkBytes = CalculateBase64MaxSafeBytes(phaseBChunkSize);

        using (ExampleWebHost increasedHost = StartBlazorServerHost(targetVersion, IncreasedSignalRLimitBytes))
        using (ChromeDriverSession session = CreateDriver())
        {
            ServerCropperPage page = new(session.Driver);
            page.Open($"{increasedHost.BaseUrl}/?chunkSize={phaseBChunkSize}");
            page.WaitForCircuitReady();

            page.UploadImageAndWaitReady("server-file-input", large100Mb.FilePath, timeoutSeconds: 90);

            ServerOperationMetrics phaseBFileStream = page.TriggerAndWaitOperation("btn-file-custom-chunks", "file-custom-chunks", timeoutSeconds: 120);
            Assert.True(
                string.Equals(phaseBFileStream.Status, "success", StringComparison.Ordinal),
                $"[{targetVersion}] 100 MiB custom-{phaseBChunkSize / 1024}KB stream failed: {phaseBFileStream.Error}");
            Assert.Equal(large100Mb.ByteLength, phaseBFileStream.TotalBytes);
            Assert.Equal(large100Mb.Sha256Hex, phaseBFileStream.Sha256);
            Assert.True(phaseBFileStream.ValidHeader, "Streamed 100 MiB BMP (custom chunk size) did not preserve BM header.");
            Assert.InRange(phaseBFileStream.MaxChunkBytes, 1, phaseBMaxAllowedChunkBytes);
            if (isNet6)
            {
                Assert.True(
                    phaseBFileStream.Chunks < phaseAFileStream.Chunks,
                    $"Expected fewer chunks on Net6 at 42 KB limit ({phaseBFileStream.Chunks}) vs 30 KB limit ({phaseAFileStream.Chunks}).");
            }
            else
            {
                Assert.True(
                    phaseBFileStream.Chunks < phaseAFileStream.Chunks / 10,
                    $"Expected >10x fewer chunks at {phaseBChunkSize / 1024} KB limit ({phaseBFileStream.Chunks}) vs 30 KB limit ({phaseAFileStream.Chunks}).");
            }

            double throughputB = CalculateThroughputMiBPerSec(phaseBFileStream);
            _output.WriteLine($"[{targetVersion}][2MB][100MiB BMP] full-file custom-{phaseBChunkSize / 1024}KB: {phaseBFileStream} ({throughputB:F2} MiB/s)");

            page.AssertCircuitHealthyAndNoSevereConsoleErrors();
        }
    }

    protected void Run100Mb4MbSignalRScaling()
    {
        using TempLargeBmpImage large100Mb = TempLargeBmpImage.Create();

        using ExampleWebHost host4Mb = StartBlazorServerHost("Net11", LargeSignalRLimitBytes);
        using ChromeDriverSession session = CreateDriver();
        ServerCropperPage page = new(session.Driver);

        page.Open($"{host4Mb.BaseUrl}/?chunkSize={LargeCustomChunkSizeBytes}");
        page.WaitForCircuitReady();

        page.UploadImageAndWaitReady("server-file-input", large100Mb.FilePath, timeoutSeconds: 90);

        ServerOperationMetrics metrics = page.TriggerAndWaitOperation("btn-file-custom-chunks", "file-custom-chunks", timeoutSeconds: 120);
        Assert.True(
            string.Equals(metrics.Status, "success", StringComparison.Ordinal),
            $"[Net11][4MB] 100 MiB custom-2MB stream failed: {metrics.Error}");
        Assert.Equal(large100Mb.ByteLength, metrics.TotalBytes);
        Assert.Equal(large100Mb.Sha256Hex, metrics.Sha256);
        Assert.True(metrics.ValidHeader, "Streamed 100 MiB BMP (4 MB SignalR) did not preserve BM header.");
        Assert.InRange(metrics.MaxChunkBytes, 1, MaxSmartBytesFor2MbLimit);
        Assert.True(metrics.Chunks <= 1700, $"Expected dramatic frame reduction with 2 MB chunk budget on 4 MB SignalR, got {metrics.Chunks}.");

        double throughput = CalculateThroughputMiBPerSec(metrics);
        _output.WriteLine($"[Net11][4MB][100MiB BMP] full-file custom-2048KB: {metrics} ({throughput:F2} MiB/s)");

        page.AssertCircuitHealthyAndNoSevereConsoleErrors();
    }

    private static ExampleWebHost StartBlazorServerHost(string targetVersion, long signalRMaxReceiveMessageSize)
    {
        string projectPath = ExampleTestHarness.ResolveExampleProjectPath("Cropper.Blazor.Server");
        string tfm = targetVersion.ToLowerInvariant() + ".0";
        return ExampleWebHost.Start(
            projectPath,
            "Cropper.Blazor.Server",
            tfm,
            signalRMaxReceiveMessageSize,
            buildWorkingDirectory: ExampleTestHarness.FindRepoRoot());
    }

    private static ChromeDriverSession CreateDriver() =>
        ExampleTestHarness.CreateDriver("CropperBlazorServerE2E", disableCache: false, respectHeadedMode: true);

    private static double CalculateThroughputMiBPerSec(ServerOperationMetrics metrics) =>
        metrics.ElapsedMs > 0
            ? (metrics.TotalBytes / (1024.0 * 1024.0)) / (metrics.ElapsedMs / 1000.0)
            : 0;
}
