using Cropper.Blazor.IntegrationTests.Pages;
using OpenQA.Selenium;
using Xunit;

namespace Cropper.Blazor.IntegrationTests;

public sealed class DocsPageTests : IClassFixture<SeleniumTestFixture>
{
    private readonly SeleniumTestFixture _fixture;
    private readonly DocsPage _page;

    public DocsPageTests(SeleniumTestFixture fixture)
    {
        _fixture = fixture;
        _page = new DocsPage(fixture);
    }

    [Theory]
    [ClassData(typeof(ExamplePageRoutes))]
    public void ExamplePage_RendersInteractiveContent(string route)
    {
        _page.RunWithDiagnostics($"ExamplePage_{route.Replace('/', '_')}", () =>
        {
            // act
            _page.Open(route);

            // assert
            Assert.True(_page.HasRunnableExamples());
            Assert.True(_page.HasCodeBlocks());
        });
    }

    [Theory]
    [InlineData("/examples/preview#add-preview-option")]
    [InlineData("/examples/dimensions#basic-dimensions-settings")]
    [InlineData("/examples/zooming#zoomable")]
    [InlineData("/examples/aspectratio#basic-setup")]
    public void ExamplePage_InitializesCropperElements(string route)
    {
        _page.RunWithDiagnostics($"ExamplePage_Init_{route.Replace('/', '_').Replace('#', '_')}", () =>
        {
            // act
            _page.Open(route);

            // assert
            _page.WaitForInitializedCropper();
        });
    }

    [Theory]
    [InlineData("Preview from String selector", "preview-example-string", 1)]
    [InlineData("Preview from ElementReference selector", "preview-example-element-reference", 1)]
    [InlineData("Preview from multiple ElementReference selector", "preview-example-multiple-element-reference", 2)]
    public void PreviewExample_RendersLiveCropperViewersForEachSelectorMode(string tabTitle, string previewTestId, int expectedPreviewCount)
    {
        _page.RunWithDiagnostics($"PreviewExample_{previewTestId}", () =>
        {
            // arrange
            _page.Open("/examples/preview#add-preview-option");

            // act & assert
            _page.SelectPreviewTabAndVerifyViewers(tabTitle, previewTestId, expectedPreviewCount);
            WaitForAllVisibleCropperCanvasesWide(minWidth: 240);
        });
    }

