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

    public string GetVisibleText()
    {
        return Fixture.ExecuteScript<string>("return document.body?.innerText ?? '';");
    }

    public void UploadImageToInputAndWaitForBlobSrc(string inputElementId, string filePath, string? previousSrc = null)
    {
        IWebElement input = Fixture.Driver.FindElement(By.Id(inputElementId));
        input.SendKeys(filePath);

        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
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
        return Fixture.ExecuteAsyncScript<string>(@"
const done = arguments[arguments.length - 1];
(async () => {
  try {
    // 1. Verify 200 KB binary blob streaming under Blazor Server default 30 KB (30720 B) SignalR limit
    const totalBytes = 200 * 1024;
    const sourceBytes = new Uint8Array(totalBytes);
    for (let i = 0; i < totalBytes; i++) sourceBytes[i] = i % 251;
    const blob = new Blob([sourceBytes], { type: 'application/octet-stream' });

    const serverBudget = 30720;
    const receivedChunks = [];
    let completed = false;
    const mockReceiver = {
      invokeMethodAsync: async (method, payload) => {
        if (method === 'ReceiveImageChunk') {
          const worstCaseJson = payload.length * 4 + 1;
          if (worstCaseJson > serverBudget) {
            throw new Error(`Chunk exceeded SignalR budget: ${worstCaseJson} > ${serverBudget}`);
          }
          receivedChunks.push(new Uint8Array(payload));
        } else if (method === 'CompleteImageTransfer') {
          completed = true;
        } else if (method === 'HandleImageProcessingError') {
          throw new Error(`Unexpected receiver error: ${payload}`);
        }
      }
    };

    await window.cropper.readBlobInChunks(blob, mockReceiver, serverBudget);
    if (!completed) throw new Error('Blob transfer did not complete.');
    if (receivedChunks.length < 10) throw new Error(`Expected multiple SignalR-safe chunks, got ${receivedChunks.length}`);
    const totalReceived = receivedChunks.reduce((acc, c) => acc + c.length, 0);
    if (totalReceived !== totalBytes) throw new Error(`Byte count mismatch: ${totalReceived} !== ${totalBytes}`);

    // Verify exact byte integrity
    let offset = 0;
    for (const chunk of receivedChunks) {
      for (let i = 0; i < chunk.length; i++) {
        if (chunk[i] !== sourceBytes[offset + i]) {
          throw new Error(`Byte mismatch at offset ${offset + i}`);
        }
      }
      offset += chunk.length;
    }

    // 2. Verify 100 KB pasted base64 string streaming via sendTextToImageReceiver under Blazor Server SignalR budget
    const bigText = 'data:image/png;base64,' + 'A'.repeat(100 * 1024);
    const textChunks = [];
    let textCompleted = false;
    const textReceiver = {
      invokeMethodAsync: async (method, payload) => {
        if (method === 'ReceiveImageChunk') {
          const worstCaseJson = payload.length * 4 + 1;
          if (worstCaseJson > serverBudget) {
            throw new Error(`Text chunk exceeded SignalR budget: ${worstCaseJson} > ${serverBudget}`);
          }
          textChunks.push(new Uint8Array(payload));
        } else if (method === 'CompleteImageTransfer') {
          textCompleted = true;
        } else if (method === 'HandleImageProcessingError') {
          throw new Error(`Unexpected text receiver error: ${payload}`);
        }
      }
    };

    await window.cropperUrlImageHelper.sendTextToImageReceiver(bigText, textReceiver, serverBudget);
    if (!textCompleted) throw new Error('Large pasted text transfer did not complete.');
    if (textChunks.length < 10) throw new Error(`Expected chunked text transfer, got ${textChunks.length}`);
    const mergedTextBytes = new Uint8Array(textChunks.reduce((a, c) => a + c.length, 0));
    let tOffset = 0;
    for (const c of textChunks) { mergedTextBytes.set(c, tOffset); tOffset += c.length; }
    const decodedText = new TextDecoder().decode(mergedTextBytes);
    if (decodedText !== bigText) throw new Error('Decoded pasted text mismatch.');

    // 3. Verify zero-copy revokeObjectUrl & revokeObjectUrlFromElement are safe on both blob: and non-blob: URLs
    const tempUrl = URL.createObjectURL(new Blob([new Uint8Array([1, 2, 3])]));
    const imgEl = document.createElement('img');
    imgEl.src = tempUrl;
    window.cropperUrlImageHelper.revokeObjectUrl('images/static.jpg');
    window.cropperUrlImageHelper.revokeObjectUrlFromElement(imgEl);
    await new Promise(resolve => setTimeout(resolve, 25));

    done('OK');
  } catch (err) {
    done('ERROR: ' + (err instanceof Error ? err.message : String(err)));
  }
})();
");
    }
}
