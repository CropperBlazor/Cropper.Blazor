using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;

namespace Cropper.Blazor.IntegrationTests;

internal static class ExampleTestHarness
{
    public static WebDriverWait CreateWait(ChromeDriver driver, int timeoutSeconds)
    {
        WebDriverWait wait = new(driver, TimeSpan.FromSeconds(timeoutSeconds))
        {
            PollingInterval = TimeSpan.FromMilliseconds(200)
        };
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));
        return wait;
    }

    public static ChromeDriverSession CreateDriver(string profileFolderName, bool disableCache = false, bool respectHeadedMode = false)
    {
        string profileDirectory = Path.Combine(Path.GetTempPath(), profileFolderName, Guid.NewGuid().ToString("N"));
        ChromeOptions options = new();
        if (!respectHeadedMode || !SeleniumTestFixture.IsHeaded)
        {
            options.AddArgument("--headless=new");
        }

        options.AddArguments(
            "--disable-gpu",
            "--no-sandbox",
            "--disable-dev-shm-usage",
            "--window-size=1440,1200",
            $"--user-data-dir={profileDirectory}");

        if (disableCache)
        {
            options.AddArgument("--disable-cache");
        }

        options.AcceptInsecureCertificates = true;
        options.SetLoggingPreference(LogType.Browser, LogLevel.All);

        try
        {
            return new ChromeDriverSession(new ChromeDriver(options), profileDirectory);
        }
        catch
        {
            ChromeDriverSession.TryDeleteProfileDirectory(profileDirectory);
            throw;
        }
    }

    public static string FindRepoRoot()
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

        throw new DirectoryNotFoundException("Could not locate repository root containing 'examples' and 'src/Cropper.Blazor'.");
    }

    public static string ResolveExampleProjectPath(string projectFolder)
    {
        string repoRoot = FindRepoRoot();
        string projectPath = Path.Combine(repoRoot, "examples", projectFolder, $"{projectFolder}.csproj");
        if (!File.Exists(projectPath))
        {
            throw new FileNotFoundException($"Could not locate example project at {projectPath}", projectPath);
        }

        return projectPath;
    }

    public static string GetProjectImagePath(string fileName)
    {
        string repoRoot = FindRepoRoot();
        string testAssetPath = Path.Combine(repoRoot, "src", "Cropper.Blazor", "Cropper.Blazor.IntegrationTests", "TestAssets", fileName);
        if (File.Exists(testAssetPath))
        {
            return testAssetPath;
        }

        string clientImagePath = Path.Combine(repoRoot, "src", "Cropper.Blazor", "Client", "wwwroot", "images", fileName);
        if (!File.Exists(clientImagePath))
        {
            throw new FileNotFoundException($"Expected project test image not found: {clientImagePath}", clientImagePath);
        }

        return clientImagePath;
    }
}

internal sealed class ChromeDriverSession : IDisposable
{
    public ChromeDriverSession(ChromeDriver driver, string profileDirectory)
    {
        Driver = driver;
        ProfileDirectory = profileDirectory;
    }

    public ChromeDriver Driver { get; }

    public string ProfileDirectory { get; }

    public void Dispose()
    {
        try
        {
            Driver.Quit();
        }
        catch (WebDriverException)
        {
        }
        finally
        {
            Driver.Dispose();
        }

        TryDeleteProfileDirectory(ProfileDirectory);
    }

    internal static void TryDeleteProfileDirectory(string profileDirectory)
    {
        try
        {
            if (Directory.Exists(profileDirectory))
            {
                Directory.Delete(profileDirectory, recursive: true);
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

internal sealed class ExampleWebHost : IDisposable
{
    private readonly Process _process;

    private ExampleWebHost(Process process, string baseUrl)
    {
        _process = process;
        BaseUrl = baseUrl;
    }

    public string BaseUrl { get; }

    public static ExampleWebHost Start(
        string projectPath,
        string projectName,
        string targetFramework,
        long? signalRMaxReceiveMessageSize = null,
        string? buildWorkingDirectory = null)
    {
        string projectDir = Path.GetDirectoryName(projectPath)!;
        ExampleProjectBuildCache.EnsureBuilt(projectPath, targetFramework, buildWorkingDirectory ?? projectDir);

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

        if (signalRMaxReceiveMessageSize.HasValue)
        {
            startInfo.Environment["CROPPER_SIGNALR_MAX_RECEIVE_MESSAGE_SIZE"] = signalRMaxReceiveMessageSize.Value.ToString();
        }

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

