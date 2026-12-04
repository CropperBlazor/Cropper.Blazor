namespace Cropper.Blazor.Constants
{
    /// <summary>
    /// Shared default values and protocol constants used across Cropper.Blazor interop services and receivers.
    /// </summary>
    internal static class CropperInteropDefaults
    {
        /// <summary>
        /// URI scheme prefix identifying browser Object URLs (<c>blob:</c>).
        /// </summary>
        public const string BlobUrlPrefix = "blob:";

        /// <summary>
        /// Runtime type name used to detect Blazor Server's SignalR-backed JavaScript runtime.
        /// </summary>
        public const string RemoteJsRuntimeTypeName = "RemoteJSRuntime";

        /// <summary>
        /// Default maximum receive chunk size (30 KB) automatically applied on Blazor Server
        /// so JS-to-.NET chunked frames remain safely below SignalR's default 32 KB message limit.
        /// </summary>
        public const int DefaultBlazorServerMaximumReceiveChunkSize = 30720;

        /// <summary>
        /// Default maximum allowed file size (500 KB) for <see cref="Microsoft.AspNetCore.Components.Forms.IBrowserFile.OpenReadStream"/>.
        /// </summary>
        public const long DefaultMaxAllowedFileSize = 512000L;

        /// <summary>
        /// Default MIME type for cropped canvas exports.
        /// </summary>
        public const string DefaultImageMimeType = "image/png";

        /// <summary>
        /// Default image encoder quality (maximum quality).
        /// </summary>
        public const float DefaultImageQuality = 1f;

        /// <summary>
        /// Minimum allowed encoder quality value.
        /// </summary>
        public const float MinimumImageQuality = 0f;

        /// <summary>
        /// Maximum allowed encoder quality value.
        /// </summary>
        public const float MaximumImageQuality = 1f;

        /// <summary>
        /// Default zero-based file index when reading from an HTML file input element.
        /// </summary>
        public const int DefaultFileIndex = 0;

        /// <summary>
        /// Default bounded channel capacity for <see cref="Components.ImageReceiver"/> to enforce
        /// end-to-end backpressure across JavaScript, SignalR, and .NET consumers.
        /// </summary>
        public const int DefaultImageReceiverChannelCapacity = 32;
    }
}

