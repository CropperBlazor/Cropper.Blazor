using OpenQA.Selenium;

namespace Cropper.Blazor.IntegrationTests.Pages;

internal sealed class DocsPage : BasePageObject
{
    public DocsPage(SeleniumTestFixture fixture) : base(fixture)
    {
        Cropper = new CropperBlock(fixture);
    }

    public CropperBlock Cropper { get; }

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

    public void WaitForCanvasInContainerReady(string containerTestId, int minWidth, bool requireSelection = false)
    {
        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "const host = document.querySelector(`[data-testid=\"${arguments[0]}\"]`);" +
            "if (!host) return false;" +
            "const canvas = host.matches('cropper-canvas') ? host : host.querySelector('cropper-canvas');" +
            "if (!canvas) return false;" +
            "const rect = canvas.getBoundingClientRect();" +
            "const image = canvas.querySelector('cropper-image');" +
            "const selection = canvas.querySelector('cropper-selection');" +
            "const imageReady = !image || image.getBoundingClientRect().height > 0;" +
            "const selectionReady = arguments[2] ? (!!selection && selection.width > 0 && selection.height > 0) : (!selection || (selection.width > 0 && selection.height > 0));" +
            "return rect.width > arguments[1] && rect.height > 0 && imageReady && selectionReady;",
            containerTestId,
            minWidth,
            requireSelection));
    }

    public void WaitForStandaloneViewerReady()
    {
        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "const viewers = Array.from(document.querySelectorAll('cropper-viewer'));" +
            "return viewers.some(viewer => {" +
            "  const rect = viewer.getBoundingClientRect();" +
            "  return rect.width > 0 && rect.height > 0 && (!viewer.shadowRoot || viewer.shadowRoot.childElementCount > 0);" +
            "});"));
    }

    public void WaitForStandaloneViewerImagesLoaded(string? expectedResize = null)
    {
        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "const selectors = ['#standalone-selection', '#standalone-secondary-selection'];" +
            "const expected = arguments[0] ? String(arguments[0]).toLowerCase() : null;" +
            "return selectors.every(sel => {" +
            "  const viewer = document.querySelector(`cropper-viewer[selection=\"${sel}\"]`);" +
            "  if (!viewer || !viewer.shadowRoot) return false;" +
            "  const rect = viewer.getBoundingClientRect();" +
            "  if (expected !== null) {" +
            "    const resizeValue = String(viewer.getAttribute('resize') ?? viewer.resize ?? '').toLowerCase();" +
            "    if (resizeValue !== expected) return false;" +
            "  }" +
            "  const cropperImg = viewer.shadowRoot.querySelector('cropper-image');" +
            "  const innerImg = cropperImg?.shadowRoot?.querySelector('img') ?? cropperImg?.$image;" +
            "  return rect.width > 0 && rect.height > 0 && innerImg && innerImg.complete && innerImg.naturalWidth > 0;" +
            "});",
            expectedResize ?? string.Empty));
    }

    public string SelectNextResizeOption(string selectTestId)
    {
        IWebElement host = Fixture.WaitForClickable(By.CssSelector($"[data-testid='{selectTestId}']"));
        IWebElement selectElement = string.Equals(host.TagName, "select", StringComparison.OrdinalIgnoreCase)
            ? host
            : host.FindElement(By.CssSelector("select"));

        ScrollIntoView(selectElement);
        string currentValue = selectElement.GetAttribute("value") ?? string.Empty;

        List<string> options = selectElement.FindElements(By.TagName("option"))
            .Select(option => option.GetAttribute("value") ?? string.Empty)
            .Where(value => !string.IsNullOrEmpty(value))
            .ToList();

        Xunit.Assert.True(options.Count > 1, $"Expected select '{selectTestId}' to have at least two non-empty options.");

        int currentIndex = options.FindIndex(value => string.Equals(value, currentValue, StringComparison.OrdinalIgnoreCase));
        string nextValue = options[(currentIndex + 1) % options.Count];

        Fixture.ExecuteScript<object?>(
            "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('change', { bubbles: true }));",
            selectElement,
            nextValue);
        return nextValue;
    }

    public void WaitForCountCondition(string testId, int? minExclusive, int? minInclusive, int? exactExpected)
    {
        Fixture.Wait.Until(_ =>
        {
            string? digits = Fixture.ExecuteScript<string>(
                "const el = document.querySelector(`[data-testid=\"${arguments[0]}\"]`);" +
                "const match = el ? (el.textContent ?? '').match(/\\d+/) : null;" +
                "return match ? match[0] : '';",
                testId);

            if (!int.TryParse(digits, out int count))
            {
                return false;
            }

            if (exactExpected.HasValue)
            {
                return count == exactExpected.Value;
            }

            if (minExclusive.HasValue)
            {
                return count > minExclusive.Value;
            }

            if (minInclusive.HasValue)
            {
                return count >= minInclusive.Value;
            }

            return true;
        });
    }

    public int ReadFirstIntegerFromTestId(string testId)
    {
        string digits = Fixture.ExecuteScript<string>(
            "const el = document.querySelector(`[data-testid=\"${arguments[0]}\"]`);" +
            "const match = el ? (el.textContent ?? '').match(/\\d+/) : null;" +
            "return match ? match[0] : '';",
            testId) ?? string.Empty;

        Xunit.Assert.True(int.TryParse(digits, out int value), $"Could not parse integer from '[data-testid=\"{testId}\"]'.");
        return value;
    }

    public string WaitForLoadedBlobImageByTestId(string imageTestId)
    {
        return Fixture.Wait.Until(_ =>
        {
            string? src = Fixture.ExecuteScript<string>(
                "const img = document.querySelector(`[data-testid=\"${arguments[0]}\"]`);" +
                "if (!img) return '';" +
                "const value = img.getAttribute('src') ?? '';" +
                "return value.startsWith('blob:') && img.complete && img.naturalWidth > 0 ? value : '';",
                imageTestId);

            return string.IsNullOrEmpty(src) ? null : src;
        })!;
    }

    public long GetApiNameColumnWidth()
    {
        return Fixture.ExecuteScript<long>(
            "const cell = document.querySelector('.docs-content-api td[data-label=\"Name\"]');" +
            "return cell ? Math.round(cell.getBoundingClientRect().width) : 0;");
    }

    public string GetMainContentText()
    {
        return Fixture.ExecuteScript<string>(
            "const main = document.querySelector('.docs-page-content, .docs-content, main, .mud-main-content');" +
            "return main ? (main.innerText ?? '') : '';") ?? string.Empty;
    }

    public bool HasApiContractLink(string contractName)
    {
        return Fixture.ExecuteScript<bool>(
            "const target = `api/${arguments[0]}`.toLowerCase();" +
            "return Array.from(document.querySelectorAll('.docs-content-api a[href]')).some(a => {" +
            "  const href = (a.getAttribute('href') ?? '').toLowerCase();" +
            "  return href === target || href.endsWith('/' + target);" +
            "});",
            contractName);
    }

    public void VerifyCropperInteropSurface()
    {
        string missing = Fixture.ExecuteScript<string>(
            "const cropperMethods = [" +
            "  'initCropper', 'destroy', 'replace', 'reset', 'clear', 'crop', 'enable', 'disable'," +
            "  'setDragMode', 'setAction', 'setAspectRatio', 'setCropBoxData', 'setCanvasData', 'setData'," +
            "  'setZoomLimits', 'setSelectionShape', 'initializeViewer', 'syncStandaloneViewer'," +
            "  'getCroppedCanvasInBackground', 'getSelectionCanvasInBackground', 'getSelectionCanvasByIndexInBackground'," +
            "  'sendCanvasInChunks', 'sendImageInChunks', 'sendCanvasObjectUrlInBackground'," +
            "  'sendCroppedCanvasObjectUrlInBackground', 'sendSelectionCanvasObjectUrlInBackground'," +
            "  'sendSelectionCanvasObjectUrlByIndexInBackground', 'canvasElementToDataInBackground', 'selectionElementToDataInBackground'," +
            "  'subscribeElementEvent', 'unsubscribeElementEvent'" +
            "];" +
            "const urlMethods = [" +
            "  'getImageUsingStreaming', 'getObjectUrlFromInputElement', 'getImageUsingStreamingInBackground'," +
            "  'getImageFromInputElementInBackground', 'readInputFileInChunks', 'revokeObjectUrl', 'revokeObjectUrlFromElement'" +
            "];" +
            "const missing = [];" +
            "if (!window.cropper) { missing.push('window.cropper'); }" +
            "else { for (const m of cropperMethods) { if (typeof window.cropper[m] !== 'function') missing.push('cropper.' + m); } }" +
            "if (!window.cropperUrlImageHelper) { missing.push('window.cropperUrlImageHelper'); }" +
            "else { for (const m of urlMethods) { if (typeof window.cropperUrlImageHelper[m] !== 'function') missing.push('cropperUrlImageHelper.' + m); } }" +
            "return missing.join(', ');") ?? string.Empty;

        Xunit.Assert.True(string.IsNullOrEmpty(missing), $"Missing expected JS interop surface members: {missing}");
    }

    public string GetFirstActiveInteropInstanceId()
    {
        return Fixture.Wait.Until(_ =>
        {
            string? id = Fixture.ExecuteScript<string>(
                "const map = window.cropper?.state?.instances;" +
                "if (!map || map.size === 0) return '';" +
                "return String(map.keys().next().value ?? '');");

            return string.IsNullOrEmpty(id) ? null : id;
        })!;
    }

    public void NavigateViaSpaLink(string href)
    {
        bool clicked = Fixture.ExecuteScript<bool>(
            "const target = arguments[0].replace(/^\\/+/, '').toLowerCase();" +
            "const link = Array.from(document.querySelectorAll('a[href]')).find(a => {" +
            "  const raw = (a.getAttribute('href') ?? '').replace(/^\\/+/, '').toLowerCase();" +
            "  return raw === target;" +
            "});" +
            "if (!link) return false;" +
            "link.click();" +
            "return true;",
            href);

        Xunit.Assert.True(clicked, $"Could not find SPA navigation link for '{href}'.");
    }

    /// <summary>
    /// Scrolls the real scrollable sidebar container (found by walking up from the target nav link) to its bottom,
    /// tags it with a probe attribute, and clicks the nav link like a user would (Blazor SPA navigation).
    /// </summary>
    public (double ScrollTopBeforeClick, double MaxScrollTop, string Container) ScrollSidebarToBottomAndClickLink(string hrefSuffix)
    {
        string lastDiag = string.Empty;

        string json = string.Empty;

        try
        {
            json = Fixture.Wait.Until(_ =>
            {
                string? result = Fixture.ExecuteScript<string>(
                    "const suffix = arguments[0].toLowerCase();" +
                    "const links = Array.from(document.querySelectorAll('.mud-drawer a.mud-nav-link'));" +
                    "const target = links.find(a => (a.getAttribute('href') ?? '').toLowerCase().endsWith(suffix));" +
                    "if (!target) return JSON.stringify({ pending: 'no-link', linkCount: links.length, url: location.href, width: window.innerWidth, drawerClass: document.querySelector('.mud-drawer')?.className ?? '' });" +
                    "let container = target.parentElement;" +
                    "while (container && container !== document.body) {" +
                    "  const overflowY = getComputedStyle(container).overflowY;" +
                    "  if ((overflowY === 'auto' || overflowY === 'scroll') && container.scrollHeight > container.clientHeight + 4) break;" +
                    "  container = container.parentElement;" +
                    "}" +
                    "if (!container || container === document.body) {" +
                    "  const nav = document.querySelector('.mud-drawer nav.mud-navmenu.overflow-auto');" +
                    "  return JSON.stringify({ pending: 'not-scrollable', width: window.innerWidth, height: window.innerHeight, navH: nav?.scrollHeight ?? -1, navC: nav?.clientHeight ?? -1, drawerClass: document.querySelector('.mud-drawer')?.className ?? '' });" +
                    "}" +
                    "container.setAttribute('data-nav-scroll-probe', '1');" +
                    "container.scrollTop = container.scrollHeight;" +
                    "const before = container.scrollTop;" +
                    "const max = container.scrollHeight - container.clientHeight;" +
                    "const descriptor = container.tagName.toLowerCase() + '.' + String(container.className).trim().replace(/\\s+/g, '.');" +
                    "target.click();" +
                    "return JSON.stringify({ before, max, descriptor });",
                    hrefSuffix);

                lastDiag = result ?? string.Empty;

                return !string.IsNullOrEmpty(result) && !result.Contains("\"pending\":", StringComparison.Ordinal) ? result : null;
            })!;
        }
        catch (WebDriverTimeoutException)
        {
            Xunit.Assert.Fail($"Sidebar scroll probe timed out. Last state: {lastDiag}");
        }

        using System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(json);
        System.Text.Json.JsonElement root = document.RootElement;

        return (root.GetProperty("before").GetDouble(), root.GetProperty("max").GetDouble(), root.GetProperty("descriptor").GetString() ?? string.Empty);
    }

    /// <summary>
    /// Reads the tagged sidebar container after navigation settled. Returns -1 when the node was re-created.
    /// </summary>
    public double ReadSidebarScrollTopAfterNavigation(string expectedUrlSuffix)
    {
        try
        {
            Fixture.Wait.Until(_ => Fixture.Driver.Url.Contains(expectedUrlSuffix, StringComparison.OrdinalIgnoreCase));
        }
        catch (WebDriverTimeoutException)
        {
            Xunit.Assert.Fail($"Sidebar click did not navigate to '{expectedUrlSuffix}'. Current URL: '{Fixture.Driver.Url}'.");
        }

        long previous = long.MinValue;
        long current = long.MinValue;

        Fixture.Wait.Until(_ =>
        {
            current = Fixture.ExecuteScript<long>(
                "const probe = document.querySelector('[data-nav-scroll-probe]');" +
                "return probe ? Math.round(probe.scrollTop) : -1;");
            bool stable = current == previous;
            previous = current;
            return stable;
        });

        return current;
    }

    public void WaitForActiveInteropInstanceCounts(int minExpectedInstances)
    {
        string? lastSnapshot = null;

        try
        {
            Fixture.Wait.Until(_ =>
            {
                lastSnapshot = Fixture.ExecuteScript<string>(
                    "const s = window.cropper?.state;" +
                    "if (!s) return 'no-state';" +
                    "const domCanvases = document.querySelectorAll('cropper-canvas').length;" +
                    "const ok = arguments[0] === 0" +
                    "  ? (s.instances.size === 0 && s.eventHandlers.size === 0 && s.instanceOptions.size === 0" +
                    "     && s.zoomLimits.size === 0 && s.zoomEventRatios.size === 0 && s.resizeCleanups.size === 0 && domCanvases === 0)" +
                    "  : (s.instances.size >= arguments[0] && s.eventHandlers.size >= s.instances.size);" +
                    "return ok ? 'OK' : JSON.stringify({" +
                    "  instances: s.instances.size, eventHandlers: s.eventHandlers.size, instanceOptions: s.instanceOptions.size," +
                    "  zoomLimits: s.zoomLimits.size, zoomEventRatios: s.zoomEventRatios.size, resizeCleanups: s.resizeCleanups.size, domCanvases" +
                    "});",
                    minExpectedInstances);

                return string.Equals(lastSnapshot, "OK", StringComparison.Ordinal);
            });
        }
        catch (WebDriverTimeoutException)
        {
            Xunit.Assert.Fail($"Expected interop instance count {(minExpectedInstances == 0 ? "== 0" : $">= {minExpectedInstances}")}, but last state was: {lastSnapshot}");
        }
    }

    public void ClickSwitch(string testId)
    {
        Fixture.Wait.Until(_ => Fixture.ExecuteScript<bool>(
            "return !!document.querySelector(`[data-testid='${arguments[0]}']`);",
            testId));

        Fixture.ExecuteScript<object>(
            "const marker = document.querySelector(`[data-testid='${arguments[0]}']`);" +
            "const root = marker.closest('.mud-switch') ?? marker;" +
            "root.scrollIntoView({ block: 'center', inline: 'center' });" +
            "const target = root.querySelector('input') ?? root.querySelector('button') ?? root;" +
            "target.click();",
            testId);
    }

    public decimal GetSelectionWidthBySelector(string selectionSelector)
    {
        object? raw = Fixture.ExecuteScript<object>(
            "const sel = document.querySelector(arguments[0]); return sel ? Number(sel.width ?? 0) : 0;",
            selectionSelector);

        return Convert.ToDecimal(raw ?? 0, System.Globalization.CultureInfo.InvariantCulture);
    }

    public void WaitForSelectionWidthBySelectorLessThan(string selectionSelector, decimal threshold)
    {
        Fixture.Wait.Until(_ => GetSelectionWidthBySelector(selectionSelector) is > 0m and var w && w < threshold);
    }

    public void WaitForSelectionWidthBySelectorGreaterThan(string selectionSelector, decimal threshold)
    {
        Fixture.Wait.Until(_ => GetSelectionWidthBySelector(selectionSelector) > threshold);
    }
}

