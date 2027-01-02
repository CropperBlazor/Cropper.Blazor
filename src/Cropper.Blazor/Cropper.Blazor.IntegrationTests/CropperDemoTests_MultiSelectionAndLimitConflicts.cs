using System.Globalization;
using Cropper.Blazor.IntegrationTests.Pages;
using OpenQA.Selenium;
using Xunit;

namespace Cropper.Blazor.IntegrationTests;

public sealed class CropperDemoTests_MultiSelectionAndLimitConflicts : IClassFixture<SeleniumTestFixture>
{
    private const double AspectRatioTolerance = 0.02;
    private const double RenderedAspectPixelTolerance = 2.5;
    private const double MoveSnapTolerancePx = 1.5;
    private const double ConvergenceTolerancePx = 2.0;

    private readonly SeleniumTestFixture _fixture;
    private readonly DemoPage _page;

    public CropperDemoTests_MultiSelectionAndLimitConflicts(SeleniumTestFixture fixture)
    {
        _fixture = fixture;
        _page = new DemoPage(fixture);
    }

    [Fact]
    public void Demo_MultiSelection_AspectRatioAndMove_DoNotSnapOrMismatchPreviousSettings()
    {
        _page.RunWithDiagnostics(nameof(Demo_MultiSelection_AspectRatioAndMove_DoNotSnapOrMismatchPreviousSettings), () =>
        {
            // arrange: open Demo (defaults to 16:9), switch to Free, apply 160x60 preset
            _page.Open();
            _page.Cropper.WaitForSelectionVisible();

            _page.ClickButtonByExactText("Free");
            WaitForAllSelectionsAspectRatio(null);

            _page.ClickButtonByText("160×60");
            _page.Cropper.WaitForSelectionDimension("width", 160);
            _page.Cropper.WaitForSelectionDimension("height", 60);

            // assert: applying 160x60 in Free mode must not corrupt Options.AspectRatio into 160/60
            WaitForAllSelectionsAspectRatio(null);

            // act: switch to 2:3 and enable multi-selection with 3 styled selections
            _page.ClickButtonByExactText("2:3");
            WaitForAllSelectionsAspectRatio(2.0 / 3.0);

            _page.SelectionCards.Enable();
            _page.SelectionCards.StartThreeStyledSelections();
            _page.SelectionCards.WaitForCardViewersBound(3);
            _page.Cropper.WaitForSelectionCount(3);

            // assert: every <cropper-selection> has consistent aspectRatio matching rendered width/height
            // and no stale resurrected selection or corrupted 160/60 ratio
            AssertEverySelectionConsistentAndNonStale(expectedCount: 3, forbiddenRatio: 160.0 / 60.0);

            // act & assert: moving each selection must not snap its width or height
            for (int index = 0; index < 3; index++)
            {
                AssertSelectionMoveDoesNotSnap(index, 12, 8);
            }

            // act & assert: switching toolbar Aspect Ratio (1:1 -> 4:3 -> Free) while 3 selections exist
            // updates ALL 3 selections consistently and moving any selection does not snap
            _page.ClickButtonByExactText("1:1");
            WaitForAllSelectionsAspectRatio(1.0);
            AssertEverySelectionConsistentAndNonStale(expectedCount: 3);
            for (int index = 0; index < 3; index++)
            {
                AssertSelectionMoveDoesNotSnap(index, 12, 8);
            }

            _page.ClickButtonByExactText("4:3");
            WaitForAllSelectionsAspectRatio(4.0 / 3.0);
            AssertEverySelectionConsistentAndNonStale(expectedCount: 3);
            for (int index = 0; index < 3; index++)
            {
                AssertSelectionMoveDoesNotSnap(index, 12, 8);
            }

            _page.ClickButtonByExactText("Free");
            WaitForAllSelectionsAspectRatio(null);
            AssertEverySelectionConsistentAndNonStale(expectedCount: 3);
            for (int index = 0; index < 3; index++)
            {
                AssertSelectionMoveDoesNotSnap(index, 12, 8);
            }

            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_ConflictingLimits_SelectionSizeAndAspectRatio_NeverFreezeOrOscillate()
    {
        _page.RunWithDiagnostics(nameof(Demo_ConflictingLimits_SelectionSizeAndAspectRatio_NeverFreezeOrOscillate), () =>
        {
            // arrange: open Demo (default 16:9) and navigate to Limits inputs via Limits & Data dialog
            _page.Open();
            _page.Cropper.WaitForSelectionVisible();

            OpenLimitsInputsViaDataDialog();

            // act 1: conflicting selection size limits against fixed 16:9 (minWidth=300 requires height>=168.75, maxHeight=100 contradicts it)
            _page.Settings.SetInput("dimensions-min-width", "300");
            _page.Settings.SetInput("dimensions-max-height", "100");
            _page.CloseStudioDialogIfOpen();

            // assert 1: converges without oscillation, stays finite (>0) and inside canvas bounds, and remains movable/resizable
            AssertSelectionsConvergedWithoutOscillation();
            Assert.True(_page.IsSelectionInsideCanvasBounds(), "Selection must remain inside canvas bounds under conflicting 16:9 size limits.");

            (SelectionSnapshot beforeMove, SelectionSnapshot afterMove) = MoveSelectionAndWaitForSettle(0, 14, 10);
            Assert.True(
                afterMove.IsFiniteGeometry && afterMove.Width > 0 && afterMove.Height > 0,
                $"Selection must stay finite and positive after move (got {afterMove.Width}x{afterMove.Height}).");
            Assert.True(
                Math.Abs(afterMove.X - beforeMove.X) > 0.5 || Math.Abs(afterMove.Y - beforeMove.Y) > 0.5,
                "Selection must remain movable under conflicting 16:9 size limits.");

            ResizeSelectionAndWaitForSettle(0, "se", 12, 12);
            AssertSelectionsConvergedWithoutOscillation();
            Assert.True(_page.IsSelectionInsideCanvasBounds(), "Selection must remain inside canvas bounds after resize under conflicting 16:9 size limits.");
            _page.AssertNoBlazorError();

            // act 2: switch to Free, clear prior limits, and apply impossible box+aspect-ratio combination
            // MinWidth=200, MaxWidth=250, MinHeight=200, MaxHeight=250 (max possible ratio 1.25) + MinAspectRatio=2.0
            ClearLimitsViaDataDialog();
            _page.ClickButtonByExactText("Free");
            WaitForAllSelectionsAspectRatio(null);
            _page.SelectInspectorTab("inspector-tab-limits");
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "return !document.querySelector('[data-testid=\"aspect-min-ratio\"]')?.disabled;"));

            _page.Settings.SetInput("dimensions-min-width", "200");
            _page.Settings.SetInput("dimensions-max-width", "250");
            _page.Settings.SetInput("dimensions-min-height", "200");
            _page.Settings.SetInput("dimensions-max-height", "250");
            _page.Settings.SetInput("aspect-min-ratio", "2");

            // assert 2: selection stays responsive and converges cleanly without oscillation or errors
            AssertSelectionsConvergedWithoutOscillation();
            ResizeSelectionAndWaitForSettle(0, "se", 10, 10);
            AssertSelectionsConvergedWithoutOscillation();
            Assert.True(_page.IsSelectionInsideCanvasBounds(), "Selection must remain inside canvas bounds under conflicting Free size + aspect ratio limits.");
            _page.AssertNoBlazorError();

            // act 3: switch to VM3, clear prior maxWidth so 9999 is accepted, and set dimensions-min-width=9999 (> canvas width)
            ClearLimitsViaDataDialog();
            _page.ClickButtonByExactText("VM3");
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must cover canvas on activation.");

            _page.SelectInspectorTab("inspector-tab-limits");
            _page.Settings.SetInput("dimensions-min-width", "9999");

            // assert 3: clamps cleanly inside canvas/image bounds with zero infinite loop and zero Blazor errors
            AssertSelectionsConvergedWithoutOscillation(settleDelayMs: 300);
            Assert.True(_page.IsSelectionInsideCanvasBounds(), "VM3 selection must clamp inside canvas bounds when min-width exceeds canvas width.");
            Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM3 selection must clamp inside image bounds when min-width exceeds canvas width.");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_ConflictingLimits_ZoomLimitsAndViewModeFit_NeverFreezeZoomOrPan()
    {
        _page.RunWithDiagnostics(nameof(Demo_ConflictingLimits_ZoomLimitsAndViewModeFit_NeverFreezeZoomOrPan), () =>
        {
            // arrange: open Demo, activate VM3 (minFit="cover", maxInset="0"), zoom in twice
            _page.Open();
            _page.Cropper.WaitForSelectionVisible();

            _page.ClickButtonByExactText("VM3");
            Assert.Equal("cover", _page.Cropper.GetProperty<string>("cropper-image", "minFit"));
            Assert.Equal("0", _page.Cropper.GetProperty<string>("cropper-image", "maxInset"));
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must cover canvas immediately on activation.");

            decimal coverRatio = _page.Cropper.GetImageZoomRatio();
            _page.ClickButtonByTitle("Zoom In");
            _page.ClickButtonByTitle("Zoom In");
            _fixture.Wait.Until(_ => _page.Cropper.GetImageZoomRatio() > coverRatio + 0.05m);
            decimal zoomedInRatio = _page.Cropper.GetImageZoomRatio();

            // act 1: open Limits & Data dialog -> Limits tab and set zoom-max-ratio=0.2 (below cover fit ratio!)
            OpenLimitsInputsViaDataDialog();
            _page.Settings.SetInput("zoom-max-ratio", "0.2");
            _page.CloseStudioDialogIfOpen();

            // act 2: click Zoom Out and assert zoom ratio shrinks cleanly toward cover fit (does not stay frozen at zoomedInRatio!)
            _page.ClickButtonByTitle("Zoom Out");
            _page.ClickButtonByTitle("Zoom Out");
            WaitForBrowserSettle(150);

            decimal ratioAfterZoomOut = _page.Cropper.GetImageZoomRatio();
            Assert.True(
                ratioAfterZoomOut < zoomedInRatio - 0.02m,
                $"Expected Zoom Out under VM3 + zoom-max-ratio=0.2 to shrink from {zoomedInRatio} toward cover fit ({coverRatio}), but stayed at {ratioAfterZoomOut}.");
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must still keep the canvas covered after zooming out.");

            // act 3: pan/move image and move selection to verify cropper remains interactive
            _page.ClickButtonByTitle("Move Left");
            _page.ClickButtonByTitle("Move Right");
            _page.ClickButtonByTitle("Move Up");
            _page.ClickButtonByTitle("Move Down");
            AssertImageTransformFiniteAndNonZero();
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must keep canvas covered after panning under conflicting zoom-max-ratio.");

            // act 4: clear limits via Limits & Data dialog and verify Zoom In works cleanly again
            ClearLimitsViaDataDialog();
            decimal ratioBeforeZoomIn = _page.Cropper.GetImageZoomRatio();
            _page.ClickButtonByTitle("Zoom In");
            _page.ClickButtonByTitle("Zoom In");
            _fixture.Wait.Until(_ => _page.Cropper.GetImageZoomRatio() > ratioBeforeZoomIn + 0.02m);

            // act 5: activate VM1 + 16:9 aspect ratio, resize/move selection near edge
            _page.ClickButtonByExactText("VM1");
            _page.ClickButtonByExactText("16:9");
            WaitForAllSelectionsAspectRatio(16.0 / 9.0);

            _page.Cropper.MoveSelectionTo(-200, -200);
            WaitForBrowserSettle(150);
            Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM1 must keep 16:9 selection inside image bounds after top-left move.");

            ResizeSelectionAndWaitForSettle(0, "se", 600, 600);
            Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM1 must keep 16:9 selection inside image bounds after oversized resize.");

            // assert: image Zoom In and Zoom Out still work cleanly under VM1 + 16:9
            decimal vm1Ratio = _page.Cropper.GetImageZoomRatio();
            _page.ClickButtonByTitle("Zoom In");
            _page.ClickButtonByTitle("Zoom In");
            _fixture.Wait.Until(_ => _page.Cropper.GetImageZoomRatio() > vm1Ratio + 0.02m);

            decimal vm1ZoomedIn = _page.Cropper.GetImageZoomRatio();
            _page.ClickButtonByTitle("Zoom Out");
            _fixture.Wait.Until(_ => _page.Cropper.GetImageZoomRatio() < vm1ZoomedIn - 0.01m);

            Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM1 must keep 16:9 selection inside image bounds after Zoom In/Out.");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_ConflictingLimits_MultiSelectionPerCardAndGlobalLimits_WorkCleanly()
    {
        _page.RunWithDiagnostics(nameof(Demo_ConflictingLimits_MultiSelectionPerCardAndGlobalLimits_WorkCleanly), () =>
        {
            // arrange: open Demo and enable multi-selection with 3 styled cards
            _page.Open();
            _page.SelectionCards.Enable();
            _page.SelectionCards.StartThreeStyledSelections();
            _page.SelectionCards.WaitForCardViewersBound(3);
            _page.Cropper.WaitForSelectionCount(3);

            // act 1: open global Limits & Data dialog, apply Avatar size preset (128-512px) and tighten global limits
            _page.OpenStudioDialogFromFooter("footer-dialog-data");
            _page.ClickByTestId("preset-limits-avatar");
            _page.ClickButtonByText("Focus Limits & Data Tab");
            _page.CloseStudioDialogIfOpen();
            _page.Settings.SetInput("dimensions-max-width", "200");

            // act 2: switch back to Layers tab and set per-card limits that conflict with global limits (e.g. max-width < global min-width)
            _page.SelectionCards.OpenLayersTab();
            _page.SelectionCards.WaitForCardViewersBound(3);

            _page.SelectionCards.SetCardLimitInput(0, "selection-card-max-width", "110");
            _page.SelectionCards.SetCardLimitInput(1, "selection-card-min-width", "160");
            _page.SelectionCards.SetCardLimitInput(1, "selection-card-max-aspect-ratio", "1");

            // act 3: add a 4th selection and move/resize cards while global + per-card limits are active
            _page.ClickByTestId("add-single-selection-btn");
            _page.Cropper.WaitForSelectionCount(4);
            _page.SelectionCards.WaitForCardViewersBound(4);

            _page.SelectionCards.MoveCardRight(0);
            _page.SelectionCards.ResizeCardWide(1);
            _page.SelectionCards.MoveCardRight(2);
            _page.SelectionCards.MoveCardRight(3);

            // assert: all 4 selections converge with finite positive geometry, no oscillation, no Blazor errors
            IReadOnlyList<SelectionSnapshot> converged = AssertSelectionsConvergedWithoutOscillation();
            Assert.Equal(4, converged.Count);
            foreach (SelectionSnapshot selection in converged)
            {
                Assert.True(
                    selection.IsFiniteGeometry && selection.Width > 0 && selection.Height > 0,
                    $"Expected finite positive selection geometry under combined global + per-card limits, got {selection.Width}x{selection.Height}.");
            }

            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_ConflictingLimits_ImageFitAndInsetContradictions_RecoverCleanly()
    {
        _page.RunWithDiagnostics(nameof(Demo_ConflictingLimits_ImageFitAndInsetContradictions_RecoverCleanly), () =>
        {
            // arrange
            _page.Open();
            _page.Cropper.WaitForSelectionVisible();

            // act 1: open Image & Fit dialog from menu and apply Inset Safe (20px) preset
            _page.OpenStudioDialogFromMenu("menu-image", "menu-open-image-dialog");
            _page.ClickPresetAndWait(
                "preset-image-inset-safe",
                "return document.querySelector('cropper-image')?.getAttribute('min-inset') === '20px';");

            // act 2: also set conflicting minFit="cover" and maxFit="contain" inside Advanced Image Options
            ExpandDialogSection("Advanced Image Options", "dialog-image-min-fit");
            SelectMudSelectOption("dialog-image-min-fit", "cover");
            ExpandDialogSection("Advanced Image Options", "dialog-image-max-fit");
            SelectMudSelectOption("dialog-image-max-fit", "contain");
            _page.CloseStudioDialog();

            WaitForImageReady();
            AssertImageTransformFiniteAndNonZero();

            // assert 1: Zoom In, Zoom Out, and Rotate must stay responsive without throwing or corrupting the image transform
            decimal ratioBeforeZoom = _page.Cropper.GetImageZoomRatio();
            _page.ClickButtonByTitle("Zoom In");
            _page.ClickButtonByTitle("Zoom In");
            WaitForBrowserSettle(150);
            decimal ratioAfterZoomIn = _page.Cropper.GetImageZoomRatio();

            _page.ClickButtonByTitle("Zoom Out");
            _page.ClickButtonByTitle("Zoom Out");
            WaitForBrowserSettle(150);
            decimal ratioAfterZoomOut = _page.Cropper.GetImageZoomRatio();

            AssertImageTransformFiniteAndNonZero();
            Assert.True(
                Math.Abs(ratioAfterZoomIn - ratioBeforeZoom) > 0.005m || Math.Abs(ratioAfterZoomOut - ratioAfterZoomIn) > 0.005m,
                $"Expected zoom controls to remain responsive under inset/fit contradictions (before={ratioBeforeZoom}, afterIn={ratioAfterZoomIn}, afterOut={ratioAfterZoomOut}).");

            _page.ClickButtonByTitle("Rotate Right");
            WaitForBrowserSettle(150);
            AssertImageTransformFiniteAndNonZero();
            _page.AssertNoBlazorError();

            // act 3: reset image constraints via preset and confirm full Zoom In / Zoom Out / Rotate recovery
            _page.OpenStudioDialogFromMenu("menu-image", "menu-open-image-dialog");
            _page.ClickPresetAndWait(
                "preset-image-reset",
                "const v = document.querySelector('cropper-image')?.getAttribute('min-inset'); return !v || v === 'auto';");
            _page.CloseStudioDialog();

            WaitForImageReady();
            decimal resetRatio = _page.Cropper.GetImageZoomRatio();
            _page.ClickButtonByTitle("Zoom In");
            _fixture.Wait.Until(_ => _page.Cropper.GetImageZoomRatio() > resetRatio + 0.01m);

            decimal recoveredZoomedIn = _page.Cropper.GetImageZoomRatio();
            _page.ClickButtonByTitle("Zoom Out");
            _fixture.Wait.Until(_ => _page.Cropper.GetImageZoomRatio() < recoveredZoomedIn - 0.01m);

            IReadOnlyCollection<object> transformBeforeSecondRotate = _page.Cropper.GetImageTransform();
            _page.ClickButtonByTitle("Rotate Right");
            _page.Cropper.WaitForTransformChange(transformBeforeSecondRotate);
            AssertImageTransformFiniteAndNonZero();

            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_MultiSelection_PerSelectionOverrides_GlobalPrecedence_AndCombinedConflicts()
    {
        _page.RunWithDiagnostics(nameof(Demo_MultiSelection_PerSelectionOverrides_GlobalPrecedence_AndCombinedConflicts), () =>
        {
            // arrange: open Demo and enable multi-selection with 3 styled selections
            _page.Open();
            _page.SelectionCards.Enable();
            _page.SelectionCards.StartThreeStyledSelections();
            _page.SelectionCards.WaitForCardViewersBound(3);
            _page.Cropper.WaitForSelectionCount(3);

            // act 1: configure Card #0 with custom 1:1 + min/max width & height + Zoomable On;
            // configure Card #1 with custom Free + min/max aspect ratio; leave Card #2 inheriting Global
            ClickCardTestId(0, "selection-card-aspect-1-1");
            WaitForSelectionAspectRatioAt(0, 1.0);
            _page.SelectionCards.SetCardLimitInput(0, "selection-card-min-width", "80");
            _page.SelectionCards.SetCardLimitInput(0, "selection-card-max-width", "160");
            _page.SelectionCards.SetCardLimitInput(0, "selection-card-min-height", "80");
            _page.SelectionCards.SetCardLimitInput(0, "selection-card-max-height", "160");
            ClickCardTestId(0, "selection-card-zoomable-toggle");
            WaitForSelectionZoomableAt(0, true);

            ClickCardTestId(1, "selection-card-aspect-free");
            WaitForSelectionAspectRatioAt(1, null);
            _page.SelectionCards.SetCardLimitInput(1, "selection-card-min-aspect-ratio", "1.2");
            _page.SelectionCards.SetCardLimitInput(1, "selection-card-max-aspect-ratio", "2");

            // assert 1: Custom badge appears on Cards #0 and #1, not on Card #2
            Assert.True(CardHasTestId(0, "selection-card-custom-badge"), "Expected Custom badge on Selection #1.");
            Assert.True(CardHasTestId(1, "selection-card-custom-badge"), "Expected Custom badge on Selection #2.");
            Assert.False(CardHasTestId(2, "selection-card-custom-badge"), "Expected no Custom badge on Selection #3 (inherits Global).");

            // act 2: switch Global toolbar aspect ratio (4:3 -> 16:9) and verify precedence
            _page.ClickButtonByExactText("4:3");
            WaitForSelectionAspectRatioAt(2, 4.0 / 3.0);
            WaitForSelectionAspectRatioAt(0, 1.0);
            WaitForSelectionAspectRatioAt(1, null);

            _page.ClickButtonByExactText("16:9");
            WaitForSelectionAspectRatioAt(2, 16.0 / 9.0);
            WaitForSelectionAspectRatioAt(0, 1.0);
            WaitForSelectionAspectRatioAt(1, null);

            // act 3: combine global limits + VM3 + image zoom + per-card selection zoom + moves
            OpenLimitsInputsViaDataDialog();
            _page.Settings.SetInput("dimensions-min-width", "90");
            _page.Settings.SetInput("dimensions-max-width", "220");
            _page.ClickButtonByExactText("VM3");
            _page.ClickButtonByTitle("Zoom In");
            _page.ClickButtonByTitle("Zoom Out");

            _page.SelectionCards.OpenLayersTab();
            _page.SelectionCards.WaitForCardViewersBound(3);

            ClickCardTestId(0, "selection-card-zoom-in");
            ClickCardTestId(0, "selection-card-zoom-out");
            ClickCardTestId(1, "selection-card-zoomable-toggle");
            WaitForSelectionZoomableAt(1, true);
            ClickCardTestId(1, "selection-card-zoom-in");
            _page.SelectionCards.MoveCardRight(0);
            _page.SelectionCards.MoveCardRight(1);
            _page.SelectionCards.MoveCardRight(2);

            // assert 3: all 3 selections converge cleanly without oscillation or errors
            IReadOnlyList<SelectionSnapshot> converged = AssertSelectionsConvergedWithoutOscillation();
            Assert.Equal(3, converged.Count);
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must remain intact while zooming/moving overridden selections.");
            _page.AssertNoBlazorError();

            // act 4: reset Card #0 override and then reset all overrides
            ClickCardTestId(0, "selection-card-reset-override");
            WaitForSelectionAspectRatioAt(0, 16.0 / 9.0);
            WaitForSelectionZoomableAt(0, false);
            Assert.False(CardHasTestId(0, "selection-card-custom-badge"), "Expected Custom badge removed after per-card reset.");

            // act 5: remove Card #0 and verify Card #1's Custom Free override shifts cleanly to index 0
            ClickCardButtonByText(0, "Remove");
            _page.Cropper.WaitForSelectionCount(2);
            _page.SelectionCards.WaitForCardViewersBound(2);
            WaitForSelectionAspectRatioAt(0, null);
            Assert.True(CardHasTestId(0, "selection-card-custom-badge"), "Expected remaining overridden card to keep its Custom badge after index shift.");
            Assert.False(CardHasTestId(1, "selection-card-custom-badge"), "Expected non-overridden card to stay Global after index shift.");

            _page.ClickByTestId("reset-all-selection-overrides");
            WaitForAllSelectionsAspectRatio(16.0 / 9.0);
            Assert.False(CardHasTestId(0, "selection-card-custom-badge"), "Expected Custom badge removed after reset all overrides.");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void MultiSelectionExample_PerSelectionAspectRatioAndZoom_WorkCleanly()
    {
        _page.RunWithDiagnostics(nameof(MultiSelectionExample_PerSelectionAspectRatioAndZoom_WorkCleanly), () =>
        {
            // arrange
            _page.Open("/examples/multiselection");
            _fixture.WaitForElement(By.CssSelector("[data-testid='ms-aspect-1-1-0']"));
            _fixture.WaitForElement(By.CssSelector("[data-testid='ms-aspect-16-9-1']"));

            // act: set independent aspect ratios & zoom on selection #0 and selection #1
            _page.ClickByTestId("ms-aspect-1-1-0");
            _page.ClickByTestId("ms-aspect-16-9-1");
            WaitForAnyContainerSelectionAspectRatioAt(0, 1.0);
            WaitForAnyContainerSelectionAspectRatioAt(1, 16.0 / 9.0);

            _page.ClickByTestId("ms-zoom-in-0");
            _page.ClickByTestId("ms-zoom-out-1");
            _page.ClickByTestId("ms-aspect-free-0");
            WaitForAnyContainerSelectionAspectRatioAt(0, null);
            WaitForAnyContainerSelectionAspectRatioAt(1, 16.0 / 9.0);

            // assert
            bool valid = _fixture.ExecuteScript<bool>(
                "const list = Array.from(document.querySelectorAll('cropper-selection'));" +
                "return list.length >= 2 && list.every(s => Number.isFinite(s.width) && Number.isFinite(s.height) && s.width > 0 && s.height > 0);");
            Assert.True(valid, "Expected all selections on /examples/multiselection to keep finite positive dimensions.");

            // act 2: toggle global limits, per-selection zoomable, per-selection limit override, and reset
            _page.ClickByTestId("ms-global-limits-toggle");
            _page.ClickByTestId("ms-global-zoom-limits-toggle");
            _page.ClickByTestId("ms-zoomable-toggle-0");
            _page.ClickByTestId("ms-limits-toggle-1");
            _page.ClickByTestId("ms-reset-0");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_HardStopLimits_DragResizeAndZoom_GlobalAndPerSelection_NeverOvershootOrBlink()
    {
        _page.RunWithDiagnostics(nameof(Demo_HardStopLimits_DragResizeAndZoom_GlobalAndPerSelection_NeverOvershootOrBlink), () =>
        {
            // arrange: open Demo, switch to Free, open Limits inputs
            _page.Open();
            _page.Cropper.WaitForSelectionVisible();
            _page.ClickButtonByExactText("Free");
            WaitForAllSelectionsAspectRatio(null);

            OpenLimitsInputsViaDataDialog();
            _page.Settings.SetInput("dimensions-min-width", "120");
            _page.Settings.SetInput("dimensions-max-width", "220");
            _page.Settings.SetInput("dimensions-min-height", "90");
            _page.Settings.SetInput("dimensions-max-height", "180");
            WaitForGlobalSelectionLimits(minWidth: 120, maxWidth: 220, minHeight: 90, maxHeight: 180);

            // act 1: simulate multi-step resize drag pushing width far above maxWidth (220) and below minWidth (120)
            IDictionary<string, object> dimTrace = _fixture.ExecuteScript<IDictionary<string, object>>(
                "const sel = document.querySelector('.img-container cropper-selection');" +
                "const canvas = document.querySelector('.img-container cropper-canvas');" +
                "const widths = [];" +
                "for (const targetW of [180, 210, 260, 340, 420]) {" +
                "  sel.$change(sel.x, sel.y, targetW, sel.height);" +
                "  widths.push(sel.width);" +
                "}" +
                "const maxObserved = Math.max(...widths);" +
                "const shrinkWidths = [];" +
                "for (const targetW of [150, 120, 80, 30, 5]) {" +
                "  sel.$change(sel.x, sel.y, targetW, sel.height);" +
                "  shrinkWidths.push(sel.width);" +
                "}" +
                "const minObserved = Math.min(...shrinkWidths);" +
                "return { maxObserved, minObserved };");

            double maxObservedW = Convert.ToDouble(dimTrace["maxObserved"], CultureInfo.InvariantCulture);
            double minObservedW = Convert.ToDouble(dimTrace["minObserved"], CultureInfo.InvariantCulture);
            Assert.True(maxObservedW <= 221.0, $"Global maxWidth=220 must hard-stop synchronously without overshoot (maxObserved={maxObservedW:F2}).");
            Assert.True(minObservedW >= 119.0, $"Global minWidth=120 must hard-stop synchronously without undershoot (minObserved={minObservedW:F2}).");

            // act 2: clear dimension limits and verify instant hard-stop for Min/Max Aspect Ratio (1.0 - 2.0)
            ClearLimitsViaDataDialog();
            _page.SelectInspectorTab("inspector-tab-limits");
            _page.Settings.SetInput("aspect-min-ratio", "1");
            _page.Settings.SetInput("aspect-max-ratio", "2");
            WaitForGlobalSelectionLimits(minAspectRatio: 1, maxAspectRatio: 2);

            IDictionary<string, object> ratioTrace = _fixture.ExecuteScript<IDictionary<string, object>>(
                "const sel = document.querySelector('.img-container cropper-selection');" +
                "const ratios = [];" +
                "for (const [w, h] of [[280, 100], [360, 100], [80, 200], [50, 220]]) {" +
                "  sel.$change(sel.x, sel.y, w, h);" +
                "  ratios.push(sel.width / sel.height);" +
                "}" +
                "return { minRatio: Math.min(...ratios), maxRatio: Math.max(...ratios) };");

            double minObservedRatio = Convert.ToDouble(ratioTrace["minRatio"], CultureInfo.InvariantCulture);
            double maxObservedRatio = Convert.ToDouble(ratioTrace["maxRatio"], CultureInfo.InvariantCulture);
            Assert.True(minObservedRatio >= 0.98, $"Global minAspectRatio=1 must hard-stop synchronously (minObserved={minObservedRatio:F3}).");
            Assert.True(maxObservedRatio <= 2.02, $"Global maxAspectRatio=2 must hard-stop synchronously (maxObserved={maxObservedRatio:F3}).");

            // act 3: multi-selection per-card override hard-stop vs global limit inheritance
            ClearLimitsViaDataDialog();
            _page.SelectionCards.Enable();
            _page.SelectionCards.StartThreeStyledSelections();
            _page.SelectionCards.WaitForCardViewersBound(3);
            _page.Cropper.WaitForSelectionCount(3);

            OpenLimitsInputsViaDataDialog();
            _page.Settings.SetInput("dimensions-max-width", "240");
            _page.SelectionCards.OpenLayersTab();
            _page.SelectionCards.WaitForCardViewersBound(3);
            _page.SelectionCards.SetCardLimitInput(0, "selection-card-min-width", "90");
            _page.SelectionCards.SetCardLimitInput(0, "selection-card-max-width", "140");
            WaitForGlobalSelectionLimits(maxWidth: 240);
            WaitForSelectionIndexLimits(0, minWidth: 90, maxWidth: 140);

            IDictionary<string, object> multiTrace = _fixture.ExecuteScript<IDictionary<string, object>>(
                "const sels = Array.from(document.querySelectorAll('.img-container cropper-selection'));" +
                "sels[0].$change(sels[0].x, sels[0].y, 320, sels[0].height);" +
                "const card0MaxW = sels[0].width;" +
                "sels[0].$change(sels[0].x, sels[0].y, 30, sels[0].height);" +
                "const card0MinW = sels[0].width;" +
                "sels[2].$change(sels[2].x, sels[2].y, 320, sels[2].height);" +
                "const card2MaxW = sels[2].width;" +
                "return { card0MaxW, card0MinW, card2MaxW };");

            double card0MaxW = Convert.ToDouble(multiTrace["card0MaxW"], CultureInfo.InvariantCulture);
            double card0MinW = Convert.ToDouble(multiTrace["card0MinW"], CultureInfo.InvariantCulture);
            double card2MaxW = Convert.ToDouble(multiTrace["card2MaxW"], CultureInfo.InvariantCulture);
            Assert.True(card0MaxW <= 141.0, $"Card #0 maxWidth=140 override must hard-stop synchronously (got {card0MaxW:F2}).");
            Assert.True(card0MinW >= 89.0, $"Card #0 minWidth=90 override must hard-stop synchronously (got {card0MinW:F2}).");
            Assert.True(card2MaxW <= 241.0, $"Card #2 inheriting global maxWidth=240 must hard-stop synchronously (got {card2MaxW:F2}).");

            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void DocsExamples_MinMaxDimensionsAndAspectRatio_EnforceInstantHardStop()
    {
        _page.RunWithDiagnostics(nameof(DocsExamples_MinMaxDimensionsAndAspectRatio_EnforceInstantHardStop), () =>
        {
            // arrange & act 1: /examples/dimensions MinMaxDimensionsExample (160..360 x 120..280)
            _page.Open("/examples/dimensions");
            _fixture.WaitForElement(By.CssSelector("[data-testid='dimensions-min-max-example'] cropper-selection"));
            WaitForBrowserSettle(200);

            IDictionary<string, object> dimsResult = _fixture.ExecuteScript<IDictionary<string, object>>(
                "const sel = document.querySelector('[data-testid=\"dimensions-min-max-example\"] cropper-selection');" +
                "sel.$change(sel.x, sel.y, 500, 380);" +
                "const maxW = sel.width; const maxH = sel.height;" +
                "sel.$change(sel.x, sel.y, 40, 40);" +
                "const minW = sel.width; const minH = sel.height;" +
                "return { maxW, maxH, minW, minH };");

            Assert.True(Convert.ToDouble(dimsResult["maxW"], CultureInfo.InvariantCulture) <= 361.0);
            Assert.True(Convert.ToDouble(dimsResult["maxH"], CultureInfo.InvariantCulture) <= 281.0);
            Assert.True(Convert.ToDouble(dimsResult["minW"], CultureInfo.InvariantCulture) >= 159.0);
            Assert.True(Convert.ToDouble(dimsResult["minH"], CultureInfo.InvariantCulture) >= 119.0);
            _page.AssertNoBlazorError();

            // arrange & act 2: /examples/aspectratio MinMaxAspectRatioExample (ratio 1.0..2.0)
            _page.Open("/examples/aspectratio");
            _fixture.WaitForElement(By.CssSelector("[data-testid='aspect-min-max-example'] cropper-selection"));
            WaitForBrowserSettle(200);

            IDictionary<string, object> aspectResult = _fixture.ExecuteScript<IDictionary<string, object>>(
                "const sel = document.querySelector('[data-testid=\"aspect-min-max-example\"] cropper-selection');" +
                "sel.$change(sel.x, sel.y, 350, 100);" +
                "const highRatio = sel.width / sel.height;" +
                "sel.$change(sel.x, sel.y, 80, 220);" +
                "const lowRatio = sel.width / sel.height;" +
                "return { highRatio, lowRatio };");

            Assert.True(Convert.ToDouble(aspectResult["highRatio"], CultureInfo.InvariantCulture) <= 2.02);
            Assert.True(Convert.ToDouble(aspectResult["lowRatio"], CultureInfo.InvariantCulture) >= 0.98);
            _page.AssertNoBlazorError();
        });
    }

    private void ClickCardTestId(int cardIndex, string testId)
    {
        IWebElement button = _fixture.Wait.Until(_ => _fixture.ExecuteScript<IWebElement?>(
            "const cards = document.querySelectorAll('[data-testid=\"selection-card\"]');" +
            "return cards[arguments[0]]?.querySelector(`[data-testid=\"${arguments[1]}\"]`) ?? null;",
            cardIndex,
            testId))!;
        _page.ClickElement(button);
    }

    private void ClickCardButtonByText(int cardIndex, string buttonText)
    {
        IWebElement button = _fixture.Wait.Until(_ => _fixture.ExecuteScript<IWebElement?>(
            "const cards = document.querySelectorAll('[data-testid=\"selection-card\"]');" +
            "const card = cards[arguments[0]];" +
            "if (!card) return null;" +
            "return Array.from(card.querySelectorAll('button')).find(b => (b.textContent ?? '').trim() === arguments[1]) ?? null;",
            cardIndex,
            buttonText))!;
        _page.ClickElement(button);
    }

    private bool CardHasTestId(int cardIndex, string testId)
    {
        return _fixture.ExecuteScript<bool>(
            "const cards = document.querySelectorAll('[data-testid=\"selection-card\"]');" +
            "return Boolean(cards[arguments[0]]?.querySelector(`[data-testid=\"${arguments[1]}\"]`));",
            cardIndex,
            testId);
    }

    private void WaitForSelectionAspectRatioAt(int index, double? expectedRatio)
    {
        bool expectFree = expectedRatio is null;
        double ratioValue = expectedRatio ?? 0.0;

        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const s = Array.from(document.querySelectorAll('.img-container cropper-selection'))[arguments[0]];" +
            "if (!s) return false;" +
            "return arguments[1]" +
            "  ? (!Number.isFinite(s.aspectRatio) || s.aspectRatio <= 0)" +
            "  : Number.isFinite(s.aspectRatio) && Math.abs(s.aspectRatio - arguments[2]) <= arguments[3];",
            index,
            expectFree,
            ratioValue,
            AspectRatioTolerance));
    }

    private void WaitForAnyContainerSelectionAspectRatioAt(int index, double? expectedRatio)
    {
        bool expectFree = expectedRatio is null;
        double ratioValue = expectedRatio ?? 0.0;

        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const s = Array.from(document.querySelectorAll('cropper-selection'))[arguments[0]];" +
            "if (!s) return false;" +
            "return arguments[1]" +
            "  ? (!Number.isFinite(s.aspectRatio) || s.aspectRatio <= 0)" +
            "  : Number.isFinite(s.aspectRatio) && Math.abs(s.aspectRatio - arguments[2]) <= arguments[3];",
            index,
            expectFree,
            ratioValue,
            AspectRatioTolerance));
    }

    private void WaitForSelectionZoomableAt(int index, bool expectedZoomable)
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const s = Array.from(document.querySelectorAll('.img-container cropper-selection'))[arguments[0]];" +
            "return Boolean(s) && Boolean(s.zoomable) === arguments[1];",
            index,
            expectedZoomable));
    }

    private void OpenLimitsInputsViaDataDialog()
    {
        _page.OpenStudioDialogFromFooter("footer-dialog-data");
        _page.ClickButtonByText("Focus Limits & Data Tab");
        _page.CloseStudioDialogIfOpen();
        _fixture.WaitForClickable(By.CssSelector("input[data-testid='dimensions-min-width']"));
    }

    private void ClearLimitsViaDataDialog()
    {
        _page.OpenStudioDialogFromFooter("footer-dialog-data");
        _page.ClickByTestId("preset-limits-clear");
        _page.CloseStudioDialog();
        WaitForBrowserSettle(150);
    }

    private void WaitForAllSelectionsAspectRatio(double? expectedRatio)
    {
        bool expectFree = expectedRatio is null;
        double ratioValue = expectedRatio ?? 0.0;

        try
        {
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const list = Array.from(document.querySelectorAll('.img-container cropper-selection'));" +
                "if (list.length === 0) return false;" +
                "const expectFree = arguments[0];" +
                "const expected = arguments[1];" +
                "const tolerance = arguments[2];" +
                "return list.every(s => expectFree" +
                "  ? (!Number.isFinite(s.aspectRatio) || s.aspectRatio <= 0)" +
                "  : Number.isFinite(s.aspectRatio) && Math.abs(s.aspectRatio - expected) <= tolerance);",
                expectFree,
                ratioValue,
                AspectRatioTolerance));
        }
        catch (WebDriverTimeoutException ex)
        {
            string actual = _fixture.ExecuteScript<string>(
                "return JSON.stringify({ url: window.location.href, allSel: document.querySelectorAll('cropper-selection').length, containerSel: Array.from(document.querySelectorAll('.img-container cropper-selection')).map(s => ({ aspectRatio: String(s.aspectRatio), attr: s.getAttribute('aspect-ratio'), w: s.width, h: s.height })), bodyHead: (document.body?.innerText ?? '').slice(0, 200) });") ?? "{}";
            string logs = string.Join(" | ", _fixture.Driver.Manage().Logs.GetLog(LogType.Browser).Select(l => $"[{l.Level}] {l.Message}"));
            throw new WebDriverTimeoutException($"Timed out waiting for aspectRatio={(expectFree ? "Free" : ratioValue.ToString("F4", CultureInfo.InvariantCulture))}. Actual: {actual}. Logs: {logs}", ex);
        }
    }

    private IReadOnlyList<SelectionSnapshot> GetSelectionSnapshots()
    {
        IReadOnlyCollection<object> rawList = _fixture.ExecuteScript<IReadOnlyCollection<object>>(
            "return Array.from(document.querySelectorAll('.img-container cropper-selection')).map(s => ({" +
            "  x: Number.isFinite(s.x) ? s.x : 0," +
            "  y: Number.isFinite(s.y) ? s.y : 0," +
            "  width: Number.isFinite(s.width) ? s.width : 0," +
            "  height: Number.isFinite(s.height) ? s.height : 0," +
            "  aspectRatio: Number.isFinite(s.aspectRatio) && s.aspectRatio > 0 ? s.aspectRatio : null," +
            "  isAspectRatioFree: !Number.isFinite(s.aspectRatio) || s.aspectRatio <= 0," +
            "  isFiniteGeometry: Number.isFinite(s.x) && Number.isFinite(s.y) && Number.isFinite(s.width) && Number.isFinite(s.height)," +
            "  hidden: Boolean(s.hidden)" +
            "}));");

        List<SelectionSnapshot> snapshots = new(rawList.Count);
        foreach (object item in rawList)
        {
            IDictionary<string, object> dict = (IDictionary<string, object>)item;
            snapshots.Add(ParseSelectionSnapshot(dict));
        }

        return snapshots;
    }

    private static SelectionSnapshot ParseSelectionSnapshot(IDictionary<string, object> dict)
    {
        double? aspectRatio = dict["aspectRatio"] is null
            ? null
            : Convert.ToDouble(dict["aspectRatio"], CultureInfo.InvariantCulture);

        return new SelectionSnapshot(
            Convert.ToDouble(dict["x"], CultureInfo.InvariantCulture),
            Convert.ToDouble(dict["y"], CultureInfo.InvariantCulture),
            Convert.ToDouble(dict["width"], CultureInfo.InvariantCulture),
            Convert.ToDouble(dict["height"], CultureInfo.InvariantCulture),
            aspectRatio,
            Convert.ToBoolean(dict["isAspectRatioFree"], CultureInfo.InvariantCulture),
            Convert.ToBoolean(dict["isFiniteGeometry"], CultureInfo.InvariantCulture),
            Convert.ToBoolean(dict["hidden"], CultureInfo.InvariantCulture));
    }

    private void AssertEverySelectionConsistentAndNonStale(int expectedCount, double? forbiddenRatio = null)
    {
        IReadOnlyList<SelectionSnapshot> snapshots = GetSelectionSnapshots();
        Assert.Equal(expectedCount, snapshots.Count);

        for (int index = 0; index < snapshots.Count; index++)
        {
            SelectionSnapshot sel = snapshots[index];
            Assert.False(sel.Hidden, $"Selection #{index} must not be hidden.");
            Assert.True(
                sel.IsFiniteGeometry && sel.Width > 0 && sel.Height > 0,
                $"Selection #{index} must have finite positive geometry, got {sel.Width}x{sel.Height}.");

            if (sel.AspectRatio is double ratio && ratio > 0)
            {
                double expectedWidthForHeight = sel.Height * ratio;
                Assert.True(
                    Math.Abs(sel.Width - expectedWidthForHeight) <= RenderedAspectPixelTolerance,
                    $"Selection #{index} rendered {sel.Width:F2}x{sel.Height:F2} does not match its aspectRatio property {ratio:F4}.");

                if (forbiddenRatio is double forbidden)
                {
                    Assert.True(
                        Math.Abs(ratio - forbidden) > 0.05,
                        $"Selection #{index} inherited stale/corrupted aspectRatio {ratio:F4} (forbidden: {forbidden:F4}).");
                }
            }
            else
            {
                Assert.True(sel.IsAspectRatioFree, $"Selection #{index} without positive finite aspectRatio must be NaN (Free).");
            }
        }
    }

    private (SelectionSnapshot Before, SelectionSnapshot After) MoveSelectionAndWaitForSettle(int index, double offsetX, double offsetY)
    {
        IDictionary<string, object>? result = _fixture.ExecuteAsyncScript<IDictionary<string, object>?>(
            "const index = arguments[0];" +
            "const offsetX = arguments[1];" +
            "const offsetY = arguments[2];" +
            "const done = arguments[arguments.length - 1];" +
            "const canvas = document.querySelector('cropper-canvas');" +
            "const selections = Array.from(document.querySelectorAll('.img-container cropper-selection'));" +
            "const sel = selections[index];" +
            "const snap = (s) => ({" +
            "  x: Number.isFinite(s.x) ? s.x : 0," +
            "  y: Number.isFinite(s.y) ? s.y : 0," +
            "  width: Number.isFinite(s.width) ? s.width : 0," +
            "  height: Number.isFinite(s.height) ? s.height : 0," +
            "  aspectRatio: Number.isFinite(s.aspectRatio) && s.aspectRatio > 0 ? s.aspectRatio : null," +
            "  isAspectRatioFree: !Number.isFinite(s.aspectRatio) || s.aspectRatio <= 0," +
            "  isFiniteGeometry: Number.isFinite(s.x) && Number.isFinite(s.y) && Number.isFinite(s.width) && Number.isFinite(s.height)," +
            "  hidden: Boolean(s.hidden)" +
            "});" +
            "if (!canvas || !sel) { done(null); return; }" +
            "const before = snap(sel);" +
            "let dx = (sel.x + sel.width + offsetX > canvas.clientWidth - 4) ? -Math.abs(offsetX) : offsetX;" +
            "if (dx < 0 && sel.x + dx < 4) dx = Math.max(-sel.x + 4, 0);" +
            "let dy = (sel.y + sel.height + offsetY > canvas.clientHeight - 4) ? -Math.abs(offsetY) : offsetY;" +
            "if (dy < 0 && sel.y + dy < 4) dy = Math.max(-sel.y + 4, 0);" +
            "sel.$move(dx, dy);" +
            "canvas.dispatchEvent(new CustomEvent('actionmove', { bubbles: true, cancelable: true, detail: { action: 'move' } }));" +
            "canvas.dispatchEvent(new CustomEvent('actionend', { bubbles: true, cancelable: true, detail: { action: 'move' } }));" +
            "requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(() => done({ before, after: snap(sel) }), 150)));",
            index,
            offsetX,
            offsetY);

        Assert.NotNull(result);
        return (
            ParseSelectionSnapshot((IDictionary<string, object>)result["before"]),
            ParseSelectionSnapshot((IDictionary<string, object>)result["after"]));
    }

    private void AssertSelectionMoveDoesNotSnap(int index, double offsetX, double offsetY)
    {
        (SelectionSnapshot before, SelectionSnapshot after) = MoveSelectionAndWaitForSettle(index, offsetX, offsetY);

        Assert.True(
            after.IsFiniteGeometry && after.Width > 0 && after.Height > 0,
            $"Selection #{index} became invalid after move: {after.Width:F2}x{after.Height:F2}.");
        Assert.True(
            Math.Abs(after.Width - before.Width) <= MoveSnapTolerancePx,
            $"Selection #{index} width snapped on move from {before.Width:F2} to {after.Width:F2}.");
        Assert.True(
            Math.Abs(after.Height - before.Height) <= MoveSnapTolerancePx,
            $"Selection #{index} height snapped on move from {before.Height:F2} to {after.Height:F2}.");
    }

    private void ResizeSelectionAndWaitForSettle(int index, string action, double offsetX, double offsetY)
    {
        _fixture.ExecuteAsyncScript<bool>(
            "const index = arguments[0];" +
            "const action = arguments[1];" +
            "const offsetX = arguments[2];" +
            "const offsetY = arguments[3];" +
            "const done = arguments[arguments.length - 1];" +
            "const canvas = document.querySelector('cropper-canvas');" +
            "const sel = Array.from(document.querySelectorAll('.img-container cropper-selection'))[index];" +
            "if (canvas && sel) {" +
            "  sel.$resize(action, offsetX, offsetY);" +
            "  canvas.dispatchEvent(new CustomEvent('actionmove', { bubbles: true, cancelable: true, detail: { action } }));" +
            "  canvas.dispatchEvent(new CustomEvent('actionend', { bubbles: true, cancelable: true, detail: { action } }));" +
            "}" +
            "requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(() => done(true), 150)));",
            index,
            action,
            offsetX,
            offsetY);
    }

    private void WaitForBrowserSettle(int delayMs = 200)
    {
        _fixture.ExecuteAsyncScript<bool>(
            "const delayMs = arguments[0];" +
            "const done = arguments[arguments.length - 1];" +
            "requestAnimationFrame(() => requestAnimationFrame(() => setTimeout(() => done(true), delayMs)));",
            delayMs);
    }

    private IReadOnlyList<SelectionSnapshot> AssertSelectionsConvergedWithoutOscillation(int settleDelayMs = 220)
    {
        WaitForBrowserSettle(120);
        IReadOnlyList<SelectionSnapshot> first = GetSelectionSnapshots();
        Assert.True(first.Count > 0, "Expected at least one <cropper-selection>.");

        WaitForBrowserSettle(settleDelayMs);
        IReadOnlyList<SelectionSnapshot> second = GetSelectionSnapshots();
        Assert.Equal(first.Count, second.Count);

        for (int index = 0; index < second.Count; index++)
        {
            SelectionSnapshot a = first[index];
            SelectionSnapshot b = second[index];
            Assert.True(
                b.IsFiniteGeometry && b.Width > 0 && b.Height > 0,
                $"Selection #{index} must remain finite and positive after settling, got {b.Width:F2}x{b.Height:F2}.");
            Assert.True(
                Math.Abs(b.X - a.X) <= ConvergenceTolerancePx
                    && Math.Abs(b.Y - a.Y) <= ConvergenceTolerancePx
                    && Math.Abs(b.Width - a.Width) <= ConvergenceTolerancePx
                    && Math.Abs(b.Height - a.Height) <= ConvergenceTolerancePx,
                $"Selection #{index} oscillated between ({a.X:F1},{a.Y:F1},{a.Width:F1}x{a.Height:F1}) and ({b.X:F1},{b.Y:F1},{b.Width:F1}x{b.Height:F1}).");
        }

        return second;
    }

    private void WaitForImageReady()
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const img = document.querySelector('cropper-image');" +
            "if (!img || img.$isReady === false || typeof img.$getTransform !== 'function') return false;" +
            "const t = img.$getTransform();" +
            "return Array.isArray(t) && t.length === 6 && t.every(Number.isFinite) && Math.hypot(t[0], t[1]) > 0;"));
    }

    private void WaitForGlobalSelectionLimits(
        double? minWidth = null,
        double? maxWidth = null,
        double? minHeight = null,
        double? maxHeight = null,
        double? minAspectRatio = null,
        double? maxAspectRatio = null)
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const limitsMap = window.cropper?.state?.selectionLimits;" +
            "if (!limitsMap || limitsMap.size === 0) return false;" +
            "const expected = arguments[0];" +
            "const matches = (actual, exp) => exp === null || (typeof actual === 'number' && Math.abs(actual - exp) <= 0.01);" +
            "for (const limits of limitsMap.values()) {" +
            "  if (matches(limits?.minWidth, expected.minWidth)" +
            "    && matches(limits?.maxWidth, expected.maxWidth)" +
            "    && matches(limits?.minHeight, expected.minHeight)" +
            "    && matches(limits?.maxHeight, expected.maxHeight)" +
            "    && matches(limits?.minAspectRatio, expected.minAspectRatio)" +
            "    && matches(limits?.maxAspectRatio, expected.maxAspectRatio)) {" +
            "    return true;" +
            "  }" +
            "}" +
            "return false;",
            new Dictionary<string, object?>
            {
                ["minWidth"] = minWidth,
                ["maxWidth"] = maxWidth,
                ["minHeight"] = minHeight,
                ["maxHeight"] = maxHeight,
                ["minAspectRatio"] = minAspectRatio,
                ["maxAspectRatio"] = maxAspectRatio
            }));
    }

    private void WaitForSelectionIndexLimits(
        int selectionIndex,
        double? minWidth = null,
        double? maxWidth = null,
        double? minHeight = null,
        double? maxHeight = null,
        double? minAspectRatio = null,
        double? maxAspectRatio = null)
    {
        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "const indexMaps = window.cropper?.state?.selectionIndexLimits;" +
            "if (!indexMaps || indexMaps.size === 0) return false;" +
            "const index = arguments[0];" +
            "const expected = arguments[1];" +
            "const matches = (actual, exp) => exp === null || (typeof actual === 'number' && Math.abs(actual - exp) <= 0.01);" +
            "for (const perIndexMap of indexMaps.values()) {" +
            "  const limits = perIndexMap?.get(index);" +
            "  if (limits" +
            "    && matches(limits.minWidth, expected.minWidth)" +
            "    && matches(limits.maxWidth, expected.maxWidth)" +
            "    && matches(limits.minHeight, expected.minHeight)" +
            "    && matches(limits.maxHeight, expected.maxHeight)" +
            "    && matches(limits.minAspectRatio, expected.minAspectRatio)" +
            "    && matches(limits.maxAspectRatio, expected.maxAspectRatio)) {" +
            "    return true;" +
            "  }" +
            "}" +
            "return false;",
            selectionIndex,
            new Dictionary<string, object?>
            {
                ["minWidth"] = minWidth,
                ["maxWidth"] = maxWidth,
                ["minHeight"] = minHeight,
                ["maxHeight"] = maxHeight,
                ["minAspectRatio"] = minAspectRatio,
                ["maxAspectRatio"] = maxAspectRatio
            }));
    }

    private void AssertImageTransformFiniteAndNonZero()
    {
        bool valid = _fixture.ExecuteScript<bool>(
            "const img = document.querySelector('cropper-image');" +
            "if (!img || typeof img.$getTransform !== 'function') return false;" +
            "const t = img.$getTransform();" +
            "return Array.isArray(t) && t.length === 6 && t.every(Number.isFinite) && Math.hypot(t[0], t[1]) > 0;");
        Assert.True(valid, "Expected <cropper-image> transform matrix to be finite with non-zero scale.");
    }

    private void ExpandDialogSection(string headingText, string expectedChildTestId)
    {
        IWebElement header = _fixture.Wait.Until(_ =>
        {
            return _fixture.ExecuteScript<IWebElement?>(
                "const heading = arguments[0];" +
                "const panels = Array.from(document.querySelectorAll('.mud-dialog:not(.mud-dialog-closed) .mud-expand-panel'));" +
                "const match = panels.find(p => (p.querySelector('.mud-expand-panel-header')?.textContent ?? '').includes(heading));" +
                "if (!match) return null;" +
                "if (match.classList.contains('mud-panel-expanded')) return match;" +
                "return match.querySelector('.mud-expand-panel-header');",
                headingText);
        })!;

        bool alreadyExpanded = _fixture.ExecuteScript<bool>(
            "return arguments[0].classList.contains('mud-panel-expanded');",
            header);

        if (!alreadyExpanded)
        {
            _page.ClickElement(header);
        }

        _fixture.WaitForElement(By.CssSelector($"[data-testid='{expectedChildTestId}']"));
    }

    private void SelectMudSelectOption(string testId, string optionText)
    {
        IWebElement trigger = _fixture.Wait.Until(driver =>
        {
            IWebElement? marker = driver.FindElements(By.CssSelector($"[data-testid='{testId}']")).FirstOrDefault();
            if (marker is null)
            {
                return null;
            }

            IWebElement? slot = _fixture.ExecuteScript<IWebElement?>(
                "const el = arguments[0];" +
                "const select = el.closest('.mud-select') ?? el;" +
                "return select.querySelector('.mud-input-slot') ?? select.querySelector('.mud-select-input') ?? select;",
                marker);
            return slot is { Displayed: true } ? slot : null;
        })!;

        _page.ClickElement(trigger);

        IWebElement option = _fixture.Wait.Until(driver =>
            driver.FindElements(By.CssSelector(".mud-popover-open .mud-list-item"))
                .FirstOrDefault(item => item.Displayed && string.Equals(item.Text.Trim(), optionText, StringComparison.OrdinalIgnoreCase)))!;

        _page.ClickElement(option);

        _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
            "return document.querySelectorAll('.mud-popover-open .mud-list-item').length === 0;"));
        WaitForImageReady();
    }

    [Fact]
    public void Demo_ScreenResize_WithViewModesGlobalAndPerSelectionOverrides_AndReset_RemainsConsistent()
    {
        _page.RunWithDiagnostics(nameof(Demo_ScreenResize_WithViewModesGlobalAndPerSelectionOverrides_AndReset_RemainsConsistent), () =>
        {
            // arrange: open Demo, enable 3 multi-selections, configure global limits + per-figure local overrides
            _page.Open();
            _page.ClickButtonByExactText("16:9");
            _page.SelectionCards.Enable();
            _page.SelectionCards.StartThreeStyledSelections();
            _page.SelectionCards.WaitForCardViewersBound(3);

            OpenLimitsInputsViaDataDialog();
            _page.Settings.SetInput("dimensions-min-width", "70");
            _page.Settings.SetInput("dimensions-max-width", "240");
            _page.Settings.SetInput("zoom-min-ratio", "0.4");
            _page.Settings.SetInput("zoom-max-ratio", "2.0");

            _page.SelectionCards.OpenLayersTab();
            ClickCardTestId(0, "selection-card-aspect-1-1");
            ClickCardTestId(0, "selection-card-zoomable-toggle");
            WaitForSelectionAspectRatioAt(0, 1.0);
            WaitForSelectionZoomableAt(0, true);

            ClickCardTestId(1, "selection-card-aspect-free");
            WaitForSelectionAspectRatioAt(1, null);
            WaitForSelectionAspectRatioAt(2, 16.0 / 9.0);

            // act & assert 1: VM1 + viewport shrink -> restore preserves all 3 figures, overrides, and image bounds
            _page.ClickButtonByExactText("VM1");
            _page.SelectionCards.WaitForCardViewersBound(3);
            using (_page.WithViewport(760, 820))
            {
                WaitForBrowserSettle(200);
                IReadOnlyList<SelectionSnapshot> vm1Shrunk = AssertSelectionsConvergedWithoutOscillation();
                Assert.Equal(3, vm1Shrunk.Count);
                Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM1 must keep selections inside image bounds after viewport shrink.");
                WaitForSelectionAspectRatioAt(0, 1.0);
                WaitForSelectionAspectRatioAt(1, null);
                WaitForSelectionAspectRatioAt(2, 16.0 / 9.0);
            }

            // act & assert 2: VM2 + viewport shrink preserves contain fit, image bounds, and overrides
            _page.ClickButtonByExactText("VM2");
            _page.SelectionCards.WaitForCardViewersBound(3);
            using (_page.WithViewport(640, 820))
            {
                WaitForBrowserSettle(200);
                Assert.True(_page.Cropper.DoesImageMeetContainFit(), "VM2 must preserve contain fit after viewport shrink.");
                Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM2 must keep selections inside image bounds after viewport shrink.");
                WaitForSelectionAspectRatioAt(0, 1.0);
                WaitForSelectionAspectRatioAt(2, 16.0 / 9.0);
            }

            // act & assert 3: VM3 + zoom in + Reset must recover cleanly (Reset must not be blocked by RestrictSelectionToImage)
            _page.ClickButtonByExactText("VM3");
            _page.SelectionCards.WaitForCardViewersBound(3);
            _page.ClickButtonByTitle("Zoom In");
            _page.ClickButtonByTitle("Zoom In");
            using (_page.WithViewport(760, 820))
            {
                WaitForBrowserSettle(200);
                Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must cover canvas after viewport shrink.");
                Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM3 must keep selections inside bounds after viewport shrink.");
            }

            _page.ClickButtonByTitle("Reset");
            WaitForBrowserSettle(150);
            AssertImageTransformFiniteAndNonZero();
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must stay valid after Reset.");
            Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM3 selection must remain inside image/canvas bounds after Reset.");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Demo_AtomicReset_UnderMinFitMaxFit_AndFullWorkspaceReset_WorksCleanly()
    {
        _page.RunWithDiagnostics(nameof(Demo_AtomicReset_UnderMinFitMaxFit_AndFullWorkspaceReset_WorksCleanly), () =>
        {
            // arrange: open Demo and activate VM3 (minFit="cover", maxInset="0", RestrictSelectionToImage=true)
            _page.DrainBrowserLogs();
            _page.Open();
            _page.Cropper.WaitForSelectionVisible();
            string initialImageSrc = _page.GetCropperImageSrc();

            _page.ClickButtonByExactText("VM3");
            WaitForImageReady();
            Assert.Equal("cover", _page.Cropper.GetProperty<string>("cropper-image", "minFit"));
            Assert.Equal("0", _page.Cropper.GetProperty<string>("cropper-image", "maxInset"));
            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must cover canvas on activation.");

            decimal initialCoverScale = _page.Cropper.GetImageZoomRatio();

            // act 1: rotate +45° and zoom in twice under VM3
            _page.ClickButtonByTitle("Rotate Right");
            _page.ClickButtonByTitle("Zoom In");
            _page.ClickButtonByTitle("Zoom In");

            _fixture.Wait.Until(_ =>
            {
                double[] transform = ReadImageTransformDoubles();
                bool rotated = Math.Abs(transform[1]) > 0.05 || Math.Abs(transform[2]) > 0.05;
                bool zoomed = _page.Cropper.GetImageZoomRatio() > initialCoverScale + 0.05m;
                return rotated && zoomed;
            });

            // act 2: click Reset and assert atomic reset restores ~0° rotation and initial cover fit scale
            _page.ClickButtonByTitle("Reset");
            _fixture.Wait.Until(_ =>
            {
                double[] transform = ReadImageTransformDoubles();
                decimal scale = _page.Cropper.GetImageZoomRatio();
                return Math.Abs(transform[1]) <= 0.02
                    && Math.Abs(transform[2]) <= 0.02
                    && Math.Abs(scale - initialCoverScale) <= 0.05m;
            });

            Assert.True(_page.Cropper.DoesImageCoverCanvas(), "VM3 must still cover canvas after atomic Reset.");
            Assert.True(_page.Cropper.IsSelectionWithinImageBounds(), "VM3 selection must stay inside image bounds after atomic Reset.");

            // act 3: exercise custom-elements-reset button
            _page.Cropper.ScrollToCustomElementsPanel();
            _page.ClickByTestId("custom-elements-reset");
            WaitForImageReady();
            _page.AssertNoBlazorError();

            // act 4: swap to a related thumbnail image in Preview tab
            _page.SelectInspectorTab("inspector-tab-preview");
            string targetRelatedSrc = _fixture.Wait.Until(_ => _fixture.ExecuteScript<string?>(
                "const current = (arguments[0] ?? '').toLowerCase();" +
                "const buttons = Array.from(document.querySelectorAll('[data-testid=\"related-image-button\"]'));" +
                "const match = buttons.find(btn => {" +
                "  const src = (btn.querySelector('img')?.getAttribute('src') ?? '').toLowerCase();" +
                "  return src.length > 0 && !current.endsWith(src);" +
                "});" +
                "if (!match) return null;" +
                "const nextSrc = match.querySelector('img').getAttribute('src');" +
                "match.scrollIntoView({ block: 'center', inline: 'center' });" +
                "match.click();" +
                "return nextSrc;",
                initialImageSrc))!;

            _fixture.Wait.Until(_ => _page.GetCropperImageSrc().EndsWith(targetRelatedSrc, StringComparison.OrdinalIgnoreCase));
            WaitForImageReady();

            // act 5: click full workspace reset button ("Reset entire studio workspace")
            IWebElement fullResetButton = _fixture.WaitForClickable(By.CssSelector("button[aria-label='Reset demo']"));
            _page.ClickElement(fullResetButton);

            // ResetAllDemoState resets options/ViewMode (back to VM0: minFit = "") and reinitializes with the active image
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const img = document.querySelector('cropper-image');" +
                "return !!img && String(img.minFit ?? '') === '';"));
            WaitForImageReady();
            _page.Cropper.WaitForSelectionVisible();

            _page.AssertNoBlazorError();
            _fixture.AssertNoBrowserConsoleErrors();
        });
    }

    private double[] ReadImageTransformDoubles()
    {
        IReadOnlyCollection<object> raw = _page.Cropper.GetImageTransform();
        return raw.Select(value => Convert.ToDouble(value, CultureInfo.InvariantCulture)).ToArray();
    }

    private sealed record SelectionSnapshot(
        double X,
        double Y,
        double Width,
        double Height,
        double? AspectRatio,
        bool IsAspectRatioFree,
        bool IsFiniteGeometry,
        bool Hidden);
}
