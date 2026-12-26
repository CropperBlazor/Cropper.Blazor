namespace Cropper.Blazor.Client.Components.Demo;

public sealed class CropperDemoSelectionLimitSettings
{
    public decimal? AspectRatioOverride { get; set; }

    public decimal? MinimumWidth { get; set; }

    public decimal? MaximumWidth { get; set; }

    public decimal? MinimumHeight { get; set; }

    public decimal? MaximumHeight { get; set; }

    public decimal? MinimumAspectRatio { get; set; }

    public decimal? MaximumAspectRatio { get; set; }

    public bool? ZoomableOverride { get; set; }

    public bool HasAnyOverride =>
        AspectRatioOverride.HasValue
        || MinimumWidth is > 0m
        || MaximumWidth is > 0m
        || MinimumHeight is > 0m
        || MaximumHeight is > 0m
        || MinimumAspectRatio is > 0m
        || MaximumAspectRatio is > 0m
        || ZoomableOverride.HasValue;

    public void Reset()
    {
        AspectRatioOverride = null;
        MinimumWidth = null;
        MaximumWidth = null;
        MinimumHeight = null;
        MaximumHeight = null;
        MinimumAspectRatio = null;
        MaximumAspectRatio = null;
        ZoomableOverride = null;
    }
}
