using OpenQA.Selenium;

namespace Cropper.Blazor.IntegrationTests.Pages;

internal sealed class DemoPage : BasePageObject
{
    public DemoPage(SeleniumTestFixture fixture) : base(fixture)
    {
        Cropper = new CropperBlock(fixture);
        SelectionCards = new SelectionCardsBlock(fixture);
        Settings = new SettingsBlock(fixture);
        DataPreview = new DataPreviewBlock(fixture);
        Dialog = new DialogBlock(fixture, Cropper);
    }

    public CropperBlock Cropper { get; }

    public SelectionCardsBlock SelectionCards { get; }

    public SettingsBlock Settings { get; }

    public DataPreviewBlock DataPreview { get; }

    public DialogBlock Dialog { get; }

    public void Open(string route = "/demo")
    {
        Fixture.NavigateTo(route);
        WaitForDocumentReady();
        Fixture.WaitForStartupElement(By.CssSelector("cropper-canvas"));
        Fixture.WaitForStartupElement(By.CssSelector("cropper-selection"));
        AssertNoBlazorError();
    }

    public void SelectInspectorTab(string tabTestId)
    {
        ClickByTestId(tabTestId);
    }

    public void OpenStudioDialogFromFooter(string footerTestId)
    {
        ClickByTestId(footerTestId);
        Fixture.WaitForElement(By.CssSelector("[data-testid='studio-dialog-close']"));
    }

    public void CloseStudioDialog()
    {
        ClickByTestId("studio-dialog-close");
    }

    public void SelectFace(string faceTestId)
    {
        ClickByTestId(faceTestId);
    }

    public void ClickAndWaitForExportDialog(string buttonText)
    {
        ClickButtonByText(buttonText);
        Dialog.WaitForCroppedCanvasDialog();
    }

    public void ClickTestIdAndWaitForExportDialog(string testId)
    {
        ClickByTestId(testId);
        Dialog.WaitForCroppedCanvasDialog();
    }

    public string GetLastExportStatus()
    {
        return Fixture.ExecuteScript<string>(
            "return document.querySelector('[data-testid=\"last-export-status\"]')?.textContent?.trim() ?? '';");
    }

    public bool HasSnackbarMessage(string textFragment)
    {
        return Fixture.ExecuteScript<bool>(
            "return Array.from(document.querySelectorAll('.mud-snackbar')).some(el => el.textContent.toLowerCase().includes(arguments[0].toLowerCase()));",
            textFragment);
    }

    public bool HasCleanStudioGeometry()
    {
        return Fixture.ExecuteScript<bool>(
            "const appBar = document.querySelector('.mud-appbar')?.getBoundingClientRect();" +
            "const menuBar = document.querySelector('[data-testid=\"studio-menubar\"]')?.getBoundingClientRect();" +
            "const liveCard = document.querySelector('.live-selection-card')?.getBoundingClientRect();" +
            "const exportCard = document.querySelector('.studio-subcard')?.getBoundingClientRect();" +
            "if (!appBar || !menuBar || !liveCard || !exportCard) return false;" +
            "const clearsAppBar = menuBar.top >= appBar.bottom - 1;" +
            "const noInspectorOverlap = liveCard.bottom <= exportCard.top + 1;" +
            "return clearsAppBar && noInspectorOverlap;");
    }
}
