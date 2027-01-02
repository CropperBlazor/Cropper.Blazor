using Cropper.Blazor.IntegrationTests.Pages;
using Xunit;
using Xunit.Abstractions;

namespace Cropper.Blazor.IntegrationTests;

public sealed class ExamplesDemoE2ETests_Net6_To_Net8(ITestOutputHelper output) : ExamplesDemoE2ETestsBase(output)
{
    [Theory]
    [InlineData("net6.0")]
    [InlineData("net7.0")]
    [InlineData("net8.0")]
    public void BlazorServer_AllButtons_Upload_And_HighResolutionCrop_Work(string targetFramework) =>
        RunBlazorServerExample(targetFramework);

    [Fact]
    public void MvcWithBlazorServer_Net7_CropperPage_Loads_Uploads_And_AllButtonsWork() =>
        RunMvcNet7Example();
}

public sealed class ExamplesDemoE2ETests_Net9_To_Net11(ITestOutputHelper output) : ExamplesDemoE2ETestsBase(output)
{
    [Theory]
    [InlineData("net9.0")]
    [InlineData("net10.0")]
    [InlineData("net11.0")]
    public void BlazorServer_AllButtons_Upload_And_HighResolutionCrop_Work(string targetFramework) =>
        RunBlazorServerExample(targetFramework);
}

public abstract class ExamplesDemoE2ETestsBase
{
    private readonly ITestOutputHelper _output;

    protected ExamplesDemoE2ETestsBase(ITestOutputHelper output)
    {
        _output = output;
    }

    protected void RunBlazorServerExample(string targetFramework)
    {
        string projectPath = ExampleTestHarness.ResolveExampleProjectPath("Cropper.Blazor.Server");
        using ExampleWebHost host = ExampleWebHost.Start(projectPath, "Cropper.Blazor.Server", targetFramework);
        using ChromeDriverSession session = ExampleTestHarness.CreateDriver("CropperBlazorExamplesE2E", disableCache: true);
        ServerCropperPage page = new(session.Driver);

        page.Open(host.BaseUrl);
        page.WaitForDemoReady();

        VerifyAllDemoFlowsUploadsAndCropQuality(page, $"Server.{targetFramework}");
    }

    protected void RunMvcNet7Example()
    {
        string projectPath = ExampleTestHarness.ResolveExampleProjectPath("Cropper.MVC.With.Blazor.Server.Net7");
        using ExampleWebHost host = ExampleWebHost.Start(projectPath, "Cropper.MVC.With.Blazor.Server.Net7", "net7.0");
        using ChromeDriverSession session = ExampleTestHarness.CreateDriver("CropperBlazorExamplesE2E", disableCache: true);
        ServerCropperPage page = new(session.Driver);

        // 1. Navigate to MVC root and follow the /Blazor/ nav link
        page.Open(host.BaseUrl);
        page.FollowMvcBlazorLink();
        page.WaitForDemoReady();
        VerifyAllDemoFlowsUploadsAndCropQuality(page, "MVC.Net7");

        // 2. Also verify direct navigation to /Blazor redirects cleanly to /Blazor/
        page.Open($"{host.BaseUrl}/Blazor");
        page.WaitForDemoReady();
        Assert.Contains("/Blazor/", session.Driver.Url, StringComparison.OrdinalIgnoreCase);
    }

    private void VerifyAllDemoFlowsUploadsAndCropQuality(ServerCropperPage page, string label)
    {
        string largeImage = ExampleTestHarness.GetProjectImagePath("Landscape-Color.jpg");
        string smallImage = ExampleTestHarness.GetProjectImagePath("error300px.png");
        long largeImageSize = new FileInfo(largeImage).Length;

        // 1. Out-of-the-box initial image: Get Cropped Canvas (Object URL) + verify full natural pixel resolution
        page.ClickAndAssertSuccess("btn-crop-object-url", "object-url");
        (long croppedWidth, long croppedHeight) = page.GetPreviewNaturalDimensions();
        Assert.True(
            croppedWidth >= 500 && croppedHeight >= 250,
            $"[{label}] Expected full-resolution cropped image (>=500x250), got {croppedWidth}x{croppedHeight}.");
        page.DismissMudDialogIfPresent();
        _output.WriteLine($"[{label}] initial object-url crop: {croppedWidth}x{croppedHeight}");

        // 2. Out-of-the-box initial image: Get Cropped Chunks (Smart) & (Custom)
        page.ClickAndAssertSuccess("btn-crop-smart-chunks", "smart-chunks");
        page.ClickAndAssertSuccess("btn-crop-custom-chunks", "custom-chunks");

        // 3. Out-of-the-box initial image (no file uploaded yet): Stream File Chunks (Smart) & (Custom)
        page.ClickAndAssertSuccess("btn-file-smart-chunks", "file-smart-chunks");
        page.ClickAndAssertSuccess("btn-file-custom-chunks", "file-custom-chunks");

        // 4. Upload Path 1 (Zero-Copy InputFile -> Object URL): upload 1.37MB high-res image and verify upload + crop + file chunking
        page.UploadImageAndAssertMetrics("server-file-input", largeImage, "import-zero-copy", expectedMinBytes: largeImageSize);
        page.ClickAndAssertSuccess("btn-crop-object-url", "object-url");
        (long uploadedCropWidth, long uploadedCropHeight) = page.GetPreviewNaturalDimensions();
        Assert.True(
            uploadedCropWidth >= 800,
            $"[{label}] Expected high-resolution crop for zero-copy uploaded image (>=800px wide), got {uploadedCropWidth}x{uploadedCropHeight}.");
        page.DismissMudDialogIfPresent();
        _output.WriteLine($"[{label}] zero-copy uploaded object-url crop: {uploadedCropWidth}x{uploadedCropHeight}");

        page.ClickAndAssertSuccess("btn-crop-smart-chunks", "smart-chunks");
        page.ClickAndAssertSuccess("btn-crop-custom-chunks", "custom-chunks");
        page.ClickAndAssertSuccess("btn-file-smart-chunks", "file-smart-chunks", expectedBytes: largeImageSize);
        page.ClickAndAssertSuccess("btn-file-custom-chunks", "file-custom-chunks", expectedBytes: largeImageSize);

        // 5. Upload Path 2 (IBrowserFile Streaming -> GetImageUsingStreamingInBackgroundAsync): upload 300x300 PNG and verify replacement + crop
        page.UploadImageAndAssertMetrics("server-stream-file-input", smallImage, "import-stream", expectedMinBytes: 1);
        page.ClickAndAssertSuccess("btn-crop-object-url", "object-url");
        (long streamedCropWidth, long streamedCropHeight) = page.GetPreviewNaturalDimensions();
        Assert.True(
            streamedCropWidth is > 0 and <= 300 && streamedCropHeight is > 0 and <= 300,
            $"[{label}] Expected stream-uploaded 300x300 image crop within 300x300, got {streamedCropWidth}x{streamedCropHeight}.");
        page.DismissMudDialogIfPresent();
        _output.WriteLine($"[{label}] stream-uploaded object-url crop: {streamedCropWidth}x{streamedCropHeight}");

        page.ClickAndAssertSuccess("btn-crop-smart-chunks", "smart-chunks");
        page.AssertNoBlazorError(label);
    }
}
