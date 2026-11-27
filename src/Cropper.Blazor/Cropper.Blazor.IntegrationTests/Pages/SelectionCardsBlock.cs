using OpenQA.Selenium;

namespace Cropper.Blazor.IntegrationTests.Pages;

internal sealed class SelectionCardsBlock : BasePageObject
{
    public SelectionCardsBlock(SeleniumTestFixture fixture) : base(fixture)
    {
    }

    public bool IsEnabled()
    {
        return Fixture.ExecuteScript<bool>(
            "return document.querySelector('[data-testid=\"advanced-selection-figures\"]')?.getAttribute('data-enabled') === 'true';");
    }

    public void OpenLayersTab()
    {
        ClickByTestId("inspector-tab-selections");
        Fixture.WaitForElement(By.CssSelector("[data-testid='advanced-selection-figures']"));
    }

    public void Enable()
    {
        OpenLayersTab();

        if (!IsEnabled())
        {
            ClickByTestId("allow-advanced-selection-figures");
            WaitForEnabled(true);
        }
    }

    public void RemoveCard(int cardIndex)
    {
        IWebElement button = Fixture.WaitForClickable(
            By.XPath($"(//*[@data-testid='selection-card'])[{cardIndex + 1}]//button[normalize-space()='Remove']"));
        ClickElement(button);
    }

    public void WaitForEnabled(bool expected)
    {
        Fixture.Wait.Until(_ => IsEnabled() == expected);
    }

    public void StartThreeStyledSelections()
    {
        ClickButtonByText("Start 3 styled selections");
        WaitForCardCountAtLeast(3);
    }

    public void AddFiveStyledSelections()
    {
        ClickByTestId("add-five-selection-figures");
        WaitForCardCountAtLeast(5);
    }

    public long GetCardCount()
    {
        return Fixture.ExecuteScript<long>("return document.querySelectorAll('[data-testid=\"selection-card\"]').length;");
    }

    public void WaitForCardCountAtLeast(long minCount)
    {
        Fixture.Wait.Until(_ => GetCardCount() >= minCount);
    }

    public void MoveCardRight(int cardIndex)
    {
        IWebElement button = Fixture.WaitForClickable(
            By.CssSelector($"[data-testid='selection-card']:nth-of-type({cardIndex + 1}) [data-testid='selection-card-move-right']"));
        ClickElement(button);
    }

    public void ResizeCardWide(int cardIndex)
    {
        IWebElement button = Fixture.WaitForClickable(
            By.CssSelector($"[data-testid='selection-card']:nth-of-type({cardIndex + 1}) [data-testid='selection-card-size-wide']"));
        ClickElement(button);
    }

    public void ExportCardInBackground(int cardIndex)
    {
        IWebElement button = Fixture.WaitForClickable(
            By.CssSelector($"[data-testid='selection-card']:nth-of-type({cardIndex + 1}) [data-testid='selection-card-export']"));
        ClickElement(button);
    }

    public void SetCardLimitInput(int cardIndex, string inputTestId, string value)
    {
        IWebElement input = Fixture.WaitForClickable(
            By.CssSelector($"[data-testid='selection-card']:nth-of-type({cardIndex + 1}) input[data-testid='{inputTestId}']"));
        ScrollIntoView(input);
        input.Click();
        input.SendKeys(Keys.Control + "a");
        input.SendKeys(Keys.Backspace);
        input.SendKeys(value);
        input.SendKeys(Keys.Tab);
    }

    public void WaitForCardViewersBound(int expectedCount)
    {
        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "const cards = Array.from(document.querySelectorAll('[data-testid=\"selection-card\"]'));" +
            "const previews = Array.from(document.querySelectorAll('[data-testid=\"selection-card-preview\"]'));" +
            "const selections = Array.from(document.querySelectorAll('.img-container cropper-selection'));" +
            "if (cards.length < arguments[0] || previews.length < arguments[0] || selections.length < arguments[0]) return false;" +
            "return previews.slice(0, arguments[0]).every((preview, index) => {" +
            "  const viewer = preview.querySelector('cropper-viewer');" +
            "  const rect = viewer?.getBoundingClientRect();" +
            "  return !!viewer && rect && rect.width > 0 && rect.height > 0 && viewer.$selection === selections[index];" +
            "});",
            expectedCount));
    }
}

