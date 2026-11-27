using System.Collections;

namespace Cropper.Blazor.IntegrationTests;

public sealed class ExamplePageRoutes : IEnumerable<object[]>
{
    private static readonly string[] Routes =
    [
        "/examples/cropperusage",
        "/examples/viewmodes",
        "/examples/preview",
        "/examples/dimensions",
        "/examples/aspectratio",
        "/examples/zooming",
        "/examples/cropping",
        "/examples/replacing",
        "/examples/rebuild"
    ];

    public IEnumerator<object[]> GetEnumerator()
    {
        foreach (string route in Routes)
        {
            yield return [route];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

public sealed class ApiPageRoutes : IEnumerable<object[]>
{
    private static readonly string[] Contracts =
    [
        "CropperComponent",
        "CroppedCanvasReceiver",
        "ImageReceiver",
        "ImageUrlReceiver",
        "CropperImageFit",
        "DragMode",
        "CropperComponentType",
        "CropperData",
        "ImageData",
        "ContainerData",
        "CanvasData",
        "CropBoxData",
        "JSEventData",
        "CroppedCanvas",
        "ActionEvent",
        "ImageSmoothingQuality",
        "Options",
        "GetCroppedCanvasOptions",
        "SetCropBoxDataOptions",
        "SetCanvasDataOptions",
        "SetDataOptions",
        "CropEndEvent",
        "CropMoveEvent",
        "CropStartEvent",
        "CropReadyEvent",
        "ZoomEvent",
        "CropEvent",
        "ImageProcessingException",
        "IUrlImageInterop"
    ];

    public IEnumerator<object[]> GetEnumerator()
    {
        yield return ["/api", "Cropper Component API"];

        foreach (string contract in Contracts)
        {
            yield return ["/api/" + contract, contract];
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
