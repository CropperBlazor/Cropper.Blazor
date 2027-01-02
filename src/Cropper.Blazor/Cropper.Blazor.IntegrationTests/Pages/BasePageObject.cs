using System.Drawing;
using OpenQA.Selenium;
using Xunit;

namespace Cropper.Blazor.IntegrationTests.Pages;

internal abstract class BasePageObject
{
    protected BasePageObject(SeleniumTestFixture fixture)
    {
        Fixture = fixture;
    }

    protected SeleniumTestFixture Fixture { get; }

    public void ScrollIntoView(IWebElement element)
    {
        Fixture.ExecuteScript<object>("arguments[0].scrollIntoView({ block: 'center', inline: 'center' });", element);
    }

    public void ClickElement(IWebElement element)
    {
        ScrollIntoView(element);

        try
        {
            element.Click();
        }
        catch (ElementClickInterceptedException)
        {
            Fixture.ExecuteScript<object>("arguments[0].click();", element);
        }
    }

    public void ClickByTestId(string testId)
    {
        IWebElement element = Fixture.WaitForClickable(By.CssSelector($"[data-testid='{testId}']"));
        ClickElement(element);
    }

    public void ClickButtonByTitle(string title)
    {
        IWebElement button = Fixture.WaitForClickable(By.CssSelector($"button[title='{title}']"));
        ClickElement(button);
    }

    public void ClickButtonByText(string buttonText)
    {
        IWebElement button = Fixture.WaitForClickable(By.XPath($"//button[contains(normalize-space(), '{buttonText}')]"));
        ClickElement(button);
    }

    public void ClickButtonByExactText(string buttonText)
    {
        IWebElement button = Fixture.WaitForClickable(By.XPath($"//button[normalize-space()='{buttonText}']"));
        ClickElement(button);
    }

    public void AssertNoBlazorError()
    {
        bool hasError = Fixture.ExecuteScript<bool>(
            "const err = document.querySelector('#blazor-error-ui'); return !!err && window.getComputedStyle(err).display !== 'none';");
        Assert.False(hasError, "Blazor unhandled error banner is visible.");
        AssertNoLeakedInteropResources();
    }

    public void AssertNoLeakedInteropResources()
    {
        string? leakReport = null;

        try
        {
            Fixture.Wait.Until(_ =>
            {
                leakReport = Fixture.ExecuteScript<string>(
                    "const s = window.cropper?.state;" +
                    "if (!s) return '';" +
                    "const issues = [];" +
                    "for (const [id, instance] of s.instances.entries()) {" +
                    "  const canvas = instance?.getCropperCanvas?.();" +
                    "  if (!canvas || !canvas.isConnected) issues.push(`detached-instance:${id}`);" +
                    "}" +
                    "const checkKeys = (name, map) => {" +
                    "  if (!map) return;" +
                    "  for (const key of map.keys()) {" +
                    "    if (!s.instances.has(key)) issues.push(`orphan-${name}:${key}`);" +
                    "  }" +
                    "};" +
                    "checkKeys('eventHandlers', s.eventHandlers);" +
                    "checkKeys('instanceOptions', s.instanceOptions);" +
                    "checkKeys('resizeCleanups', s.resizeCleanups);" +
                    "checkKeys('zoomLimits', s.zoomLimits);" +
                    "checkKeys('zoomEventRatios', s.zoomEventRatios);" +
                    "checkKeys('selectionLimits', s.selectionLimits);" +
                    "checkKeys('selectionIndexLimits', s.selectionIndexLimits);" +
                    "return issues.join('; ');");

                return string.IsNullOrEmpty(leakReport);
            });
        }
        catch (WebDriverTimeoutException)
        {
            Assert.Fail($"Detected leaked JS interop resources: {leakReport}");
        }
    }

    public void DrainBrowserLogs()
    {
        try
        {
            Fixture.Driver.Manage().Logs.GetLog(LogType.Browser);
        }
        catch (WebDriverException)
        {
            // Browser log retrieval is optional depending on driver capabilities.
        }
    }

    public string ReadTestIdText(string testId)
    {
        return Fixture.ExecuteScript<string>(
            "const el = document.querySelector(`[data-testid=\"${arguments[0]}\"]`);" +
            "return el ? (el.textContent ?? '').trim() : '';",
            testId) ?? string.Empty;
    }

    public string WaitForTestIdTextContains(string testId, string expectedSubstring)
    {
        return Fixture.Wait.Until(_ =>
        {
            string text = ReadTestIdText(testId);
            return text.Contains(expectedSubstring, StringComparison.OrdinalIgnoreCase) ? text : null;
        })!;
    }

    public void WaitForNoHorizontalOverflow(string viewportLabel)
    {
        bool noOverflow = Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "return document.documentElement.scrollWidth <= window.innerWidth + 2;"));

        Assert.True(noOverflow, $"Expected no horizontal overflow at {viewportLabel}.");
    }

    public void AssertNoConsoleErrorContaining(string text)
    {
        try
        {
            IReadOnlyCollection<LogEntry> logs = Fixture.Driver.Manage().Logs.GetLog(LogType.Browser);
            Assert.DoesNotContain(logs, log => log.Level == LogLevel.Severe && log.Message.Contains(text, StringComparison.OrdinalIgnoreCase));
        }
        catch (WebDriverException)
        {
            // Browser log retrieval is optional depending on driver capabilities.
        }
    }

    public IDisposable WithViewport(int width, int height)
    {
        Size originalSize = Fixture.Driver.Manage().Window.Size;
        Fixture.Driver.Manage().Window.Size = new Size(width, height);
        int tolerance = width < 520 ? Math.Max(80, 540 - width) : 80;
        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "return Math.abs(window.innerWidth - arguments[0]) <= arguments[1];",
            width,
            tolerance));
        return new ViewportScope(Fixture, originalSize);
    }

    public void RunWithDiagnostics(string testName, Action scenario)
    {
        try
        {
            scenario();
        }
        catch
        {
            string artifactsDirectory = Fixture.CaptureDiagnostics(testName);
            Fixture.PauseForInspection($"Test '{testName}' failed. Diagnostics captured in: {artifactsDirectory}");
            throw;
        }
    }

    protected void WaitForDocumentReady()
    {
        Fixture.Wait.Until(driver =>
            ((IJavaScriptExecutor)driver).ExecuteScript("return document.readyState")?.Equals("complete") == true);
    }

    private sealed class ViewportScope : IDisposable
    {
        private readonly SeleniumTestFixture _fixture;
        private readonly Size _originalSize;

        public ViewportScope(SeleniumTestFixture fixture, Size originalSize)
        {
            _fixture = fixture;
            _originalSize = originalSize;
        }

        public void Dispose()
        {
            _fixture.Driver.Manage().Window.Size = _originalSize;
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return Math.abs(window.innerWidth - arguments[0]) <= 80;",
                _originalSize.Width));
        }
    }
}

