using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;
using Xunit.Abstractions;

namespace Cropper.Blazor.IntegrationTests;

public sealed class ExamplesDemoE2ETests
{
    private readonly ITestOutputHelper _output;

    public ExamplesDemoE2ETests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Theory]
    [InlineData("net6.0")]
    [InlineData("net7.0")]
    [InlineData("net8.0")]
    [InlineData("net9.0")]
    [InlineData("net10.0")]
    [InlineData("net11.0")]
    public void BlazorServer_AllButtons_Upload_And_HighResolutionCrop_Work(string targetFramework)
    {
        string projectPath = ResolveExampleProjectPath("Cropper.Blazor.Server");
        using ExampleWebHost host = ExampleWebHost.Start(projectPath, "Cropper.Blazor.Server", targetFramework);
        using ChromeDriver driver = CreateDriver();

        driver.Navigate().GoToUrl(host.BaseUrl);
        WaitForDemoReady(driver);

        VerifyAllDemoFlowsUploadsAndCropQuality(driver, $"Server.{targetFramework}");
    }

    [Fact]
    public void MvcWithBlazorServer_Net7_CropperPage_Loads_Uploads_And_AllButtonsWork()
    {
        string projectPath = ResolveExampleProjectPath("Cropper.MVC.With.Blazor.Server.Net7");
        using ExampleWebHost host = ExampleWebHost.Start(projectPath, "Cropper.MVC.With.Blazor.Server.Net7", "net7.0");
        using ChromeDriver driver = CreateDriver();

        // 1. Navigate to MVC root and follow the /Blazor/ nav link
        driver.Navigate().GoToUrl(host.BaseUrl);
        WebDriverWait wait = CreateWait(driver, 20);
        IWebElement blazorLink = wait.Until(d => d.FindElement(By.CssSelector("a[href='/Blazor/']")));
        blazorLink.Click();

        WaitForDemoReady(driver);
        VerifyAllDemoFlowsUploadsAndCropQuality(driver, "MVC.Net7");

        // 2. Also verify direct navigation to /Blazor redirects cleanly to /Blazor/
        driver.Navigate().GoToUrl($"{host.BaseUrl}/Blazor");
        WaitForDemoReady(driver);
        Assert.Contains("/Blazor/", driver.Url, StringComparison.OrdinalIgnoreCase);
    }

    private void VerifyAllDemoFlowsUploadsAndCropQuality(ChromeDriver driver, string label)
    {
        string largeImage = GetSampleImagePath("Landscape-Color.jpg");
        string smallImage = GetSampleImagePath("error300px.png");
        long largeImageSize = new FileInfo(largeImage).Length;

        // 1. Out-of-the-box initial image: Get Cropped Canvas (Object URL) + verify full natural pixel resolution
        ClickAndWaitSuccess(driver, "btn-crop-object-url", "object-url");
        (long croppedWidth, long croppedHeight) = GetPreviewNaturalDimensions(driver);
        Assert.True(
            croppedWidth >= 500 && croppedHeight >= 250,
            $"[{label}] Expected full-resolution cropped image (>=500x250), got {croppedWidth}x{croppedHeight}.");
        DismissMudDialogIfPresent(driver);
        _output.WriteLine($"[{label}] initial object-url crop: {croppedWidth}x{croppedHeight}");

        // 2. Out-of-the-box initial image: Get Cropped Chunks (Smart) & (Custom)
        ClickAndWaitSuccess(driver, "btn-crop-smart-chunks", "smart-chunks");
        ClickAndWaitSuccess(driver, "btn-crop-custom-chunks", "custom-chunks");

        // 3. Out-of-the-box initial image (no file uploaded yet): Stream File Chunks (Smart) & (Custom)
        ClickAndWaitSuccess(driver, "btn-file-smart-chunks", "file-smart-chunks");
        ClickAndWaitSuccess(driver, "btn-file-custom-chunks", "file-custom-chunks");

        // 4. Upload Path 1 (Zero-Copy InputFile -> Object URL): upload 1.37MB high-res image and verify upload + crop + file chunking
        UploadImageAndWaitReady(driver, "server-file-input", largeImage, "import-zero-copy", expectedMinBytes: largeImageSize);
        ClickAndWaitSuccess(driver, "btn-crop-object-url", "object-url");
        (long uploadedCropWidth, long uploadedCropHeight) = GetPreviewNaturalDimensions(driver);
        Assert.True(
            uploadedCropWidth >= 800,
            $"[{label}] Expected high-resolution crop for zero-copy uploaded image (>=800px wide), got {uploadedCropWidth}x{uploadedCropHeight}.");
        DismissMudDialogIfPresent(driver);
        _output.WriteLine($"[{label}] zero-copy uploaded object-url crop: {uploadedCropWidth}x{uploadedCropHeight}");

        ClickAndWaitSuccess(driver, "btn-crop-smart-chunks", "smart-chunks");
        ClickAndWaitSuccess(driver, "btn-crop-custom-chunks", "custom-chunks");
        ClickAndWaitSuccess(driver, "btn-file-smart-chunks", "file-smart-chunks", expectedBytes: largeImageSize);
        ClickAndWaitSuccess(driver, "btn-file-custom-chunks", "file-custom-chunks", expectedBytes: largeImageSize);

        // 5. Upload Path 2 (IBrowserFile Streaming -> GetImageUsingStreamingInBackgroundAsync): upload 300x300 PNG and verify replacement + crop
        UploadImageAndWaitReady(driver, "server-stream-file-input", smallImage, "import-stream", expectedMinBytes: 1);
        ClickAndWaitSuccess(driver, "btn-crop-object-url", "object-url");
        (long streamedCropWidth, long streamedCropHeight) = GetPreviewNaturalDimensions(driver);
        Assert.True(
            streamedCropWidth is > 0 and <= 300 && streamedCropHeight is > 0 and <= 300,
            $"[{label}] Expected stream-uploaded 300x300 image crop within 300x300, got {streamedCropWidth}x{streamedCropHeight}.");
        DismissMudDialogIfPresent(driver);
        _output.WriteLine($"[{label}] stream-uploaded object-url crop: {streamedCropWidth}x{streamedCropHeight}");

        ClickAndWaitSuccess(driver, "btn-crop-smart-chunks", "smart-chunks");
        AssertNoBlazorError(driver, label);
    }

    private static void WaitForDemoReady(ChromeDriver driver)
    {
        WebDriverWait wait = CreateWait(driver, 30);
        try
        {
            wait.Until(d =>
            {
                object? ready = ((IJavaScriptExecutor)d).ExecuteScript(
                    "const status = document.querySelector('[data-testid=\"server-crop-status\"]');" +
                    "const canvas = document.querySelector('cropper-canvas');" +
                    "const img = document.querySelector('cropper-image');" +
                    "return status?.getAttribute('data-interactive') === 'true' && status?.getAttribute('data-cropper-ready') === 'true' && Boolean(canvas) && Boolean(img);");
                return ready is bool b && b;
            });
        }
        catch (WebDriverTimeoutException ex)
        {
            string? diag = ((IJavaScriptExecutor)driver).ExecuteScript(
                "const status = document.querySelector('[data-testid=\"server-crop-status\"]');" +
                "const err = document.getElementById('blazor-error-ui');" +
                "const errVisible = err ? window.getComputedStyle(err).display : 'missing';" +
                "const attrs = status ? Array.from(status.attributes).map(a => a.name + '=' + a.value).join(', ') : 'missing';" +
                "return `url=${location.href} | errUI=${errVisible} | canvas=${Boolean(document.querySelector('cropper-canvas'))} | img=${Boolean(document.querySelector('cropper-image'))} | status=[${attrs}]`;")?.ToString();
            string logs = string.Join(Environment.NewLine, driver.Manage().Logs.GetLog(LogType.Browser).Select(l => $"[{l.Level}] {l.Message}"));
            throw new WebDriverTimeoutException($"WaitForDemoReady timed out. {diag}{Environment.NewLine}BrowserLogs:{Environment.NewLine}{logs}", ex);
        }
    }

    private static void UploadImageAndWaitReady(
        ChromeDriver driver,
        string inputTestId,
        string filePath,
        string expectedMode,
        long expectedMinBytes)
    {
        string previousSrc = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.querySelector('[data-testid=\"server-crop-status\"]')?.getAttribute('data-src') ?? '';")?.ToString() ?? string.Empty;

        IWebElement input = driver.FindElement(By.CssSelector($"[data-testid='{inputTestId}']"));
        input.SendKeys(filePath);

        WebDriverWait wait = CreateWait(driver, 30);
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
            return done is bool b && b;
        });

        string status = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.querySelector('[data-testid=\"server-crop-status\"]')?.getAttribute('data-status') ?? '';")?.ToString() ?? string.Empty;
        string error = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.querySelector('[data-testid=\"server-crop-status\"]')?.getAttribute('data-error') ?? '';")?.ToString() ?? string.Empty;
        string validHeader = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.querySelector('[data-testid=\"server-crop-status\"]')?.getAttribute('data-valid-header') ?? '';")?.ToString() ?? string.Empty;
        long bytes = long.Parse(((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.querySelector('[data-testid=\"server-crop-status\"]')?.getAttribute('data-bytes') ?? '0';")?.ToString() ?? "0");

        Assert.True(
            string.Equals(status, "success", StringComparison.Ordinal),
            $"Upload '{expectedMode}' ({inputTestId}) failed with status='{status}', error='{error}'.");
        Assert.Equal("true", validHeader);
        Assert.True(bytes >= expectedMinBytes, $"Expected uploaded bytes >= {expectedMinBytes} for '{expectedMode}', got {bytes}.");
    }

    private static void ClickAndWaitSuccess(
        ChromeDriver driver,
        string buttonTestId,
        string expectedMode,
        long? expectedBytes = null)
    {
        IWebElement button = driver.FindElement(By.CssSelector($"[data-testid='{buttonTestId}']"));
        ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", button);

        WebDriverWait wait = CreateWait(driver, 35);
        wait.Until(d =>
        {
            object? finished = ((IJavaScriptExecutor)d).ExecuteScript(
                "const s = document.querySelector('[data-testid=\"server-crop-status\"]');" +
                "if (!s) return false;" +
                "const mode = s.getAttribute('data-mode');" +
                "const st = s.getAttribute('data-status');" +
                "return mode === arguments[0] && (st === 'success' || st === 'error');",
                expectedMode);
            return finished is bool b && b;
        });

        string status = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.querySelector('[data-testid=\"server-crop-status\"]')?.getAttribute('data-status') ?? '';")?.ToString() ?? string.Empty;
        string error = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.querySelector('[data-testid=\"server-crop-status\"]')?.getAttribute('data-error') ?? '';")?.ToString() ?? string.Empty;
        string validHeader = ((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.querySelector('[data-testid=\"server-crop-status\"]')?.getAttribute('data-valid-header') ?? '';")?.ToString() ?? string.Empty;
        long bytes = long.Parse(((IJavaScriptExecutor)driver).ExecuteScript(
            "return document.querySelector('[data-testid=\"server-crop-status\"]')?.getAttribute('data-bytes') ?? '0';")?.ToString() ?? "0");

        Assert.True(
            string.Equals(status, "success", StringComparison.Ordinal),
            $"Operation '{expectedMode}' ({buttonTestId}) failed with status='{status}', error='{error}'.");
        Assert.Equal("true", validHeader);
        if (expectedBytes.HasValue)
        {
            Assert.Equal(expectedBytes.Value, bytes);
        }
    }

    private static (long Width, long Height) GetPreviewNaturalDimensions(ChromeDriver driver)
    {
        WebDriverWait wait = CreateWait(driver, 15);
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

    private static void DismissMudDialogIfPresent(ChromeDriver driver)
    {
        ((IJavaScriptExecutor)driver).ExecuteScript(
            "document.querySelector('.mud-dialog button.mud-button-close')?.click();");
    }

    private static void AssertNoBlazorError(ChromeDriver driver, string label)
    {
        object? result = ((IJavaScriptExecutor)driver).ExecuteScript(
            "const ui = document.getElementById('blazor-error-ui');" +
            "if (!ui) return false;" +
            "return window.getComputedStyle(ui).display !== 'none';");
        bool hasBlazorError = result is bool flag && flag;
        Assert.False(hasBlazorError, $"[{label}] Blazor error UI was displayed.");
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
        options.AddArguments(
            "--headless=new",
            "--disable-gpu",
            "--no-sandbox",
            "--disable-dev-shm-usage",
            "--window-size=1440,1200");
        options.SetLoggingPreference(LogType.Browser, LogLevel.All);
        return new ChromeDriver(options);
    }

    private static string ResolveExampleProjectPath(string projectFolder)
    {
        string repoRoot = FindRepoRoot();
        string projectPath = Path.Combine(repoRoot, "examples", projectFolder, $"{projectFolder}.csproj");
        if (!File.Exists(projectPath))
        {
            throw new FileNotFoundException($"Could not locate example project at {projectPath}");
        }

        return projectPath;
    }

    private static string GetSampleImagePath(string fileName)
    {
        string repoRoot = FindRepoRoot();
        string imagePath = Path.Combine(repoRoot, "src", "Cropper.Blazor", "Client", "wwwroot", "images", fileName);
        if (!File.Exists(imagePath))
        {
            throw new FileNotFoundException($"Sample image not found at {imagePath}");
        }

        return imagePath;
    }

    private static string FindRepoRoot()
    {
        DirectoryInfo? dir = new(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "examples"))
                && Directory.Exists(Path.Combine(dir.FullName, "src", "Cropper.Blazor")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root containing 'examples' and 'src/Cropper.Blazor'.");
    }

    private sealed class ExampleWebHost : IDisposable
    {
        private readonly Process _process;

        public string BaseUrl { get; }

        private ExampleWebHost(Process process, string baseUrl)
        {
            _process = process;
            BaseUrl = baseUrl;
        }

        public static ExampleWebHost Start(string projectPath, string projectName, string targetFramework)
        {
            BuildProject(projectPath, targetFramework);

            string projectDir = Path.GetDirectoryName(projectPath)!;
            string binDir = Path.Combine(projectDir, "bin", "Debug", targetFramework);
            string assemblyPath = Path.Combine(binDir, $"{projectName}.dll");
            if (!File.Exists(assemblyPath))
            {
                throw new FileNotFoundException($"Built example assembly not found at {assemblyPath}", assemblyPath);
            }

            int port = GetFreeTcpPort();
            string baseUrl = $"http://127.0.0.1:{port}";

            ProcessStartInfo startInfo = new("dotnet")
            {
                WorkingDirectory = projectDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            startInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
            startInfo.Environment["DOTNET_ROLL_FORWARD"] = "Major";
            startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
            startInfo.Environment["ASPNETCORE_URLS"] = baseUrl;

            string staticWebAssetsManifest = Path.Combine(binDir, $"{projectName}.staticwebassets.runtime.json");
            if (File.Exists(staticWebAssetsManifest))
            {
                startInfo.Environment["ASPNETCORE_STATICWEBASSETS"] = staticWebAssetsManifest;
            }

            startInfo.ArgumentList.Add(assemblyPath);
            startInfo.ArgumentList.Add("--urls");
            startInfo.ArgumentList.Add(baseUrl);

            Process process = Process.Start(startInfo)
                ?? throw new InvalidOperationException($"Failed to start {projectName} ({targetFramework}).");

            List<string> logs = [];
            process.OutputDataReceived += (_, e) => { if (e.Data is not null) { lock (logs) logs.Add(e.Data); } };
            process.ErrorDataReceived += (_, e) => { if (e.Data is not null) { lock (logs) logs.Add(e.Data); } };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            WaitForReady(process, baseUrl, $"{projectName} ({targetFramework})", logs);
            return new ExampleWebHost(process, baseUrl);
        }

        private static void BuildProject(string projectPath, string targetFramework)
        {
            ProcessStartInfo buildInfo = new("dotnet")
            {
                WorkingDirectory = Path.GetDirectoryName(projectPath)!,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            buildInfo.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";
            buildInfo.ArgumentList.Add("build");
            buildInfo.ArgumentList.Add(projectPath);
            buildInfo.ArgumentList.Add("-f");
            buildInfo.ArgumentList.Add(targetFramework);
            buildInfo.ArgumentList.Add("-c");
            buildInfo.ArgumentList.Add("Debug");
            buildInfo.ArgumentList.Add("-m:1");
            buildInfo.ArgumentList.Add("/nodeReuse:false");

            using Process process = Process.Start(buildInfo)
                ?? throw new InvalidOperationException($"Failed to start dotnet build for {projectPath} ({targetFramework}).");

            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException($"Failed to build {projectPath} ({targetFramework}).{Environment.NewLine}{stdout}{Environment.NewLine}{stderr}");
            }
        }

        private static void WaitForReady(Process process, string baseUrl, string projectName, List<string> logs)
        {
            using HttpClient httpClient = new();
            DateTimeOffset deadline = DateTimeOffset.UtcNow.AddSeconds(60);

            while (DateTimeOffset.UtcNow < deadline)
            {
                if (process.HasExited)
                {
                    string logText;
                    lock (logs) logText = string.Join(Environment.NewLine, logs);
                    throw new InvalidOperationException($"{projectName} exited prematurely with code {process.ExitCode}.{Environment.NewLine}{logText}");
                }

                try
                {
                    using HttpResponseMessage response = httpClient.GetAsync(baseUrl).GetAwaiter().GetResult();
                    if ((int)response.StatusCode < 500)
                    {
                        return;
                    }
                }
                catch (HttpRequestException)
                {
                }

                Thread.Sleep(300);
            }

            string capturedLogs;
            lock (logs) capturedLogs = string.Join(Environment.NewLine, logs);
            throw new TimeoutException($"{projectName} did not become ready at {baseUrl}.{Environment.NewLine}{capturedLogs}");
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
