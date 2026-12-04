using OpenQA.Selenium;

namespace Cropper.Blazor.IntegrationTests.Pages;

internal sealed class DocsPage : BasePageObject
{
    public DocsPage(SeleniumTestFixture fixture) : base(fixture)
    {
    }

    public void Open(string route)
    {
        Fixture.NavigateTo(route);
        WaitForDocumentReady();
        Fixture.WaitForStartupElement(By.CssSelector(".docs-page-content, .docs-content, main, .mud-main-content"));
        AssertNoBlazorError();
    }

    public bool HasRunnableExamples()
    {
        return Fixture.Driver.FindElements(By.CssSelector(".img-container, cropper-canvas, cropper-image, .docs-example, .docs-source-code")).Count > 0;
    }

    public bool HasCodeBlocks()
    {
        return Fixture.Driver.FindElements(By.CssSelector("pre, code, .docs-code")).Count > 0;
    }

    public bool HasContractMemberSections()
    {
        return Fixture.Driver.FindElements(By.XPath("//*[normalize-space()='Properties' or normalize-space()='Methods' or normalize-space()='EventCallbacks' or normalize-space()='Description']")).Count > 0;
    }

    public void WaitForText(string expectedText)
    {
        Fixture.WaitForElement(By.XPath($"//*[contains(normalize-space(), '{expectedText}')]"));
    }

    public void WaitForInitializedCropper()
    {
        Fixture.WaitForElement(By.CssSelector("cropper-canvas"));
        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "const canvas = document.querySelector('cropper-canvas');" +
            "const image = document.querySelector('cropper-image');" +
            "const selection = document.querySelector('cropper-selection');" +
            "return !!canvas && !!image && !!selection && canvas.clientHeight > 0 && image.getBoundingClientRect().height > 0 && selection.width > 0 && selection.height > 0;"));
    }

    public void SelectPreviewTabAndVerifyViewers(string tabTitle, string previewTestId, int expectedPreviewCount)
    {
        ClickButtonByText(tabTitle);
        Fixture.WaitForElement(By.CssSelector($"[data-testid='{previewTestId}']"));
        AssertNoBlazorError();

        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "const previews = Array.from(document.querySelectorAll(`[data-testid='${arguments[0]}']`));" +
            "return previews.length === arguments[1] && previews.every(preview => {" +
            "  const rect = preview.getBoundingClientRect();" +
            "  const viewer = preview.querySelector('cropper-viewer');" +
            "  const viewerRect = viewer?.getBoundingClientRect();" +
            "  return rect.width > 0 && rect.height > 0 && !!viewer && viewer.shadowRoot?.childElementCount > 0 && viewerRect.width > 0 && viewerRect.height > 0;" +
            "});",
            previewTestId,
            expectedPreviewCount));
    }

    public void ResizeMinMaxDimensionsSelectionAndWait(int requestedWidth, int requestedHeight, int expectedWidth, int expectedHeight)
    {
        Fixture.ExecuteScript<object>(
            "const section = document.querySelector('[data-testid=\"dimensions-min-max-section\"]');" +
            "const selection = section?.querySelector('cropper-selection');" +
            "const canvas = section?.querySelector('cropper-canvas');" +
            "selection?.$change(selection.x, selection.y, arguments[0], arguments[1], selection.aspectRatio, true);" +
            "canvas?.dispatchEvent(new CustomEvent('change', { bubbles: true, cancelable: true, composed: true, detail: { x: selection.x, y: selection.y, width: arguments[0], height: arguments[1] } }));",
            requestedWidth,
            requestedHeight);

        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "const section = document.querySelector('[data-testid=\"dimensions-min-max-section\"]');" +
            "const selection = section?.querySelector('cropper-selection');" +
            "const width = Math.round(selection?.width ?? 0);" +
            "const height = Math.round(selection?.height ?? 0);" +
            "return Math.abs(width - arguments[0]) <= 2 && Math.abs(height - arguments[1]) <= 2;",
            expectedWidth,
            expectedHeight));
    }

    public bool HasLinkHref(string hrefFragment)
    {
        return Fixture.ExecuteScript<bool>(
            "return Array.from(document.querySelectorAll('a[href]')).some(a => (a.getAttribute('href') ?? '').includes(arguments[0]));",
            hrefFragment);
    }

    public string GetElementProperty(string selector, string propertyName)
    {
        return Fixture.ExecuteScript<string>(
            "const el = document.querySelector(arguments[0]); return el ? String(el[arguments[1]] ?? '') : '';",
            selector,
            propertyName);
    }

    public void UploadImageToInputAndWaitForBlobSrc(string inputElementId, string filePath)
    {
        IWebElement input = Fixture.Driver.FindElement(By.Id(inputElementId));
        input.SendKeys(filePath);

        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "const img = document.querySelector('cropper-image');" +
            "const src = img?.getAttribute('src') ?? img?.src ?? '';" +
            "return src.startsWith('blob:');"));
    }

    public string ClickTestIdAndWaitForImageSrc(string buttonTestId, string imageTestId, string expectedPrefix, string? previousSrc = null)
    {
        IWebElement button = Fixture.WaitForClickable(By.CssSelector($"[data-testid='{buttonTestId}']"));
        Fixture.ExecuteScript<object>("arguments[0].scrollIntoView({ block: 'center' });", button);
        button.Click();

        return Fixture.Wait.Until(_ =>
        {
            string? src = Fixture.ExecuteScript<string>(
                "const img = document.querySelector(`[data-testid='${arguments[0]}']`);" +
                "const value = img?.getAttribute('src') ?? '';" +
                "return value;",
                imageTestId);

            if (string.IsNullOrEmpty(src) || !src.StartsWith(expectedPrefix, StringComparison.Ordinal))
            {
                return null;
            }

            if (previousSrc is not null && string.Equals(src, previousSrc, StringComparison.Ordinal))
            {
                return null;
            }

            return src;
        })!;
    }

    public void ClickTestIdAndWaitForElementRemoved(string buttonTestId, string targetTestId)
    {
        IWebElement button = Fixture.WaitForClickable(By.CssSelector($"[data-testid='{buttonTestId}']"));
        Fixture.ExecuteScript<object>("arguments[0].scrollIntoView({ block: 'center' });", button);
        button.Click();

        Fixture.Wait.Until(_ => Fixture.Driver.FindElements(By.CssSelector($"[data-testid='{targetTestId}']")).Count == 0);
    }

    public string GetActiveCropperImageSrc()
    {
        return Fixture.ExecuteScript<string>(
            "const img = document.querySelector('cropper-image');" +
            "return img?.getAttribute('src') ?? img?.src ?? '';") ?? string.Empty;
    }

    public void WaitForActiveCropperImageSrcContains(string expectedFragment)
    {
        Fixture.Wait.Until(_ => GetActiveCropperImageSrc().Contains(expectedFragment, StringComparison.OrdinalIgnoreCase));
    }

    public void SetNumericFieldByTestId(string testId, string value)
    {
        IWebElement container = Fixture.WaitForElement(By.CssSelector($"[data-testid='{testId}']"));
        IWebElement input = string.Equals(container.TagName, "input", StringComparison.OrdinalIgnoreCase)
            ? container
            : container.FindElement(By.CssSelector("input"));
        ScrollIntoView(input);
        input.Click();
        input.SendKeys(Keys.Control + "a");
        input.SendKeys(value);
        input.SendKeys(Keys.Tab);
    }
}

