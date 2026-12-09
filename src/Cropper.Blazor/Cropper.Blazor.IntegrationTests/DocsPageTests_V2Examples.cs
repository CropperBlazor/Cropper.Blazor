using System.Drawing;
using Cropper.Blazor.IntegrationTests.Pages;
using OpenQA.Selenium;
using Xunit;

namespace Cropper.Blazor.IntegrationTests;

public sealed class DocsPageTests_V2Examples : IClassFixture<SeleniumTestFixture>
{
    private const int MinDesktopCanvasWidth = 240;

    private readonly SeleniumTestFixture _fixture;
    private readonly DocsPage _page;

    public DocsPageTests_V2Examples(SeleniumTestFixture fixture)
    {
        _fixture = fixture;
        _page = new DocsPage(fixture);
    }

    [Fact]
    public void ElementsPage_RendersDeclarativeAndStandaloneElements_AndControlsWork()
    {
        _page.RunWithDiagnostics(nameof(ElementsPage_RendersDeclarativeAndStandaloneElements_AndControlsWork), () =>
        {
            // arrange
            DrainBrowserLogs();
            _page.Open("/examples/elements");

            // assert: declarative, multi-selection declarative, standalone, and custom-template canvases render without collapse
            WaitForCanvasInContainerReady("elements-declarative-cropper", MinDesktopCanvasWidth);
            WaitForCanvasInContainerReady("elements-multi-selection-declarative", MinDesktopCanvasWidth, requireSelection: true);
            WaitForCanvasInContainerReady("elements-standalone-canvas", MinDesktopCanvasWidth);
            WaitForStandaloneViewerReady();

            // assert: MultiSelectionDeclarativeExample renders 2 selections + 2 indexed CropperViewer previews
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const host = document.querySelector('[data-testid=\"elements-multi-selection-declarative\"]');" +
                "if (!host) return false;" +
                "const selections = Array.from(host.querySelectorAll('cropper-selection'));" +
                "const viewers = Array.from(host.querySelectorAll('cropper-viewer'));" +
                "const selectionsReady = selections.length >= 2 && selections.every(s => s.width > 0 && s.height > 0);" +
                "const viewersReady = viewers.length >= 2 && viewers.every(v => {" +
                "  const rect = v.getBoundingClientRect();" +
                "  return rect.width > 0 && rect.height > 0 && (!v.shadowRoot || v.shadowRoot.childElementCount > 0);" +
                "});" +
                "return selectionsReady && viewersReady;"));

            // assert: CustomTemplateExample renders wide canvas with its 5x5 custom grid
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const host = document.querySelector('.template-example-container');" +
                "const canvas = host?.querySelector('cropper-canvas');" +
                "const image = canvas?.querySelector('cropper-image');" +
                "const selection = canvas?.querySelector('cropper-selection');" +
                "const grid = canvas?.querySelector('cropper-grid');" +
                "const rect = canvas?.getBoundingClientRect();" +
                "return !!canvas && rect.width > arguments[0] && rect.height > 0" +
                "  && !!image && image.getBoundingClientRect().height > 0" +
                "  && !!selection && selection.width > 0 && selection.height > 0" +
                "  && grid?.getAttribute('rows') === '5' && grid?.getAttribute('columns') === '5';",
                MinDesktopCanvasWidth));

            // act & assert: shade controls work cleanly
            _page.ClickByTestId("elements-shade-change-btn");
            _page.AssertNoBlazorError();

            _page.ClickByTestId("elements-shade-reset-btn");
            _page.AssertNoBlazorError();

            // act & assert: StandaloneElementsExample @ref actions, OnTransform/OnChange status, and exported preview
            _page.ClickByTestId("elements-standalone-rotate-btn");
            string rotatedStatus = _fixture.Wait.Until(_ =>
            {
                string text = ReadTestIdText("elements-standalone-status");
                return text.Contains('[', StringComparison.Ordinal)
                    && !text.Contains("Waiting for image transform", StringComparison.OrdinalIgnoreCase)
                    ? text
                    : null;
            })!;
            Assert.Contains("[", rotatedStatus, StringComparison.Ordinal);

            _page.ClickByTestId("elements-standalone-reset-btn");
            string resetStatus = _fixture.Wait.Until(_ =>
            {
                string text = ReadTestIdText("elements-standalone-status");
                return !string.Equals(text, rotatedStatus, StringComparison.Ordinal)
                    && text.Contains('[', StringComparison.Ordinal)
                    ? text
                    : null;
            })!;
            Assert.NotEqual(rotatedStatus, resetStatus);

            _page.ClickByTestId("elements-standalone-center-btn");
            string centeredStatus = WaitForTestIdTextContains("elements-standalone-status", "x=");
            Assert.Contains("y=", centeredStatus, StringComparison.OrdinalIgnoreCase);

            _page.ClickByTestId("elements-standalone-export-btn");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const img = document.querySelector('[data-testid=\"elements-standalone-exported-preview\"] img');" +
                "if (!img) return false;" +
                "const src = img.getAttribute('src') ?? '';" +
                "return src.startsWith('blob:') && img.complete && img.naturalWidth > 0;"));

            // act & assert: changing viewer resize select updates <cropper-viewer> cleanly
            string selectedResize = SelectNextResizeOption("elements-viewer-resize-select");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const viewers = Array.from(document.querySelectorAll('cropper-viewer'));" +
                "const expected = String(arguments[0] ?? '').toLowerCase();" +
                "return viewers.some(viewer => {" +
                "  const rect = viewer.getBoundingClientRect();" +
                "  const resizeValue = String(viewer.getAttribute('resize') ?? viewer.resize ?? '').toLowerCase();" +
                "  return rect.width > 0 && rect.height > 0 && resizeValue === expected;" +
                "});",
                selectedResize));

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void MultiSelectionPage_AddsRemovesExportsAndPreviewsMultipleSelections()
    {
        _page.RunWithDiagnostics(nameof(MultiSelectionPage_AddsRemovesExportsAndPreviewsMultipleSelections), () =>
        {
            // arrange
            DrainBrowserLogs();
            _page.Open("/examples/multiselection");
            _page.WaitForInitializedCropper();

            WaitForCountCondition("ms-count", minExclusive: null, minInclusive: 2, exactExpected: null);
            int initialCount = ReadFirstIntegerFromTestId("ms-count");
            Assert.True(initialCount >= 2, $"Expected at least 2 initial selections, but got {initialCount}.");

            // act & assert: add selection increments count
            _page.ClickByTestId("ms-add-btn");
            WaitForCountCondition("ms-count", minExclusive: initialCount, minInclusive: null, exactExpected: null);
            int afterAddCount = ReadFirstIntegerFromTestId("ms-count");
            Assert.True(afterAddCount > initialCount, $"Expected selection count to increment above {initialCount}, but got {afterAddCount}.");

            // act & assert: toggle shape and export all selections as loaded blob: Object URLs
            _page.ClickByTestId("ms-shape-btn");
            _page.AssertNoBlazorError();

            _page.ClickByTestId("ms-export-all-btn");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const imgs = Array.from(document.querySelectorAll('[data-testid=\"ms-export-grid\"] img'));" +
                "return imgs.length >= 2 && imgs.every(img => {" +
                "  const src = img.getAttribute('src') ?? '';" +
                "  return src.startsWith('blob:') && img.complete && img.naturalWidth > 0;" +
                "});"));

            // act & assert: remove selection decrements count cleanly
            _page.ClickByTestId("ms-remove-btn");
            WaitForCountCondition("ms-count", minExclusive: null, minInclusive: null, exactExpected: afterAddCount - 1);
            int afterRemoveCount = ReadFirstIntegerFromTestId("ms-count");
            Assert.Equal(afterAddCount - 1, afterRemoveCount);

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void TransformsPage_ExecutesImageAndCanvasCommands_AndExportsFullCanvas()
    {
        _page.RunWithDiagnostics(nameof(TransformsPage_ExecutesImageAndCanvasCommands_AndExportsFullCanvas), () =>
        {
            // arrange
            DrainBrowserLogs();
            _page.Open("/examples/transforms");
            _page.WaitForInitializedCropper();

            // act & assert: execute image transforms and read numeric transform matrix
            _page.ClickByTestId("tr-rotate-btn");
            _page.ClickByTestId("tr-flip-x-btn");
            _page.ClickByTestId("tr-skew-btn");
            _page.ClickByTestId("tr-get-matrix-btn");

            string matrixOutput = _fixture.Wait.Until(_ =>
            {
                string text = _fixture.ExecuteScript<string>(
                    "const el = document.querySelector('[data-testid=\"tr-matrix-output\"]');" +
                    "return el ? (el.textContent ?? '').trim() : '';") ?? string.Empty;

                bool hasNumericValues = _fixture.ExecuteScript<bool>(
                    "const matches = String(arguments[0]).match(/-?\\d+(?:\\.\\d+)?/g);" +
                    "return Array.isArray(matches) && matches.length >= 6;",
                    text);

                return hasNumericValues ? text : null;
            })!;
            Assert.False(string.IsNullOrWhiteSpace(matrixOutput));

            // act & assert: rotate-to, reset transform, center selection
            _page.ClickByTestId("tr-rotateto-btn");
            _page.ClickByTestId("tr-reset-transform-btn");
            _page.ClickByTestId("tr-center-sel-btn");
            _page.AssertNoBlazorError();

            // act & assert: export full canvas as loaded blob: Object URL
            _page.ClickByTestId("tr-full-canvas-btn");
            string fullCanvasSrc = WaitForLoadedBlobImageByTestId("tr-full-canvas-img");
            Assert.StartsWith("blob:", fullCanvasSrc, StringComparison.Ordinal);

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void EventsPage_IsolatesMultiInstanceEventsByCorrelationId()
    {
        _page.RunWithDiagnostics(nameof(EventsPage_IsolatesMultiInstanceEventsByCorrelationId), () =>
        {
            // arrange
            DrainBrowserLogs();
            _page.Open("/examples/events");
            WaitForCanvasInContainerReady("ev-cropper-a", minWidth: 100, requireSelection: true);
            WaitForCanvasInContainerReady("ev-cropper-b", minWidth: 100, requireSelection: true);

            // act & assert: Cropper A action records correlationId in log A without leaking into log B
            _page.ClickByTestId("ev-action-a-btn");
            string logA = WaitForTestIdTextContains("ev-log-a", "cropper-a");
            Assert.Contains("cropper-a", logA, StringComparison.OrdinalIgnoreCase);

            // act & assert: Cropper B action records correlationId in log B without leaking into log A
            _page.ClickByTestId("ev-action-b-btn");
            string logB = WaitForTestIdTextContains("ev-log-b", "cropper-b");
            Assert.Contains("cropper-b", logB, StringComparison.OrdinalIgnoreCase);

            string finalLogA = ReadTestIdText("ev-log-a");
            Assert.DoesNotContain("cropper-b", finalLogA, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("cropper-a", logB, StringComparison.OrdinalIgnoreCase);

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void ReplacingExample_ReplaceAndResetButtonSwitchesImageAndResetsSelection()
    {
        _page.RunWithDiagnostics(nameof(ReplacingExample_ReplaceAndResetButtonSwitchesImageAndResetsSelection), () =>
        {
            // arrange
            DrainBrowserLogs();
            _page.Open("/examples/replacing");
            _page.WaitForInitializedCropper();
            Assert.Contains("Landscape-Color.jpg", _page.GetActiveCropperImageSrc(), StringComparison.OrdinalIgnoreCase);

            // act & assert: replace & reset switches image and preserves a valid selection
            _page.ClickByTestId("replace-url-reset-button");
            _page.WaitForActiveCropperImageSrcContains("raspberry.jpg");
            _page.WaitForInitializedCropper();

            // act & assert: second click restores original image and resets cleanly
            _page.ClickByTestId("replace-url-reset-button");
            _page.WaitForActiveCropperImageSrcContains("Landscape-Color.jpg");
            _page.WaitForInitializedCropper();

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void ApiPage_HasNoHorizontalOverflowOnDesktopAndMobile()
    {
        _page.RunWithDiagnostics(nameof(ApiPage_HasNoHorizontalOverflowOnDesktopAndMobile), () =>
        {
            Size originalSize = _fixture.Driver.Manage().Window.Size;

            try
            {
                // arrange & act: desktop viewport
                DrainBrowserLogs();
                _fixture.Driver.Manage().Window.Size = new Size(1440, 1200);
                _page.Open("/api");
                _page.WaitForText("Cropper Component API");

                // assert: desktop has no horizontal overflow
                WaitForNoHorizontalOverflow("desktop (1440x1200)");

                // act & assert: mobile viewport (440x956) has no horizontal overflow
                _fixture.Driver.Manage().Window.Size = new Size(440, 956);
                _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                    "return window.innerWidth <= 520;"));
                WaitForNoHorizontalOverflow("mobile (440x956)");

                _page.AssertNoBlazorError();
                _fixture.AssertNoBrowserConsoleErrors();
            }
            finally
            {
                _fixture.Driver.Manage().Window.Size = originalSize;
            }
        });
    }

    private void DrainBrowserLogs()
    {
        try
        {
            _ = _fixture.Driver.Manage().Logs.GetLog(LogType.Browser);
        }
        catch (WebDriverException)
        {
            // Browser log retrieval is optional depending on driver capabilities.
        }
    }

    private void WaitForCanvasInContainerReady(string containerTestId, int minWidth, bool requireSelection = false)
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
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

    private void WaitForStandaloneViewerReady()
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const viewers = Array.from(document.querySelectorAll('cropper-viewer'));" +
            "return viewers.some(viewer => {" +
            "  const rect = viewer.getBoundingClientRect();" +
            "  return rect.width > 0 && rect.height > 0 && (!viewer.shadowRoot || viewer.shadowRoot.childElementCount > 0);" +
            "});"));
    }

    private string SelectNextResizeOption(string selectTestId)
    {
        IWebElement host = _fixture.WaitForClickable(By.CssSelector($"[data-testid='{selectTestId}']"));
        IWebElement selectElement = string.Equals(host.TagName, "select", StringComparison.OrdinalIgnoreCase)
            ? host
            : host.FindElement(By.CssSelector("select"));

        _page.ScrollIntoView(selectElement);
        string currentValue = selectElement.GetAttribute("value") ?? string.Empty;

        string? nextValue = selectElement.FindElements(By.TagName("option"))
            .Select(option => option.GetAttribute("value") ?? string.Empty)
            .FirstOrDefault(value => !string.IsNullOrEmpty(value) && !string.Equals(value, currentValue, StringComparison.OrdinalIgnoreCase));

        Assert.False(string.IsNullOrEmpty(nextValue), $"Expected select '{selectTestId}' to have at least one alternate option.");
        _fixture.ExecuteScript<object?>(
            "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('change', { bubbles: true }));",
            selectElement,
            nextValue!);
        return nextValue!;
    }

    private void WaitForCountCondition(string testId, int? minExclusive, int? minInclusive, int? exactExpected)
    {
        _fixture.Wait.Until(_ =>
        {
            string? digits = _fixture.ExecuteScript<string>(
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

    private int ReadFirstIntegerFromTestId(string testId)
    {
        string digits = _fixture.ExecuteScript<string>(
            "const el = document.querySelector(`[data-testid=\"${arguments[0]}\"]`);" +
            "const match = el ? (el.textContent ?? '').match(/\\d+/) : null;" +
            "return match ? match[0] : '';",
            testId) ?? string.Empty;

        Assert.True(int.TryParse(digits, out int value), $"Could not parse integer from '[data-testid=\"{testId}\"]'.");
        return value;
    }

    private string WaitForLoadedBlobImageByTestId(string imageTestId)
    {
        return _fixture.Wait.Until(_ =>
        {
            string? src = _fixture.ExecuteScript<string>(
                "const img = document.querySelector(`[data-testid=\"${arguments[0]}\"]`);" +
                "if (!img) return '';" +
                "const value = img.getAttribute('src') ?? '';" +
                "return value.startsWith('blob:') && img.complete && img.naturalWidth > 0 ? value : '';",
                imageTestId);

            return string.IsNullOrEmpty(src) ? null : src;
        })!;
    }

    private string WaitForTestIdTextContains(string testId, string expectedSubstring)
    {
        return _fixture.Wait.Until(_ =>
        {
            string text = ReadTestIdText(testId);
            return text.Contains(expectedSubstring, StringComparison.OrdinalIgnoreCase) ? text : null;
        })!;
    }

    private string ReadTestIdText(string testId)
    {
        return _fixture.ExecuteScript<string>(
            "const el = document.querySelector(`[data-testid=\"${arguments[0]}\"]`);" +
            "return el ? (el.textContent ?? '').trim() : '';",
            testId) ?? string.Empty;
    }

    private void WaitForNoHorizontalOverflow(string viewportLabel)
    {
        bool noOverflow = _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "return document.documentElement.scrollWidth <= window.innerWidth + 2;"));

        Assert.True(noOverflow, $"Expected no horizontal overflow on /api at {viewportLabel}.");
    }
}
