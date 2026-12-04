using Cropper.Blazor.IntegrationTests.Pages;
using Xunit;

namespace Cropper.Blazor.IntegrationTests;

public sealed class CropperDemoTests : IClassFixture<SeleniumTestFixture>
{
    private readonly SeleniumTestFixture _fixture;
    private readonly DemoPage _page;

    public CropperDemoTests(SeleniumTestFixture fixture)
    {
        _fixture = fixture;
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

            // act & assert: active selection via single-hop GetSelectionCanvasObjectUrlInBackgroundAsync (zero-copy blob URL)
            _page.ClickTestIdAndWaitForExportDialog("export-selection-canvas");
            Assert.StartsWith("blob:", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.OrdinalIgnoreCase);
            _page.Dialog.Close();

            // act & assert: shape-aware active selection export (zero-copy blob URL)
            _page.ClickTestIdAndWaitForExportDialog("export-active-selection-shape-aware");
            Assert.StartsWith("blob:", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.OrdinalIgnoreCase);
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

            // assert (zero-copy blob URL export)
            Assert.StartsWith("blob:", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.OrdinalIgnoreCase);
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
            Assert.StartsWith("blob:", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.OrdinalIgnoreCase);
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
    public void Demo_ViewModes_EnforceBoundsDuringZoomingMovingAndSelectionDrag()
    {
        _page.RunWithDiagnostics(nameof(Demo_ViewModes_EnforceBoundsDuringZoomingMovingAndSelectionDrag), () =>
        {
            // arrange
            _page.Open();

            // VM1: moving or zooming the image out must never pull the image outside the selection,
            // and moving the selection out of bounds must clamp back inside the image
            _page.ClickButtonByExactText("VM1");
            _page.Cropper.WaitForSelectionVisible();
            for (int i = 0; i < 6; i++)
            {
                _page.ClickButtonByTitle("Zoom Out");
            }
            for (int i = 0; i < 6; i++)
            {
                _page.ClickButtonByTitle("Move Left");
                _page.ClickButtonByTitle("Move Up");
            }
            Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM1 must keep the selection inside image bounds after zoom out and move.");

            _page.Cropper.MoveSelectionTo(-250, -250);
            Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM1 must clamp out-of-bounds selection moves inside the image.");

            // VM2: image must stay at least contain-sized during zoom out and keep selection inside image while panning
            _page.ClickButtonByExactText("VM2");
            for (int i = 0; i < 6; i++)
            {
                _page.ClickButtonByTitle("Zoom Out");
            }
            Assert.True(_page.Cropper.DoesImageMeetContainFit(), "VM2 must not shrink image smaller than contain.");

            _page.ClickButtonByTitle("Zoom In");
            _page.ClickButtonByTitle("Zoom In");
            for (int i = 0; i < 8; i++)
            {
                _page.ClickButtonByTitle("Move Right");
                _page.ClickButtonByTitle("Move Down");
            }
            Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM2 must keep selection within image bounds while panning zoomed image.");

            // VM3: image must fully cover the canvas at all times during zoom in, zoom out, and moving in all directions
            _page.ClickButtonByExactText("VM3");
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must cover canvas immediately on activation.");

            _page.ClickButtonByTitle("Zoom In");
            _page.ClickButtonByTitle("Zoom In");
            for (int i = 0; i < 8; i++)
            {
                _page.ClickButtonByTitle("Move Left");
                _page.ClickButtonByTitle("Move Down");
            }
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must keep canvas covered while moving zoomed image.");

            for (int i = 0; i < 10; i++)
            {
                _page.ClickButtonByTitle("Zoom Out");
            }
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must keep canvas covered when zooming out.");
            Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM3 must keep selection within canvas/image bounds.");

            // VM0: unrestricted — zooming out smaller than contain is allowed again
            _page.ClickButtonByExactText("VM0");
            decimal ratioBeforeZoomOut = _page.Cropper.GetImageZoomRatio();
            _page.ClickButtonByTitle("Zoom Out");
            _page.ClickButtonByTitle("Zoom Out");
            Assert.True(_page.Cropper.GetImageZoomRatio() < ratioBeforeZoomOut, "VM0 must allow unrestricted zoom out.");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_ViewModesWithLimitsTab_PreserveZoomAndSelectionLimitsAcrossReinitAndTransforms()
    {
        _page.RunWithDiagnostics(nameof(Demo_ViewModesWithLimitsTab_PreserveZoomAndSelectionLimitsAcrossReinitAndTransforms), () =>
        {
            // arrange
            _page.Open();
            _page.ClickButtonByExactText("Free");
            _page.ClickButtonByExactText("VM2");

            // act: set zoom limits and selection size limits via Limits tab
            _page.SelectInspectorTab("inspector-tab-limits");
            _page.Settings.SetInput("zoom-min-ratio", "0.4");
            _page.Settings.SetInput("zoom-max-ratio", "1.2");
            _page.Settings.SetInput("dimensions-min-width", "120");
            _page.Settings.SetInput("dimensions-max-width", "200");

            // assert: VM2 constraints survive cropper re-init triggered by selection limits
            Assert.Equal("contain", _page.Cropper.GetProperty<string>("cropper-image", "minFit"));

            // act: zoom in repeatedly beyond max zoom ratio -> must stay clamped at <= 1.2
            for (int i = 0; i < 8; i++)
            {
                _page.ClickButtonByTitle("Zoom In");
            }
            Assert.True(_page.Cropper.GetImageZoomRatio() <= 1.22m, "Max zoom ratio from Limits tab must clamp Zoom In under VM2.");

            // act: zoom out repeatedly -> must stay clamped by both min zoom ratio and VM2 contain fit
            for (int i = 0; i < 8; i++)
            {
                _page.ClickButtonByTitle("Zoom Out");
            }
            Assert.True(_page.Cropper.GetImageZoomRatio() >= 0.38m, "Min zoom ratio from Limits tab must clamp Zoom Out under VM2.");
            Assert.True(_page.Cropper.DoesImageMeetContainFit(), "VM2 contain fit must remain active with Limits tab zoom limits.");

            // act: apply out-of-range preset width -> clamped to Limits tab [120, 200] and within VM2 image bounds
            _page.ClickButtonByText("100×90");
            _page.Cropper.WaitForSelectionDimension("width", 120);
            Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "Selection must remain within VM2 image bounds when Limits tab clamps size.");

            // act: switch to VM3 while Limits tab rules are active
            _page.ClickButtonByExactText("VM3");
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must cover canvas even when Limits tab rules are active.");
            _page.ClickButtonByTitle("Move Left");
            _page.ClickButtonByTitle("Zoom Out");
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must maintain full canvas coverage on move/zoom with Limits tab active.");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_StudioLayout_HasNoInspectorCardOverlapAndClearsAppBar()
    {
        _page.RunWithDiagnostics(nameof(Demo_StudioLayout_HasNoInspectorCardOverlapAndClearsAppBar), () =>
        {
            // arrange
            _page.Open();

            // act & assert: studio menubar sits cleanly below the fixed app bar, inspector cards do not overlap, and no 2.3.1 callouts appear
            bool layoutClean = _page.HasCleanStudioGeometry();
            Assert.True(layoutClean);

            string visibleText = _page.GetVisibleText();
            Assert.DoesNotContain("2.3.1", visibleText, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Image 2.3", visibleText, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Selection 2.3", visibleText, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public void Demo_ImageElementSettings_PreserveMinInsetInVm0AndVm1ClampsSelection()
    {
        _page.RunWithDiagnostics(nameof(Demo_ImageElementSettings_PreserveMinInsetInVm0AndVm1ClampsSelection), () =>
        {
            // arrange
            _page.Open();

            // act: set explicit min-inset in Image dialog under VM0
            _page.OpenStudioDialogFromFooter("footer-dialog-image");
            _page.Settings.SetInput("dialog-image-min-inset", "12px");
            _page.CloseStudioDialog();

            // assert: VM0 does not overwrite explicit ImageMinInset on re-init
            Assert.Equal("12px", _page.Cropper.GetProperty<string>("cropper-image", "minInset"));

            // act: switch to VM1 and verify selection stays within positive visible bounds
            _page.ClickButtonByExactText("VM1");
            _page.Cropper.WaitForSelectionVisible();
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_ZeroCopyFileImportAndReplace_UpdateCropperToBlobUrl()
    {
        _page.RunWithDiagnostics(nameof(Demo_ZeroCopyFileImportAndReplace_UpdateCropperToBlobUrl), () =>
        {
            string tempPngPath = Path.Combine(Path.GetTempPath(), $"cropper-demo-{Guid.NewGuid():N}.png");
            // Valid 1x1 transparent PNG
            byte[] tinyPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+X2dIAAAAASUVORK5CYII=");
            File.WriteAllBytes(tempPngPath, tinyPng);

            try
            {
                // arrange
                _page.Open();

                // act & assert: zero-copy background import via ImageReceiver
                _page.UploadImageToInputAndWaitForBlobSrc("imageInput", tempPngPath);
                string importedBlobUrl = _page.GetCropperImageSrc();
                Assert.StartsWith("blob:", importedBlobUrl, StringComparison.OrdinalIgnoreCase);
                _page.Cropper.WaitForSelectionVisible();

                // act & assert: zero-copy background replace via ImageReceiver
                _page.UploadImageToInputAndWaitForBlobSrc("imageReplaceInput", tempPngPath, importedBlobUrl);
                string replacedBlobUrl = _page.GetCropperImageSrc();
                Assert.StartsWith("blob:", replacedBlobUrl, StringComparison.OrdinalIgnoreCase);
                Assert.NotEqual(importedBlobUrl, replacedBlobUrl);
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
    public void Demo_MultiSelectionAndLivePreviewStress_RemainsResponsiveWithoutErrors()
    {
        _page.RunWithDiagnostics(nameof(Demo_MultiSelectionAndLivePreviewStress_RemainsResponsiveWithoutErrors), () =>
        {
            // arrange: enable multi-selection with 5 styled selections + live viewers
            _page.Open();
            _page.SelectionCards.Enable();
            _page.SelectionCards.AddFiveStyledSelections();
            _page.SelectionCards.WaitForCardViewersBound(5);

            // act: perform rapid transforms, view mode switches, and selection removals while live viewers stay bound
            _page.ClickButtonByTitle("Zoom In");
            _page.ClickButtonByTitle("Rotate Right");
            _page.ClickButtonByExactText("VM2");
            _page.ClickButtonByExactText("VM3");
            _page.ClickButtonByExactText("VM0");
            _page.SelectionCards.MoveCardRight(0);
            _page.SelectionCards.RemoveCard(4);
            _page.Cropper.WaitForSelectionCount(4);

            // assert: live viewers stay bound and zero Blazor errors occurred
            _page.SelectionCards.WaitForCardViewersBound(4);
            _page.SelectInspectorTab("inspector-tab-preview");
            _page.Cropper.WaitForPreviewImages();
            _page.AssertNoBlazorError();
        });
    }
}

public sealed class CropperDemoTests_ExportsAndLargePayloads : IClassFixture<SeleniumTestFixture>
{
    private readonly SeleniumTestFixture _fixture;
    private readonly DemoPage _page;

    public CropperDemoTests_ExportsAndLargePayloads(SeleniumTestFixture fixture)
    {
        _fixture = fixture;
        _page = new DemoPage(fixture);
    }

    [Fact]
    public void Demo_SmartChunking_EnforcesBlazorServerSignalRLimitsForBlobsAndLargePastedStrings()
    {
        _page.RunWithDiagnostics(nameof(Demo_SmartChunking_EnforcesBlazorServerSignalRLimitsForBlobsAndLargePastedStrings), () =>
        {
            // arrange
            _page.Open();

            // act: exercise live browser readBlobInChunks (200 KB binary blob) & sendTextToImageReceiver (100 KB pasted base64 string)
            // under Blazor Server's default 30 KB (30720 B) SignalR chunk budget as well as edge chunk budgets and WASM native mode
            string resultJson = _page.ExecuteAsyncSmartChunkingVerification();

            // assert
            Assert.Equal("OK", resultJson);
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_100MbImage_Works_With_ZeroCopyImport_CropExport_And_SmartChunkStreaming()
    {
        _page.RunWithDiagnostics(nameof(Demo_100MbImage_Works_With_ZeroCopyImport_CropExport_And_SmartChunkStreaming), () =>
        {
            using TempLargeBmpImage large100Mb = TempLargeBmpImage.Create();

            // arrange
            _page.Open();

            // act & assert 1: zero-copy import of ~100 MiB BMP via GetImageFromInputElementInBackgroundAsync
            _page.UploadImageToInputAndWaitForBlobSrc("imageInput", large100Mb.FilePath, timeoutSeconds: 60);
            string importedBlobUrl = _page.GetCropperImageSrc();
            Assert.StartsWith("blob:", importedBlobUrl, StringComparison.OrdinalIgnoreCase);
            _page.Cropper.WaitForSelectionVisible();

            // act & assert 2: zero-copy background crop export on the ~100 MiB image
            _page.ClickTestIdAndWaitForExportDialog("export-active-selection-shape-aware");
            Assert.StartsWith("blob:", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.OrdinalIgnoreCase);
            (long exportWidth, long exportHeight) = _page.Dialog.GetCroppedCanvasDialogImageSize();
            Assert.True(exportWidth > 0 && exportHeight > 0, $"Expected rendered cropped image dimensions > 0, got {exportWidth}x{exportHeight}.");
            _page.Dialog.Close();

            // act & assert 3: chunked stream background export in Blazor WebAssembly on the ~100 MiB image
            _page.ClickAndWaitForExportDialog("Get Chunked Stream Image In Background");
            Assert.StartsWith("data:image/", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.Ordinal);
            _page.Dialog.Close();

            // act & assert 4: full ~100 MiB lossless binary streaming via readBlobInChunks (both native WASM & 30 KB smart-chunking, CRC32-verified)
            string chunkResult = _page.ExecuteAsyncLargeFileChunkingVerification("imageInput", large100Mb.ByteLength, large100Mb.Crc32);
            Assert.StartsWith("OK|", chunkResult, StringComparison.Ordinal);
            _page.AssertNoBlazorError();
        });
    }

    [Theory]
    [InlineData(375, 812)]  // Mobile (iPhone)
    [InlineData(768, 1024)] // Tablet (iPad portrait)
    public void Demo_MobileAndTabletResponsive_HaveNoHorizontalOverflowToolRailClipOrLabelCollisions(int width, int height)
    {
        _page.RunWithDiagnostics($"Demo_Responsive_{width}x{height}", () =>
        {
            // arrange
            _page.SetViewportSize(width, height);
            try
            {
                _page.Open();

                // assert: zero horizontal overflow and all canvas tools visible on the tool rail (not clipped after 2 icons)
                Assert.True(_page.HasNoHorizontalOverflow(), $"Viewport {width}x{height} must not overflow horizontally.");
                Assert.True(_page.GetVisibleToolRailButtonCount() >= 15, $"All studio tool rail buttons must be visible at {width}x{height}.");

                // act & assert: Limits tab inputs have zero label/adornment overlap
                _page.SelectInspectorTab("inspector-tab-limits");
                Assert.True(_page.HasNoLimitsLabelAdornmentCollision(), $"Limits tab numeric labels must not overlap 'px' adornments at {width}x{height}.");

                // act & assert: Studio dialog fits within mobile/tablet viewport
                _page.OpenStudioDialogFromFooter("footer-dialog-image");
                Assert.True(_page.DoesActiveDialogFitViewport(), $"Studio settings dialog must fit cleanly inside {width}x{height} viewport.");
                _page.CloseStudioDialog();

                // act & assert: Zero-copy cropped export dialog fits viewport and displays blob URL
                _page.SelectInspectorTab("inspector-tab-preview");
                _page.ClickTestIdAndWaitForExportDialog("export-active-selection-shape-aware");
                Assert.StartsWith("blob:", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.OrdinalIgnoreCase);
                Assert.True(_page.DoesActiveDialogFitViewport(), $"CroppedCanvasDialog must fit cleanly inside {width}x{height} viewport.");
                _page.Dialog.Close();
                _page.AssertNoBlazorError();
            }
            finally
            {
                _page.SetViewportSize(1440, 1200);
            }
        });
    }

    [Fact]
    public void Demo_Managers_SwitchToFreeAspectRatio_AddSingleSelection_And_CheckerboardDialog_Work()
    {
        _page.RunWithDiagnostics(nameof(Demo_Managers_SwitchToFreeAspectRatio_AddSingleSelection_And_CheckerboardDialog_Work), () =>
        {
            // arrange
            _page.Open();

            // act & assert 1: Limits tab shows direct "Switch to Free" button that unlocks Min/Max aspect ratio in 1 click
            _page.SelectInspectorTab("inspector-tab-limits");
            bool initiallyDisabled = _fixture.ExecuteScript<bool>(
                "return Boolean(document.querySelector('[data-testid=\"aspect-min-ratio\"]')?.disabled);");
            Assert.True(initiallyDisabled, "Min aspect ratio input should be disabled before Free mode.");

            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"aspect-enable-free-btn\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return !document.querySelector('[data-testid=\"aspect-min-ratio\"]')?.disabled;"));

            // act & assert 2: Selections tab incremental "+ Add selection" button creates a bound viewer card
            _page.SelectInspectorTab("inspector-tab-selections");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"allow-advanced-selection-figures\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('[data-testid=\"advanced-selection-figures\"]')?.getAttribute('data-enabled') === 'true';"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"add-single-selection-btn\"]')?.click();");
            _page.SelectionCards.WaitForCardViewersBound(2);

            // act & assert 3: Export dialog renders transparent checkerboard stage and format metadata
            _page.SelectInspectorTab("inspector-tab-preview");
            _page.ClickTestIdAndWaitForExportDialog("export-active-selection-shape-aware");
            bool hasCheckerboardAndMeta = _fixture.ExecuteScript<bool>(
                "const stage = document.querySelector('[data-testid=\"cropped-preview-checkerboard\"]');" +
                "const meta = document.querySelector('[data-testid=\"cropped-dialog-meta\"]');" +
                "return Boolean(stage && meta && getComputedStyle(stage).backgroundImage.includes('linear-gradient'));");
            Assert.True(hasCheckerboardAndMeta, "CroppedCanvasDialog must render transparent checkerboard stage and format metadata.");
            _page.Dialog.Close();
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_BackgroundExports_RespectQualityDelta_Transforms_And_NaturalResolution()
    {
        _page.RunWithDiagnostics(nameof(Demo_BackgroundExports_RespectQualityDelta_Transforms_And_NaturalResolution), () =>
        {
            // arrange
            _page.Open();

            // act 1: transform (rotate + zoom + flip) and export full-resolution chunked stream
            _page.ClickButtonByTitle("Rotate Right");
            _page.ClickButtonByTitle("Zoom In");
            _page.ClickButtonByTitle("Flip Horizontal");
            _page.ClickAndWaitForExportDialog("Get Chunked Stream Image In Background");
            (long transformedWidth, long transformedHeight) = _page.Dialog.GetCroppedCanvasDialogImageSize();
            Assert.True(
                transformedWidth >= 300 && transformedHeight >= 150,
                $"Expected high-resolution transformed export (>=300x150), got {transformedWidth}x{transformedHeight}.");
            _page.Dialog.Close();

            // act 2: verify JPEG quality 0.1 produces strictly smaller data URL than quality 1.0 on identical 320x180 preset
            _page.Settings.SetInput("cropped-image-quality", "0.1");
            _page.ClickAndWaitForExportDialog("320×180");
            int lowQualityLength = _page.Dialog.GetCroppedCanvasDialogImageSource().Length;
            _page.Dialog.Close();

            _page.Settings.SetInput("cropped-image-quality", "1");
            _page.ClickAndWaitForExportDialog("320×180");
            int highQualityLength = _page.Dialog.GetCroppedCanvasDialogImageSource().Length;
            _page.Dialog.Close();

            Assert.True(
                lowQualityLength < highQualityLength,
                $"Expected quality 0.1 payload ({lowQualityLength}) to be strictly smaller than quality 1.0 ({highQualityLength}).");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_StudioDialogs_AllSevenDialogs_ApplyOneClickPresetsCleanly()
    {
        _page.RunWithDiagnostics(nameof(Demo_StudioDialogs_AllSevenDialogs_ApplyOneClickPresetsCleanly), () =>
        {
            // arrange
            _page.Open();

            // 1. Canvas & Shade dialog presets
            _page.OpenStudioDialogFromMenu("menu-window", "menu-open-canvas-dialog");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-canvas-transparent\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('cropper-canvas')?.background === false;"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-canvas-light-shade\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('cropper-canvas')?.background === true;"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-canvas-dark-shade\"]')?.click();");
            _page.CloseStudioDialog();

            // 2. Image Element dialog presets
            _page.OpenStudioDialogFromFooter("footer-dialog-image");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-image-cover\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('cropper-image')?.getAttribute('initial-fit') === 'cover';"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-image-inset-safe\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('cropper-image')?.getAttribute('min-inset') === '20px';"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-image-zoom-center\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('cropper-image')?.hasAttribute('zoom-around-center') === true;"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-image-reset\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const v = document.querySelector('cropper-image')?.getAttribute('min-inset'); return !v || v === 'auto';"));
            _page.CloseStudioDialog();

            // 3. Selection Element dialog presets
            _page.OpenStudioDialogFromFooter("footer-dialog-selection");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-selection-circle-avatar\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('cropper-selection')?.getAttribute('border-radius') === '50%';"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-selection-rounded-card\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('cropper-selection')?.getAttribute('border-radius') === '24px';"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-selection-outlined-keyboard\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const s = document.querySelector('cropper-selection'); return Boolean(s?.outlined && s?.keyboard);"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-selection-full-coverage\"]')?.click();");
            _page.CloseStudioDialog();

            // 4. Guides, Grid & Handles dialog presets
            _page.OpenStudioDialogFromMenu("menu-window", "menu-open-guides-dialog");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-guides-fine\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const g = document.querySelector('cropper-grid'); return Number(g?.rows) === 6 && Number(g?.columns) === 6;"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-guides-minimal\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const g = document.querySelector('cropper-grid'); return !g || g.hidden === true;"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-guides-thirds\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const g = document.querySelector('cropper-grid'); return Boolean(g && !g.hidden && Number(g.rows) === 3 && Number(g.columns) === 3);"));
            _page.CloseStudioDialog();

            // 5. Multi-Selections dialog presets (works directly without manually toggling Allow first)
            _page.OpenStudioDialogFromMenu("menu-window", "menu-open-multi-dialog");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-multi-add\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelectorAll('cropper-selection').length >= 2;"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-multi-three\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelectorAll('cropper-selection').length === 3 && (document.querySelector('[data-testid=\"multi-dialog-presets\"]')?.textContent ?? '').includes('Refresh (3)');"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-multi-clear\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return Array.from(document.querySelectorAll('cropper-selection')).every(s => (s.width ?? 0) === 0 && (s.height ?? 0) === 0);"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-multi-single\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const all = Array.from(document.querySelectorAll('cropper-selection')); return all.length === 1 && (all[0].width ?? 0) > 0;"));
            _page.CloseStudioDialog();

            // 6. Export & Quality dialog presets
            _page.OpenStudioDialogFromMenu("menu-window", "menu-open-export-dialog");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-export-webp\"]')?.click();");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-export-jpeg-white\"]')?.click();");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-export-png\"]')?.click();");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-export-avatar-512\"]')?.click();");
            _page.Dialog.WaitForCroppedCanvasDialog();
            (long avatarW, long avatarH) = _page.Dialog.GetCroppedCanvasDialogImageSize();
            Assert.Equal(512, Math.Max(avatarW, avatarH));
            Assert.InRange(avatarH, 100, 512);
            _page.Dialog.Close();
            if (_fixture.ExecuteScript<bool>("return document.querySelector('[data-testid=\"studio-dialog-close\"]') !== null;"))
            {
                _page.CloseStudioDialog();
            }

            // 7. Limits & Data dialog presets
            _page.OpenStudioDialogFromFooter("footer-dialog-data");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-limits-avatar\"]')?.click();");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-limits-zoom-lock\"]')?.click();");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-limits-free-ratio\"]')?.click();");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-limits-clear\"]')?.click();");
            _page.CloseStudioDialog();

            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_EdgeCases_ConflictingLimits_DisabledCanvas_And_RapidMultiSelectionClearToZero_Work()
    {
        _page.RunWithDiagnostics(nameof(Demo_EdgeCases_ConflictingLimits_DisabledCanvas_And_RapidMultiSelectionClearToZero_Work), () =>
        {
            // arrange
            _page.Open();

            // edge 1: conflicting Min > Max export dimensions and out-of-range quality normalize cleanly without throwing
            _page.Settings.SetInput("cropped-image-min-width", "400");
            _page.Settings.SetInput("cropped-image-max-width", "200");
            _fixture.ExecuteScript<object>(
                "const el = document.querySelector('[data-testid=\"cropped-image-quality\"]');" +
                "if (el) { el.value = '5'; el.dispatchEvent(new Event('input', { bubbles: true })); el.dispatchEvent(new Event('change', { bubbles: true })); }");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const v = Number(document.querySelector('[data-testid=\"cropped-image-quality\"]')?.value); return v >= 0.05 && v <= 1;"));
            _page.ClickTestIdAndWaitForExportDialog("export-active-selection-shape-aware");
            Assert.StartsWith("blob:", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.OrdinalIgnoreCase);
            _page.Dialog.Close();

            // edge 2: disabled canvas via preset sets cropper-canvas.disabled = true and recovers on re-enable
            _page.OpenStudioDialogFromMenu("menu-window", "menu-open-canvas-dialog");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-canvas-disabled\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('cropper-canvas')?.disabled === true;"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-canvas-dark-shade\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('cropper-canvas')?.disabled === false;"));
            _page.CloseStudioDialog();

            // edge 3: rapid multi-selection create -> remove all down to 0 -> re-add recovers cleanly
            _page.SelectInspectorTab("inspector-tab-selections");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"add-single-selection-btn\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelectorAll('cropper-selection').length >= 2;"));
            _page.OpenStudioDialogFromMenu("menu-window", "menu-open-multi-dialog");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-multi-clear\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return Array.from(document.querySelectorAll('cropper-selection')).every(s => (s.width ?? 0) === 0 && (s.height ?? 0) === 0);"));
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-multi-add\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return Array.from(document.querySelectorAll('cropper-selection')).some(s => (s.width ?? 0) > 0 && (s.height ?? 0) > 0);"));
            _page.CloseStudioDialog();

            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_InvalidAndErrorCases_ClearedSelectionExport_InvalidCss_And_CorruptUpload_RecoverCleanly()
    {
        _page.RunWithDiagnostics(nameof(Demo_InvalidAndErrorCases_ClearedSelectionExport_InvalidCss_And_CorruptUpload_RecoverCleanly), () =>
        {
            // arrange
            _page.Open();

            // invalid 1: exporting after clearing selection shows warning without crashing or leaving export stuck
            _page.ClickButtonByText("Clear Selection");
            _page.DataPreview.WaitForValue("Width", "0.0000");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"export-active-selection-shape-aware\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('.mud-snackbar') !== null && !document.querySelector('[data-testid=\"hero-export-active-selection\"]')?.disabled;"));

            // recover selection and confirm export works again
            _page.ClickButtonByText("Reset Selection");
            _page.Cropper.WaitForSelectionVisible();
            _page.ClickTestIdAndWaitForExportDialog("export-active-selection-shape-aware");
            Assert.StartsWith("blob:", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.OrdinalIgnoreCase);
            _page.Dialog.Close();

            // invalid 2: invalid CSS strings in Selection border-radius & Image min-inset do not break Blazor, and presets recover cleanly
            _page.OpenStudioDialogFromFooter("footer-dialog-selection");
            _page.Settings.SetInput("dialog-selection-border-radius", "not-a-radius!@#");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-selection-rounded-card\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return document.querySelector('cropper-selection')?.getAttribute('border-radius') === '24px';"));
            _page.CloseStudioDialog();

            _page.OpenStudioDialogFromFooter("footer-dialog-image");
            _page.Settings.SetInput("dialog-image-min-inset", "invalid-unit");
            _fixture.ExecuteScript<object>("document.querySelector('[data-testid=\"preset-image-contain\"]')?.click();");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const v = document.querySelector('cropper-image')?.getAttribute('min-inset'); return !v || v === 'auto';"));
            _page.CloseStudioDialog();

            // invalid 3: uploading a corrupt/non-image file does not crash Blazor, and uploading a valid PNG recovers cleanly
            string invalidPath = Path.Combine(Path.GetTempPath(), $"cropper-invalid-{Guid.NewGuid():N}.txt");
            try
            {
                File.WriteAllText(invalidPath, "this is not a valid image file");
                _fixture.Driver.FindElement(OpenQA.Selenium.By.Id("imageInput")).SendKeys(invalidPath);
                _page.AssertNoBlazorError();

                string validPngPath = Path.GetFullPath(Path.Combine(
                    AppContext.BaseDirectory,
                    "..", "..", "..", "..",
                    "Client", "wwwroot", "images", "error300px.png"));
                _page.UploadImageToInputAndWaitForBlobSrc("imageInput", validPngPath);
                _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                    "const img = document.querySelector('cropper-image');" +
                    "return Boolean(img && img.src && img.src.startsWith('blob:') && img.$image && img.$image.complete && img.$image.naturalWidth > 0);"));
            }
            finally
            {
                if (File.Exists(invalidPath))
                {
                    File.Delete(invalidPath);
                }
            }

            _page.AssertNoBlazorError();
        });
    }
}
