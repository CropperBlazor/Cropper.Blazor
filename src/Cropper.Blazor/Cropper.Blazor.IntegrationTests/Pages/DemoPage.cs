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
    const envelopeReserve = Math.min(256, Math.floor(serverBudget / 8));
    const receivedChunks = [];
    let completed = false;
    const mockReceiver = {
      invokeMethodAsync: async (method, payload) => {
        if (method === 'ReceiveImageChunk') {
          const base64Frame = Math.ceil(payload.length / 3) * 4 + envelopeReserve;
          if (base64Frame > serverBudget) {
            throw new Error(`Chunk exceeded SignalR budget: ${base64Frame} > ${serverBudget}`);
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
    if (receivedChunks.length < 5) throw new Error(`Expected multiple SignalR-safe chunks, got ${receivedChunks.length}`);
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
          const base64Frame = Math.ceil(payload.length / 3) * 4 + envelopeReserve;
          if (base64Frame > serverBudget) {
            throw new Error(`Text chunk exceeded SignalR budget: ${base64Frame} > ${serverBudget}`);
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
    if (textChunks.length < 4) throw new Error(`Expected chunked text transfer, got ${textChunks.length}`);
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

    public string ExecuteAsyncLargeFileChunkingVerification(string inputElementId, long expectedBytes, uint expectedCrc32)
    {
        return Fixture.ExecuteAsyncScript<string>(@"
const inputId = arguments[0];
const expectedBytes = arguments[1];
const expectedCrc32 = arguments[2] >>> 0;
const done = arguments[arguments.length - 1];
(async () => {
  try {
    const input = document.getElementById(inputId);
    const file = input?.files?.[0];
    if (!file) throw new Error(`No file found on #${inputId}`);
    if (file.size !== expectedBytes) throw new Error(`File size mismatch: ${file.size} !== ${expectedBytes}`);

    const crcTable = new Uint32Array(256);
    for (let i = 0; i < 256; i++) {
      let c = i;
      for (let k = 0; k < 8; k++) {
        c = (c & 1) ? (0xEDB88320 ^ (c >>> 1)) : (c >>> 1);
      }
      crcTable[i] = c >>> 0;
    }

    const streamAndVerify = async (chunkBudget) => {
      let crc = 0xFFFFFFFF;
      let totalBytes = 0;
      let chunkCount = 0;
      let maxChunkBytes = 0;
      let completed = false;
      const started = performance.now();

      const receiver = {
        invokeMethodAsync: async (method, payload) => {
          if (method === 'ReceiveImageChunk') {
            if (chunkBudget !== undefined) {
              const reserve = Math.min(256, Math.floor(chunkBudget / 8));
              const base64Frame = Math.ceil(payload.length / 3) * 4 + reserve;
              if (base64Frame > chunkBudget) {
                throw new Error(`Chunk exceeded budget ${chunkBudget}: ${base64Frame}`);
              }
            }
            chunkCount++;
            totalBytes += payload.length;
            if (payload.length > maxChunkBytes) maxChunkBytes = payload.length;
            for (let i = 0; i < payload.length; i++) {
              crc = crcTable[(crc ^ payload[i]) & 0xFF] ^ (crc >>> 8);
            }
          } else if (method === 'CompleteImageTransfer') {
            completed = true;
          } else if (method === 'HandleImageProcessingError') {
            throw new Error(`Unexpected receiver error: ${payload}`);
          }
        }
      };

      await window.cropper.readBlobInChunks(file, receiver, chunkBudget);
      const elapsedMs = Math.round(performance.now() - started);
      const actualCrc32 = (~crc) >>> 0;

      if (!completed) throw new Error(`Transfer did not complete (budget=${chunkBudget})`);
      if (totalBytes !== expectedBytes) throw new Error(`Byte mismatch (budget=${chunkBudget}): ${totalBytes} !== ${expectedBytes}`);
      if (actualCrc32 !== expectedCrc32) throw new Error(`CRC32 mismatch (budget=${chunkBudget}): ${actualCrc32} !== ${expectedCrc32}`);
      return { totalBytes, chunkCount, maxChunkBytes, elapsedMs };
    };

    // 1. Native WASM unthrottled streaming (undefined budget -> full ReadableStream chunks)
    const nativeResult = await streamAndVerify(undefined);

    // 2. Strict Blazor Server 30 KB smart-chunking mode over the exact same ~100 MiB file
    const serverBudget = 30720;
    const smartResult = await streamAndVerify(serverBudget);
    if (smartResult.chunkCount < 4500) {
      throw new Error(`Expected >= 4,500 chunks under 30 KB Base64 limit, got ${smartResult.chunkCount}`);
    }
    if (smartResult.maxChunkBytes > 22848) {
      throw new Error(`Max smart chunk exceeded 22,848 B: ${smartResult.maxChunkBytes}`);
    }

    done(`OK|native:${nativeResult.chunkCount}chunks/${nativeResult.elapsedMs}ms|smart30KB:${smartResult.chunkCount}chunks/max${smartResult.maxChunkBytes}B/${smartResult.elapsedMs}ms`);
  } catch (err) {
    done('ERROR: ' + (err instanceof Error ? err.message : String(err)));
  }
})();
", inputElementId, expectedBytes, (long)expectedCrc32);
    }
}
