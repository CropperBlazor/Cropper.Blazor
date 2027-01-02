using System.Text.RegularExpressions;
using Cropper.Blazor.IntegrationTests.Pages;
using Xunit;

namespace Cropper.Blazor.IntegrationTests;

public sealed partial class DocsPageTests_V2Examples : IClassFixture<SeleniumTestFixture>
{
    private const int MinDesktopCanvasWidth = 240;

    [GeneratedRegex(@"-?\d+(?:\.\d+)?")]
    private static partial Regex NumericTokenRegex();

    private readonly SeleniumTestFixture _fixture;
    private readonly DocsPage _page;

    public DocsPageTests_V2Examples(SeleniumTestFixture fixture)
    {
        _fixture = fixture;
        _page = new DocsPage(fixture);
    }

    [Fact]
    public void ElementsPage_RendersTypedOptionsAndStandaloneElements_AndControlsWork()
    {
        _page.RunWithDiagnostics(nameof(ElementsPage_RendersTypedOptionsAndStandaloneElements_AndControlsWork), () =>
        {
            // arrange
            _page.DrainBrowserLogs();
            _page.Open("/examples/elements");

            // assert: typed options, multi-selection options, standalone, and custom-template canvases render without collapse
            _page.WaitForCanvasInContainerReady("elements-typed-options-cropper", MinDesktopCanvasWidth);
            _page.WaitForCanvasInContainerReady("elements-multi-selection-options", MinDesktopCanvasWidth, requireSelection: true);
            _page.WaitForCanvasInContainerReady("elements-standalone-canvas", MinDesktopCanvasWidth);
            _page.WaitForStandaloneViewerReady();

            // assert: MultiSelectionOptionsExample renders 2 selections + 2 indexed CropperViewer previews
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const host = document.querySelector('[data-testid=\"elements-multi-selection-options\"]');" +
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
                string text = _page.ReadTestIdText("elements-standalone-status");
                return text.Contains('[', StringComparison.Ordinal)
                    && !text.Contains("Waiting for image transform", StringComparison.OrdinalIgnoreCase)
                    ? text
                    : null;
            })!;
            Assert.Contains("[", rotatedStatus, StringComparison.Ordinal);

            _page.ClickByTestId("elements-standalone-reset-btn");
            string resetStatus = _fixture.Wait.Until(_ =>
            {
                string text = _page.ReadTestIdText("elements-standalone-status");
                return !string.Equals(text, rotatedStatus, StringComparison.Ordinal)
                    && text.Contains('[', StringComparison.Ordinal)
                    ? text
                    : null;
            })!;
            Assert.NotEqual(rotatedStatus, resetStatus);

            _page.ClickByTestId("elements-standalone-center-btn");
            string centeredStatus = _page.WaitForTestIdTextContains("elements-standalone-status", "x=");
            Assert.Contains("y=", centeredStatus, StringComparison.OrdinalIgnoreCase);

            _page.ClickByTestId("elements-standalone-export-btn");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const img = document.querySelector('[data-testid=\"elements-standalone-exported-preview\"] img');" +
                "if (!img) return false;" +
                "const src = img.getAttribute('src') ?? '';" +
                "return src.startsWith('blob:') && img.complete && img.naturalWidth > 0;"));

            // act & assert: BOTH standalone <cropper-viewer> elements render a live cloned <cropper-image> in Shadow DOM
            _page.WaitForStandaloneViewerImagesLoaded();

            // act & assert: cycling through ALL viewer resize modes (Horizontal -> Vertical -> None -> Both) updates ALL standalone <cropper-viewer> elements cleanly without collapsing
            for (int step = 0; step < 4; step++)
            {
                string selectedResize = _page.SelectNextResizeOption("elements-viewer-resize-select");
                _page.WaitForStandaloneViewerImagesLoaded(selectedResize);
            }

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void ElementsPage_StandaloneCanvasResponsive_RescalesOnViewportResizeAndTogglesCleanly()
    {
        _page.RunWithDiagnostics(nameof(ElementsPage_StandaloneCanvasResponsive_RescalesOnViewportResizeAndTogglesCleanly), () =>
        {
            const string standaloneSelectionSelector = "#standalone-selection";

            // arrange
            _page.DrainBrowserLogs();
            _page.Open("/examples/elements");
            _page.WaitForCanvasInContainerReady("elements-standalone-canvas", MinDesktopCanvasWidth, requireSelection: true);

            decimal initialWidth = _page.GetSelectionWidthBySelector(standaloneSelectionSelector);
            Assert.True(initialWidth > 0m, "Initial standalone selection width must be positive.");

            // act & assert 1: shrinking viewport rescales standalone <cropper-selection> when Responsive="true"
            using (_page.WithViewport(480, 850))
            {
                _page.WaitForSelectionWidthBySelectorLessThan(standaloneSelectionSelector, initialWidth);
            }

            // act & assert 2: restoring desktop viewport scales standalone selection back up
            _page.WaitForSelectionWidthBySelectorGreaterThan(standaloneSelectionSelector, initialWidth * 0.8m);

            // act & assert 3: toggling Responsive OFF stops rescaling on viewport resize
            _page.ClickSwitch("elements-standalone-responsive-switch");
            decimal widthWithResponsiveOff = _page.GetSelectionWidthBySelector(standaloneSelectionSelector);

            using (_page.WithViewport(480, 850))
            {
                decimal widthAfterShrinkWithResponsiveOff = _page.GetSelectionWidthBySelector(standaloneSelectionSelector);
                Assert.True(
                    Math.Abs(widthAfterShrinkWithResponsiveOff - widthWithResponsiveOff) <= 1m,
                    "Standalone selection width must remain unchanged on resize when CropperCanvas.Responsive is false.");
            }

            // act & assert 4: toggling Responsive back ON resumes rescaling cleanly
            _page.ClickSwitch("elements-standalone-responsive-switch");
            decimal widthAfterReEnabled = _page.GetSelectionWidthBySelector(standaloneSelectionSelector);

            using (_page.WithViewport(480, 850))
            {
                _page.WaitForSelectionWidthBySelectorLessThan(standaloneSelectionSelector, widthAfterReEnabled);
            }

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
            _page.DrainBrowserLogs();
            _page.Open("/examples/multiselection");
            _page.WaitForInitializedCropper();

            _page.WaitForCountCondition("ms-count", minExclusive: null, minInclusive: 2, exactExpected: null);
            int initialCount = _page.ReadFirstIntegerFromTestId("ms-count");
            Assert.True(initialCount >= 2, $"Expected at least 2 initial selections, but got {initialCount}.");

            // act & assert: add selection increments count
            _page.ClickByTestId("ms-add-btn");
            _page.WaitForCountCondition("ms-count", minExclusive: initialCount, minInclusive: null, exactExpected: null);
            int afterAddCount = _page.ReadFirstIntegerFromTestId("ms-count");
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
            _page.WaitForCountCondition("ms-count", minExclusive: null, minInclusive: null, exactExpected: afterAddCount - 1);
            int afterRemoveCount = _page.ReadFirstIntegerFromTestId("ms-count");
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
            _page.DrainBrowserLogs();
            _page.Open("/examples/transforms");
            _page.WaitForInitializedCropper();

            // act & assert: execute image transforms and read numeric transform matrix
            _page.ClickByTestId("tr-rotate-btn");
            _page.ClickByTestId("tr-flip-x-btn");
            _page.ClickByTestId("tr-skew-btn");
            _page.ClickByTestId("tr-get-matrix-btn");

            string matrixOutput = _fixture.Wait.Until(_ =>
            {
                string text = _page.ReadTestIdText("tr-matrix-output");
                return NumericTokenRegex().Matches(text).Count >= 6 ? text : null;
            })!;
            Assert.False(string.IsNullOrWhiteSpace(matrixOutput));

            // act & assert: rotate-to, reset transform, center selection
            _page.ClickByTestId("tr-rotateto-btn");
            _page.ClickByTestId("tr-reset-transform-btn");
            _page.ClickByTestId("tr-center-sel-btn");
            _page.AssertNoBlazorError();

            // act & assert: export full canvas as loaded blob: Object URL
            _page.ClickByTestId("tr-full-canvas-btn");
            string fullCanvasSrc = _page.WaitForLoadedBlobImageByTestId("tr-full-canvas-img");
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
            _page.DrainBrowserLogs();
            _page.Open("/examples/events");
            _page.WaitForCanvasInContainerReady("ev-cropper-a", minWidth: 100, requireSelection: true);
            _page.WaitForCanvasInContainerReady("ev-cropper-b", minWidth: 100, requireSelection: true);

            // act & assert: Cropper A action records correlationId in log A without leaking into log B
            _page.ClickByTestId("ev-action-a-btn");
            string logA = _page.WaitForTestIdTextContains("ev-log-a", "cropper-a");
            Assert.Contains("cropper-a", logA, StringComparison.OrdinalIgnoreCase);

            // act & assert: Cropper B action records correlationId in log B without leaking into log A
            _page.ClickByTestId("ev-action-b-btn");
            string logB = _page.WaitForTestIdTextContains("ev-log-b", "cropper-b");
            Assert.Contains("cropper-b", logB, StringComparison.OrdinalIgnoreCase);

            string finalLogA = _page.ReadTestIdText("ev-log-a");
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
            _page.DrainBrowserLogs();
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
            using (_page.WithViewport(1440, 1200))
            {
                // arrange & act: desktop viewport
                _page.DrainBrowserLogs();
                _page.Open("/api");
                _page.WaitForText("Cropper Component API");

                // assert: desktop has no horizontal overflow and Name column is not squished
                _page.WaitForNoHorizontalOverflow("desktop (1440x1200)");
                long nameColumnWidth = _page.GetApiNameColumnWidth();
                Assert.True(
                    nameColumnWidth >= 180,
                    $"Expected desktop API Name column width >= 180px to prevent mid-word wrapping, but got {nameColumnWidth}px.");

                // act & assert: mobile viewport (440x956) has no horizontal overflow
                using IDisposable mobileViewport = _page.WithViewport(440, 956);
                _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                    "return window.innerWidth <= 520;"));
                _page.WaitForNoHorizontalOverflow("mobile (440x956)");

                _page.AssertNoBlazorError();
                _fixture.AssertNoBrowserConsoleErrors();
            }
        });
    }

    [Fact]
    public void ApiPage_CompileTimeCatalog_MatchesAllContractKindsAndLinksExactly()
    {
        _page.RunWithDiagnostics(nameof(ApiPage_CompileTimeCatalog_MatchesAllContractKindsAndLinksExactly), () =>
        {
            _page.DrainBrowserLogs();

            // 1. Component (/api -> CropperComponent): Pages link, Properties, EventCallbacks, Methods, and clickable type links
            _page.Open("/api");
            _page.WaitForText("Cropper Component API");
            string componentText = _page.GetMainContentText();
            Assert.Contains("Properties", componentText, StringComparison.Ordinal);
            Assert.Contains("Event Callbacks", componentText, StringComparison.Ordinal);
            Assert.Contains("Methods", componentText, StringComparison.Ordinal);
            Assert.Contains("CropperState", componentText, StringComparison.Ordinal);
            Assert.True(_page.HasApiContractLink("Options"), "Expected CropperComponent API page to link to api/Options.");
            Assert.True(_page.HasApiContractLink("CropperState"), "Expected CropperComponent API page to link to api/CropperState.");

            // 2. ComponentContract (ImageReceiver): methods & async streaming members
            _page.Open("/api/ImageReceiver");
            _page.WaitForText("ImageReceiver");
            string receiverText = _page.GetMainContentText();
            Assert.Contains("GetObjectUrlAsync", receiverText, StringComparison.Ordinal);
            Assert.Contains("CopyToAsync", receiverText, StringComparison.Ordinal);

            // 3. Enum (CropperViewerResize): enum header + all 4 values
            _page.Open("/api/CropperViewerResize");
            _page.WaitForText("Enum CropperViewerResize");
            string enumText = _page.GetMainContentText();
            Assert.Contains("None", enumText, StringComparison.Ordinal);
            Assert.Contains("Both", enumText, StringComparison.Ordinal);
            Assert.Contains("Horizontal", enumText, StringComparison.Ordinal);
            Assert.Contains("Vertical", enumText, StringComparison.Ordinal);

            // 4. Options (ViewerElementOptions): property + clickable enum link
            _page.Open("/api/ViewerElementOptions");
            _page.WaitForText("Contract ViewerElementOptions");
            Assert.True(_page.HasApiContractLink("CropperViewerResize"), "Expected ViewerElementOptions API page to link to api/CropperViewerResize.");

            // 5. Generic Event Contract (JSEventData) & v2 Element Event (CropperCanvasActionEvent)
            _page.Open("/api/JSEventData");
            _page.WaitForText("JSEventData");
            Assert.Contains("Detail", _page.GetMainContentText(), StringComparison.Ordinal);

            _page.Open("/api/CropperCanvasActionEvent");
            _page.WaitForText("Contract CropperCanvasActionEvent");
            Assert.Contains("Action", _page.GetMainContentText(), StringComparison.Ordinal);

            // 6. Exception (ImageProcessingException), Base Class (CropperReceiverBase), Interface (IUrlImageInterop), Static Helper (ServiceCollectionExtensions & CropperShapePresets)
            _page.Open("/api/ImageProcessingException");
            _page.WaitForText("Contract ImageProcessingException");
            string exceptionText = _page.GetMainContentText();
            Assert.Contains("Exception", exceptionText, StringComparison.Ordinal);
            Assert.Contains("Constructors", exceptionText, StringComparison.Ordinal);
            Assert.Contains("ImageProcessingException(string message)", exceptionText, StringComparison.Ordinal);

            _page.Open("/api/CropperReceiverBase");
            _page.WaitForText("CropperReceiverBase");
            string baseReceiverText = _page.GetMainContentText();
            Assert.Contains("CroppedCanvasReceiver", baseReceiverText, StringComparison.Ordinal);
            Assert.Contains("ImageReceiver", baseReceiverText, StringComparison.Ordinal);

            _page.Open("/api/CropperShapePresets");
            _page.WaitForText("Helper CropperShapePresets");
            string presetsText = _page.GetMainContentText();
            Assert.Contains("Pentagon", presetsText, StringComparison.Ordinal);
            Assert.Contains("Diamond", presetsText, StringComparison.Ordinal);
            Assert.Contains("Octagon", presetsText, StringComparison.Ordinal);
            Assert.Contains("ToCssClipPath", presetsText, StringComparison.Ordinal);

            _page.Open("/api/IUrlImageInterop");
            _page.WaitForText("Interface IUrlImageInterop");
            Assert.Contains("GetImageObjectUrlFromInputElementAsync", _page.GetMainContentText(), StringComparison.Ordinal);

            _page.Open("/api/ServiceCollectionExtensions");
            _page.WaitForText("Helper ServiceCollectionExtensions");
            Assert.Contains("AddCropper", _page.GetMainContentText(), StringComparison.Ordinal);

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void ExamplePage_ShowHideCode_CopyToClipboard_And_MigrationGenerics_Work()
    {
        _page.RunWithDiagnostics(nameof(ExamplePage_ShowHideCode_CopyToClipboard_And_MigrationGenerics_Work), () =>
        {
            _page.DrainBrowserLogs();
            _page.Open("/examples/cropperusage");
            _page.WaitForInitializedCropper();

            // assert: code block is initially visible with non-empty highlighted markup and visible copy button
            bool initiallyVisible = _fixture.ExecuteScript<bool>(
                "const src = document.querySelector('.docs-section-source.show-code .docs-section-source-container');" +
                "const copyBtn = document.querySelector('[data-testid=\"copy-code-button\"]');" +
                "return Boolean(src && src.innerText.trim().length > 20 && src.getBoundingClientRect().height > 20 && copyBtn && copyBtn.getBoundingClientRect().width > 0);");
            Assert.True(initiallyVisible, "Expected initial example code block and copy-to-clipboard button to be visible with non-empty code.");

            // act & assert: clicking Hide code collapses the code block and flips label to Show code
            _page.ClickByTestId("toggle-code-button");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const btn = document.querySelector('[data-testid=\"toggle-code-button\"]');" +
                "const source = document.querySelector('.docs-section-source');" +
                "return Boolean(btn && btn.innerText.includes('Show code') && source && !source.classList.contains('show-code'));"));

            // act & assert: clicking Show code re-expands the code block and Copy button is clickable without errors
            _page.ClickByTestId("toggle-code-button");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const btn = document.querySelector('[data-testid=\"toggle-code-button\"]');" +
                "const source = document.querySelector('.docs-section-source.show-code');" +
                "return Boolean(btn && btn.innerText.includes('Hide code') && source);"));

            _page.ClickByTestId("copy-code-button");
            _page.AssertNoBlazorError();

            // assert: Migration page single-code blocks preserve generic types (<CropperImageTransformEvent>) without HTML decoding
            _page.Open("/migration");
            _page.WaitForText("Migration Guide: v1 to v2");
            string migrationText = _page.GetMainContentText();
            Assert.Contains("JSEventData<CropperImageTransformEvent>", migrationText, StringComparison.Ordinal);

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void ApiSidebar_PreservesScrollPosition_WhenNavigatingBetweenItems()
    {
        _page.RunWithDiagnostics(nameof(ApiSidebar_PreservesScrollPosition_WhenNavigatingBetweenItems), () =>
        {
            using (_page.WithViewport(1440, 900))
            {
                _page.DrainBrowserLogs();
                _page.Open("/api");
                _page.WaitForText("Cropper Component API");

                // act: scroll the real sidebar container to the bottom and click a far-down item like a user
                (double before, double max, string container) = _page.ScrollSidebarToBottomAndClickLink("api/ServiceCollectionExtensions");
                Assert.True(max > 0, $"Expected the API sidebar ('{container}') to be scrollable, but max scrollTop was {max}.");
                Assert.True(before > 0, $"Expected sidebar ('{container}') to be scrolled before the click, but scrollTop was {before}.");

                // assert: same DOM node, scroll position preserved (not reset to the top)
                double after = _page.ReadSidebarScrollTopAfterNavigation("api/ServiceCollectionExtensions");
                Assert.True(after >= 0, $"Sidebar container '{container}' was re-created during navigation, which resets its scroll position.");
                Assert.True(after >= before - 2, $"Sidebar '{container}' scrollTop jumped from {before} to {after} after navigating between items.");

                _page.AssertNoBlazorError();
                _fixture.AssertNoBrowserConsoleErrors();
            }
        });
    }

    [Fact]
    public void ApiPage_XmlDescriptions_DoNotInjectRawHtmlInputs()
    {
        _page.RunWithDiagnostics(nameof(ApiPage_XmlDescriptions_DoNotInjectRawHtmlInputs), () =>
        {
            _page.DrainBrowserLogs();

            foreach (string route in new[] { "/api", "/api/IUrlImageInterop" })
            {
                _page.Open(route);
                _page.WaitForText("Methods");

                long injectedInputCount = _fixture.ExecuteScript<long>(
                    "return document.querySelectorAll('.docs-content-api td input, .docs-content-api td cropper-canvas').length;");
                Assert.Equal(0, injectedInputCount);

                if (route == "/api/IUrlImageInterop")
                {
                    string apiText = _fixture.ExecuteScript<string>(
                        "return Array.from(document.querySelectorAll('.docs-content-api')).map(el => el.innerText).join('\\n');") ?? string.Empty;
                    Assert.Contains("<input type=\"file\">", apiText, StringComparison.Ordinal);
                }
            }

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void CropperJsInterop_ExposesV2Contract_DefaultPlainHandle_AndDisposesAllResourcesOnNavigation()
    {
        _page.RunWithDiagnostics(nameof(CropperJsInterop_ExposesV2Contract_DefaultPlainHandle_AndDisposesAllResourcesOnNavigation), () =>
        {
            _page.DrainBrowserLogs();

            // 1. Verify full JS/TS interop contract, default Options.HandlePlain = true, and active resource registration
            _page.Open("/examples/cropperusage");
            _page.WaitForInitializedCropper();
            _page.VerifyCropperInteropSurface();
            _page.WaitForActiveInteropInstanceCounts(minExpectedInstances: 1);

            bool hasDefaultPlainHandle = _fixture.ExecuteScript<bool>(
                "return Boolean(document.querySelector('cropper-canvas > cropper-handle[plain]'));");
            Assert.True(hasDefaultPlainHandle, "Expected default Options.HandlePlain = true to render cropper-canvas > cropper-handle[plain].");

            // 2. Verify reversed canvas drag (endX < startX, endY < startY) creates a positive selection inside the dragged quadrant
            bool reversedDragOk = _fixture.ExecuteScript<bool>(
                "const canvas = document.querySelector('cropper-canvas');" +
                "const selection = canvas?.querySelector('cropper-selection');" +
                "const plain = canvas?.querySelector('cropper-handle[plain]');" +
                "if (!canvas || !selection || !plain) return false;" +
                "const prevAction = plain.getAttribute('action');" +
                "plain.setAttribute('action', 'select');" +
                "const rect = canvas.getBoundingClientRect();" +
                "const startX = rect.left + Math.round(rect.width * 0.70);" +
                "const startY = rect.top + Math.round(rect.height * 0.70);" +
                "const endX = rect.left + Math.round(rect.width * 0.25);" +
                "const endY = rect.top + Math.round(rect.height * 0.25);" +
                "canvas.dispatchEvent(new CustomEvent('action', { cancelable: true, detail: { action: 'select', startX, startY, endX, endY } }));" +
                "if (prevAction !== null) plain.setAttribute('action', prevAction);" +
                "const expectedX = Math.min(startX, endX) - rect.left;" +
                "const expectedY = Math.min(startY, endY) - rect.top;" +
                "return selection.width > 10 && selection.height > 10" +
                "  && Math.abs(selection.x - expectedX) <= 2" +
                "  && Math.abs(selection.y - expectedY) <= 2;");
            Assert.True(reversedDragOk, "Expected reversed drag selection to position at top-left (Math.min) with positive width and height.");

            // 3. Verify setCropBoxData position-only update preserves aspectRatio on /examples/aspectratio
            _page.Open("/examples/aspectratio");
            _page.WaitForInitializedCropper();
            string aspectCropperId = _page.GetFirstActiveInteropInstanceId();

            bool aspectRatioPreserved = _fixture.ExecuteScript<bool>(
                "const id = arguments[0];" +
                "const sel = document.querySelector('cropper-selection');" +
                "if (!sel || sel.width <= 0 || sel.height <= 0) return false;" +
                "const beforeRatio = sel.width / sel.height;" +
                "const beforeWidth = sel.width;" +
                "const beforeHeight = sel.height;" +
                "window.cropper.setCropBoxData(id, { left: 15, top: 15, width: null, height: null });" +
                "const afterRatio = sel.width / sel.height;" +
                "return sel.width > 0 && sel.height > 0" +
                "  && Math.abs(afterRatio - beforeRatio) < 0.05" +
                "  && Math.abs(sel.width - beforeWidth) < 2" +
                "  && Math.abs(sel.height - beforeHeight) < 2;",
                aspectCropperId);
            Assert.True(aspectRatioPreserved, "Expected position-only setCropBoxData(width: null, height: null) to preserve aspectRatio and dimensions.");

            // 4. Multi-route churn across custom templates/elements + Object URL revocation check
            _page.Open("/examples/elements");
            _page.WaitForInitializedCropper();
            _page.AssertNoLeakedInteropResources();

            _page.Open("/examples/multiselection");
            _page.WaitForInitializedCropper();
            _page.AssertNoLeakedInteropResources();

            _fixture.ExecuteScript<object>(
                "const origRevoke = URL.revokeObjectURL;" +
                "window.__cropperRevokeVerified = false;" +
                "const blobUrl = URL.createObjectURL(new Blob(['test'], { type: 'text/plain' }));" +
                "URL.revokeObjectURL = (u) => {" +
                "  if (u === blobUrl) { window.__cropperRevokeVerified = true; URL.revokeObjectURL = origRevoke; }" +
                "  origRevoke.call(URL, u);" +
                "};" +
                "window.cropperUrlImageHelper.revokeObjectUrl(blobUrl);");
            bool revokeObjectUrlWorks = _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "if (!window.__cropperRevokeVerified) return false;" +
                "delete window.__cropperRevokeVerified;" +
                "return true;"));
            Assert.True(revokeObjectUrlWorks, "Expected cropperUrlImageHelper.revokeObjectUrl to revoke created blob: URLs.");

            // 5. Navigate via Blazor SPA (preserving the same JS runtime) to a non-cropper route and verify ALL JS interop state maps and timers are completely disposed (0 leaks)
            _page.NavigateViaSpaLink("/api");
            _page.WaitForText("Cropper Component API");
            _page.WaitForActiveInteropInstanceCounts(minExpectedInstances: 0);

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void DocsCodeSubTabs_SplitRazorCSharpCssScopedAndThemeVariables_AndCroppingDualTabsWork()
    {
        _page.RunWithDiagnostics(nameof(DocsCodeSubTabs_SplitRazorCSharpCssScopedAndThemeVariables_AndCroppingDualTabsWork), () =>
        {
            _page.DrainBrowserLogs();
            _page.Open("/examples/cropping");
            _page.WaitForInitializedCropper();

            // 1. Verify Code Sub-Tabs (Razor, C#, Styles.css, Scoped (.razor.css), Theme Variables, Full .razor) render & switch cleanly
            bool hasAllSubTabs = _fixture.ExecuteScript<bool>(
                "const bar = document.querySelector('[data-testid=\"docs-code-subtabs\"]');" +
                "if (!bar) return false;" +
                "return ['razor', 'csharp', 'css', 'scoped-css', 'theme-vars', 'full'].every(" +
                "  k => Boolean(bar.querySelector(`[data-testid=\"code-subtab-${k}\"]`)));");
            Assert.True(hasAllSubTabs, "Expected Razor, C#, Styles.css, Scoped (.razor.css), Theme Variables, and Full .razor sub-tabs.");

            // Razor tab excludes <style> and @code
            string razorText = _fixture.ExecuteScript<string>(
                "const bar = document.querySelector('[data-testid=\"docs-code-subtabs\"]');" +
                "return bar?.parentElement?.querySelector('.mud-codeblock')?.innerText ?? '';") ?? string.Empty;
            Assert.DoesNotContain("<style>", razorText, StringComparison.OrdinalIgnoreCase);

            // Switch to Scoped (.razor.css) and verify ::deep is shown
            _fixture.ExecuteScript<object>(
                "document.querySelector('[data-testid=\"docs-code-subtabs\"] [data-testid=\"code-subtab-scoped-css\"]')?.click();");
            string scopedCssText = _fixture.Wait.Until(_ =>
            {
                string text = _fixture.ExecuteScript<string>(
                    "const bar = document.querySelector('[data-testid=\"docs-code-subtabs\"]');" +
                    "return bar?.parentElement?.querySelector('.mud-codeblock')?.innerText ?? '';") ?? string.Empty;
                return text.Contains("::deep", StringComparison.Ordinal) ? text : null;
            })!;
            Assert.Contains("::deep cropper-canvas", scopedCssText, StringComparison.Ordinal);

            // Switch to Theme Variables and verify concrete :root --mud-palette-* fallbacks are shown without DevTools
            _fixture.ExecuteScript<object>(
                "document.querySelector('[data-testid=\"docs-code-subtabs\"] [data-testid=\"code-subtab-theme-vars\"]')?.click();");
            string themeVarsText = _fixture.Wait.Until(_ =>
            {
                string text = _fixture.ExecuteScript<string>(
                    "const bar = document.querySelector('[data-testid=\"docs-code-subtabs\"]');" +
                    "return bar?.parentElement?.querySelector('.mud-codeblock')?.innerText ?? '';") ?? string.Empty;
                return text.Contains("--mud-palette-primary:", StringComparison.Ordinal) ? text : null;
            })!;
            Assert.Contains(":root", themeVarsText, StringComparison.Ordinal);

            // 2. Verify Round Crop Native v2 (Zero JS) and Custom JS Mask variant tabs both export valid blob: images
            _page.ClickByTestId("round-crop-btn");
            string nativeRoundUrl = _page.WaitForLoadedBlobImageByTestId("round-crop-img");
            Assert.StartsWith("blob:", nativeRoundUrl, StringComparison.Ordinal);

            _fixture.ExecuteScript<object>(
                "const btn = Array.from(document.querySelectorAll('.docs-section-content-toolbar .file-button'))" +
                "  .find(b => b.textContent?.trim() === 'Custom JS Mask');" +
                "btn?.click();");
            WaitForExampleCropperSelectionReadyByButtonTestId("round-custom-js-crop-btn");
            _page.ClickByTestId("round-custom-js-crop-btn");
            string customRoundUrl = _page.WaitForLoadedBlobImageByTestId("round-custom-js-crop-img");
            Assert.StartsWith("blob:", customRoundUrl, StringComparison.Ordinal);

            // 3. Verify Polygon Crop Native v2 (Zero JS — Pentagon & Diamond) and Custom JS Mask variant tabs + script.js sub-tab
            _page.ClickByTestId("polygon-preset-diamond-btn");
            _page.ClickByTestId("polygon-crop-btn");
            string nativePolygonUrl = _page.WaitForLoadedBlobImageByTestId("polygon-crop-img");
            Assert.StartsWith("blob:", nativePolygonUrl, StringComparison.Ordinal);

            _fixture.ExecuteScript<object>(
                "const buttons = Array.from(document.querySelectorAll('.docs-section-content-toolbar .file-button'))" +
                "  .filter(b => b.textContent?.trim() === 'Custom JS Mask');" +
                "buttons[1]?.click();");
            WaitForExampleCropperSelectionReadyByButtonTestId("polygon-custom-js-crop-btn");
            _page.ClickByTestId("polygon-custom-js-crop-btn");
            string customPolygonUrl = _page.WaitForLoadedBlobImageByTestId("polygon-custom-js-crop-img");
            Assert.StartsWith("blob:", customPolygonUrl, StringComparison.Ordinal);

            bool hasScriptSubTabOnCustomJs = _fixture.ExecuteScript<bool>(
                "return document.querySelectorAll('[data-testid=\"code-subtab-script\"]').length >= 2;");
            Assert.True(hasScriptSubTabOnCustomJs, "Expected Custom JS Mask tabs to expose a script.js code sub-tab.");

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    [Fact]
    public void ReplacePage_SwitchesTabsWithoutHeightBlink_AndRepeatedStreamReplaceSucceeds()
    {
        _page.RunWithDiagnostics(nameof(ReplacePage_SwitchesTabsWithoutHeightBlink_AndRepeatedStreamReplaceSucceeds), () =>
        {
            _page.DrainBrowserLogs();
            _page.Open("/examples/replacing");
            _page.WaitForInitializedCropper();

            // 1. Measure toolbar button & stage container dimensions before and across tab switches (Replace by URL <-> Replace from file)
            double initialStageHeight = Convert.ToDouble(_fixture.ExecuteScript<object>(
                "return document.querySelector('.docs-section-content .img-container')?.getBoundingClientRect().height ?? 0;"));
            double initialTabWidth = Convert.ToDouble(_fixture.ExecuteScript<object>(
                "return document.querySelector('.docs-section-content-toolbar .file-button')?.getBoundingClientRect().width ?? 0;"));
            Assert.True(initialStageHeight >= 250, $"Expected stable stage height >= 250px, got {initialStageHeight}.");

            for (int cycle = 0; cycle < 2; cycle++)
            {
                _page.ClickButtonByExactText("Replace from file");
                double fileStageHeight = Convert.ToDouble(_fixture.ExecuteScript<object>(
                    "return document.querySelector('.docs-section-content .img-container')?.getBoundingClientRect().height ?? 0;"));
                double tabWidthOnFile = Convert.ToDouble(_fixture.ExecuteScript<object>(
                    "return document.querySelector('.docs-section-content-toolbar .file-button')?.getBoundingClientRect().width ?? 0;"));
                Assert.True(Math.Abs(fileStageHeight - initialStageHeight) <= 1.5, $"Stage height blinked from {initialStageHeight} to {fileStageHeight}.");
                Assert.True(Math.Abs(tabWidthOnFile - initialTabWidth) <= 0.5, $"Tab button width shifted from {initialTabWidth} to {tabWidthOnFile}.");

                _page.ClickButtonByExactText("Replace by URL");
                double urlStageHeight = Convert.ToDouble(_fixture.ExecuteScript<object>(
                    "return document.querySelector('.docs-section-content .img-container')?.getBoundingClientRect().height ?? 0;"));
                Assert.True(Math.Abs(urlStageHeight - initialStageHeight) <= 1.5, $"Stage height blinked from {initialStageHeight} to {urlStageHeight}.");
            }

            // 2. Click 'Replace from .NET Stream (ReplaceFromStreamAsync)' multiple times and verify zero 'Failed to fetch' errors
            string? previousBlobSrc = null;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                _page.ClickByTestId("replace-stream-btn");
                string nextBlobSrc = _fixture.Wait.Until(_ =>
                {
                    string status = _page.ReadTestIdText("replace-stream-status");
                    if (status.Contains("failed", StringComparison.OrdinalIgnoreCase))
                    {
                        Assert.Fail($"ReplaceFromStreamAsync failed on attempt {attempt + 1}: {status}");
                    }

                    string src = _fixture.ExecuteScript<string>(
                        "return document.querySelector('[data-testid=\"replace-stream-example\"] cropper-image')?.getAttribute('src') ?? '';") ?? string.Empty;
                    return src.StartsWith("blob:", StringComparison.Ordinal) && src != previousBlobSrc ? src : null;
                })!;

                previousBlobSrc = nextBlobSrc;
            }

            string finalStatus = _page.ReadTestIdText("replace-stream-status");
            Assert.Contains("Replaced image in 1 line via ReplaceFromStreamAsync()", finalStatus, StringComparison.Ordinal);
            Assert.DoesNotContain("Failed to fetch", finalStatus, StringComparison.OrdinalIgnoreCase);

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    private void WaitForExampleCropperSelectionReadyByButtonTestId(string buttonTestId)
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const btn = document.querySelector(`[data-testid=\"${arguments[0]}\"]`);" +
            "const container = btn?.closest('.crop-example-container');" +
            "const canvas = container?.querySelector('cropper-canvas');" +
            "const image = canvas?.querySelector('cropper-image');" +
            "const selection = canvas?.querySelector('cropper-selection');" +
            "if (!canvas || !image || !selection) return false;" +
            "const imgRect = image.getBoundingClientRect();" +
            "return canvas.clientHeight > 0 && imgRect.width > 0 && imgRect.height > 0 && selection.width > 0 && selection.height > 0;",
            buttonTestId));
    }
}
