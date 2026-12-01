namespace Cropper.Blazor.Constants
{
    /// <summary>
    /// Centralized JavaScript interop function identifiers invoked by Cropper.Blazor services.
    /// </summary>
    internal static class CropperJsInteropMethods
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
        public const string SetAspectRatio = "cropper.setAspectRatio";
        public const string SetCanvasData = "cropper.setCanvasData";
        public const string SetCropBoxData = "cropper.setCropBoxData";
        public const string SetData = "cropper.setData";
        public const string SetDragMode = "cropper.setDragMode";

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

        // Queries & background exports
        public const string GetCanvasData = "cropper.getCanvasData";
        public const string GetContainerData = "cropper.getContainerData";
        public const string GetCropBoxData = "cropper.getCropBoxData";
        public const string GetData = "cropper.getData";
        public const string GetImageData = "cropper.getImageData";
        public const string GetCroppedCanvasInBackground = "cropper.getCroppedCanvasInBackground";
        public const string GetSelectionCanvasInBackground = "cropper.getSelectionCanvasInBackground";
        public const string GetSelectionCanvasByIndexInBackground = "cropper.getSelectionCanvasByIndexInBackground";
        public const string SendCanvasInChunks = "cropper.sendCanvasInChunks";
        public const string SendCanvasObjectUrlInBackground = "cropper.sendCanvasObjectUrlInBackground";
        public const string SendImageInChunks = "cropper.sendImageInChunks";
        public const string SendCroppedCanvasObjectUrlInBackground = "cropper.sendCroppedCanvasObjectUrlInBackground";
        public const string SendSelectionCanvasObjectUrlInBackground = "cropper.sendSelectionCanvasObjectUrlInBackground";
        public const string SendSelectionCanvasObjectUrlByIndexInBackground = "cropper.sendSelectionCanvasObjectUrlByIndexInBackground";

        // Selection commands
        public const string GetSelectionsData = "cropper.getSelectionsData";
        public const string ResetSelection = "cropper.resetSelection";
        public const string CenterSelection = "cropper.centerSelection";
        public const string ClearSelection = "cropper.clearSelection";
        public const string MoveSelectionTo = "cropper.moveSelectionTo";
        public const string ChangeSelection = "cropper.changeSelection";
        public const string CreateSelection = "cropper.createSelection";
        public const string RemoveSelectionByIndex = "cropper.removeSelectionByIndex";
        public const string ChangeSelectionByIndex = "cropper.changeSelectionByIndex";
        public const string SetSelectionShapeByIndex = "cropper.setSelectionShapeByIndex";
        public const string GetSelectionCount = "cropper.getSelectionCount";

        // Viewer commands
        public const string InitializeViewer = "cropper.initializeViewer";

        // URL image helper methods
        public const string GetImageUsingStreamingInBackground = "cropperUrlImageHelper.getImageUsingStreamingInBackground";
        public const string GetImageFromInputElementInBackground = "cropperUrlImageHelper.getImageFromInputElementInBackground";
        public const string RevokeObjectUrl = "cropperUrlImageHelper.revokeObjectUrl";
        public const string RevokeObjectUrlFromElement = "cropperUrlImageHelper.revokeObjectUrlFromElement";
    }
}

