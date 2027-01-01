using Cropper.Blazor.IntegrationTests.Pages;
using OpenQA.Selenium;
using Xunit;

namespace Cropper.Blazor.IntegrationTests;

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
            using (_page.WithViewport(width, height))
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

            _page.ClickPresetAndWait(
                "aspect-enable-free-btn",
                "return !document.querySelector('[data-testid=\"aspect-min-ratio\"]')?.disabled;");

            // act & assert 2: Selections tab incremental "+ Add selection" button creates a bound viewer card
            _page.SelectionCards.Enable();
            _page.ClickByTestId("add-single-selection-btn");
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
            _page.ClickPresetAndWait("preset-canvas-transparent", "return document.querySelector('cropper-canvas')?.background === false;");
            _page.ClickPresetAndWait("preset-canvas-light-shade", "return document.querySelector('cropper-canvas')?.background === true;");
            _page.ClickByTestId("preset-canvas-dark-shade");
            _page.CloseStudioDialog();

            // 2. Image Element dialog presets
            _page.OpenStudioDialogFromFooter("footer-dialog-image");
            _page.ClickPresetAndWait("preset-image-cover", "return document.querySelector('cropper-image')?.getAttribute('initial-fit') === 'cover';");
            _page.ClickPresetAndWait("preset-image-inset-safe", "return document.querySelector('cropper-image')?.getAttribute('min-inset') === '20px';");
            _page.ClickPresetAndWait("preset-image-zoom-center", "return document.querySelector('cropper-image')?.hasAttribute('zoom-around-center') === true;");
            _page.ClickPresetAndWait("preset-image-reset", "const v = document.querySelector('cropper-image')?.getAttribute('min-inset'); return !v || v === 'auto';");
            _page.CloseStudioDialog();

            // 3. Selection Element dialog presets
            _page.OpenStudioDialogFromFooter("footer-dialog-selection");
            _page.ClickPresetAndWait("preset-selection-circle-avatar", "return document.querySelector('cropper-selection')?.getAttribute('border-radius') === '50%';");
            _page.ClickPresetAndWait("preset-selection-rounded-card", "return document.querySelector('cropper-selection')?.getAttribute('border-radius') === '24px';");
            _page.ClickPresetAndWait("preset-selection-outlined-keyboard", "const s = document.querySelector('cropper-selection'); return Boolean(s?.outlined && s?.keyboard);");
            _page.ClickByTestId("preset-selection-full-coverage");
            _page.CloseStudioDialog();

            // 4. Guides, Grid & Handles dialog presets
            _page.OpenStudioDialogFromMenu("menu-window", "menu-open-guides-dialog");
            _page.ClickPresetAndWait("preset-guides-fine", "const g = document.querySelector('cropper-grid'); return Number(g?.rows) === 6 && Number(g?.columns) === 6;");
            _page.ClickPresetAndWait("preset-guides-minimal", "const g = document.querySelector('cropper-grid'); return !g || g.hidden === true;");
            _page.ClickPresetAndWait("preset-guides-thirds", "const g = document.querySelector('cropper-grid'); return Boolean(g && !g.hidden && Number(g.rows) === 3 && Number(g.columns) === 3);");
            _page.CloseStudioDialog();

            // 5. Multi-Selections dialog presets (works directly without manually toggling Allow first)
            _page.OpenStudioDialogFromMenu("menu-window", "menu-open-multi-dialog");
            _page.ClickPresetAndWait("preset-multi-add", "return document.querySelectorAll('cropper-selection').length >= 2;");
            _page.ClickPresetAndWait("preset-multi-three", "return document.querySelectorAll('cropper-selection').length === 3 && (document.querySelector('[data-testid=\"multi-dialog-presets\"]')?.textContent ?? '').includes('Refresh (3)');");
            _page.ClickPresetAndWait("preset-multi-clear", "return Array.from(document.querySelectorAll('cropper-selection')).every(s => (s.width ?? 0) === 0 && (s.height ?? 0) === 0);");
            _page.ClickPresetAndWait("preset-multi-single", "const all = Array.from(document.querySelectorAll('cropper-selection')); return all.length === 1 && (all[0].width ?? 0) > 0;");
            _page.CloseStudioDialog();

            // 6. Export & Quality dialog presets
            _page.OpenStudioDialogFromMenu("menu-window", "menu-open-export-dialog");
            _page.ClickByTestId("preset-export-webp");
            _page.ClickByTestId("preset-export-jpeg-white");
            _page.ClickByTestId("preset-export-png");
            _page.ClickTestIdAndWaitForExportDialog("preset-export-avatar-512");
            (long avatarW, long avatarH) = _page.Dialog.GetCroppedCanvasDialogImageSize();
            Assert.InRange(Math.Max(avatarW, avatarH), 510, 512);
            Assert.InRange(avatarH, 100, 512);
            _page.Dialog.Close();
            _page.CloseStudioDialogIfOpen();

            // 7. Limits & Data dialog presets
            _page.OpenStudioDialogFromFooter("footer-dialog-data");
            _page.ClickByTestId("preset-limits-avatar");
            _page.ClickByTestId("preset-limits-zoom-lock");
            _page.ClickByTestId("preset-limits-free-ratio");
            _page.ClickByTestId("preset-limits-clear");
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
            _page.ClickPresetAndWait("preset-canvas-disabled", "return document.querySelector('cropper-canvas')?.disabled === true;");
            _page.ClickPresetAndWait("preset-canvas-dark-shade", "return document.querySelector('cropper-canvas')?.disabled === false;");
            _page.CloseStudioDialog();

            // edge 3: rapid multi-selection create -> remove all down to 0 -> re-add recovers cleanly
            _page.SelectInspectorTab("inspector-tab-selections");
            _page.ClickPresetAndWait("add-single-selection-btn", "return document.querySelectorAll('cropper-selection').length >= 2;");
            _page.OpenStudioDialogFromMenu("menu-window", "menu-open-multi-dialog");
            _page.ClickPresetAndWait("preset-multi-clear", "return Array.from(document.querySelectorAll('cropper-selection')).every(s => (s.width ?? 0) === 0 && (s.height ?? 0) === 0);");
            _page.ClickPresetAndWait("preset-multi-add", "return Array.from(document.querySelectorAll('cropper-selection')).some(s => (s.width ?? 0) > 0 && (s.height ?? 0) > 0);");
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
            _page.ClickPresetAndWait(
                "export-active-selection-shape-aware",
                "return document.querySelector('.mud-snackbar') !== null && !document.querySelector('[data-testid=\"hero-export-active-selection\"]')?.disabled;");

            // recover selection and confirm export works again
            _page.ClickButtonByText("Reset Selection");
            _page.Cropper.WaitForSelectionVisible();
            _page.ClickTestIdAndWaitForExportDialog("export-active-selection-shape-aware");
            Assert.StartsWith("blob:", _page.Dialog.GetCroppedCanvasDialogImageSource(), StringComparison.OrdinalIgnoreCase);
            _page.Dialog.Close();

            // invalid 2: invalid CSS strings in Selection border-radius & Image min-inset do not break Blazor, and presets recover cleanly
            _page.OpenStudioDialogFromFooter("footer-dialog-selection");
            _page.Settings.SetInput("dialog-selection-border-radius", "not-a-radius!@#");
            _page.ClickPresetAndWait("preset-selection-rounded-card", "return document.querySelector('cropper-selection')?.getAttribute('border-radius') === '24px';");
            _page.CloseStudioDialog();

            _page.OpenStudioDialogFromFooter("footer-dialog-image");
            _page.Settings.SetInput("dialog-image-min-inset", "invalid-unit");
            _page.ClickPresetAndWait("preset-image-contain", "const v = document.querySelector('cropper-image')?.getAttribute('min-inset'); return !v || v === 'auto';");
            _page.CloseStudioDialog();

            // invalid 3: uploading a corrupt/non-image file does not crash Blazor, and uploading a valid PNG recovers cleanly
            string invalidPath = Path.Combine(Path.GetTempPath(), $"cropper-invalid-{Guid.NewGuid():N}.txt");
            try
            {
                File.WriteAllText(invalidPath, "this is not a valid image file");
                _fixture.Driver.FindElement(By.Id("imageInput")).SendKeys(invalidPath);
                _page.AssertNoBlazorError();

                string validPngPath = ExampleTestHarness.GetProjectImagePath("error300px.png");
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

