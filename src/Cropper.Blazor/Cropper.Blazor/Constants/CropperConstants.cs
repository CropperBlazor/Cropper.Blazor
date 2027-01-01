namespace Cropper.Blazor.Constants
{
    /// <summary>
    /// Unified compile-time constants facade grouping domain constants across protocol, presets, and DOM events.
    /// Individual domain classes (<see cref="CropperInteropDefaults"/>, <see cref="CropperJsInteropMethods"/>,
    /// <see cref="CropperDomEvents"/>, <see cref="CropperErrorMessages"/>, <see cref="CropperComponentInvokableMethods"/>,
    /// and <see cref="CropperReceiverInvokableMethods"/>) remain directly accessible.
    /// </summary>
    internal static class CropperConstants
    {
        public static class Protocol
        {
            public const string BlobUrlPrefix = CropperInteropDefaults.BlobUrlPrefix;
            public const string DefaultImageMimeType = CropperInteropDefaults.DefaultImageMimeType;
            public const float DefaultImageQuality = CropperInteropDefaults.DefaultImageQuality;
            public const int DefaultBlazorServerMaximumReceiveChunkSize = CropperInteropDefaults.DefaultBlazorServerMaximumReceiveChunkSize;
            public const long DefaultMaxAllowedFileSize = CropperInteropDefaults.DefaultMaxAllowedFileSize;
            public const int DefaultImageReceiverChannelCapacity = CropperInteropDefaults.DefaultImageReceiverChannelCapacity;
        }

        public static class Presets
        {
            public const string CircularBorderRadius = CropperInteropDefaults.CircularBorderRadius;
            public const int MinPolygonCoordinateCount = CropperInteropDefaults.MinPolygonCoordinateCount;
            public const int CoordinatePairStride = CropperInteropDefaults.CoordinatePairStride;
        }

        public static class Events
        {
            public const string Action = CropperDomEvents.Action;
            public const string ActionStart = CropperDomEvents.ActionStart;
            public const string ActionMove = CropperDomEvents.ActionMove;
            public const string ActionEnd = CropperDomEvents.ActionEnd;
            public const string Change = CropperDomEvents.Change;
            public const string Transform = CropperDomEvents.Transform;
        }
    }
}
