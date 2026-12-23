namespace Cropper.Blazor.Constants
{
    /// <summary>
    /// Centralized <see cref="Microsoft.JSInterop.JSInvokableAttribute"/> method names used by <see cref="Components.CropperComponent"/>.
    /// </summary>
    internal static class CropperComponentInvokableMethods
    {
        public const string CropperIsCroped = "CropperIsCroped";
        public const string CropperIsEnded = "CropperIsEnded";
        public const string CropperIsMoved = "CropperIsMoved";
        public const string CropperIsStarted = "CropperIsStarted";
        public const string CropperIsZoomed = "CropperIsZoomed";
        public const string IsReady = "IsReady";
    }
}
