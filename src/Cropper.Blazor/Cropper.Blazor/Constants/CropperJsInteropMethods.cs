namespace Cropper.Blazor.Constants
{
    /// <summary>
    /// Centralized JavaScript interop function identifiers invoked by Cropper.Blazor services.
    /// </summary>
    internal static partial class CropperJsInteropMethods
    {
        public const string ImportModule = "import";

        // Core cropper lifecycle & canvas/data commands
        public const string InitCropper = "cropper.initCropper";
        public const string Clear = "cropper.clear";
        public const string Crop = "cropper.crop";
        public const string Destroy = "cropper.destroy";
        public const string Disable = "cropper.disable";
        public const string Enable = "cropper.enable";
        public const string Reset = "cropper.reset";
        public const string SetAction = "cropper.setAction";
        public const string SetAspectRatio = "cropper.setAspectRatio";
        public const string SetCanvasData = "cropper.setCanvasData";
        public const string SetCropBoxData = "cropper.setCropBoxData";
        public const string SetData = "cropper.setData";
        public const string SetDragMode = "cropper.setDragMode";
        public const string ChangeShade = "cropper.changeShade";
        public const string ResetShade = "cropper.resetShade";
        public const string RenderShade = "cropper.renderShade";

        // Image commands & background replacement
        public const string Move = "cropper.move";
        public const string MoveTo = "cropper.moveTo";
        public const string Center = "cropper.center";
        public const string Replace = "cropper.replace";
        public const string ReplaceImageInBackground = "cropper.replaceImageInBackground";
        public const string ReplaceImageFromInputElementInBackground = "cropper.replaceImageFromInputElementInBackground";
        public const string Rotate = "cropper.rotate";
        public const string RotateTo = "cropper.rotateTo";
        public const string Scale = "cropper.scale";
        public const string ScaleX = "cropper.scaleX";
        public const string ScaleY = "cropper.scaleY";
        public const string Zoom = "cropper.zoom";
        public const string ZoomTo = "cropper.zoomTo";
        public const string SetZoomLimits = "cropper.setZoomLimits";
        public const string Skew = "cropper.skew";
        public const string Translate = "cropper.translate";
        public const string Transform = "cropper.transform";
        public const string SetTransform = "cropper.setTransform";
        public const string GetTransform = "cropper.getTransform";
        public const string ResetTransform = "cropper.resetTransform";

        // Queries & background exports
        public const string GetCanvasData = "cropper.getCanvasData";
        public const string GetContainerData = "cropper.getContainerData";
        public const string GetCropBoxData = "cropper.getCropBoxData";
        public const string GetData = "cropper.getData";
        public const string GetImageData = "cropper.getImageData";
        public const string GetCanvasInBackground = "cropper.getCanvasInBackground";
        public const string GetCroppedCanvasInBackground = "cropper.getCroppedCanvasInBackground";
        public const string GetSelectionCanvasInBackground = "cropper.getSelectionCanvasInBackground";
        public const string GetSelectionCanvasByIndexInBackground = "cropper.getSelectionCanvasByIndexInBackground";
        public const string SendCanvasInChunks = "cropper.sendCanvasInChunks";
        public const string SendCanvasObjectUrlInBackground = "cropper.sendCanvasObjectUrlInBackground";
        public const string SendFullCanvasObjectUrlInBackground = "cropper.sendFullCanvasObjectUrlInBackground";
        public const string SendImageInChunks = "cropper.sendImageInChunks";
        public const string SendCroppedCanvasObjectUrlInBackground = "cropper.sendCroppedCanvasObjectUrlInBackground";
        public const string SendSelectionCanvasObjectUrlInBackground = "cropper.sendSelectionCanvasObjectUrlInBackground";
        public const string SendSelectionCanvasObjectUrlByIndexInBackground = "cropper.sendSelectionCanvasObjectUrlByIndexInBackground";

        // Selection commands
        public const string GetSelectionsData = "cropper.getSelectionsData";
        public const string ResetSelection = "cropper.resetSelection";
        public const string CenterSelection = "cropper.centerSelection";
        public const string ClearSelection = "cropper.clearSelection";
        public const string RenderSelection = "cropper.renderSelection";
        public const string MoveSelection = "cropper.moveSelection";
        public const string MoveSelectionTo = "cropper.moveSelectionTo";
        public const string ResizeSelection = "cropper.resizeSelection";
        public const string ZoomSelection = "cropper.zoomSelection";
        public const string ZoomSelectionByIndex = "cropper.zoomSelectionByIndex";
        public const string ChangeSelection = "cropper.changeSelection";
        public const string CreateSelection = "cropper.createSelection";
        public const string RemoveSelectionByIndex = "cropper.removeSelectionByIndex";
        public const string ChangeSelectionByIndex = "cropper.changeSelectionByIndex";
        public const string SetSelectionAspectRatioByIndex = "cropper.setSelectionAspectRatioByIndex";
        public const string SetSelectionZoomableByIndex = "cropper.setSelectionZoomableByIndex";
        public const string SetSelectionLimits = "cropper.setSelectionLimits";
        public const string SetSelectionLimitsByIndex = "cropper.setSelectionLimitsByIndex";
        public const string SetSelectionShape = "cropper.setSelectionShape";
        public const string SetSelectionShapeByIndex = "cropper.setSelectionShapeByIndex";
        public const string GetSelectionCount = "cropper.getSelectionCount";

        // Viewer commands
        public const string InitializeViewer = "cropper.initializeViewer";
        public const string SyncStandaloneViewer = "cropper.syncStandaloneViewer";
        public const string UnobserveViewerResize = "cropper.unobserveViewerResize";
    }
}
