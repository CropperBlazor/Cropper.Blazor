using Cropper.Blazor.Components;
using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Components.Demo;

public partial class CropperDemoAdvancedSelections
{
    [Parameter]
    public bool IsEnabled { get; set; }

    [Parameter]
    public IReadOnlyList<CropperSelectionData> SelectionItems { get; set; } = [];

    [Parameter]
    public CropperState CropperState { get; set; } = null!;

    [Parameter]
    public int ActiveSelectionVersion { get; set; }

    [Parameter]
    public int MinimumSelectionCount { get; set; }

    [Parameter]
    public int MaximumSelectionCount { get; set; }

    [Parameter]
    public int AdvancedFigureLineWidth { get; set; }

    [Parameter]
    public string AdvancedFigureColor { get; set; } = string.Empty;

    [Parameter]
    public string AdvancedFigureBackgroundColor { get; set; } = string.Empty;

    [Parameter]
    public decimal AdvancedFigureBackgroundAlpha { get; set; }

    [Parameter]
    public EventCallback AllowAdvancedSelectionFigures { get; set; }

    [Parameter]
    public EventCallback CreateAdvancedMultipleSelectionFigures { get; set; }

    [Parameter]
    public EventCallback AddSingleSelectionFigure { get; set; }

    [Parameter]
    public EventCallback AddFiveSelectionFigures { get; set; }

    [Parameter]
    public EventCallback RefreshSelectionItems { get; set; }

    [Parameter]
    public EventCallback<int> RemoveSelection { get; set; }

    [Parameter]
    public EventCallback<int> SetMinimumSelectionCount { get; set; }

    [Parameter]
    public EventCallback<int> SetMaximumSelectionCount { get; set; }

    [Parameter]
    public EventCallback<int> AdvancedFigureLineWidthChanged { get; set; }

    [Parameter]
    public EventCallback<string> AdvancedFigureColorChanged { get; set; }

    [Parameter]
    public EventCallback<string> AdvancedFigureBackgroundColorChanged { get; set; }

    [Parameter]
    public EventCallback<decimal> AdvancedFigureBackgroundAlphaChanged { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, decimal OffsetX, decimal OffsetY)> MoveSelection { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, decimal Width, decimal Height)> ResizeSelection { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, string? Shape)> SetSelectionFigure { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, string? Shape)> ExportSelectionInBackground { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, decimal? Value)> SetSelectionMinimumWidth { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, decimal? Value)> SetSelectionMaximumWidth { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, decimal? Value)> SetSelectionMinimumHeight { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, decimal? Value)> SetSelectionMaximumHeight { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, decimal? Value)> SetSelectionMinimumAspectRatio { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, decimal? Value)> SetSelectionMaximumAspectRatio { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, decimal? AspectRatio)> SetSelectionAspectRatio { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, decimal Scale)> ZoomSelection { get; set; }

    [Parameter]
    public EventCallback<(int SelectionIndex, bool Zoomable)> SetSelectionZoomable { get; set; }

    [Parameter]
    public EventCallback<int> ResetSelectionOverrides { get; set; }

    [Parameter]
    public EventCallback ResetAllSelectionOverrides { get; set; }

    [Parameter]
    public bool HasAnySelectionOverrides { get; set; }

    [Parameter]
    public Func<int, CropperDemoSelectionLimitSettings> GetSelectionLimits { get; set; } = _ => new CropperDemoSelectionLimitSettings();
}
