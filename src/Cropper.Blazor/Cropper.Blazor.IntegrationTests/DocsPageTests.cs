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
        });
    }

    [Theory]
    [ClassData(typeof(ApiPageRoutes))]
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
}
