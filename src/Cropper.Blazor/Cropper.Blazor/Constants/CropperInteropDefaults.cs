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

        /// <summary>
        /// CSS angle unit suffix for degree rotations (<c>deg</c>).
        /// </summary>
        public const string DegreeUnit = "deg";

        /// <summary>
        /// Explicit HTML attribute value emitted for <see langword="false"/> nullable boolean parameters on Cropper.js custom elements.
        /// </summary>
        public const string BooleanFalseAttributeValue = "false";

        /// <summary>
        /// Default CSS inset attribute value (<c>"auto"</c>) for Cropper.js v2 <c>min-inset</c> and <c>max-inset</c> attributes.
        /// </summary>
        public const string InsetAuto = "auto";

        /// <summary>
        /// Default internal static web asset path to the Cropper.Blazor JavaScript interop module.
        /// </summary>
        public const string DefaultInternalPathToCropperModule = "_content/Cropper.Blazor/cropperJsInterop.min.js";

        /// <summary>
        /// Default fill color for alpha values in the output cropped canvas.
        /// </summary>
        public const string DefaultFillColor = "transparent";

        /// <summary>
        /// Default automatic cropping area percentage when initializing the cropper.
        /// </summary>
        public static readonly decimal DefaultAutoCropArea = 0.5m;

        /// <summary>
        /// Default initial coverage ratio for the circular and square avatar presets.
        /// </summary>
        public const decimal DefaultCircularAvatarCoverage = 0.8m;

        /// <summary>
        /// Square 1:1 aspect ratio used by avatar presets.
        /// </summary>
        public static readonly decimal SquareAspectRatio = 1m;

        /// <summary>
        /// Exclusive lower bound for selection coverage ratios.
        /// </summary>
        public static readonly decimal MinCoverageExclusive = 0m;

        /// <summary>
        /// Inclusive upper bound for selection coverage ratios.
        /// </summary>
        public static readonly decimal MaxCoverageInclusive = 1m;

        /// <summary>
        /// CSS border-radius value used to style circular selections and shades.
        /// </summary>
        public const string CircularBorderRadius = "50%";

        /// <summary>
        /// Minimum coordinate count for a valid 2D polygon (at least 3 vertices = 6 values).
        /// </summary>
        public const int MinPolygonCoordinateCount = 6;

        /// <summary>
        /// Coordinate pair stride (<c>x, y</c>) when iterating flat polygon point arrays.
        /// </summary>
        public const int CoordinatePairStride = 2;

        /// <summary>
        /// Default zoom ratio applied when zooming by mouse wheel.
        /// </summary>
        public static readonly decimal DefaultWheelZoomRatio = 0.1m;

        /// <summary>
        /// Default row count for Cropper.js v2 <c>&lt;cropper-grid&gt;</c> elements.
        /// </summary>
        public static readonly decimal DefaultGridRows = 3m;

        /// <summary>
        /// Default column count for Cropper.js v2 <c>&lt;cropper-grid&gt;</c> elements.
        /// </summary>
        public static readonly decimal DefaultGridColumns = 3m;

        /// <summary>
        /// Default correlation identifier included with cropper JavaScript events.
        /// </summary>
        public const string DefaultCorrelationId = "Cropper.Blazor";

        /// <summary>
        /// Default minimum dimension (width or height) for canvas and crop box constraints.
        /// </summary>
        public static readonly decimal DefaultMinDimension = 0;

        /// <summary>
        /// Sentinel version value indicating a viewer or state version has not yet been initialized.
        /// </summary>
        public const int UninitializedVersion = -1;

        /// <summary>
        /// Atomic state flag value indicating an inactive (not canceled / not disposed) state.
        /// </summary>
        public const int StateInactive = 0;

        /// <summary>
        /// Atomic state flag value indicating an active (canceled / disposed) state.
        /// </summary>
        public const int StateActive = 1;

        /// <summary>
        /// Expected element count for a 2D affine transformation matrix (<c>[a, b, c, d, e, f]</c>).
        /// </summary>
        public const int AffineMatrixLength = 6;
    }
}

