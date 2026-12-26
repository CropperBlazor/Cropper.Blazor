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
        "/examples/rebuild",
        "/examples/elements",
        "/examples/multiselection",
        "/examples/transforms",
        "/examples/events"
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
        "CropperViewer",
        "CropperState",
        "CroppedCanvasReceiver",
        "ImageReceiver",
        "CropperCanvas",
        "CropperImage",
        "CropperSelection",
        "CropperShade",
        "CropperHandle",
        "CropperGrid",
        "CropperCrosshair",
        "CropperCanvasElement",
        "CropperImageElement",
        "CropperSelectionElement",
        "CropperShadeElement",
        "CropperHandleElement",
        "CropperResizeHandleElement",
        "CropperGridElement",
        "CropperCrosshairElement",
        "CropperImageFit",
        "CropperViewerResize",
        "CropperAction",
        "CropperHandleElementTarget",
        "DragMode",
        "CropperComponentType",
        "CropperData",
        "CropperSelectionData",
        "ImageData",
        "ContainerData",
        "CanvasData",
        "CropBoxData",
        "JSEventData",
        "OriginalEvent",
        "CroppedCanvas",
        "ActionEvent",
        "ImageSmoothingQuality",
        "Options",
        "CanvasElementOptions",
        "ImageElementOptions",
        "SelectionElementOptions",
        "ShadeElementOptions",
        "HandleElementOptions",
        "ResizeHandleElementOptions",
        "GridElementOptions",
        "CrosshairElementOptions",
        "ViewerElementOptions",
        "GetCroppedCanvasOptions",
        "SetCropBoxDataOptions",
        "SetCanvasDataOptions",
        "SetDataOptions",
        "CropperJsInteropOptions",
        "ICropperJsInteropOptions",
        "CropEndEvent",
        "CropMoveEvent",
        "CropStartEvent",
        "CropReadyEvent",
        "ZoomEvent",
        "CropEvent",
        "CropperCanvasActionEvent",
        "CropperImageTransformEvent",
        "CropperSelectionChangeEvent",
        "ImageProcessingException",
        "ICropperJsInterop",
        "IUrlImageInterop",
        "IBaseJsInterop",
        "DataUrlDecoder",
        "EnumExtensions",
        "ServiceCollectionExtensions"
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
