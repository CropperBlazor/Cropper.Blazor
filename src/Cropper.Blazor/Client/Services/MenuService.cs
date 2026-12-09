using Cropper.Blazor.Client.Models;

namespace Cropper.Blazor.Client.Services
{
    public interface IMenuService
    {
        //Menu sections
        IEnumerable<DocsLink> DocsLinkExamples { get; }
        IEnumerable<DocsLink> DocsLinkApi { get; }
    }

    /// <summary>
    /// The aim of this class is to add new items to NavMenu
    /// </summary>
    public class MenuService : IMenuService
    {
        private static readonly IReadOnlyList<DocsLink> Examples =
        [
            new() {Title = "Basic Usage", Href = "examples/cropperusage"},
            new() {Title = "View Modes", Href = "examples/viewmodes"},
            new() {Title = "Preview", Href = "examples/preview"},
            new() {Title = "Crop Box Dimensions", Href = "examples/dimensions"},
            new() {Title = "Aspect Ratio", Href = "examples/aspectratio"},
            new() {Title = "Zooming", Href = "examples/zooming"},
            new() {Title = "Cropping", Href = "examples/cropping"},
            new() {Title = "Replacing", Href = "examples/replacing"},
            new() {Title = "Rebuild cropper", Href = "examples/rebuild"},
            new() {Title = "Elements", Href = "examples/elements"},
            new() {Title = "Multi-Selection", Href = "examples/multiselection"},
            new() {Title = "Transforms & Commands", Href = "examples/transforms"},
            new() {Title = "Events & Multi-Instance", Href = "examples/events"}
        ];

