using System.Globalization;
using Cropper.Blazor.IntegrationTests.Pages;
using OpenQA.Selenium;
using Xunit;

namespace Cropper.Blazor.IntegrationTests;

public sealed class DocsPageTests_InteractiveCoverage : IClassFixture<SeleniumTestFixture>
{
    private const int MinDesktopCanvasWidth = 240;

    private readonly SeleniumTestFixture _fixture;
    private readonly DocsPage _page;

    public DocsPageTests_InteractiveCoverage(SeleniumTestFixture fixture)
    {
        _fixture = fixture;
        _page = new DocsPage(fixture);
    }

    [Fact]
    public void ZoomingExamples_InteractiveZoomControlsAndProgrammaticZoomWithWheelDisabled_WorkWithoutErrors()
    {
        _page.RunWithDiagnostics(nameof(ZoomingExamples_InteractiveZoomControlsAndProgrammaticZoomWithWheelDisabled_WorkWithoutErrors), () =>
        {
            // arrange
            _page.DrainBrowserLogs();
            _page.Open("/examples/zooming");
            _page.WaitForInitializedCropper();

            // assert: ZoomableExample, WheelZoomRatioExample, RelativeZoomExample, and AbsoluteZoomExample canvases render cleanly
            WaitForCropperWithImageSrcReady("Rivne2.jpg");
            WaitForCropperWithImageSrcReady("Odesa.jpg");
            WaitForCropperWithImageSrcReady("Rivne.jpg");
            WaitForCropperWithImageSrcReady("dolphin.jpg");

            // act & assert 1: toggle Zoom On Wheel OFF and Zoomable (Selection Zoom) ON in ZoomableExample
            ClickMudSwitchByLabel("Zoom On Wheel");
            WaitForCropperWithImageSrcReady("Rivne2.jpg");

            ClickMudSwitchByLabel("Zoomable (Selection Zoom)");
            WaitForCropperWithImageSrcReady("Rivne2.jpg");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const host = document.querySelector('.zoom-example-cropper-container');" +
                "const sel = host?.querySelector('cropper-selection');" +
                "return !!sel && sel.zoomable === true;"));

            // act & assert 2: RelativeZoomExample programmatic zoom updates image transform and fires ZoomEvent
            double initialRelativeScale = GetImageTransformScaleBySrc("Rivne.jpg");
            SetLabeledNumericInputInImageSection("Rivne.jpg", "Zoom Ratio", "0.2");
            _fixture.Wait.Until(_ => Math.Abs(GetImageTransformScaleBySrc("Rivne.jpg") - initialRelativeScale) > 0.01);

            string relativeCurrentRatio = _fixture.Wait.Until(_ =>
            {
                string value = ReadLabeledInputValueInImageSection("Rivne.jpg", "Current Ratio");
                return !string.IsNullOrWhiteSpace(value) ? value : null;
            })!;
            Assert.False(string.IsNullOrWhiteSpace(relativeCurrentRatio));

            // act & assert 3: AbsoluteZoomExample programmatic ZoomTo updates image transform and Current Ratio
            string initialAbsoluteRatio = _fixture.Wait.Until(_ =>
            {
                string value = ReadLabeledInputValueInImageSection("dolphin.jpg", "Current Ratio");
                return !string.IsNullOrWhiteSpace(value) ? value : null;
            })!;
            double initialAbsoluteScale = GetImageTransformScaleBySrc("dolphin.jpg");

            SetLabeledNumericInputInImageSection("dolphin.jpg", "Zoom Ratio", "0.8");
            _fixture.Wait.Until(_ => Math.Abs(GetImageTransformScaleBySrc("dolphin.jpg") - initialAbsoluteScale) > 0.05);

            string updatedAbsoluteRatio = _fixture.Wait.Until(_ =>
            {
                string value = ReadLabeledInputValueInImageSection("dolphin.jpg", "Current Ratio");
                return !string.IsNullOrWhiteSpace(value) && !string.Equals(value, initialAbsoluteRatio, StringComparison.Ordinal)
                    ? value
                    : null;
            })!;
            Assert.NotEqual(initialAbsoluteRatio, updatedAbsoluteRatio);

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void ReplacingExamples_InputFileIndexAndChunkReading_WorkWithoutErrors()
    {
        _page.RunWithDiagnostics(nameof(ReplacingExamples_InputFileIndexAndChunkReading_WorkWithoutErrors), () =>
        {
            string firstImagePath = ExampleTestHarness.GetProjectImagePath("error300px.png");
            string secondImagePath = ExampleTestHarness.GetProjectImagePath("raspberry.jpg");

            // arrange
            _page.DrainBrowserLogs();
            _page.Open("/examples/replacing");
            _page.WaitForInitializedCropper();
            _page.WaitForCanvasInContainerReady("replace-stream-example", MinDesktopCanvasWidth, requireSelection: true);

            // act & assert 1: upload 2 local images to multi-file input
            IWebElement fileInput = _fixture.WaitForElement(By.Id("streamChunkReplaceInput"));
            _page.ScrollIntoView(fileInput);
            fileInput.SendKeys($"{firstImagePath}\n{secondImagePath}");

            _page.WaitForTestIdTextContains("replace-stream-status", "Selected 2 file(s)");
            IWebElement indexSelect = _fixture.WaitForElement(By.CssSelector("[data-testid='replace-file-index-select']"));

            // act & assert 2: select fileIndex 1 and replace via ReplaceFromInputElementAsync
            _page.ScrollIntoView(indexSelect);
            _fixture.ExecuteScript<object?>(
                "arguments[0].value = '1'; arguments[0].dispatchEvent(new Event('change', { bubbles: true }));",
                indexSelect);

            _page.ClickByTestId("replace-by-file-index-btn");
            string indexStatus = _page.WaitForTestIdTextContains("replace-stream-status", "input.files[1]");
            Assert.Contains("raspberry.jpg", indexStatus, StringComparison.OrdinalIgnoreCase);
            WaitForContainerCropperImageBlobSrc("replace-stream-example");

            // act & assert 3: replace via ReplaceFromFileAsync
            _page.ClickByTestId("replace-from-file-btn");
            string fileStatus = _page.WaitForTestIdTextContains("replace-stream-status", "ReplaceFromFileAsync()");
            Assert.Contains("raspberry.jpg", fileStatus, StringComparison.OrdinalIgnoreCase);
            WaitForContainerCropperImageBlobSrc("replace-stream-example");

            // act & assert 4: read raw chunks via ReadInputFileInChunksInBackgroundAsync
            _page.ClickByTestId("read-file-chunks-btn");
            string chunksStatus = _page.WaitForTestIdTextContains("replace-stream-status", "ReadInputFileInChunksInBackgroundAsync streamed");
            Assert.Contains("chunk(s)", chunksStatus, StringComparison.OrdinalIgnoreCase);

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void ElementsExamples_StandaloneAvatar_FitInset_AndByteExports_WorkWithoutErrors()
    {
        _page.RunWithDiagnostics(nameof(ElementsExamples_StandaloneAvatar_FitInset_AndByteExports_WorkWithoutErrors), () =>
        {
            // arrange
            _page.DrainBrowserLogs();
            _page.Open("/examples/elements");
            _page.WaitForCanvasInContainerReady("elements-standalone-avatar", MinDesktopCanvasWidth, requireSelection: true);
            _page.WaitForCanvasInContainerReady("elements-standalone-fit-inset", MinDesktopCanvasWidth, requireSelection: true);
            _page.WaitForCanvasInContainerReady("elements-standalone-canvas", MinDesktopCanvasWidth, requireSelection: true);

            // act & assert 1: StandaloneCircularAvatarExample viewer + Rounded PNG export
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const viewer = document.querySelector('cropper-viewer[selection=\"#standalone-avatar-selection\"]');" +
                "if (!viewer || !viewer.shadowRoot) return false;" +
                "const rect = viewer.getBoundingClientRect();" +
                "const cropperImg = viewer.shadowRoot.querySelector('cropper-image');" +
                "const innerImg = cropperImg?.shadowRoot?.querySelector('img') ?? cropperImg?.$image;" +
                "return rect.width > 0 && rect.height > 0 && !!innerImg && innerImg.complete && innerImg.naturalWidth > 0;"));

            _page.ClickByTestId("elements-avatar-export-btn");
            string avatarBlobSrc = _page.WaitForLoadedBlobImageByTestId("elements-avatar-exported-img");
            Assert.StartsWith("blob:", avatarBlobSrc, StringComparison.Ordinal);
            _page.WaitForTestIdTextContains("elements-avatar-status", "Rounded = true");

            // act & assert 2: StandaloneFitInsetExample declarative attributes + disabled switch toggle
            bool fitInsetAttrsValid = _fixture.ExecuteScript<bool>(
                "const host = document.querySelector('[data-testid=\"elements-standalone-fit-inset\"]');" +
                "const img = host?.querySelector('cropper-image');" +
                "const sel = host?.querySelector('cropper-selection');" +
                "return img?.getAttribute('min-fit') === 'contain'" +
                "  && img?.getAttribute('max-inset') === '0'" +
                "  && sel?.getAttribute('min-inset') === '0';");
            Assert.True(fitInsetAttrsValid, "Expected min-fit='contain', max-inset='0', and min-inset='0' on StandaloneFitInsetExample.");

            _page.ClickSwitch("elements-fit-inset-disabled-switch");
            _page.WaitForTestIdTextContains("elements-fit-inset-status", "Canvas is disabled");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const canvas = document.querySelector('[data-testid=\"elements-standalone-fit-inset\"] cropper-canvas');" +
                "return !!canvas && canvas.disabled === true;"));

            _page.ClickSwitch("elements-fit-inset-disabled-switch");
            _page.WaitForTestIdTextContains("elements-fit-inset-status", "Canvas is active");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const canvas = document.querySelector('[data-testid=\"elements-standalone-fit-inset\"] cropper-canvas');" +
                "return !!canvas && canvas.disabled === false;"));

            // act & assert 3: StandaloneElementsExample byte exports, canvas Object URL, zoom, SetAction, Shade Render, AddStyles + NextTick
            _page.ClickByTestId("elements-standalone-sel-bytes-btn");
            string selBytesStatus = _page.WaitForTestIdTextContains("elements-standalone-bytes-status", "Selection GetCanvasBytesAsync:");
            Assert.Contains("bytes (image/png)", selBytesStatus, StringComparison.OrdinalIgnoreCase);

            _page.ClickByTestId("elements-standalone-canvas-bytes-btn");
            string canvasBytesStatus = _page.WaitForTestIdTextContains("elements-standalone-bytes-status", "Canvas GetCanvasBytesAsync:");
            Assert.Contains("bytes (image/png)", canvasBytesStatus, StringComparison.OrdinalIgnoreCase);

            _page.ClickByTestId("elements-standalone-canvas-url-btn");
            _page.WaitForTestIdTextContains("elements-standalone-bytes-status", "Exported full standalone CropperCanvas");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const img = document.querySelector('[data-testid=\"elements-standalone-canvas-exported-preview\"] img');" +
                "const src = img?.getAttribute('src') ?? '';" +
                "return src.startsWith('blob:') && img.complete && img.naturalWidth > 0;"));

            _page.ClickByTestId("elements-standalone-zoom-btn");
            _page.WaitForTestIdTextContains("elements-standalone-bytes-status", "Zoomed primary selection");

            _page.ClickByTestId("elements-standalone-action-move-btn");
            _page.WaitForTestIdTextContains("elements-standalone-bytes-status", "CropperAction.Move");

            _page.ClickByTestId("elements-standalone-action-select-btn");
            _page.WaitForTestIdTextContains("elements-standalone-bytes-status", "CropperAction.Select");

            _page.ClickByTestId("elements-standalone-shade-render-btn");
            _page.WaitForTestIdTextContains("elements-standalone-bytes-status", "RenderAsync()");

            _page.ClickByTestId("elements-standalone-add-styles-btn");
            _page.WaitForTestIdTextContains("elements-standalone-bytes-status", "AddStylesAsync()");

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void DimensionsExample_GetSetCropBoxAndCanvasData_AndWidthToggle_WorkWithoutErrors()
    {
        _page.RunWithDiagnostics(nameof(DimensionsExample_GetSetCropBoxAndCanvasData_AndWidthToggle_WorkWithoutErrors), () =>
        {
            // arrange
            _page.DrainBrowserLogs();
            _page.Open("/examples/dimensions");
            _page.WaitForCanvasInContainerReady("dimensions-data-host", MinDesktopCanvasWidth, requireSelection: true);

            // act & assert 1: Get & Set CropBoxData
            _page.ClickByTestId("dims-get-cropbox-btn");
            string initialCropBox = _page.WaitForTestIdTextContains("dims-cropbox-output", "left=");
            Assert.Contains("width=", initialCropBox, StringComparison.OrdinalIgnoreCase);

            _page.ClickByTestId("dims-set-cropbox-btn");
            string updatedCropBox = _fixture.Wait.Until(_ =>
            {
                string text = _page.ReadTestIdText("dims-cropbox-output");
                return text.Contains("220", StringComparison.Ordinal) && text.Contains("160", StringComparison.Ordinal)
                    ? text
                    : null;
            })!;
            Assert.Contains("220", updatedCropBox, StringComparison.Ordinal);
            Assert.Contains("160", updatedCropBox, StringComparison.Ordinal);

            // act & assert 2: Get & Set CanvasData (SetCanvasData updates cropper-image transform; GetCanvasData reads canvas rect)
            _page.ClickByTestId("dims-get-canvas-btn");
            string initialCanvas = _page.WaitForTestIdTextContains("dims-canvas-output", "natural");
            Assert.Contains("left=", initialCanvas, StringComparison.OrdinalIgnoreCase);

            string beforeTransform = _fixture.ExecuteScript<string>(
                "const img = document.querySelector('[data-testid=\"dimensions-data-host\"] cropper-image');" +
                "return img && typeof img.$getTransform === 'function' ? img.$getTransform().map(n => n.toFixed(3)).join(',') : '';");

            _page.ClickByTestId("dims-set-canvas-btn");
            _fixture.Wait.Until(_ =>
            {
                string currentTransform = _fixture.ExecuteScript<string>(
                    "const img = document.querySelector('[data-testid=\"dimensions-data-host\"] cropper-image');" +
                    "return img && typeof img.$getTransform === 'function' ? img.$getTransform().map(n => n.toFixed(3)).join(',') : '';");
                return !string.IsNullOrEmpty(currentTransform) && !string.Equals(currentTransform, beforeTransform, StringComparison.Ordinal);
            });
            string updatedCanvas = _page.WaitForTestIdTextContains("dims-canvas-output", "natural");
            Assert.Contains("left=", updatedCanvas, StringComparison.OrdinalIgnoreCase);

            // act & assert 3: Toggle container width 100% -> 65% -> 100%
            double fullHostWidth = GetElementClientWidth("[data-testid='dimensions-data-host']");
            Assert.True(fullHostWidth > MinDesktopCanvasWidth, $"Expected full host width > {MinDesktopCanvasWidth}, got {fullHostWidth}.");

            _page.ClickByTestId("dims-toggle-width-btn");
            _page.WaitForTestIdTextContains("dims-width-status", "65%");
            _fixture.Wait.Until(_ => GetElementClientWidth("[data-testid='dimensions-data-host']") < fullHostWidth - 20);

            _page.ClickByTestId("dims-toggle-width-btn");
            _page.WaitForTestIdTextContains("dims-width-status", "100%");
            _fixture.Wait.Until(_ => GetElementClientWidth("[data-testid='dimensions-data-host']") >= fullHostWidth - 20);

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void BasicUsageExamples_ErrorFallbackAndCanvasComponentType_WorkWithoutErrors()
    {
        _page.RunWithDiagnostics(nameof(BasicUsageExamples_ErrorFallbackAndCanvasComponentType_WorkWithoutErrors), () =>
        {
            // arrange
            _page.DrainBrowserLogs();
            _page.Open("/examples/cropperusage");
            _page.WaitForInitializedCropper();

            // assert 1: ImageLoadingErrorExample renders custom fallback content initially
            _fixture.WaitForElement(By.CssSelector("[data-testid='error-fallback-custom-content']"));

            // act & assert 2: recover valid image replaces fallback with initialized cropper
            _page.ClickByTestId("error-fallback-recover-btn");
            _fixture.Wait.Until(_ => _fixture.Driver.FindElements(By.CssSelector("[data-testid='error-fallback-custom-content']")).Count == 0);
            _fixture.WaitForElement(By.CssSelector("[data-testid='error-fallback-trigger-btn']"));
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const host = document.querySelector('.custom-error-cropper-host');" +
                "const canvas = host?.querySelector('cropper-canvas');" +
                "const selection = host?.querySelector('cropper-selection');" +
                "const rect = canvas?.getBoundingClientRect();" +
                "return !!canvas && rect.width > 200 && rect.height > 0 && !!selection && selection.width > 0 && selection.height > 0;"));

            // act & assert 3: trigger load error restores custom ErrorLoadImageContent fallback
            _page.ClickByTestId("error-fallback-trigger-btn");
            _fixture.WaitForElement(By.CssSelector("[data-testid='error-fallback-custom-content']"));
            _fixture.WaitForElement(By.CssSelector("[data-testid='error-fallback-recover-btn']"));

            // assert 4: CanvasCropperComponentTypeExample renders <cropper-canvas> cleanly
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const host = document.querySelector('.cropper-canvas-container');" +
                "const canvas = host?.querySelector('cropper-canvas');" +
                "const selection = host?.querySelector('cropper-selection');" +
                "const rect = canvas?.getBoundingClientRect();" +
                "return !!canvas && rect.width > 200 && rect.height > 0 && !!selection && selection.width > 0 && selection.height > 0;"));

            _page.AssertNoBlazorError();
            AssertNoUnexpectedConsoleErrorsExcluding("incorrect-image-link");
        });
    }

    [Fact]
    public void TransformsAndCroppingExamples_SecondaryControls_WorkWithoutErrors()
    {
        _page.RunWithDiagnostics(nameof(TransformsAndCroppingExamples_SecondaryControls_WorkWithoutErrors), () =>
        {
            // act & assert 1: ImageTransformsExample secondary controls on /examples/transforms
            _page.DrainBrowserLogs();
            _page.Open("/examples/transforms");
            _page.WaitForInitializedCropper();

            _page.ClickByTestId("tr-flip-y-btn");
            _page.WaitForTestIdTextContains("tr-status-box", "scaleY = -1");

            _page.ClickByTestId("tr-scale-xy-btn");
            _page.WaitForTestIdTextContains("tr-status-box", "ScaleAsync(x, y)");

            _page.ClickByTestId("tr-moveto-btn");
            _page.WaitForTestIdTextContains("tr-status-box", "MoveToAsync");

            _page.ClickByTestId("tr-translate-btn");
            _page.WaitForTestIdTextContains("tr-status-box", "TranslateAsync");

            _page.ClickByTestId("tr-transform-btn");
            _page.WaitForTestIdTextContains("tr-status-box", "TransformAsync");

            _page.ClickByTestId("tr-set-transform-btn");
            _page.WaitForTestIdTextContains("tr-status-box", "SetTransformAsync");
            _page.WaitForTestIdTextContains("tr-matrix-output", "[");

            _page.ClickByTestId("tr-dragmode-btn");
            _page.WaitForTestIdTextContains("tr-status-box", "SetDragModeAsync(DragMode.Move)");

            _page.ClickByTestId("tr-clear-btn");
            _page.WaitForTestIdTextContains("tr-status-box", "ClearAsync()");

            _page.ClickByTestId("tr-crop-btn");
            _page.WaitForTestIdTextContains("tr-status-box", "CropAsync()");

            _page.AssertNoBlazorError();

            // act & assert 2: CropPolygonImageExample Pentagon & Octagon presets + MultiSelectionCropExample clear button on /examples/cropping
            _page.Open("/examples/cropping");
            _page.WaitForInitializedCropper();

            _page.ClickByTestId("polygon-preset-octagon-btn");
            _page.ClickByTestId("polygon-crop-btn");
            string octagonSrc = _page.WaitForLoadedBlobImageByTestId("polygon-crop-img");
            Assert.StartsWith("blob:", octagonSrc, StringComparison.Ordinal);
            _page.WaitForTestIdTextContains("polygon-crop-status", "Octagon");

            _page.ClickByTestId("polygon-preset-pentagon-btn");
            _page.ClickByTestId("polygon-crop-btn");
            string pentagonSrc = _fixture.Wait.Until(_ =>
            {
                string status = _page.ReadTestIdText("polygon-crop-status");
                if (!status.Contains("Pentagon", StringComparison.OrdinalIgnoreCase))
                {
                    return null;
                }

                string? src = _fixture.ExecuteScript<string>(
                    "const img = document.querySelector('[data-testid=\"polygon-crop-img\"]');" +
                    "const value = img?.getAttribute('src') ?? '';" +
                    "return value.startsWith('blob:') && img.complete && img.naturalWidth > 0 ? value : '';");
                return string.IsNullOrEmpty(src) || string.Equals(src, octagonSrc, StringComparison.Ordinal) ? null : src;
            })!;
            Assert.StartsWith("blob:", pentagonSrc, StringComparison.Ordinal);

            _page.WaitForTestIdTextContains("multi-add-selection-btn", "(2 /");
            _page.ClickByTestId("multi-export-btn");
            string multiSrc = _page.WaitForLoadedBlobImageByTestId("multi-crop-img-0");
            Assert.StartsWith("blob:", multiSrc, StringComparison.Ordinal);

            _page.ClickTestIdAndWaitForElementRemoved("multi-clear-btn", "multi-export-grid");
            _page.WaitForTestIdTextContains("multi-export-status", "Cleared and revoked");

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    private void WaitForCropperWithImageSrcReady(string imageFileName)
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const img = Array.from(document.querySelectorAll('cropper-image'))" +
            "  .find(el => (el.getAttribute('src') ?? el.src ?? '').toLowerCase().includes(arguments[0].toLowerCase()));" +
            "if (!img || img.$isReady === false || typeof img.$getTransform !== 'function') return false;" +
            "const canvas = img.closest('cropper-canvas');" +
            "const sel = canvas?.querySelector('cropper-selection');" +
            "const rect = canvas?.getBoundingClientRect();" +
            "const t = img.$getTransform();" +
            "return !!canvas && rect.width > 200 && rect.height > 0" +
            "  && !!sel && sel.width > 0 && sel.height > 0" +
            "  && Array.isArray(t) && t.length === 6 && t.every(Number.isFinite) && Math.hypot(t[0], t[1]) > 0;",
            imageFileName));
    }

    private double GetImageTransformScaleBySrc(string imageFileName)
    {
        object? raw = _fixture.ExecuteScript<object>(
            "const img = Array.from(document.querySelectorAll('cropper-image'))" +
            "  .find(el => (el.getAttribute('src') ?? el.src ?? '').toLowerCase().includes(arguments[0].toLowerCase()));" +
            "if (!img || typeof img.$getTransform !== 'function') return 0;" +
            "const t = img.$getTransform();" +
            "return Math.hypot(t[0] || 0, t[1] || 0);",
            imageFileName);
        return Convert.ToDouble(raw ?? 0, CultureInfo.InvariantCulture);
    }

    private void ClickMudSwitchByLabel(string labelText)
    {
        IWebElement switchTarget = _fixture.Wait.Until(_ => _fixture.ExecuteScript<IWebElement?>(
            "const label = arguments[0].toLowerCase();" +
            "const switches = Array.from(document.querySelectorAll('.mud-switch'));" +
            "const match = switches.find(sw => (sw.textContent ?? '').toLowerCase().includes(label));" +
            "return match ? (match.querySelector('input') ?? match) : null;",
            labelText))!;

        _page.ScrollIntoView(switchTarget);
        _fixture.ExecuteScript<object>("arguments[0].click();", switchTarget);
    }

    private void SetLabeledNumericInputInImageSection(string imageFileName, string fieldLabel, string value)
    {
        IWebElement input = _fixture.Wait.Until(_ => _fixture.ExecuteScript<IWebElement?>(
            "const img = Array.from(document.querySelectorAll('cropper-image'))" +
            "  .find(el => (el.getAttribute('src') ?? el.src ?? '').toLowerCase().includes(arguments[0].toLowerCase()));" +
            "const grid = img?.closest('.mud-grid');" +
            "if (!grid) return null;" +
            "const controls = Array.from(grid.querySelectorAll('.mud-input-control'));" +
            "const match = controls.find(c => (c.querySelector('label')?.textContent ?? '').trim().toLowerCase() === arguments[1].toLowerCase());" +
            "return match?.querySelector('input') ?? null;",
            imageFileName,
            fieldLabel))!;

        _page.ScrollIntoView(input);
        input.Click();
        input.SendKeys(Keys.Control + "a");
        input.SendKeys(value);
        input.SendKeys(Keys.Tab);
    }

    private string ReadLabeledInputValueInImageSection(string imageFileName, string fieldLabel)
    {
        return _fixture.ExecuteScript<string>(
            "const img = Array.from(document.querySelectorAll('cropper-image'))" +
            "  .find(el => (el.getAttribute('src') ?? el.src ?? '').toLowerCase().includes(arguments[0].toLowerCase()));" +
            "const grid = img?.closest('.mud-grid');" +
            "if (!grid) return '';" +
            "const controls = Array.from(grid.querySelectorAll('.mud-input-control'));" +
            "const match = controls.find(c => (c.querySelector('label')?.textContent ?? '').trim().toLowerCase() === arguments[1].toLowerCase());" +
            "return (match?.querySelector('input')?.value ?? '').trim();",
            imageFileName,
            fieldLabel) ?? string.Empty;
    }

    private void WaitForContainerCropperImageBlobSrc(string containerTestId)
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const host = document.querySelector(`[data-testid=\"${arguments[0]}\"]`);" +
            "const img = host?.querySelector('cropper-image');" +
            "const src = img?.getAttribute('src') ?? img?.src ?? '';" +
            "return src.startsWith('blob:');",
            containerTestId));
    }

    private double GetElementClientWidth(string cssSelector)
    {
        object? raw = _fixture.ExecuteScript<object>(
            "const el = document.querySelector(arguments[0]); return el ? el.getBoundingClientRect().width : 0;",
            cssSelector);
        return Convert.ToDouble(raw ?? 0, CultureInfo.InvariantCulture);
    }

    private void AssertNoUnexpectedConsoleErrorsExcluding(string expectedFragment)
    {
        IReadOnlyCollection<LogEntry> logs;

        try
        {
            logs = _fixture.Driver.Manage().Logs.GetLog(LogType.Browser);
        }
        catch (WebDriverException)
        {
            return;
        }

        Assert.DoesNotContain(
            logs,
            log => log.Level == LogLevel.Severe
                && !log.Message.Contains("hot-reload-settings.json", StringComparison.OrdinalIgnoreCase)
                && !log.Message.Contains(expectedFragment, StringComparison.OrdinalIgnoreCase));
    }
}
