using Cropper.Blazor.IntegrationTests.Pages;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;
using Xunit;
using Xunit.Abstractions;

namespace Cropper.Blazor.IntegrationTests;

public sealed class BlazorServerDotNet67InteropTests(ITestOutputHelper output)
{
    private const int DefaultSignalRLimitBytes = 32 * 1024;

    [Theory]
    [InlineData("Net6")]
    [InlineData("Net7")]
    public void BlazorServer_Net6AndNet7_LiveJsInterop_Receivers_Decimals_FreeRatio_And_StandaloneEvents_Work(string targetVersion)
    {
        string projectPath = ExampleTestHarness.ResolveExampleProjectPath("Cropper.Blazor.Server");
        string tfm = targetVersion.ToLowerInvariant() + ".0";

        using ExampleWebHost host = ExampleWebHost.Start(
            projectPath,
            "Cropper.Blazor.Server",
            tfm,
            DefaultSignalRLimitBytes,
            buildWorkingDirectory: ExampleTestHarness.FindRepoRoot());

        using ChromeDriverSession session = ExampleTestHarness.CreateDriver(
            $"CropperBlazorDotNet67Interop_{targetVersion}",
            disableCache: false,
            respectHeadedMode: true);

        ServerCropperPage page = new(session.Driver);
        WebDriverWait wait = ExampleTestHarness.CreateWait(session.Driver, 30);

        page.Open($"{host.BaseUrl}/interop-diagnostics");

        // Wait for Blazor Server circuit interactive + cropper ready
        wait.Until(d =>
        {
            object? ready = ((IJavaScriptExecutor)d).ExecuteScript(
                "const el = document.querySelector('[data-testid=\"diag-status\"]');" +
                "return el?.getAttribute('data-interactive') === 'true' && el?.getAttribute('data-cropper-ready') === 'true';");
            return ready is true;
        });

        // 1. Run scientific-notation GetTransformAsync, Free GetSelectionsDataAsync, CroppedCanvasReceiver, and 1-hop GetCanvasObjectUrlAsync
        ClickAndWaitDiagResult(session.Driver, wait, "diag-run-all", "all-passed", targetVersion);

        // 2. Run ImageReceiver Task<bool> backpressure + mid-stream cancellation under default 32 KB SignalR limit
        ClickAndWaitDiagResult(session.Driver, wait, "diag-run-cancel", "cancel-passed", targetVersion);

        string cancelledChunks = session.Driver
            .FindElement(By.CssSelector("[data-testid='diag-status']"))
            .GetAttribute("data-cancelled-chunks") ?? "0";
        Assert.True(int.Parse(cancelledChunks) >= 1, $"[{targetVersion}] Expected >= 1 chunk received before cancellation.");

        // 3. Run standalone <CropperSelection> MoveAsync/ResizeAsync and verify [JSInvokable] OnChange fires on .NET 6/7
        ClickAndWaitDiagResult(session.Driver, wait, "diag-run-standalone", "standalone-passed", targetVersion);

        wait.Until(d =>
        {
            string countText = d.FindElement(By.CssSelector("[data-testid='diag-status']"))
                .GetAttribute("data-standalone-changes") ?? "0";
            return int.Parse(countText) >= 1;
        });

        output.WriteLine($"[{targetVersion}] All live .NET 6/7 JS interop diagnostics passed cleanly.");
        page.AssertCircuitHealthyAndNoSevereConsoleErrors();
    }

    private static void ClickAndWaitDiagResult(
        IWebDriver driver,
        WebDriverWait wait,
        string buttonTestId,
        string expectedResult,
        string targetVersion)
    {
        IWebElement button = driver.FindElement(By.CssSelector($"[data-testid='{buttonTestId}']"));
        ((IJavaScriptExecutor)driver).ExecuteScript("arguments[0].click();", button);

        wait.Until(d =>
        {
            IWebElement status = d.FindElement(By.CssSelector("[data-testid='diag-status']"));
            string result = status.GetAttribute("data-result") ?? string.Empty;
            if (string.Equals(result, "error", StringComparison.Ordinal))
            {
                string error = status.GetAttribute("data-error") ?? "<empty>";
                throw new InvalidOperationException($"[{targetVersion}] Diagnostic '{buttonTestId}' failed: {error}");
            }

            return string.Equals(result, expectedResult, StringComparison.Ordinal);
        });
    }
}