        private static readonly IReadOnlyList<DocsLink> Api =
        [
            new() {Title = "CropperComponent", Href = "api"},
            new() {Title = "CropperViewer", Href = "api/CropperViewer"},
            new() {Title = "CropperState", Href = "api/CropperState"},
            new() {Title = "CroppedCanvasReceiver", Href = "api/CroppedCanvasReceiver"},
            new() {Title = "ImageReceiver", Href = "api/ImageReceiver"},
            new() {Group = "Elements", Title = "CropperCanvas", Href = "api/CropperCanvas"},
            new() {Group = "Elements", Title = "CropperImage", Href = "api/CropperImage"},
            new() {Group = "Elements", Title = "CropperSelection", Href = "api/CropperSelection"},
            new() {Group = "Elements", Title = "CropperShade", Href = "api/CropperShade"},
            new() {Group = "Elements", Title = "CropperHandle", Href = "api/CropperHandle"},
            new() {Group = "Elements", Title = "CropperGrid", Href = "api/CropperGrid"},
            new() {Group = "Elements", Title = "CropperCrosshair", Href = "api/CropperCrosshair"},
            new() {Group = "Elements", Title = "CropperCanvasElement", Href = "api/CropperCanvasElement"},
            new() {Group = "Elements", Title = "CropperImageElement", Href = "api/CropperImageElement"},
            new() {Group = "Elements", Title = "CropperSelectionElement", Href = "api/CropperSelectionElement"},
            new() {Group = "Elements", Title = "CropperShadeElement", Href = "api/CropperShadeElement"},
            new() {Group = "Elements", Title = "CropperHandleElement", Href = "api/CropperHandleElement"},
            new() {Group = "Elements", Title = "CropperResizeHandleElement", Href = "api/CropperResizeHandleElement"},
            new() {Group = "Elements", Title = "CropperGridElement", Href = "api/CropperGridElement"},
            new() {Group = "Elements", Title = "CropperCrosshairElement", Href = "api/CropperCrosshairElement"},
            new() {Group = "Data", Title = "CropperImageFit", Href = "api/CropperImageFit"},
            new() {Group = "Data", Title = "CropperViewerResize", Href = "api/CropperViewerResize"},
            new() {Group = "Data", Title = "CropperAction", Href = "api/CropperAction"},
            new() {Group = "Data", Title = "CropperHandleElementTarget", Href = "api/CropperHandleElementTarget"},
            new() {Group = "Data", Title = "DragMode", Href = "api/DragMode"},
            new() {Group = "Data", Title = "CropperComponentType", Href = "api/CropperComponentType"},
            new() {Group = "Data", Title = "CropperData", Href = "api/CropperData"},
            new() {Group = "Data", Title = "CropperSelectionData", Href = "api/CropperSelectionData"},
            new() {Group = "Data", Title = "ImageData", Href = "api/ImageData"},
            new() {Group = "Data", Title = "ContainerData", Href = "api/ContainerData"},
            new() {Group = "Data", Title = "CanvasData", Href = "api/CanvasData"},
            new() {Group = "Data", Title = "CropBoxData", Href = "api/CropBoxData"},
            new() {Group = "Data", Title = "JSEventData", Href = "api/JSEventData"},
            new() {Group = "Data", Title = "OriginalEvent", Href = "api/OriginalEvent"},
            new() {Group = "Data", Title = "CroppedCanvas", Href = "api/CroppedCanvas"},
            new() {Group = "Data", Title = "ActionEvent", Href = "api/ActionEvent"},
            new() {Group = "Data", Title = "ImageSmoothingQuality", Href = "api/ImageSmoothingQuality"},
            new() {Group = "Options", Title = "Options", Href = "api/Options"},
            new() {Group = "Options", Title = "CanvasElementOptions", Href = "api/CanvasElementOptions"},
            new() {Group = "Options", Title = "ImageElementOptions", Href = "api/ImageElementOptions"},
            new() {Group = "Options", Title = "SelectionElementOptions", Href = "api/SelectionElementOptions"},
            new() {Group = "Options", Title = "ShadeElementOptions", Href = "api/ShadeElementOptions"},
            new() {Group = "Options", Title = "HandleElementOptions", Href = "api/HandleElementOptions"},
            new() {Group = "Options", Title = "ResizeHandleElementOptions", Href = "api/ResizeHandleElementOptions"},
            new() {Group = "Options", Title = "GridElementOptions", Href = "api/GridElementOptions"},
            new() {Group = "Options", Title = "CrosshairElementOptions", Href = "api/CrosshairElementOptions"},
            new() {Group = "Options", Title = "ViewerElementOptions", Href = "api/ViewerElementOptions"},
            new() {Group = "Options", Title = "GetCroppedCanvasOptions", Href = "api/GetCroppedCanvasOptions"},
            new() {Group = "Options", Title = "SetCropBoxDataOptions", Href = "api/SetCropBoxDataOptions"},
            new() {Group = "Options", Title = "SetCanvasDataOptions", Href = "api/SetCanvasDataOptions"},
            new() {Group = "Options", Title = "SetDataOptions", Href = "api/SetDataOptions"},
            new() {Group = "Options", Title = "CropperJsInteropOptions", Href = "api/CropperJsInteropOptions"},
            new() {Group = "Options", Title = "ICropperJsInteropOptions", Href = "api/ICropperJsInteropOptions"},
            new() {Group = "Events", Title = "CropEndEvent", Href = "api/CropEndEvent"},
            new() {Group = "Events", Title = "CropMoveEvent", Href = "api/CropMoveEvent"},
            new() {Group = "Events", Title = "CropStartEvent", Href = "api/CropStartEvent"},
            new() {Group = "Events", Title = "CropReadyEvent", Href = "api/CropReadyEvent"},
            new() {Group = "Events", Title = "ZoomEvent", Href = "api/ZoomEvent"},
            new() {Group = "Events", Title = "CropEvent", Href = "api/CropEvent"},
            new() {Group = "Events", Title = "CropperCanvasActionEvent", Href = "api/CropperCanvasActionEvent"},
            new() {Group = "Events", Title = "CropperImageTransformEvent", Href = "api/CropperImageTransformEvent"},
            new() {Group = "Events", Title = "CropperSelectionChangeEvent", Href = "api/CropperSelectionChangeEvent"},
            new() {Group = "Exceptions", Title = "ImageProcessingException", Href = "api/ImageProcessingException"},
            new() {Group = "Helpers", Title = "IUrlImageInterop", Href = "api/IUrlImageInterop"},
            new() {Group = "Helpers", Title = "DataUrlDecoder", Href = "api/DataUrlDecoder"},
            new() {Group = "Helpers", Title = "EnumExtensions", Href = "api/EnumExtensions"},
            new() {Group = "Helpers", Title = "ServiceCollectionExtensions", Href = "api/ServiceCollectionExtensions"}
        ];

        /// <summary>
        /// Examples menu links
        /// </summary>
        public IEnumerable<DocsLink> DocsLinkExamples => Examples;

        public IEnumerable<DocsLink> DocsLinkApi => Api;
    }
}
