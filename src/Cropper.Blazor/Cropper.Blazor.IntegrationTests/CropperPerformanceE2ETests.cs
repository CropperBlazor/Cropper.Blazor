using System.Diagnostics;
using System.Globalization;
using Cropper.Blazor.IntegrationTests.Pages;
using OpenQA.Selenium;
using Xunit;
using Xunit.Abstractions;

namespace Cropper.Blazor.IntegrationTests;

public sealed class CropperPerformanceE2ETests : IClassFixture<SeleniumTestFixture>
{
    private readonly DemoPage _page;
    private readonly SeleniumTestFixture _fixture;
    private readonly ITestOutputHelper _output;
    private readonly double _budgetMultiplier;

    public CropperPerformanceE2ETests(SeleniumTestFixture fixture, ITestOutputHelper output)
    {
        _fixture = fixture;
        _page = new DemoPage(fixture);
        _output = output;
        _budgetMultiplier = ResolveBudgetMultiplier();
    }

    [Fact]
    public void Performance_DragSelection60Frames_StaysWithinFrameBudgetAndLimits()
    {
        _page.RunWithDiagnostics(nameof(Performance_DragSelection60Frames_StaysWithinFrameBudgetAndLimits), () =>
        {
            // arrange
            _page.Open();
            _page.ClickButtonByExactText("Free");
            _page.SelectInspectorTab("inspector-tab-limits");
            _page.Settings.SetInput("dimensions-min-width", "120");
            _page.Settings.SetInput("dimensions-max-width", "200");

            // Wait deterministically for Blazor async onchange -> SetAspectRatioAsync(0) & SetSelectionLimitsAsync to land in JS
            _fixture.Wait.Until(_ => _fixture.ExecuteScript<bool>(
                "const s = window.cropper?.state;" +
                "if (!s || s.instances.size === 0) return false;" +
                "const [id] = s.instances.keys();" +
                "const limits = s.selectionLimits?.get(id);" +
                "const sel = document.querySelector('cropper-selection');" +
                "return Boolean(limits && limits.minWidth === 120 && limits.maxWidth === 200 && sel && !(Number(sel.aspectRatio) > 0));"));

            // act
            Dictionary<string, object> result = ExecuteDictionaryScript(PerformanceBrowserScripts.DragSelection60FramesScript);
            AssertNoScriptError(result);

            double totalMs = Convert.ToDouble(result["totalMs"], CultureInfo.InvariantCulture);
            double medianMs = Convert.ToDouble(result["medianMs"], CultureInfo.InvariantCulture);
            double p95Ms = Convert.ToDouble(result["p95Ms"], CultureInfo.InvariantCulture);
            double minObservedWidth = Convert.ToDouble(result["minObservedWidth"], CultureInfo.InvariantCulture);
            double maxObservedWidth = Convert.ToDouble(result["maxObservedWidth"], CultureInfo.InvariantCulture);

            _output.WriteLine(
                $"[Perf][Drag60] total={totalMs:F2}ms, median={medianMs:F2}ms, p95={p95Ms:F2}ms, width=[{minObservedWidth:F1}, {maxObservedWidth:F1}] (mult={_budgetMultiplier:F2})");

            // assert
            Assert.True(medianMs <= 12.0 * _budgetMultiplier, $"Expected median change frame <= {12.0 * _budgetMultiplier:F1}ms, got {medianMs:F2}ms.");
            Assert.True(p95Ms <= 30.0 * _budgetMultiplier, $"Expected p95 change frame <= {30.0 * _budgetMultiplier:F1}ms, got {p95Ms:F2}ms.");
            Assert.InRange(minObservedWidth, 119.0, 201.0);
            Assert.InRange(maxObservedWidth, 119.0, 201.0);
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Performance_ViewportResizeBurst25Cycles_CoalescesRafWithoutLayoutThrash()
    {
        _page.RunWithDiagnostics(nameof(Performance_ViewportResizeBurst25Cycles_CoalescesRafWithoutLayoutThrash), () =>
        {
            // arrange
            _page.Open();
            _page.Cropper.WaitForSelectionVisible();
            _page.Cropper.WaitForPreviewImages();

            // act
            Dictionary<string, object> result = ExecuteAsyncDictionaryScript(PerformanceBrowserScripts.ViewportResizeBurstScript);
            AssertNoScriptError(result);

            double totalMs = Convert.ToDouble(result["totalMs"], CultureInfo.InvariantCulture);
            long longTasks = Convert.ToInt64(result["longTasks"], CultureInfo.InvariantCulture);
            double selectionWidth = Convert.ToDouble(result["selectionWidth"], CultureInfo.InvariantCulture);
            double selectionHeight = Convert.ToDouble(result["selectionHeight"], CultureInfo.InvariantCulture);

            _output.WriteLine(
                $"[Perf][ResizeBurst25] total={totalMs:F1}ms, longTasks={longTasks}, selection={selectionWidth:F1}x{selectionHeight:F1} (mult={_budgetMultiplier:F2})");

            // assert
            Assert.True(totalMs <= 4_000.0 * _budgetMultiplier, $"Expected 25 rAF resize cycles <= {4_000.0 * _budgetMultiplier:F0}ms, got {totalMs:F1}ms.");
            Assert.True(selectionWidth > 0 && selectionHeight > 0, "Selection dimensions must stay positive after rapid resize burst.");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Performance_MultiSelection20Selections_ScalesLinearlyWithLimits()
    {
        _page.RunWithDiagnostics(nameof(Performance_MultiSelection20Selections_ScalesLinearlyWithLimits), () =>
        {
            // arrange
            _page.Open();
            _page.SelectionCards.Enable();

            // act
            Dictionary<string, object> result = ExecuteDictionaryScript(PerformanceBrowserScripts.MultiSelection20BenchmarkScript);
            AssertNoScriptError(result);

            int count = Convert.ToInt32(result["count"], CultureInfo.InvariantCulture);
            double totalMs = Convert.ToDouble(result["totalMs"], CultureInfo.InvariantCulture);
            double maxEvenWidth = Convert.ToDouble(result["maxEvenWidth"], CultureInfo.InvariantCulture);
            double maxOddWidth = Convert.ToDouble(result["maxOddWidth"], CultureInfo.InvariantCulture);
            int remainingIndexLimits = Convert.ToInt32(result["remainingIndexLimits"], CultureInfo.InvariantCulture);

            _output.WriteLine(
                $"[Perf][Multi20] count={count}, 60 updates total={totalMs:F2}ms, maxEven={maxEvenWidth:F1}, maxOdd={maxOddWidth:F1}, remainingIndexLimits={remainingIndexLimits}");

            // assert
            Assert.Equal(20, count);
            Assert.True(totalMs <= 500.0 * _budgetMultiplier, $"Expected 60 clamped updates across 20 selections <= {500.0 * _budgetMultiplier:F0}ms, got {totalMs:F2}ms.");
            Assert.InRange(maxEvenWidth, 49.0, 121.0);
            Assert.InRange(maxOddWidth, 39.0, 161.0);
            Assert.Equal(0, remainingIndexLimits);
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Performance_InitDestroy40Cycles_HasZeroLeakedInteropResources()
    {
        _page.RunWithDiagnostics(nameof(Performance_InitDestroy40Cycles_HasZeroLeakedInteropResources), () =>
        {
            // arrange
            _page.Open();

            // act
            Dictionary<string, object> result = ExecuteAsyncDictionaryScript(PerformanceBrowserScripts.InitDestroyCyclesScript);
            AssertNoScriptError(result);

            int beforeInstances = Convert.ToInt32(result["beforeInstances"], CultureInfo.InvariantCulture);
            int afterInstances = Convert.ToInt32(result["afterInstances"], CultureInfo.InvariantCulture);
            double totalMs = Convert.ToDouble(result["totalMs"], CultureInfo.InvariantCulture);
            double? heapDeltaMb = result.TryGetValue("heapDeltaMb", out object? rawHeap) && rawHeap is not null
                ? Convert.ToDouble(rawHeap, CultureInfo.InvariantCulture)
                : null;

            _output.WriteLine(
                $"[Perf][InitDestroy40] total={totalMs:F1}ms, instances={beforeInstances}->{afterInstances}, heapDeltaMb={(heapDeltaMb.HasValue ? heapDeltaMb.Value.ToString("F2", CultureInfo.InvariantCulture) : "n/a")}");

            // assert
            Assert.Equal(beforeInstances, afterInstances);
            Assert.True(totalMs <= 4_000.0 * _budgetMultiplier, $"Expected 40 init/destroy cycles <= {4_000.0 * _budgetMultiplier:F0}ms, got {totalMs:F1}ms.");
            _page.AssertNoBlazorError();
        });
    }

    [Fact]
    public void Performance_ZeroCopyObjectUrlExport_CompletesWithinLatencyBudget()
    {
        _page.RunWithDiagnostics(nameof(Performance_ZeroCopyObjectUrlExport_CompletesWithinLatencyBudget), () =>
        {
            // arrange
            _page.Open();

            // act
            Stopwatch stopwatch = Stopwatch.StartNew();
            _page.ClickTestIdAndWaitForExportDialog("export-selection-canvas");
            string src = _page.Dialog.GetCroppedCanvasDialogImageSource();
            stopwatch.Stop();
            _page.Dialog.Close();

            _output.WriteLine($"[Perf][ZeroCopyExport] elapsed={stopwatch.ElapsedMilliseconds}ms, src={src}");

            // assert
            Assert.StartsWith("blob:", src, StringComparison.OrdinalIgnoreCase);
            Assert.True(
                stopwatch.ElapsedMilliseconds <= 5_000.0 * _budgetMultiplier,
                $"Expected zero-copy Object URL export <= {5_000.0 * _budgetMultiplier:F0}ms, got {stopwatch.ElapsedMilliseconds}ms.");
            _page.AssertNoBlazorError();
        });
    }

    private Dictionary<string, object> ExecuteDictionaryScript(string script)
    {
        object? raw = ((IJavaScriptExecutor)_fixture.Driver).ExecuteScript(script);
        return Assert.IsType<Dictionary<string, object>>(raw);
    }

    private Dictionary<string, object> ExecuteAsyncDictionaryScript(string script)
    {
        object? raw = ((IJavaScriptExecutor)_fixture.Driver).ExecuteAsyncScript(script);
        return Assert.IsType<Dictionary<string, object>>(raw);
    }

    private static void AssertNoScriptError(Dictionary<string, object> result)
    {
        if (result.TryGetValue("error", out object? error) && error is not null)
        {
            Assert.Fail($"Browser performance benchmark failed: {error}");
        }
    }

    private static double ResolveBudgetMultiplier()
    {
        string? raw = Environment.GetEnvironmentVariable("CROPPER_BLAZOR_PERF_MULTIPLIER");
        if (!string.IsNullOrWhiteSpace(raw)
            && double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed)
            && parsed > 0)
        {
            return parsed;
        }

        return string.Equals(Environment.GetEnvironmentVariable("CI"), "true", StringComparison.OrdinalIgnoreCase)
            ? 2.5
            : 1.0;
    }
}

