using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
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
        using BlazorServerTestHost host = BlazorServerTestHost.Start(targetVersion, DefaultSignalRLimitBytes);
        using ChromeDriver driver = CreateDriver();

        string smallImage = GetExistingProjectImagePath("error300px.png");         // ~26.8 KB (< 32 KB default SignalR limit)
        string mediumImage = GetExistingProjectImagePath("Mushrooms.jpg");         // ~202 KB (> 32 KB default SignalR limit)
        string largeImage = GetExistingProjectImagePath("Landscape-Color.jpg");    // ~1.37 MB (multi-chunk)

        driver.Navigate().GoToUrl(host.BaseUrl);
        WaitForBlazorServerCircuitReady(driver);

        // 1. Small image (< 32 KB default SignalR limit): zero-copy upload + small smart-chunked export
        ConfigureExport(driver, width: null, height: null, mimeType: "image/jpeg");
        UploadImageAndWaitReady(driver, "server-file-input", smallImage);
        OperationMetrics smallSmart = TriggerAndWaitOperation(driver, "btn-crop-smart-chunks", "smart-chunks");
        AssertSuccessfulBinaryExport(driver, smallSmart, MaxSmartBytesFor30KbLimit, minChunks: 1, maxElapsedMs: 20_000);
        Assert.Equal(1, smallSmart.Chunks);
        _output.WriteLine($"[{targetVersion}][32KB][error300px.png] smart-chunks: {smallSmart}");

        // 2. Small image via explicit IBrowserFile stream import (GetImageUsingStreamingInBackgroundAsync)
        UploadImageAndWaitReady(driver, "server-stream-file-input", smallImage);
        OperationMetrics smallStreamImport = ReadMetrics(driver);
        Assert.Equal("success", smallStreamImport.Status);
        Assert.Equal("import-stream", smallStreamImport.Mode);
        Assert.True(smallStreamImport.ValidHeader, "Streamed import did not return a valid blob: Object URL.");
        _output.WriteLine($"[{targetVersion}][32KB][error300px.png] import-stream: {smallStreamImport}");

        // 3. Medium image (> 32 KB default SignalR limit): 1280x720 JPEG export forces multi-chunk transfer <= 7,679 B/chunk
        ConfigureExport(driver, width: 1280, height: 720, mimeType: "image/jpeg");
        UploadImageAndWaitReady(driver, "server-file-input", mediumImage);
        OperationMetrics mediumSmart = TriggerAndWaitOperation(driver, "btn-crop-smart-chunks", "smart-chunks");
        AssertSuccessfulBinaryExport(driver, mediumSmart, MaxSmartBytesFor30KbLimit, minChunks: 5, maxElapsedMs: 25_000);
        Assert.True(mediumSmart.TotalBytes > DefaultSignalRLimitBytes, $"Expected medium export > 32 KB, got {mediumSmart.TotalBytes} B.");
        _output.WriteLine($"[{targetVersion}][32KB][Mushrooms.jpg 1280x720] smart-chunks: {mediumSmart}");

        // 4. Large image (~1.37 MB): zero-copy Object URL export + 1920x1080 PNG multi-MB smart-chunked streaming under strict 32 KB limit
        ConfigureExport(driver, width: 1920, height: 1080, mimeType: "image/png");
        UploadImageAndWaitReady(driver, "server-file-input", largeImage);
        OperationMetrics largeObjectUrl = TriggerAndWaitOperation(driver, "btn-crop-object-url", "object-url");
        Assert.Equal("success", largeObjectUrl.Status);
        Assert.True(largeObjectUrl.ValidHeader, "Zero-copy Object URL export did not return a blob: URL.");
        AssertPreviewImageRendered(driver);
        DismissMudDialogIfPresent(driver);
        _output.WriteLine($"[{targetVersion}][32KB][Landscape-Color.jpg] object-url: {largeObjectUrl}");

        OperationMetrics largeSmart = TriggerAndWaitOperation(driver, "btn-crop-smart-chunks", "smart-chunks");
        AssertSuccessfulBinaryExport(driver, largeSmart, MaxSmartBytesFor30KbLimit, minChunks: 50, maxElapsedMs: 35_000);
        Assert.True(largeSmart.TotalBytes > 512 * 1024, $"Expected large PNG export > 512 KB, got {largeSmart.TotalBytes} B.");
        _output.WriteLine($"[{targetVersion}][32KB][Landscape-Color.jpg 1920x1080 PNG] smart-chunks: {largeSmart}");

        AssertCircuitHealthyAndNoSevereConsoleErrors(driver);
    }

    protected void RunMultiMegabyteScaling()
    {
        string smallImage = GetExistingProjectImagePath("error300px.png");                                   // ~26.8 KB
        string largeImage = GetExistingProjectImagePath("Landscape-Color.jpg");                              // ~1.37 MB
        string hugeImage = GetExistingProjectImagePath("beautiful-sunset-view-with-snow-covered-mountains.jpg"); // ~10.28 MB

        OperationMetrics defaultLimitLargeSmart;
        OperationMetrics defaultLimitHugeSmart;

        // Phase A: Strict default 32 KB SignalR limit (auto 30 KB smart chunking)
        using (BlazorServerTestHost defaultHost = BlazorServerTestHost.Start("Net11", DefaultSignalRLimitBytes))
        using (ChromeDriver driver = CreateDriver())
        {
            driver.Navigate().GoToUrl(defaultHost.BaseUrl);
            WaitForBlazorServerCircuitReady(driver);

            ConfigureExport(driver, width: 1920, height: 1080, mimeType: "image/png");
            UploadImageAndWaitReady(driver, "server-file-input", largeImage);
            defaultLimitLargeSmart = TriggerAndWaitOperation(driver, "btn-crop-smart-chunks", "smart-chunks");
            AssertSuccessfulBinaryExport(driver, defaultLimitLargeSmart, MaxSmartBytesFor30KbLimit, minChunks: 50, maxElapsedMs: 35_000);
            _output.WriteLine($"[Net11][32KB][Landscape-Color.jpg 1920x1080 PNG] smart-chunks: {defaultLimitLargeSmart}");

            // Huge 10.28 MB image: zero-copy Object URL + 2560x1440 PNG multi-MB smart chunked binary streaming under strict 32 KB limit
            ConfigureExport(driver, width: 2560, height: 1440, mimeType: "image/png");
            UploadImageAndWaitReady(driver, "server-file-input", hugeImage);
            OperationMetrics hugeObjectUrl = TriggerAndWaitOperation(driver, "btn-crop-object-url", "object-url");
            Assert.Equal("success", hugeObjectUrl.Status);
            Assert.True(hugeObjectUrl.ValidHeader);
            AssertPreviewImageRendered(driver);
            DismissMudDialogIfPresent(driver);
            _output.WriteLine($"[Net11][32KB][10.28MB sunset 2560x1440 PNG] object-url: {hugeObjectUrl}");

            defaultLimitHugeSmart = TriggerAndWaitOperation(driver, "btn-crop-smart-chunks", "smart-chunks");
            AssertSuccessfulBinaryExport(driver, defaultLimitHugeSmart, MaxSmartBytesFor30KbLimit, minChunks: 150, maxElapsedMs: 45_000);
            Assert.True(defaultLimitHugeSmart.TotalBytes > 1024 * 1024, $"Expected multi-MB PNG export (>1 MB), got {defaultLimitHugeSmart.TotalBytes} B.");
            _output.WriteLine($"[Net11][32KB][10.28MB sunset 2560x1440 PNG] smart-chunks: {defaultLimitHugeSmart}");

            AssertCircuitHealthyAndNoSevereConsoleErrors(driver);
        }

        // Phase B: Increased 2 MB SignalR limit with explicit 512 KB maximumReceiveChunkSize
        using (BlazorServerTestHost increasedHost = BlazorServerTestHost.Start("Net11", IncreasedSignalRLimitBytes))
        using (ChromeDriver driver = CreateDriver())
        {
            driver.Navigate().GoToUrl($"{increasedHost.BaseUrl}/?chunkSize={CustomIncreasedChunkSizeBytes}");
            WaitForBlazorServerCircuitReady(driver);

            // Small 26.8 KB image transfers in 1 single chunk when chunk limit is 512 KB (maxSafeBytes = 131,071 B)
            ConfigureExport(driver, width: null, height: null, mimeType: "image/jpeg");
            UploadImageAndWaitReady(driver, "server-file-input", smallImage);
            OperationMetrics smallCustom = TriggerAndWaitOperation(driver, "btn-crop-custom-chunks", "custom-chunks");
            AssertSuccessfulBinaryExport(driver, smallCustom, MaxSmartBytesFor512KbLimit, minChunks: 1, maxElapsedMs: 20_000);
            Assert.Equal(1, smallCustom.Chunks);
            _output.WriteLine($"[Net11][2MB][error300px.png] custom-512KB: {smallCustom}");

            // Large 1.37 MB image (1920x1080 PNG) uses ~17x fewer chunks with 512 KB limit than 30 KB limit
            ConfigureExport(driver, width: 1920, height: 1080, mimeType: "image/png");
            UploadImageAndWaitReady(driver, "server-file-input", largeImage);
            OperationMetrics increasedLargeCustom = TriggerAndWaitOperation(driver, "btn-crop-custom-chunks", "custom-chunks");
            AssertSuccessfulBinaryExport(driver, increasedLargeCustom, MaxSmartBytesFor512KbLimit, minChunks: 2, maxElapsedMs: 30_000);
            Assert.True(
                increasedLargeCustom.Chunks < defaultLimitLargeSmart.Chunks / 5,
                $"Expected far fewer chunks with 512 KB limit ({increasedLargeCustom.Chunks}) than default 30 KB limit ({defaultLimitLargeSmart.Chunks}).");
            _output.WriteLine($"[Net11][2MB][Landscape-Color.jpg 1920x1080 PNG] custom-512KB: {increasedLargeCustom}");

            // Huge 10.28 MB image (2560x1440 PNG) transfers with dramatically fewer SignalR frames
            ConfigureExport(driver, width: 2560, height: 1440, mimeType: "image/png");
            UploadImageAndWaitReady(driver, "server-file-input", hugeImage);
            OperationMetrics increasedHugeCustom = TriggerAndWaitOperation(driver, "btn-crop-custom-chunks", "custom-chunks");
            AssertSuccessfulBinaryExport(driver, increasedHugeCustom, MaxSmartBytesFor512KbLimit, minChunks: 5, maxElapsedMs: 45_000);
            Assert.True(
                increasedHugeCustom.Chunks < defaultLimitHugeSmart.Chunks / 5,
                $"Expected far fewer chunks for 10.28 MB image with 512 KB limit ({increasedHugeCustom.Chunks}) than 30 KB limit ({defaultLimitHugeSmart.Chunks}).");
            _output.WriteLine($"[Net11][2MB][10.28MB sunset 2560x1440 PNG] custom-512KB: {increasedHugeCustom}");

            AssertCircuitHealthyAndNoSevereConsoleErrors(driver);
        }
    }

    protected void Run100MbSmartChunking(string targetVersion)
    {
        using TempLargeBmpImage large100Mb = TempLargeBmpImage.Create();
        OperationMetrics phaseAFileStream;

        // Phase A: Default 32 KB SignalR limit (zero-copy 100 MiB import/export + full 100 MiB auto 30 KB smart-chunked stream)
        using (BlazorServerTestHost defaultHost = BlazorServerTestHost.Start(targetVersion, DefaultSignalRLimitBytes))
        using (ChromeDriver driver = CreateDriver())
        {
            driver.Navigate().GoToUrl(defaultHost.BaseUrl);
            WaitForBlazorServerCircuitReady(driver);

            ConfigureExport(driver, width: 1280, height: 720, mimeType: "image/jpeg");
            UploadImageAndWaitReady(driver, "server-file-input", large100Mb.FilePath, timeoutSeconds: 90);
            OperationMetrics importMetrics = ReadMetrics(driver);
            Assert.Equal("success", importMetrics.Status);
            Assert.Equal(large100Mb.ByteLength, importMetrics.TotalBytes);
            _output.WriteLine($"[{targetVersion}][32KB][100MiB BMP] zero-copy import: {importMetrics}");

            // Zero-copy Object URL crop export on 100 MiB image
            OperationMetrics objectUrlExport = TriggerAndWaitOperation(driver, "btn-crop-object-url", "object-url", timeoutSeconds: 60);
            Assert.Equal("success", objectUrlExport.Status);
            Assert.True(objectUrlExport.ValidHeader, "Zero-copy Object URL export on 100 MiB image did not return a blob: URL.");
            AssertPreviewImageRendered(driver);
            DismissMudDialogIfPresent(driver);
            _output.WriteLine($"[{targetVersion}][32KB][100MiB BMP] object-url crop: {objectUrlExport}");

            // Smart-chunked cropped export on 100 MiB image under strict 32 KB SignalR limit
            OperationMetrics smartCropExport = TriggerAndWaitOperation(driver, "btn-crop-smart-chunks", "smart-chunks", timeoutSeconds: 60);
            AssertSuccessfulBinaryExport(driver, smartCropExport, MaxSmartBytesFor30KbLimit, minChunks: 2, maxElapsedMs: 45_000);
            _output.WriteLine($"[{targetVersion}][32KB][100MiB BMP] smart-chunks crop: {smartCropExport}");

            // Full ~100 MiB lossless binary streaming via readBlobInChunks under strict 32 KB SignalR limit (auto 30 KB Base64 smart chunks)
            phaseAFileStream = TriggerAndWaitOperation(driver, "btn-file-smart-chunks", "file-smart-chunks", timeoutSeconds: 180);
            Assert.True(
                string.Equals(phaseAFileStream.Status, "success", StringComparison.Ordinal),
                $"[{targetVersion}] 100 MiB smart-chunk stream failed: {phaseAFileStream.Error}");
            Assert.Equal(large100Mb.ByteLength, phaseAFileStream.TotalBytes);
            Assert.Equal(large100Mb.Sha256Hex, phaseAFileStream.Sha256);
            Assert.True(phaseAFileStream.ValidHeader, "Streamed 100 MiB BMP did not preserve BM header.");
            Assert.InRange(phaseAFileStream.MaxChunkBytes, 1, MaxSmartBytesFor30KbLimit);
            Assert.True(phaseAFileStream.Chunks >= 4_500, $"Expected >= 4,500 chunks for 100 MiB at 30 KB Base64 limit, got {phaseAFileStream.Chunks}.");
            double throughputA = phaseAFileStream.ElapsedMs > 0
                ? (phaseAFileStream.TotalBytes / (1024.0 * 1024.0)) / (phaseAFileStream.ElapsedMs / 1000.0)
                : 0;
            _output.WriteLine($"[{targetVersion}][32KB][100MiB BMP] full-file smart-chunks: {phaseAFileStream} ({throughputA:F2} MiB/s)");

            AssertCircuitHealthyAndNoSevereConsoleErrors(driver);
        }

        // Phase B: Increased 2 MB SignalR limit + custom chunk size (full 100 MiB lossless SHA-256 stream).
        // Note: ASP.NET Core .NET 6 RemoteJSRuntime.ReceiveByteArray enforces a hardcoded 32,768 B incoming byte[] ceiling
        // (lifted in .NET 7+ to honor HubOptions.MaximumReceiveMessageSize), so .NET 6 scales up to 42 KB (maxSafeBytes = 32,064 B),
        // while .NET 7-.NET 11 scale up to 512 KB (maxSafeBytes = 393,024 B).
        bool isNet6 = string.Equals(targetVersion, "Net6", StringComparison.OrdinalIgnoreCase);
        int phaseBChunkSize = isNet6 ? 42 * 1024 : CustomIncreasedChunkSizeBytes;
        int phaseBMaxAllowedChunkBytes = CalculateBase64MaxSafeBytes(phaseBChunkSize);

        using (BlazorServerTestHost increasedHost = BlazorServerTestHost.Start(targetVersion, IncreasedSignalRLimitBytes))
        using (ChromeDriver driver = CreateDriver())
        {
            driver.Navigate().GoToUrl($"{increasedHost.BaseUrl}/?chunkSize={phaseBChunkSize}");
            WaitForBlazorServerCircuitReady(driver);

            UploadImageAndWaitReady(driver, "server-file-input", large100Mb.FilePath, timeoutSeconds: 90);

            OperationMetrics phaseBFileStream = TriggerAndWaitOperation(driver, "btn-file-custom-chunks", "file-custom-chunks", timeoutSeconds: 120);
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

            double throughputB = phaseBFileStream.ElapsedMs > 0
                ? (phaseBFileStream.TotalBytes / (1024.0 * 1024.0)) / (phaseBFileStream.ElapsedMs / 1000.0)
                : 0;
            _output.WriteLine($"[{targetVersion}][2MB][100MiB BMP] full-file custom-{phaseBChunkSize / 1024}KB: {phaseBFileStream} ({throughputB:F2} MiB/s)");

            AssertCircuitHealthyAndNoSevereConsoleErrors(driver);
        }
    }

    protected void Run100Mb4MbSignalRScaling()
    {
        using TempLargeBmpImage large100Mb = TempLargeBmpImage.Create();

        using BlazorServerTestHost host4Mb = BlazorServerTestHost.Start("Net11", LargeSignalRLimitBytes);
        using ChromeDriver driver = CreateDriver();

        driver.Navigate().GoToUrl($"{host4Mb.BaseUrl}/?chunkSize={LargeCustomChunkSizeBytes}");
        WaitForBlazorServerCircuitReady(driver);

        UploadImageAndWaitReady(driver, "server-file-input", large100Mb.FilePath, timeoutSeconds: 90);

        OperationMetrics metrics = TriggerAndWaitOperation(driver, "btn-file-custom-chunks", "file-custom-chunks", timeoutSeconds: 120);
        Assert.True(
            string.Equals(metrics.Status, "success", StringComparison.Ordinal),
            $"[Net11][4MB] 100 MiB custom-2MB stream failed: {metrics.Error}");
        Assert.Equal(large100Mb.ByteLength, metrics.TotalBytes);
        Assert.Equal(large100Mb.Sha256Hex, metrics.Sha256);
        Assert.True(metrics.ValidHeader, "Streamed 100 MiB BMP (4 MB SignalR) did not preserve BM header.");
        Assert.InRange(metrics.MaxChunkBytes, 1, MaxSmartBytesFor2MbLimit);
        Assert.True(metrics.Chunks <= 1700, $"Expected dramatic frame reduction with 2 MB chunk budget on 4 MB SignalR, got {metrics.Chunks}.");

        double throughput = metrics.ElapsedMs > 0
            ? (metrics.TotalBytes / (1024.0 * 1024.0)) / (metrics.ElapsedMs / 1000.0)
            : 0;
        _output.WriteLine($"[Net11][4MB][100MiB BMP] full-file custom-2048KB: {metrics} ({throughput:F2} MiB/s)");

        AssertCircuitHealthyAndNoSevereConsoleErrors(driver);
    }

    private static void ConfigureExport(ChromeDriver driver, int? width, int? height, string mimeType)
    {
        ((IJavaScriptExecutor)driver).ExecuteScript(
            "const setVal = (sel, val) => { const el = document.querySelector(sel); el.value = val; el.dispatchEvent(new Event('change', { bubbles: true })); };" +
            "setVal('[data-testid=\"crop-width\"]', arguments[0]);" +
            "setVal('[data-testid=\"crop-height\"]', arguments[1]);" +
            "setVal('[data-testid=\"crop-format\"]', arguments[2]);",
            width?.ToString() ?? string.Empty,
            height?.ToString() ?? string.Empty,
            mimeType);
        Thread.Sleep(150);
    }

    private static void UploadImageAndWaitReady(ChromeDriver driver, string inputTestId, string imagePath, int timeoutSeconds = 45)
    {
        WebDriverWait wait = CreateWait(driver, timeoutSeconds);
        IWebElement statusElement = driver.FindElement(By.CssSelector("[data-testid='server-crop-status']"));
        string previousSrc = statusElement.GetAttribute("data-src") ?? string.Empty;

        IWebElement fileInput = driver.FindElement(By.CssSelector($"[data-testid='{inputTestId}']"));
        fileInput.SendKeys(imagePath);

        try
        {
            wait.Until(d =>
            {
                IWebElement status = d.FindElement(By.CssSelector("[data-testid='server-crop-status']"));
                string currentSrc = status.GetAttribute("data-src") ?? string.Empty;
                string currentStatus = status.GetAttribute("data-status") ?? string.Empty;
                string cropperReady = status.GetAttribute("data-cropper-ready") ?? string.Empty;

                if (string.Equals(currentStatus, "error", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException($"Image upload failed: {status.GetAttribute("data-error")}");
                }

                return !string.Equals(currentSrc, previousSrc, StringComparison.Ordinal)
                    && currentSrc.StartsWith("blob:", StringComparison.OrdinalIgnoreCase)
                    && string.Equals(cropperReady, "true", StringComparison.OrdinalIgnoreCase);
            });
        }
        catch (WebDriverTimeoutException ex)
        {
            throw new WebDriverTimeoutException(BuildDiagnostics(driver, $"UploadImageAndWaitReady timed out for {inputTestId} ({Path.GetFileName(imagePath)})."), ex);
        }
    }

    private static OperationMetrics TriggerAndWaitOperation(ChromeDriver driver, string buttonTestId, string expectedMode, int timeoutSeconds = 60)
    {
        WebDriverWait wait = CreateWait(driver, timeoutSeconds);
        IWebElement button = wait.Until(d =>
        {
            IWebElement el = d.FindElement(By.CssSelector($"[data-testid='{buttonTestId}']"));
            return el.Displayed && el.Enabled ? el : null;
        })!;

        ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", button);

        try
        {
            wait.Until(d =>
            {
                IWebElement status = d.FindElement(By.CssSelector("[data-testid='server-crop-status']"));
                string mode = status.GetAttribute("data-mode") ?? string.Empty;
                string state = status.GetAttribute("data-status") ?? string.Empty;

                return string.Equals(mode, expectedMode, StringComparison.Ordinal)
                    && (string.Equals(state, "success", StringComparison.Ordinal)
                        || string.Equals(state, "error", StringComparison.Ordinal));
            });
        }
        catch (WebDriverTimeoutException ex)
        {
            throw new WebDriverTimeoutException(BuildDiagnostics(driver, $"TriggerAndWaitOperation timed out for {buttonTestId} (expectedMode={expectedMode})."), ex);
        }

        return ReadMetrics(driver);
    }

    private static OperationMetrics ReadMetrics(ChromeDriver driver)
    {
        IWebElement status = driver.FindElement(By.CssSelector("[data-testid='server-crop-status']"));
        return new OperationMetrics(
            Status: status.GetAttribute("data-status") ?? string.Empty,
            Mode: status.GetAttribute("data-mode") ?? string.Empty,
            TotalBytes: long.Parse(status.GetAttribute("data-bytes") ?? "0"),
            Chunks: int.Parse(status.GetAttribute("data-chunks") ?? "0"),
            MaxChunkBytes: int.Parse(status.GetAttribute("data-max-chunk-bytes") ?? "0"),
            ElapsedMs: long.Parse(status.GetAttribute("data-elapsed-ms") ?? "0"),
            ValidHeader: string.Equals(status.GetAttribute("data-valid-header"), "true", StringComparison.OrdinalIgnoreCase),
            Sha256: status.GetAttribute("data-sha256") ?? string.Empty,
            Error: status.GetAttribute("data-error") ?? string.Empty);
    }

    private static void AssertSuccessfulBinaryExport(
        ChromeDriver driver,
        OperationMetrics metrics,
        int maxAllowedChunkBytes,
        int minChunks,
        long maxElapsedMs)
    {
        Assert.True(
            string.Equals(metrics.Status, "success", StringComparison.Ordinal),
            $"Expected status 'success' for {metrics.Mode}, got '{metrics.Status}'. Error: {metrics.Error}");
        Assert.True(metrics.ValidHeader, $"Received bytes for {metrics.Mode} did not have a valid JPEG/PNG header.");
        Assert.True(metrics.TotalBytes > 0, $"Expected > 0 bytes for {metrics.Mode}.");
        Assert.True(metrics.Chunks >= minChunks, $"Expected >= {minChunks} chunks for {metrics.Mode}, got {metrics.Chunks}.");
        Assert.True(
            metrics.MaxChunkBytes > 0 && metrics.MaxChunkBytes <= maxAllowedChunkBytes,
            $"Expected max chunk size in (0, {maxAllowedChunkBytes}], got {metrics.MaxChunkBytes}.");
        Assert.True(
            metrics.ElapsedMs < maxElapsedMs,
            $"Expected {metrics.Mode} to finish in < {maxElapsedMs} ms, took {metrics.ElapsedMs} ms.");

        AssertPreviewImageRendered(driver);
    }

    private static void AssertPreviewImageRendered(ChromeDriver driver)
    {
        WebDriverWait wait = CreateWait(driver, 15);
        wait.Until(d =>
        {
            object? result = ((IJavaScriptExecutor)d).ExecuteScript(
                "const img = document.querySelector('[data-testid=\"server-cropped-preview\"]');" +
                "return Boolean(img && img.complete && img.naturalWidth > 0 && img.naturalHeight > 0);");
            return result is true;
        });
    }

    private static void DismissMudDialogIfPresent(ChromeDriver driver)
    {
        try
        {
            IReadOnlyCollection<IWebElement> closeButtons = driver.FindElements(By.CssSelector(".mud-dialog .mud-button-close, .mud-dialog button[aria-label='Close'], .mud-dialog-close-button"));
            if (closeButtons.Count > 0)
            {
                ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", closeButtons.First());
            }
            else
            {
                driver.FindElement(By.TagName("body")).SendKeys(Keys.Escape);
            }

            Thread.Sleep(150);
        }
        catch (WebDriverException)
        {
        }
    }

    private static void WaitForBlazorServerCircuitReady(ChromeDriver driver)
    {
        WebDriverWait wait = CreateWait(driver, 30);
        try
        {
            wait.Until(d =>
            {
                object? ready = ((IJavaScriptExecutor)d).ExecuteScript(
                    "const status = document.querySelector('[data-testid=\"server-crop-status\"]');" +
                    "const input = document.querySelector('[data-testid=\"server-file-input\"]');" +
                    "return Boolean(status && input && status.getAttribute('data-interactive') === 'true');");
                return ready is true;
            });
        }
        catch (WebDriverTimeoutException ex)
        {
            throw new WebDriverTimeoutException(BuildDiagnostics(driver, "WaitForBlazorServerCircuitReady timed out."), ex);
        }
    }

    private static string BuildDiagnostics(ChromeDriver driver, string message)
    {
        string statusAttrs = string.Empty;
        try
        {
            statusAttrs = (string?)((IJavaScriptExecutor)driver).ExecuteScript(
                "const el = document.querySelector('[data-testid=\"server-crop-status\"]');" +
                "return el ? Array.from(el.attributes).map(a => a.name + '=' + a.value).join(', ') : '<missing>';") ?? "<null>";
        }
        catch (WebDriverException)
        {
        }

        string consoleLogs = string.Empty;
        try
        {
            consoleLogs = string.Join(
                Environment.NewLine,
                driver.Manage().Logs.GetLog(LogType.Browser).Select(l => $"[{l.Level}] {l.Message}"));
        }
        catch (WebDriverException)
        {
        }

        return $"{message}{Environment.NewLine}URL: {driver.Url}{Environment.NewLine}StatusAttrs: {statusAttrs}{Environment.NewLine}BrowserLogs:{Environment.NewLine}{consoleLogs}";
    }

    private static void AssertCircuitHealthyAndNoSevereConsoleErrors(ChromeDriver driver)
    {
        object? errorUiVisible = ((IJavaScriptExecutor)driver).ExecuteScript(
            "const err = document.getElementById('blazor-error-ui');" +
            "const recon = document.getElementById('components-reconnect-modal');" +
            "const errShown = err && window.getComputedStyle(err).display !== 'none';" +
            "const reconShown = recon && recon.classList.contains('components-reconnect-show');" +
            "return Boolean(errShown || reconShown);");
        Assert.False(errorUiVisible is true, "Blazor Server circuit disconnected or displayed #blazor-error-ui.");

        try
        {
            IReadOnlyCollection<LogEntry> logs = driver.Manage().Logs.GetLog(LogType.Browser);
            List<LogEntry> severeErrors = logs
                .Where(log => log.Level == LogLevel.Severe
                    && !log.Message.Contains("fengyuanchen.github.io", StringComparison.OrdinalIgnoreCase)
                    && !log.Message.Contains("not-found-image.jpg", StringComparison.OrdinalIgnoreCase)
                    && !log.Message.Contains("Permissions policy violation: unload is not allowed", StringComparison.OrdinalIgnoreCase))
                .ToList();

            Assert.True(
                severeErrors.Count == 0,
                $"Unexpected severe browser console errors:{Environment.NewLine}{string.Join(Environment.NewLine, severeErrors.Select(e => e.Message))}");
        }
        catch (WebDriverException)
        {
        }
    }

    private static WebDriverWait CreateWait(ChromeDriver driver, int timeoutSeconds)
    {
        WebDriverWait wait = new(driver, TimeSpan.FromSeconds(timeoutSeconds))
        {
            PollingInterval = TimeSpan.FromMilliseconds(200)
        };
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
        return wait;
    }

    private static ChromeDriver CreateDriver()
    {
        ChromeOptions options = new();
        if (!SeleniumTestFixture.IsHeaded)
        {
            options.AddArgument("--headless=new");
        }

        options.AddArgument("--disable-gpu");
        options.AddArgument("--no-sandbox");
        options.AddArgument("--disable-dev-shm-usage");
        options.AddArgument("--window-size=1440,1200");
        options.AddArgument($"--user-data-dir={Path.Combine(Path.GetTempPath(), "CropperBlazorServerE2E", Guid.NewGuid().ToString("N"))}");
        options.AcceptInsecureCertificates = true;
        options.SetLoggingPreference(LogType.Browser, LogLevel.All);

        return new ChromeDriver(options);
    }

    private static string GetExistingProjectImagePath(string fileName)
    {
        string repoRoot = FindRepoRoot();
        string testAssetPath = Path.Combine(repoRoot, "src", "Cropper.Blazor", "Cropper.Blazor.IntegrationTests", "TestAssets", fileName);
        if (File.Exists(testAssetPath))
        {
            return testAssetPath;
        }

        string path = Path.Combine(repoRoot, "src", "Cropper.Blazor", "Client", "wwwroot", "images", fileName);
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Expected project test image not found: {path}", path);
        }

        return path;
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "examples"))
                && Directory.Exists(Path.Combine(directory.FullName, "src", "Cropper.Blazor")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root containing examples/ and src/Cropper.Blazor/.");
    }

    private sealed record OperationMetrics(
        string Status,
        string Mode,
        long TotalBytes,
        int Chunks,
        int MaxChunkBytes,
        long ElapsedMs,
        bool ValidHeader,
        string Sha256,
        string Error)
    {
        public override string ToString() =>
            $"status={Status}, mode={Mode}, bytes={TotalBytes:N0}, chunks={Chunks}, maxChunk={MaxChunkBytes:N0}B, elapsed={ElapsedMs}ms, validHeader={ValidHeader}";
    }

    private sealed class BlazorServerTestHost : IDisposable
    {
        private readonly Process _process;

        private BlazorServerTestHost(Process process, string baseUrl)
        {
            _process = process;
            BaseUrl = baseUrl;
        }

        public string BaseUrl { get; }

        public static BlazorServerTestHost Start(string targetVersion, long signalRMaxReceiveMessageSize)
        {
            string repoRoot = FindRepoRoot();
            const string projectName = "Cropper.Blazor.Server";
            string projectDir = Path.Combine(repoRoot, "examples", projectName);
            string projectPath = Path.Combine(projectDir, $"{projectName}.csproj");
            string tfm = targetVersion.ToLowerInvariant() + ".0";

            EnsureBuilt(projectPath, tfm, repoRoot);

            string binDir = Path.Combine(projectDir, "bin", "Debug", tfm);
            string assemblyPath = Path.Combine(binDir, $"{projectName}.dll");
            if (!File.Exists(assemblyPath))
            {
                throw new FileNotFoundException($"Built Blazor Server assembly not found: {assemblyPath}", assemblyPath);
            }

            int port = GetFreeTcpPort();
            string baseUrl = $"http://127.0.0.1:{port}";

            ProcessStartInfo startInfo = new()
            {
                FileName = "dotnet",
                Arguments = $"\"{assemblyPath}\" --urls {baseUrl}",
                WorkingDirectory = projectDir,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
            startInfo.Environment["DOTNET_ROLL_FORWARD"] = "Major";
            startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
            startInfo.Environment["CROPPER_SIGNALR_MAX_RECEIVE_MESSAGE_SIZE"] = signalRMaxReceiveMessageSize.ToString();

            string staticWebAssetsManifest = Path.Combine(binDir, $"{projectName}.staticwebassets.runtime.json");
            if (File.Exists(staticWebAssetsManifest))
            {
                startInfo.Environment["ASPNETCORE_STATICWEBASSETS"] = staticWebAssetsManifest;
            }

            List<string> logs = new();
            Process process = Process.Start(startInfo)
                ?? throw new InvalidOperationException($"Could not start {projectName} ({tfm}).");

            process.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (logs) logs.Add(e.Data); };
            process.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (logs) logs.Add(e.Data); };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            WaitForReady(process, baseUrl, $"{projectName} ({tfm})", logs);

            return new BlazorServerTestHost(process, baseUrl);
        }

        private static void EnsureBuilt(string projectPath, string tfm, string workingDirectory)
        {
            ExampleProjectBuildCache.EnsureBuilt(projectPath, tfm, workingDirectory);
        }

        private static void WaitForReady(Process process, string baseUrl, string projectName, List<string> logs)
        {
            using HttpClient httpClient = new();
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(60);
            Exception? lastException = null;

            while (DateTimeOffset.UtcNow < deadline)
            {
                if (process.HasExited)
                {
                    string logText;
                    lock (logs) logText = string.Join(Environment.NewLine, logs);
                    throw new InvalidOperationException(
                        $"{projectName} exited prematurely with code {process.ExitCode}.{Environment.NewLine}{logText}");
                }

                try
                {
                    using HttpResponseMessage response = httpClient.GetAsync(baseUrl).GetAwaiter().GetResult();
                    if ((int)response.StatusCode < 500)
                    {
                        return;
                    }
                }
                catch (Exception ex)
                {
                    lastException = ex;
                }

                Thread.Sleep(300);
            }

            string capturedLogs;
            lock (logs) capturedLogs = string.Join(Environment.NewLine, logs);
            throw new TimeoutException(
                $"{projectName} did not become ready at {baseUrl}.{Environment.NewLine}{capturedLogs}",
                lastException);
        }

        private static int GetFreeTcpPort()
        {
            TcpListener listener = new(IPAddress.Loopback, 0);
            listener.Start();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();
            return port;
        }

        public void Dispose()
        {
            try
            {
                if (!_process.HasExited)
                {
                    _process.Kill(entireProcessTree: true);
                }
            }
            catch (InvalidOperationException)
            {
            }
            finally
            {
                _process.Dispose();
            }
        }
    }
}
