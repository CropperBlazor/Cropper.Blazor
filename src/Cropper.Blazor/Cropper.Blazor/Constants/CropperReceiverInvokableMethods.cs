namespace Cropper.Blazor.Constants
{
    /// <summary>
    /// Centralized <see cref="Microsoft.JSInterop.JSInvokableAttribute"/> method names used by Cropper.Blazor receivers.
    /// </summary>
    internal static class CropperReceiverInvokableMethods
    {
        public const string ReceiveImageChunk = "ReceiveImageChunk";
        public const string CompleteImageTransfer = "CompleteImageTransfer";
        public const string CompleteImageTransferWithChunk = "CompleteImageTransferWithChunk";
        public const string HandleImageProcessingError = "HandleImageProcessingError";
        public const string ReceiveCanvasReference = "ReceiveCanvasReference";
        public const string HandleCanvasProcessingError = "HandleCanvasProcessingError";
    }
}

