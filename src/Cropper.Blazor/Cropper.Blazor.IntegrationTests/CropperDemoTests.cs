using Cropper.Blazor.IntegrationTests.Pages;
using Xunit;

namespace Cropper.Blazor.IntegrationTests;

public sealed class CropperDemoTests : IClassFixture<SeleniumTestFixture>
{
    private readonly DemoPage _page;

    public CropperDemoTests(SeleniumTestFixture fixture)
    {
        _page = new DemoPage(fixture);
    }

    [Fact]
    public void Demo_LoadsCropperElementsAndLivePreviews()
    {
        _page.RunWithDiagnostics(nameof(Demo_LoadsCropperElementsAndLivePreviews), () =>
        {
            // act
            _page.Open();

            // assert
            _page.Cropper.WaitForSelectionVisible();
            _page.Cropper.WaitForPreviewImages();
            _page.DataPreview.WaitForValue("X");
            _page.DataPreview.WaitForValue("Y");
            _page.DataPreview.WaitForValue("Width");
            _page.DataPreview.WaitForValue("Height");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_CoreTransforms_UpdateImageTransformAndSelectionGeometry()
    {
        _page.RunWithDiagnostics(nameof(Demo_CoreTransforms_UpdateImageTransformAndSelectionGeometry), () =>
        {
            // arrange
            _page.Open();
            IReadOnlyCollection<object> initialTransform = _page.Cropper.GetImageTransform();

            // act
            _page.ClickButtonByTitle("Zoom In");
            _page.Cropper.WaitForTransformChange(initialTransform);

            _page.ClickButtonByText("Center contain");
            _page.ClickButtonByText("Center cover");
            _page.ClickButtonByText("Selection 160");

            // assert
            _page.Cropper.WaitForSelectionDimension("width", 160);
            _page.Cropper.WaitForSelectionDimension("height", 90);

            _page.ClickButtonByText("Center Selection");
            _page.ClickButtonByText("Reset Selection");
            _page.ClickButtonByText("Clear Selection");
            _page.DataPreview.WaitForValue("Width", "0.0000");
        });
    }

    [Fact]
    public void Demo_AsyncBackgroundExports_OpenCroppedCanvasDialogAndReportMetrics()
    {
        _page.RunWithDiagnostics(nameof(Demo_AsyncBackgroundExports_OpenCroppedCanvasDialogAndReportMetrics), () =>
        {
            // arrange
            _page.Open();

            // act & assert: active selection via CroppedCanvasReceiver + ImageReceiver
            _page.ClickTestIdAndWaitForExportDialog("export-selection-canvas");
            Assert.StartsWith("data:image/", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.Ordinal);
            _page.Dialog.Close();

            // act & assert: shape-aware active selection export
            _page.ClickTestIdAndWaitForExportDialog("export-active-selection-shape-aware");
            Assert.StartsWith("data:image/", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.Ordinal);
            Assert.NotEmpty(_page.GetLastExportStatus());
            _page.Dialog.Close();

            // act & assert: chunked stream background export
            _page.ClickAndWaitForExportDialog("Get Chunked Stream Image In Background");
            Assert.StartsWith("data:image/", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.Ordinal);
            _page.Dialog.Close();
        });
    }

    [Theory]
    [InlineData("0.2")]
    [InlineData("1")]
    public void Demo_CroppedImageQualityControls_ProduceRequestedPresetDimensions(string quality)
    {
        _page.RunWithDiagnostics($"Demo_CroppedImageQualityControls_{quality}", () =>
        {
            // arrange
            _page.Open();
            _page.Settings.SetInput("cropped-image-quality", quality);

            // act
            _page.ClickAndWaitForExportDialog("320×180");
            (long width, long height) = _page.Dialog.GetCroppedCanvasDialogImageSize();
            string src = _page.Dialog.GetCroppedCanvasDialogImageSource();

            // assert
            Assert.InRange(width, 319, 320);
            Assert.InRange(height, 179, 180);
            Assert.StartsWith("data:image/jpeg;base64,", src, StringComparison.Ordinal);
            _page.Dialog.Close();
        });
    }

    [Fact]
    public void Demo_MultiSelectionCards_BindLiveViewersAndExportSelectedCardInBackground()
    {
        _page.RunWithDiagnostics(nameof(Demo_MultiSelectionCards_BindLiveViewersAndExportSelectedCardInBackground), () =>
        {
            // arrange
            _page.Open();
            _page.SelectionCards.Enable();
            _page.SelectionCards.StartThreeStyledSelections();
            _page.SelectionCards.WaitForCardViewersBound(3);

            // act: resize first card and verify canvas updates
            _page.SelectionCards.ResizeCardWide(0);
            Assert.True(_page.Cropper.GetSelectionWidth(0) >= 158);

            // act: export card #1 (circle) asynchronously in background via CroppedCanvasReceiver
            _page.SelectionCards.ExportCardInBackground(0);
            _page.Dialog.WaitForCroppedCanvasDialog();

            // assert
            Assert.StartsWith("data:image/png;base64,", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.Ordinal);
            Assert.Contains("Selection #1", _page.GetLastExportStatus(), StringComparison.Ordinal);
            _page.Dialog.Close();
        });
    }

    [Fact]
    public void Demo_MultiSelectionLimits_EnforceMaximumSelectionCountAndPerCardBounds()
    {
        _page.RunWithDiagnostics(nameof(Demo_MultiSelectionLimits_EnforceMaximumSelectionCountAndPerCardBounds), () =>
        {
            // arrange
            _page.Open();
            _page.SelectionCards.Enable();
            _page.Settings.SetInput("maximum-selection-count", "2");

            // act
            _page.ClickButtonByText("Start 3 styled selections");
            _page.Cropper.WaitForSelectionCount(2);
            _page.Cropper.DispatchNativeSelectionDrag(40, 40, 80, 60);

            // assert: max count respected
            _page.Cropper.WaitForSelectionCount(2);

            // act: per-card min/max width bounds
            _page.SelectionCards.SetCardLimitInput(0, "selection-card-min-width", "150");
            _page.SelectionCards.SetCardLimitInput(1, "selection-card-max-width", "90");

            // assert
            _page.Cropper.WaitForSelectionWidthInRange(0, 149, 1000);
            _page.Cropper.WaitForSelectionWidthInRange(1, 0, 91);
        });
    }

    [Fact]
    public void Demo_CustomElementSettings_UpdateCanvasImageGridCrosshairAndHandles()
    {
        _page.RunWithDiagnostics(nameof(Demo_CustomElementSettings_UpdateCanvasImageGridCrosshairAndHandles), () =>
        {
            // arrange
            _page.Open();
            _page.Cropper.ScrollToCustomElementsPanel();

            // act & assert: canvas background & theme color
            _page.Settings.ClickSwitch("v2-main-background");
            Assert.False(_page.Cropper.GetProperty<bool>("cropper-canvas", "background"));
            _page.Settings.ClickSwitch("v2-main-background");
            Assert.True(_page.Cropper.GetProperty<bool>("cropper-canvas", "background"));

            _page.Settings.SetColorInput("v2-main-canvas-theme-color", "#ff0000");
            Assert.Equal("#ff0000", _page.Cropper.GetProperty<string>("cropper-canvas", "themeColor"));

            // act & assert: grid rows/columns & image alt
            _page.Settings.SetInput("v2-main-grid-rows", "5");
            Assert.Equal("5", _page.Cropper.GetAttribute("cropper-grid", "rows"));

            _page.Settings.SetInput("v2-main-image-alt", "Updated v2 alt");
            Assert.Equal("Updated v2 alt", _page.Cropper.GetAttribute("cropper-image", "alt"));
        });
    }

    [Theory]
    [InlineData("cropper-face-circle", "cropper-face-circle")]
    [InlineData("cropper-face-pentagon", "cropper-face-pentagon")]
    [InlineData("cropper-face-arrow", "cropper-face-arrow")]
    public void Demo_FaceShapes_ApplyV2SelectionClassAndOpenFilteredDialog(string faceTestId, string expectedContainerClass)
    {
        _page.RunWithDiagnostics($"Demo_FaceShapes_{faceTestId}", () =>
        {
            // arrange
            _page.Open();

            // act
            _page.SelectFace(faceTestId);

            // assert
            Assert.Contains(expectedContainerClass, _page.Cropper.GetContainerClasses(), StringComparison.Ordinal);

            _page.ClickAndWaitForExportDialog("GET In Background");
            Assert.StartsWith("data:image/png;base64,", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.Ordinal);
            _page.Dialog.Close();
        });
    }

    [Theory]
    [InlineData("dimensions-min-width", "200", "width", "100×90", 200)]
    [InlineData("dimensions-max-width", "120", "width", "200×90", 120)]
    public void Demo_DimensionsSettings_ClampSelectionSize(string settingTestId, string settingValue, string dimension, string presetButtonText, int expectedValue)
    {
        _page.RunWithDiagnostics($"Demo_DimensionsSettings_{settingTestId}", () =>
        {
            // arrange
            _page.Open();
            _page.ClickButtonByExactText("Free");
            _page.SelectInspectorTab("inspector-tab-limits");
            _page.Settings.SetInput(settingTestId, settingValue);

            // act
            _page.ClickButtonByText(presetButtonText);

            // assert
            _page.Cropper.WaitForSelectionDimension(dimension, expectedValue);
        });
    }

    [Fact]
    public void Demo_RemovingActiveSelection_SwitchesFocusToRemainingSelection()
    {
        _page.RunWithDiagnostics(nameof(Demo_RemovingActiveSelection_SwitchesFocusToRemainingSelection), () =>
        {
            // arrange
            _page.Open();
            _page.SelectionCards.Enable();
            _page.SelectionCards.StartThreeStyledSelections();
            _page.SelectionCards.WaitForCardViewersBound(3);

            // act: remove the last (currently active) selection card
            _page.SelectionCards.RemoveCard(2);
            _page.Cropper.WaitForSelectionCount(2);

            // assert: a remaining selection becomes active with non-zero dimensions and live viewers remain bound
            bool hasActiveRemaining = _page.Cropper.GetActiveSelectionDimension("width") > 0
                && _page.Cropper.GetActiveSelectionDimension("height") > 0;
            Assert.True(hasActiveRemaining);
            _page.SelectionCards.WaitForCardViewersBound(2);
        });
    }

    [Fact]
    public void Demo_PhotoshopStudioDialog_AppliesCropper231SelectionBorderRadius()
    {
        _page.RunWithDiagnostics(nameof(Demo_PhotoshopStudioDialog_AppliesCropper231SelectionBorderRadius), () =>
        {
            // arrange
            _page.Open();

            // act: open Selection 2.3 dialog, set border-radius, close dialog
            _page.OpenStudioDialogFromFooter("footer-dialog-selection");
            _page.Settings.SetInput("dialog-selection-border-radius", "24px");
            _page.CloseStudioDialog();

            // assert: <cropper-selection> reflects the Cropper.js 2.3.1 border-radius property
            Assert.Equal("24px", _page.Cropper.GetProperty<string>("cropper-selection", "borderRadius"));
        });
    }

    [Fact]
    public void Demo_ViewModes_ApplyCropper231MinFitAndInsetConstraints()
    {
        _page.RunWithDiagnostics(nameof(Demo_ViewModes_ApplyCropper231MinFitAndInsetConstraints), () =>
        {
            // arrange
            _page.Open();

            // act & assert: VM2 applies minFit = contain
            _page.ClickButtonByExactText("VM2");
            Assert.Equal("contain", _page.Cropper.GetProperty<string>("cropper-image", "minFit"));

            // act & assert: VM3 applies minFit = cover and maxInset = 0
            _page.ClickButtonByExactText("VM3");
            Assert.Equal("cover", _page.Cropper.GetProperty<string>("cropper-image", "minFit"));
            Assert.Equal("0", _page.Cropper.GetProperty<string>("cropper-image", "maxInset"));

            // act & assert: VM0 clears constraints back to unrestricted
            _page.ClickButtonByExactText("VM0");
            Assert.True(string.IsNullOrEmpty(_page.Cropper.GetProperty<string>("cropper-image", "minFit")));
            Assert.Equal("auto", _page.Cropper.GetProperty<string>("cropper-image", "maxInset"));
        });
    }

    [Fact]
    public void Demo_StudioLayout_HasNoInspectorCardOverlapAndClearsAppBar()
    {
        _page.RunWithDiagnostics(nameof(Demo_StudioLayout_HasNoInspectorCardOverlapAndClearsAppBar), () =>
        {
            // arrange
            _page.Open();

            // act & assert: studio menubar sits cleanly below the fixed app bar and inspector cards do not overlap
            bool layoutClean = _page.HasCleanStudioGeometry();
            Assert.True(layoutClean);
        });
    }
}
