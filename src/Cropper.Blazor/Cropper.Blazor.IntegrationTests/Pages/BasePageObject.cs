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
}

