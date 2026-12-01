namespace Cropper.Blazor.Constants
{
    /// <summary>
    /// Centralized validation and error messages used across Cropper.Blazor interop services and components.
    /// </summary>
    internal static class CropperErrorMessages
    {
        public const string InvalidMaximumReceiveChunkSize = "Chunk size must be greater than 0 bytes when specified.";
        public const string InvalidFileIndex = "File index must be non-negative.";
        public const string InvalidSelectionIndex = "Selection index must be non-negative.";
        public const string InvalidImageQualityFormat = "The given number should be between 0 and 1 for indicating the image quality, but found {0}.";
        public const string InvalidChannelCapacity = "Channel capacity must be greater than 0.";
    }
}

