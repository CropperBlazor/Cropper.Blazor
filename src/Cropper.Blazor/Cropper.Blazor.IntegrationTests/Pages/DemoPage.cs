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

    public void OpenStudioDialogFromMenu(string menuTestId, string menuItemTestId)
    {
        Fixture.ExecuteScript<object>(
            "const menu = document.querySelector(`[data-testid='${arguments[0]}']`);" +
            "const trigger = menu?.querySelector('button') ?? menu;" +
            "trigger?.click();",
            menuTestId);
        Fixture.WaitForElement(By.CssSelector($"[data-testid='{menuItemTestId}']"));
        ClickByTestId(menuItemTestId);
        Fixture.WaitForElement(By.CssSelector("[data-testid='studio-dialog-close']"));
    }

    public void CloseStudioDialog()
    {
        ClickByTestId("studio-dialog-close");
    }

    public void CloseStudioDialogIfOpen()
    {
        if (Fixture.ExecuteScript<bool>("return document.querySelector('[data-testid=\"studio-dialog-close\"]') !== null;"))
        {
            CloseStudioDialog();
        }
    }

    public void ClickPresetAndWait(string presetTestId, string conditionScript)
    {
        ClickByTestId(presetTestId);
        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(conditionScript));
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

    public string GetVisibleText()
    {
        return Fixture.ExecuteScript<string>("return document.body?.innerText ?? '';");
    }

    public decimal GetSelectionWidth()
    {
        return Convert.ToDecimal(
            Fixture.ExecuteScript<object>("return Number(document.querySelector('cropper-selection')?.width ?? 0);"));
    }

    public void WaitForSelectionWidthLessThan(decimal maxWidth)
    {
        Fixture.Wait.Until(_ =>
        {
            decimal currentWidth = GetSelectionWidth();
            return currentWidth > 0m && currentWidth < maxWidth;
        });
    }

    public void WaitForSelectionWidthGreaterThan(decimal minWidth)
    {
        Fixture.Wait.Until(_ => GetSelectionWidth() > minWidth);
    }

    public bool IsSelectionInsideCanvasBounds()
    {
        return Fixture.ExecuteScript<bool>(@"
            const canvas = document.querySelector('cropper-canvas');
            const sel = document.querySelector('cropper-selection');
            if (!canvas || !sel) return false;
            return sel.x >= -1 && sel.y >= -1
                && (sel.x + sel.width) <= (canvas.clientWidth + 1)
                && (sel.y + sel.height) <= (canvas.clientHeight + 1);
        ");
    }

    public bool IsSelectionMoveHandlePreservedInCropMode()
    {
        return Fixture.ExecuteScript<bool>(@"
            const canvas = document.querySelector('cropper-canvas');
            const handle = document.querySelector('cropper-selection > cropper-handle[action=""move""]');
            if (!canvas || !handle) return false;
            const detail = {
                action: 'move',
                relatedEvent: new PointerEvent('pointerdown', { bubbles: true, cancelable: true })
            };
            Object.defineProperty(detail.relatedEvent, 'target', { value: handle });
            const ev = new CustomEvent('action', { bubbles: true, cancelable: true, detail });
            canvas.dispatchEvent(ev);
            return detail.action === 'move';
        ");
    }

    public void UploadImageToInputAndWaitForBlobSrc(string inputElementId, string filePath, string? previousSrc = null, int timeoutSeconds = 15)
    {
        IWebElement input = Fixture.Driver.FindElement(By.Id(inputElementId));
        input.SendKeys(filePath);

        OpenQA.Selenium.Support.UI.WebDriverWait wait = new(Fixture.Driver, TimeSpan.FromSeconds(timeoutSeconds))
        {
            PollingInterval = TimeSpan.FromMilliseconds(200)
        };
        wait.IgnoreExceptionTypes(typeof(NoSuchElementException), typeof(StaleElementReferenceException));

        wait.Until(_ => Fixture.ExecuteScript<bool>(
            "const img = document.querySelector('cropper-image');" +
            "const src = img?.getAttribute('src') ?? img?.src ?? '';" +
            "return src.startsWith('blob:') && src !== (arguments[0] ?? '');",
            previousSrc ?? string.Empty));
    }

    public string GetCropperImageSrc()
    {
        return Fixture.ExecuteScript<string>(
            "const img = document.querySelector('cropper-image'); return img?.getAttribute('src') ?? img?.src ?? '';");
    }

    public void SetViewportSize(int width, int height)
    {
        Fixture.Driver.Manage().Window.Size = new System.Drawing.Size(width, height);
    }

    public bool HasNoHorizontalOverflow()
    {
        return Fixture.ExecuteScript<bool>(
            "return document.documentElement.scrollWidth <= window.innerWidth + 2;");
    }

    public long GetVisibleToolRailButtonCount()
    {
        return Fixture.ExecuteScript<long>(
            "const rail = document.querySelector('.studio-tool-rail');" +
            "if (!rail) return 0;" +
            "const buttons = Array.from(rail.querySelectorAll('button, label'));" +
            "return buttons.filter(el => {" +
            "  const r = el.getBoundingClientRect();" +
            "  return r.width > 0 && r.height > 0 && r.left >= -1 && r.right <= window.innerWidth + 2;" +
            "}).length;");
    }

    public bool HasNoLimitsLabelAdornmentCollision()
    {
        return Fixture.ExecuteScript<bool>(
            "const testIds = ['dimensions-min-height', 'dimensions-min-width', 'dimensions-max-height', 'dimensions-max-width'];" +
            "return testIds.every(id => {" +
            "  const input = document.querySelector(`[data-testid='${id}']`);" +
            "  const control = input?.closest('.mud-input-control');" +
            "  if (!control) return false;" +
            "  const label = control.querySelector('label');" +
            "  const adornment = control.querySelector('.mud-input-adornment-end');" +
            "  if (!label || !adornment) return true;" +
            "  const lr = label.getBoundingClientRect();" +
            "  const ar = adornment.getBoundingClientRect();" +
            "  if (lr.width === 0 || ar.width === 0) return true;" +
            "  const overlapX = lr.left < ar.right - 1 && lr.right > ar.left + 1;" +
            "  const overlapY = lr.top < ar.bottom - 1 && lr.bottom > ar.top + 1;" +
            "  return !(overlapX && overlapY);" +
            "});");
    }

    public bool DoesActiveDialogFitViewport()
    {
        return Fixture.ExecuteScript<bool>(
            "const dialog = document.querySelector('.mud-dialog:not(.mud-dialog-closed)');" +
            "if (!dialog) return false;" +
            "const r = dialog.getBoundingClientRect();" +
            "return r.width > 0 && r.left >= -2 && r.right <= window.innerWidth + 2;");
    }

    public string ExecuteAsyncSmartChunkingVerification()
    {
        return Fixture.ExecuteAsyncScript<string>(ChunkingBrowserScripts.VerifySmartChunking);
    }

    public string ExecuteAsyncLargeFileChunkingVerification(string inputElementId, long expectedBytes, uint expectedCrc32)
    {
        return Fixture.ExecuteAsyncScript<string>(
            ChunkingBrowserScripts.VerifyLargeFileChunking,
            inputElementId,
            expectedBytes,
            (long)expectedCrc32);
    }
}