    [Fact]
    public void PreviewPage_RendersCropperViewerAndWideCanvasesWithoutCollapse()
    {
        _page.RunWithDiagnostics(nameof(PreviewPage_RendersCropperViewerAndWideCanvasesWithoutCollapse), () =>
        {
            // act
            _page.Open("/examples/preview");

            // assert: live declarative CropperViewer renders cleanly and no canvas collapses to 200px
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const viewer = document.querySelector('[data-testid=\"preview-example-viewer\"]');" +
                "const rect = viewer?.getBoundingClientRect();" +
                "return !!viewer && rect.width > 0 && rect.height > 0 && (!viewer.shadowRoot || viewer.shadowRoot.childElementCount > 0);"));
            WaitForAllVisibleCropperCanvasesWide(minWidth: 240);
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void BasicUsagePage_RendersWideCanvasesAndOverlayCropperCleanly()
    {
        _page.RunWithDiagnostics(nameof(BasicUsagePage_RendersWideCanvasesAndOverlayCropperCleanly), () =>
        {
            // act
            _page.Open("/examples/cropperusage");
            _page.WaitForInitializedCropper();

            // assert: primary usage, container, cross-origin, and overlay canvases render wide without flexbox collapse
            WaitForCanvasWidthGreaterThan(".basic-usage-example cropper-canvas", minWidth: 240);
            WaitForCanvasWidthGreaterThan(".cropper-container-example cropper-canvas", minWidth: 240);
            WaitForCanvasWidthGreaterThan(".cross-origin-cropper-example cropper-canvas", minWidth: 240);
            WaitForCanvasWidthGreaterThan(".overlay-cropper-wrapper cropper-canvas", minWidth: 240);

            // assert: overlay renders above cropper and toggles cleanly
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const overlay = document.querySelector('.overlay-cropper-wrapper .overlay-container .overlay-component');" +
                "const rect = overlay?.getBoundingClientRect();" +
                "return !!overlay && rect.width > 240 && rect.height > 100;"));

            IWebElement toggleButton = _fixture.WaitForClickable(By.CssSelector(".overlay-toggle-button"));
            _page.ClickElement(toggleButton);
            _fixture.Wait.Until(_ => _fixture.Driver.FindElements(By.CssSelector(".overlay-cropper-wrapper .overlay-container")).Count == 0);

            toggleButton = _fixture.WaitForClickable(By.CssSelector(".overlay-toggle-button"));
            _page.ClickElement(toggleButton);
            _fixture.Wait.Until(_ => _fixture.Driver.FindElements(By.CssSelector(".overlay-cropper-wrapper .overlay-container")).Count == 1);

            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void DimensionsExample_ClampsSelectionToMinAndMaxNaturalBounds()
    {
        _page.RunWithDiagnostics(nameof(DimensionsExample_ClampsSelectionToMinAndMaxNaturalBounds), () =>
        {
            // arrange
            _page.Open("/examples/dimensions#min-and-max-dimensions");
            _page.WaitForInitializedCropper();

            // act & assert
            _page.ResizeMinMaxDimensionsSelectionAndWait(120, 80, 320, 160);
            _page.ResizeMinMaxDimensionsSelectionAndWait(900, 500, 480, 320);
        });
    }

    [Fact]
    public void MigrationGuidePage_RendersV1ToV2UpgradeInstructions()
    {
        _page.RunWithDiagnostics(nameof(MigrationGuidePage_RendersV1ToV2UpgradeInstructions), () =>
        {
            // act
            _page.Open("/migration");

            // assert
            _page.WaitForText("Migration Guide: v1 to v2");
            Assert.True(_page.HasCodeBlocks());
            Assert.True(_page.HasLinkHref("fengyuanchen.github.io/cropperjs/migration.html"));
            Assert.True(_page.HasLinkHref("fengyuanchen.github.io/cropperjs/api/cropper-canvas.html"));
            Assert.True(_page.HasLinkHref("fengyuanchen.github.io/cropperjs/api/cropper-image.html"));
            Assert.True(_page.HasLinkHref("fengyuanchen.github.io/cropperjs/api/cropper-selection.html"));
            Assert.True(_page.HasLinkHref("fengyuanchen.github.io/cropperjs/api/cropper-viewer.html"));
        });
    }

    [Fact]
    public void ViewModesExample_SwitchesAllFourModesCleanly()
    {
        _page.RunWithDiagnostics(nameof(ViewModesExample_SwitchesAllFourModesCleanly), () =>
        {
            // arrange
            _page.Open("/examples/viewmodes");
            _page.WaitForInitializedCropper();

            // act & assert: VM2 -> contain, VM3 -> cover + maxInset 0, VM0 -> unrestricted
            _page.ClickButtonByExactText("VM2");
            Assert.Equal("contain", _page.GetElementProperty("cropper-image", "minFit"));

            _page.ClickButtonByExactText("VM3");
            Assert.Equal("cover", _page.GetElementProperty("cropper-image", "minFit"));
            Assert.Equal("0", _page.GetElementProperty("cropper-image", "maxInset"));

            _page.ClickButtonByExactText("VM0");
            Assert.Equal(string.Empty, _page.GetElementProperty("cropper-image", "minFit"));
            Assert.Equal("auto", _page.GetElementProperty("cropper-image", "maxInset"));

            _page.ClickButtonByExactText("VM1");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void RebuildExample_ZeroCopyFileInputRebuildsCropperWithBlobUrl()
    {
        _page.RunWithDiagnostics(nameof(RebuildExample_ZeroCopyFileInputRebuildsCropperWithBlobUrl), () =>
        {
            string tempPngPath = Path.Combine(Path.GetTempPath(), $"cropper-rebuild-{Guid.NewGuid():N}.png");
            byte[] tinyPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+X2dIAAAAASUVORK5CYII=");
            File.WriteAllBytes(tempPngPath, tinyPng);

            try
            {
                // arrange
                _page.Open("/examples/rebuild");
                _page.WaitForInitializedCropper();

                // act & assert
                _page.UploadImageToInputAndWaitForBlobSrc("imageRebuildInput", tempPngPath);
                _page.AssertNoBlazorError();
            }
            finally
            {
                if (File.Exists(tempPngPath))
                {
                    File.Delete(tempPngPath);
                }
            }
        });
    }

    [Fact]
    public void CroppingExamples_BasicZeroCopyPullBasedAndAdvancedAllProduceImagesAndRevokeCleanly()
    {
        _page.RunWithDiagnostics(nameof(CroppingExamples_BasicZeroCopyPullBasedAndAdvancedAllProduceImagesAndRevokeCleanly), () =>
        {
            // arrange
            _page.Open("/examples/cropping");
            _page.WaitForInitializedCropper();

            // act & assert: Basic chunked streaming Data URL export
            string basicSrc = _page.ClickTestIdAndWaitForImageSrc("basic-crop-btn", "basic-crop-img", "data:image/png;base64,");
            Assert.True(basicSrc.Length > 64);
            WaitForImageNaturalWidth("basic-crop-img");

            // act & assert: Zero-copy Object URL export + re-crop revocation + RevokeObjectUrlFromElementAsync
            string firstBlobUrl = _page.ClickTestIdAndWaitForImageSrc("zero-copy-crop-btn", "zero-copy-crop-img", "blob:");
            WaitForImageNaturalWidth("zero-copy-crop-img");
            string secondBlobUrl = _page.ClickTestIdAndWaitForImageSrc("zero-copy-crop-btn", "zero-copy-crop-img", "blob:", previousSrc: firstBlobUrl);
            Assert.NotEqual(firstBlobUrl, secondBlobUrl);
            WaitForImageNaturalWidth("zero-copy-crop-img");
            _page.ClickTestIdAndWaitForElementRemoved("revoke-element-url-btn", "zero-copy-crop-img");

            // act & assert: Pull-based CroppedCanvasReceiver + GetCanvasObjectUrlInBackgroundAsync
            string pullBlobUrl = _page.ClickTestIdAndWaitForImageSrc("pull-receiver-crop-btn", "pull-receiver-crop-img", "blob:");
            Assert.StartsWith("blob:", pullBlobUrl, StringComparison.Ordinal);
            WaitForImageNaturalWidth("pull-receiver-crop-img");

            // act & assert: Advanced callback CroppedCanvasReceiver + zero-copy Object URL export
            string advancedSrc = _page.ClickTestIdAndWaitForImageSrc("advanced-crop-btn", "advanced-crop-img", "blob:");
            Assert.StartsWith("blob:", advancedSrc, StringComparison.Ordinal);
            WaitForImageNaturalWidth("advanced-crop-img");

            // act & assert: Round & Polygon background crops + binary streaming zero-copy preview
            string roundSrc = _page.ClickTestIdAndWaitForImageSrc("round-crop-btn", "round-crop-img", "blob:");
            Assert.StartsWith("blob:", roundSrc, StringComparison.Ordinal);
            WaitForImageNaturalWidth("round-crop-img");

            string polygonSrc = _page.ClickTestIdAndWaitForImageSrc("polygon-crop-btn", "polygon-crop-img", "blob:");
            Assert.StartsWith("blob:", polygonSrc, StringComparison.Ordinal);
            WaitForImageNaturalWidth("polygon-crop-img");

            string streamingSrc = _page.ClickTestIdAndWaitForImageSrc("streaming-crop-btn", "streaming-crop-img", "blob:");
            Assert.StartsWith("blob:", streamingSrc, StringComparison.Ordinal);
            WaitForImageNaturalWidth("streaming-crop-img");

            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void CroppingExamples_FormatBoundsMultiSelectionAndUploadPayloadWorkCleanly()
    {
        _page.RunWithDiagnostics(nameof(CroppingExamples_FormatBoundsMultiSelectionAndUploadPayloadWorkCleanly), () =>
        {
            // arrange
            _page.Open("/examples/cropping");
            _page.WaitForInitializedCropper();

            // act & assert: Format / quality / FillColor / natural pixel bounds export
            IWebElement formatSelectEl = _fixture.WaitForClickable(By.CssSelector("[data-testid='format-crop-select']"));
            _page.ScrollIntoView(formatSelectEl);
            _fixture.ExecuteScript<object?>(
                "arguments[0].value = arguments[1]; arguments[0].dispatchEvent(new Event('change', { bubbles: true }));",
                formatSelectEl,
                "image/jpeg");

            string formatBlobUrl = _page.ClickTestIdAndWaitForImageSrc("format-crop-btn", "format-crop-img", "blob:");
            Assert.StartsWith("blob:", formatBlobUrl, StringComparison.Ordinal);
            WaitForImageNaturalWidth("format-crop-img");

            string formatMetadata = _fixture.Wait.Until(_ =>
            {
                string text = _fixture.ExecuteScript<string>(
                    "const el = document.querySelector('[data-testid=\"format-crop-metadata\"]');" +
                    "return el ? (el.textContent ?? '').trim() : '';") ?? string.Empty;

                return text.Contains("Output:", StringComparison.OrdinalIgnoreCase)
                    && text.Contains("image/jpeg", StringComparison.OrdinalIgnoreCase)
                    ? text
                    : null;
            })!;
            Assert.Contains("image/jpeg", formatMetadata, StringComparison.OrdinalIgnoreCase);

            // act & assert: Multi-selection add & export by zero-based index
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const btn = document.querySelector('[data-testid=\"multi-add-selection-btn\"]');" +
                "return !!btn && (btn.textContent ?? '').includes('(2 /');"));

            _page.ClickByTestId("multi-add-selection-btn");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const status = document.querySelector('[data-testid=\"multi-export-status\"]');" +
                "return !!status && (status.textContent ?? '').includes('Active selections:');"));

            _page.ClickByTestId("multi-export-btn");
            string firstSelectionSrc = WaitForBlobImageLoaded("multi-crop-img-0");
            string secondSelectionSrc = WaitForBlobImageLoaded("multi-crop-img-1");
            Assert.StartsWith("blob:", firstSelectionSrc, StringComparison.Ordinal);
            Assert.StartsWith("blob:", secondSelectionSrc, StringComparison.Ordinal);

            // act & assert: Direct binary MultipartFormDataContent upload payload + external DataUrlDecoder utility
            _page.ClickByTestId("prepare-upload-btn");
            string uploadSummary = _fixture.Wait.Until(_ =>
            {
                string text = _fixture.ExecuteScript<string>(
                    "const el = document.querySelector('[data-testid=\"prepare-upload-summary\"]');" +
                    "return el ? (el.textContent ?? '').trim() : '';") ?? string.Empty;

                return text.Contains("bytes", StringComparison.OrdinalIgnoreCase)
                    && text.Contains("Form field:", StringComparison.OrdinalIgnoreCase)
                    ? text
                    : null;
            })!;
            Assert.Contains("0% Base64 overhead", uploadSummary, StringComparison.OrdinalIgnoreCase);

            _page.ClickByTestId("decode-data-url-btn");
            _page.WaitForText("Decoded Base64 payload:");

            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void ReplacingExample_UrlReplaceSwitchesImageWithoutReverting()
    {
        _page.RunWithDiagnostics(nameof(ReplacingExample_UrlReplaceSwitchesImageWithoutReverting), () =>
        {
            // arrange
            _page.Open("/examples/replacing");
            _page.WaitForInitializedCropper();
            Assert.Contains("Landscape-Color.jpg", _page.GetActiveCropperImageSrc(), StringComparison.OrdinalIgnoreCase);

            // act & assert
            _page.ClickByTestId("replace-url-button");
            _page.WaitForActiveCropperImageSrcContains("raspberry.jpg");
            _page.AssertNoBlazorError();

            // Verify second click restores original image cleanly
            _page.ClickByTestId("replace-url-button");
            _page.WaitForActiveCropperImageSrcContains("Landscape-Color.jpg");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void ReplacingExample_ZeroCopyFileInputReplacesCropperWithBlobUrl()
    {
        _page.RunWithDiagnostics(nameof(ReplacingExample_ZeroCopyFileInputReplacesCropperWithBlobUrl), () =>
        {
            string tempPngPath = Path.Combine(Path.GetTempPath(), $"cropper-replace-{Guid.NewGuid():N}.png");
            byte[] tinyPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+X2dIAAAAASUVORK5CYII=");
            File.WriteAllBytes(tempPngPath, tinyPng);

            try
            {
                // arrange
                _page.Open("/examples/replacing");
                _page.WaitForInitializedCropper();
                _page.ClickButtonByText("Replace from file");
                _page.WaitForInitializedCropper();

                // act & assert
                _page.UploadImageToInputAndWaitForBlobSrc("imageReplaceInput", tempPngPath);
                Assert.StartsWith("blob:", _page.GetActiveCropperImageSrc(), StringComparison.Ordinal);
                _page.AssertNoBlazorError();
            }
            finally
            {
                if (File.Exists(tempPngPath))
                {
                    File.Delete(tempPngPath);
                }
            }
        });
    }

    [Fact]
    public void ZoomingExample_MinMaxZoomLimitsApplyWithoutJsErrors()
    {
        _page.RunWithDiagnostics(nameof(ZoomingExample_MinMaxZoomLimitsApplyWithoutJsErrors), () =>
        {
            // arrange
            _page.Open("/examples/zooming");
            _page.WaitForInitializedCropper();

            // act
            _page.SetNumericFieldByTestId("min-zoom-ratio-input", "0.2");
            _page.SetNumericFieldByTestId("max-zoom-ratio-input", "2.0");

            // assert
            _page.AssertNoBlazorError();
            _page.AssertNoConsoleErrorContaining("overrideOnZoomCropperEvent");
        });
    }

    [Fact]
    public void HomePage_LoadsInstallationAndCodeBlocksWithoutErrors()
    {
        _page.RunWithDiagnostics(nameof(HomePage_LoadsInstallationAndCodeBlocksWithoutErrors), () =>
        {
            // act
            _page.Open("/");

            // assert
            Assert.True(_page.HasCodeBlocks());
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void AboutPage_RendersCoreTeamAndProjectLinksWithoutErrors()
    {
        _page.RunWithDiagnostics(nameof(AboutPage_RendersCoreTeamAndProjectLinksWithoutErrors), () =>
        {
            // act
            _page.Open("/about");

            // assert
            _page.WaitForText("Core Team");
            Assert.True(_page.HasLinkHref("github.com/CropperBlazor/Cropper.Blazor"));
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void ReleasesPage_RendersHeaderAndReleaseStateWithoutErrors()
    {
        _page.RunWithDiagnostics(nameof(ReleasesPage_RendersHeaderAndReleaseStateWithoutErrors), () =>
        {
            // act
            _page.Open("/releases");

            // assert
            _page.WaitForText("Releases");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelectorAll('.docs-github-releases .release-card, .releases-error-container').length > 0;"));
            Assert.True(_page.HasLinkHref("github.com/CropperBlazor/Cropper.Blazor/releases"));
            _page.AssertNoBlazorError();
        });
    }

    private void WaitForImageNaturalWidth(string imageTestId)
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const img = document.querySelector(`[data-testid=\"${arguments[0]}\"]`);" +
            "return !!img && img.complete && img.naturalWidth > 0;",
            imageTestId));
    }

    private string WaitForBlobImageLoaded(string imageTestId)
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

    private void WaitForAllVisibleCropperCanvasesWide(int minWidth)
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const canvases = Array.from(document.querySelectorAll('cropper-canvas'))" +
            "  .filter(canvas => canvas.getBoundingClientRect().height > 0);" +
            "return canvases.length > 0 && canvases.every(canvas => canvas.getBoundingClientRect().width > arguments[0]);",
            minWidth));
    }

    private void WaitForCanvasWidthGreaterThan(string selector, int minWidth)
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const canvas = document.querySelector(arguments[0]);" +
            "const rect = canvas?.getBoundingClientRect();" +
            "return !!canvas && rect.width > arguments[1] && rect.height > 0;",
            selector,
            minWidth));
    }
}

public sealed class DocsPageTests_ApiPart1 : IClassFixture<SeleniumTestFixture>
{
    private readonly DocsPage _page;

    public DocsPageTests_ApiPart1(SeleniumTestFixture fixture)
    {
        _page = new DocsPage(fixture);
    }

    [Theory]
    [InlineData("/api/CropperJsInterop")]
    [InlineData("/api/ICropperJsInterop")]
    [InlineData("/api/BaseJsInterop")]
    [InlineData("/api/IBaseJsInterop")]
    [InlineData("/api/UrlImageInterop")]
    public void ApiPage_ExcludesInternalCropperJsInteropServices(string route)
    {
        _page.RunWithDiagnostics($"ApiPage_Excluded_{route.Replace('/', '_')}", () =>
        {
            // act
            _page.Open(route);

            // assert
            _page.WaitForText("The requested contract or component does not exist.");
        });
    }

    [Theory]
    [InlineData("/api/CropperElementBase", "CropperElementBase")]
    [InlineData("/api/CropperReceiverBase", "CropperReceiverBase")]
    public void ApiPage_AbstractBaseTypesRenderWithoutError(string route, string expectedText)
    {
        _page.RunWithDiagnostics($"ApiPage_Abstract_{expectedText}", () =>
        {
            // act
            _page.Open(route);
            _page.WaitForText(expectedText);

            // assert
            _page.AssertNoBlazorError();
            Assert.True(_page.HasContractMemberSections());
        });
    }

    [Theory]
    [MemberData(nameof(GetApiRoutesPart1))]
    public void ApiPage_RendersContractMembers(string route, string expectedText)
    {
        _page.RunWithDiagnostics($"ApiPage_{route.Replace('/', '_')}", () =>
        {
            // act
            _page.Open(route);
            _page.WaitForText(expectedText);

            // assert
            Assert.True(_page.HasContractMemberSections());
        });
    }

    public static IEnumerable<object[]> GetApiRoutesPart1()
    {
        List<object[]> all = [.. new ApiPageRoutes()];
        int midpoint = all.Count / 2;
        return all.Take(midpoint);
    }
}

public sealed class DocsPageTests_ApiPart2 : IClassFixture<SeleniumTestFixture>
{
    private readonly DocsPage _page;

    public DocsPageTests_ApiPart2(SeleniumTestFixture fixture)
    {
        _page = new DocsPage(fixture);
    }

    [Theory]
    [MemberData(nameof(GetApiRoutesPart2))]
    public void ApiPage_RendersContractMembers(string route, string expectedText)
    {
        _page.RunWithDiagnostics($"ApiPage_{route.Replace('/', '_')}", () =>
        {
            // act
            _page.Open(route);
            _page.WaitForText(expectedText);

            // assert
            Assert.True(_page.HasContractMemberSections());
        });
    }

    public static IEnumerable<object[]> GetApiRoutesPart2()
    {
        List<object[]> all = [.. new ApiPageRoutes()];
        int midpoint = all.Count / 2;
        return all.Skip(midpoint);
    }
}
