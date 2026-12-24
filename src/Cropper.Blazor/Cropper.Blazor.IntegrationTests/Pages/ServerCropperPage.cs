using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace Cropper.Blazor.IntegrationTests.Pages;

internal sealed record ServerOperationMetrics(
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

internal sealed class ServerCropperPage
{
    private readonly ChromeDriver _driver;

    public ServerCropperPage(ChromeDriver driver)
    {
        _driver = driver;
    }

    public void Open(string url) => _driver.Navigate().GoToUrl(url);

    public void FollowMvcBlazorLink()
    {
        WebDriverWait wait = ExampleTestHarness.CreateWait(_driver, 20);
        IWebElement blazorLink = wait.Until(d => d.FindElement(By.CssSelector("a[href='/Blazor/']")));
        blazorLink.Click();
    }

    public void WaitForCircuitReady()
    {
        WebDriverWait wait = ExampleTestHarness.CreateWait(_driver, 30);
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
            throw new WebDriverTimeoutException(BuildDiagnostics("WaitForCircuitReady timed out."), ex);
        }
    }

    public void WaitForDemoReady()
    {
        WebDriverWait wait = ExampleTestHarness.CreateWait(_driver, 30);
        try
        {
            wait.Until(d =>
            {
                object? ready = ((IJavaScriptExecutor)d).ExecuteScript(
                    "const status = document.querySelector('[data-testid=\"server-crop-status\"]');" +
                    "const canvas = document.querySelector('cropper-canvas');" +
                    "const img = document.querySelector('cropper-image');" +
                    "return status?.getAttribute('data-interactive') === 'true' && status?.getAttribute('data-cropper-ready') === 'true' && Boolean(canvas) && Boolean(img);");
                return ready is true;
            });
        }
        catch (WebDriverTimeoutException ex)
        {
            throw new WebDriverTimeoutException(BuildDiagnostics("WaitForDemoReady timed out."), ex);
        }
    }

    public void ConfigureExport(int? width, int? height, string mimeType)
    {
        ((IJavaScriptExecutor)_driver).ExecuteScript(
            "const setVal = (sel, val) => { const el = document.querySelector(sel); el.value = val; el.dispatchEvent(new Event('change', { bubbles: true })); };" +
            "setVal('[data-testid=\"crop-width\"]', arguments[0]);" +
            "setVal('[data-testid=\"crop-height\"]', arguments[1]);" +
            "setVal('[data-testid=\"crop-format\"]', arguments[2]);",
            width?.ToString() ?? string.Empty,
            height?.ToString() ?? string.Empty,
            mimeType);
        Thread.Sleep(150);
    }

    public void UploadImageAndWaitReady(string inputTestId, string imagePath, int timeoutSeconds = 45)
    {
        WebDriverWait wait = ExampleTestHarness.CreateWait(_driver, timeoutSeconds);
        IWebElement statusElement = _driver.FindElement(By.CssSelector("[data-testid='server-crop-status']"));
        string previousSrc = statusElement.GetAttribute("data-src") ?? string.Empty;

        IWebElement fileInput = _driver.FindElement(By.CssSelector($"[data-testid='{inputTestId}']"));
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
            throw new WebDriverTimeoutException(
                BuildDiagnostics($"UploadImageAndWaitReady timed out for {inputTestId} ({Path.GetFileName(imagePath)})."),
                ex);
        }
    }

    public void UploadImageAndAssertMetrics(
        string inputTestId,
        string filePath,
        string expectedMode,
        long expectedMinBytes,
        int timeoutSeconds = 30)
    {
        string previousSrc = ((IJavaScriptExecutor)_driver).ExecuteScript(
            "return document.querySelector('[data-testid=\"server-crop-status\"]')?.getAttribute('data-src') ?? '';")?.ToString() ?? string.Empty;

        IWebElement input = _driver.FindElement(By.CssSelector($"[data-testid='{inputTestId}']"));
        input.SendKeys(filePath);

        WebDriverWait wait = ExampleTestHarness.CreateWait(_driver, timeoutSeconds);
        wait.Until(d =>
        {
            object? done = ((IJavaScriptExecutor)d).ExecuteScript(
                "const status = document.querySelector('[data-testid=\"server-crop-status\"]');" +
                "if (!status) return false;" +
                "const state = status.getAttribute('data-status');" +
                "const mode = status.getAttribute('data-mode');" +
                "const ready = status.getAttribute('data-cropper-ready');" +
                "const src = status.getAttribute('data-src') ?? '';" +
                "return mode === arguments[1] && (state === 'error' || (state === 'success' && ready === 'true' && src.startsWith('blob:') && src !== arguments[0]));",
                previousSrc,
                expectedMode);
            return done is true;
        });

        ServerOperationMetrics metrics = ReadMetrics();
        Assert.True(
            string.Equals(metrics.Status, "success", StringComparison.Ordinal),
            $"Upload '{expectedMode}' ({inputTestId}) failed with status='{metrics.Status}', error='{metrics.Error}'.");
        Assert.True(metrics.ValidHeader, $"Expected valid header for '{expectedMode}'.");
        Assert.True(metrics.TotalBytes >= expectedMinBytes, $"Expected uploaded bytes >= {expectedMinBytes} for '{expectedMode}', got {metrics.TotalBytes}.");
    }

    public ServerOperationMetrics TriggerAndWaitOperation(string buttonTestId, string expectedMode, int timeoutSeconds = 60)
    {
        WebDriverWait wait = ExampleTestHarness.CreateWait(_driver, timeoutSeconds);
        IWebElement button = wait.Until(d =>
        {
            IWebElement el = d.FindElement(By.CssSelector($"[data-testid='{buttonTestId}']"));
            return el.Displayed && el.Enabled ? el : null;
        })!;

        ((IJavaScriptExecutor)_driver).ExecuteScript("arguments[0].click();", button);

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
            throw new WebDriverTimeoutException(
                BuildDiagnostics($"TriggerAndWaitOperation timed out for {buttonTestId} (expectedMode={expectedMode})."),
                ex);
        }

        return ReadMetrics();
    }

    public ServerOperationMetrics ClickAndAssertSuccess(string buttonTestId, string expectedMode, long? expectedBytes = null, int timeoutSeconds = 35)
    {
        ServerOperationMetrics metrics = TriggerAndWaitOperation(buttonTestId, expectedMode, timeoutSeconds);
        Assert.True(
            string.Equals(metrics.Status, "success", StringComparison.Ordinal),
            $"Operation '{expectedMode}' ({buttonTestId}) failed with status='{metrics.Status}', error='{metrics.Error}'.");
        Assert.True(metrics.ValidHeader, $"Expected valid header for '{expectedMode}'.");
        if (expectedBytes.HasValue)
        {
            Assert.Equal(expectedBytes.Value, metrics.TotalBytes);
        }

        return metrics;
    }

    public ServerOperationMetrics ReadMetrics()
    {
        IWebElement status = _driver.FindElement(By.CssSelector("[data-testid='server-crop-status']"));
        return new ServerOperationMetrics(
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

    public void AssertSuccessfulBinaryExport(
        ServerOperationMetrics metrics,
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

        AssertPreviewImageRendered();
    }

    public (long Width, long Height) GetPreviewNaturalDimensions()
    {
        WebDriverWait wait = ExampleTestHarness.CreateWait(_driver, 15);
        long[] dimensions = wait.Until(d =>
        {
            object? dims = ((IJavaScriptExecutor)d).ExecuteScript(
                "const img = document.querySelector('[data-testid=\"server-cropped-preview\"]');" +
                "if (!img || !img.complete || img.naturalWidth === 0) return null;" +
                "return [img.naturalWidth, img.naturalHeight];");
            if (dims is IReadOnlyList<object> list && list.Count == 2)
            {
                return new[] { Convert.ToInt64(list[0]), Convert.ToInt64(list[1]) };
            }

            return null;
        }) ?? throw new NoSuchElementException("Cropped preview image not loaded yet.");

        return (dimensions[0], dimensions[1]);
    }

    public void AssertPreviewImageRendered()
    {
        WebDriverWait wait = ExampleTestHarness.CreateWait(_driver, 15);
        wait.Until(d =>
        {
            object? result = ((IJavaScriptExecutor)d).ExecuteScript(
                "const img = document.querySelector('[data-testid=\"server-cropped-preview\"]');" +
                "return Boolean(img && img.complete && img.naturalWidth > 0 && img.naturalHeight > 0);");
            return result is true;
        });
    }

    public void DismissMudDialogIfPresent()
    {
        try
        {
            IReadOnlyCollection<IWebElement> closeButtons = _driver.FindElements(
                By.CssSelector(".mud-dialog .mud-button-close, .mud-dialog button[aria-label='Close'], .mud-dialog-close-button"));
            if (closeButtons.Count > 0)
            {
                ((IJavaScriptExecutor)_driver).ExecuteScript("arguments[0].click();", closeButtons.First());
            }
            else
            {
                _driver.FindElement(By.TagName("body")).SendKeys(Keys.Escape);
            }

            ExampleTestHarness.CreateWait(_driver, 5).Until(d => d.FindElements(By.CssSelector(".mud-dialog")).Count == 0);
        }
        catch (WebDriverException)
        {
        }
    }

    public void AssertCircuitHealthyAndNoSevereConsoleErrors()
    {
        object? errorUiVisible = ((IJavaScriptExecutor)_driver).ExecuteScript(
            "const err = document.getElementById('blazor-error-ui');" +
            "const recon = document.getElementById('components-reconnect-modal');" +
            "const errShown = err && window.getComputedStyle(err).display !== 'none';" +
            "const reconShown = recon && recon.classList.contains('components-reconnect-show');" +
            "return Boolean(errShown || reconShown);");
        Assert.False(errorUiVisible is true, "Blazor Server circuit disconnected or displayed #blazor-error-ui.");

        try
        {
            IReadOnlyCollection<LogEntry> logs = _driver.Manage().Logs.GetLog(LogType.Browser);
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

    public void AssertNoBlazorError(string label)
    {
        object? result = ((IJavaScriptExecutor)_driver).ExecuteScript(
            "const ui = document.getElementById('blazor-error-ui');" +
            "if (!ui) return false;" +
            "return window.getComputedStyle(ui).display !== 'none';");
        Assert.False(result is true, $"[{label}] Blazor error UI was displayed.");
    }

    public string BuildDiagnostics(string message)
    {
        string statusAttrs = string.Empty;
        try
        {
            statusAttrs = (string?)((IJavaScriptExecutor)_driver).ExecuteScript(
                "const el = document.querySelector('[data-testid=\"server-crop-status\"]');" +
                "return el ? Array.from(el.attributes).map(a => a.name + '=' + a.value).join(', ') : '<missing>';") ?? "<null>";
        }
        catch (WebDriverException)
        {
        }

        string cropperState = string.Empty;
        try
        {
            cropperState = (string?)((IJavaScriptExecutor)_driver).ExecuteScript(
                "const s = window.cropper?.state;" +
                "const canvases = document.querySelectorAll('cropper-canvas').length;" +
                "if (!s) return 'no-window-cropper, canvases=' + canvases;" +
                "return JSON.stringify({ canvases, instances: s.instances.size, opts: Array.from(s.instanceOptions.entries()) });") ?? "<null>";
        }
        catch (WebDriverException)
        {
        }

        string consoleLogs = string.Empty;
        try
        {
            consoleLogs = string.Join(
                Environment.NewLine,
                _driver.Manage().Logs.GetLog(LogType.Browser).Select(l => $"[{l.Level}] {l.Message}"));
        }
        catch (WebDriverException)
        {
        }

        return $"{message}{Environment.NewLine}URL: {_driver.Url}{Environment.NewLine}StatusAttrs: {statusAttrs}{Environment.NewLine}CropperState: {cropperState}{Environment.NewLine}BrowserLogs:{Environment.NewLine}{consoleLogs}";
    }
}

