using Cropper.Blazor.Models;
using Microsoft.AspNetCore.Components;

namespace Cropper.Blazor.Client.Components.Demo;

public partial class CropperDemoCroppedImageQuality
{
    [Parameter]
    public string CroppedImageMimeType { get; set; } = "image/jpeg";

    [Parameter]
    public string CroppedImageFillColor { get; set; } = "transparent";

    [Parameter]
    public double CroppedImageQuality { get; set; }

    [Parameter]
    public ImageSmoothingQuality CroppedImageSmoothingQuality { get; set; }

    [Parameter]
    public decimal? CroppedImageMinimumWidth { get; set; }

    [Parameter]
    public decimal? CroppedImageMaximumWidth { get; set; }

    [Parameter]
    public decimal? CroppedImageMinimumHeight { get; set; }

    [Parameter]
    public decimal? CroppedImageMaximumHeight { get; set; }

    [Parameter]
    public EventCallback<string> CroppedImageMimeTypeChanged { get; set; }

    [Parameter]
    public EventCallback<string> CroppedImageFillColorChanged { get; set; }

    [Parameter]
    public EventCallback<double> CroppedImageQualityChanged { get; set; }

    [Parameter]
    public EventCallback<ImageSmoothingQuality> CroppedImageSmoothingQualityChanged { get; set; }

    [Parameter]
    public EventCallback<decimal?> CroppedImageMinimumWidthChanged { get; set; }

    [Parameter]
    public EventCallback<decimal?> CroppedImageMaximumWidthChanged { get; set; }

    [Parameter]
    public EventCallback<decimal?> CroppedImageMinimumHeightChanged { get; set; }

    [Parameter]
    public EventCallback<decimal?> CroppedImageMaximumHeightChanged { get; set; }
}
