using Cropper.Blazor.IntegrationTests.Pages;
using Xunit;

namespace Cropper.Blazor.IntegrationTests;

public sealed class DocsPageTests : IClassFixture<SeleniumTestFixture>
{
    private readonly DocsPage _page;

    public DocsPageTests(SeleniumTestFixture fixture)
    {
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

            // act & assert: Basic chunked streaming export
            string basicSrc = _page.ClickTestIdAndWaitForImageSrc("basic-crop-btn", "basic-crop-img", "data:image/png;base64,");
            Assert.True(basicSrc.Length > 64);

            // act & assert: Zero-copy Object URL export + re-crop revocation + RevokeObjectUrlFromElementAsync
            string firstBlobUrl = _page.ClickTestIdAndWaitForImageSrc("zero-copy-crop-btn", "zero-copy-crop-img", "blob:");
            string secondBlobUrl = _page.ClickTestIdAndWaitForImageSrc("zero-copy-crop-btn", "zero-copy-crop-img", "blob:", previousSrc: firstBlobUrl);
            Assert.NotEqual(firstBlobUrl, secondBlobUrl);
            _page.ClickTestIdAndWaitForElementRemoved("revoke-element-url-btn", "zero-copy-crop-img");

            // act & assert: Pull-based CroppedCanvasReceiver + GetCanvasObjectUrlInBackgroundAsync
            string pullBlobUrl = _page.ClickTestIdAndWaitForImageSrc("pull-receiver-crop-btn", "pull-receiver-crop-img", "blob:");
            Assert.StartsWith("blob:", pullBlobUrl, StringComparison.Ordinal);

            // act & assert: Advanced callback CroppedCanvasReceiver + GetCanvasDataInBackgroundAsync
            string advancedSrc = _page.ClickTestIdAndWaitForImageSrc("advanced-crop-btn", "advanced-crop-img", "data:image/png;base64,");
            Assert.True(advancedSrc.Length > 64);

            // act & assert: Round & Polygon background crops + CopyToAsync streaming export
            string roundSrc = _page.ClickTestIdAndWaitForImageSrc("round-crop-btn", "round-crop-img", "data:image/png;base64,");
            Assert.True(roundSrc.Length > 64);

            string polygonSrc = _page.ClickTestIdAndWaitForImageSrc("polygon-crop-btn", "polygon-crop-img", "data:image/png;base64,");
            Assert.True(polygonSrc.Length > 64);

            string streamingSrc = _page.ClickTestIdAndWaitForImageSrc("streaming-crop-btn", "streaming-crop-img", "data:image/png;base64,");
            Assert.True(streamingSrc.Length > 64);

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
