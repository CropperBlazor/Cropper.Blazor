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
        public const string ConflictingModulePathOptions = "IsActiveGlobalPath and IsActiveBaseUri cannot both be enabled at the same time.";
        public const string EmptyGlobalPathToCropperModule = "GlobalPathToCropperModule must be non-empty when IsActiveGlobalPath is enabled.";
        public const string EmptyDefaultInternalPathToCropperModule = "DefaultInternalPathToCropperModule must be non-empty.";
        public const string CropperJsInteropNotRegistered = "ICropperJsInterop is not registered in the service container. Call services.AddCropper() during application startup.";
        public const string PreviewEmptyElementReference = "'Preview' must not contain an empty Reference element.";
        public const string PreviewEmptyOrWhitespaceString = "'Preview' should be not an empty or include white spaces in the string.";
        public const string PreviewCollectionContainsEmptyElementReference = "'Preview' must not contain an empty Reference element in the ElementReference collection.";
        public const string PreviewEmptyElementReferenceCollection = "'Preview' should be not an empty collection of ElementReference.";
        public const string PreviewUnsupportedTypeFormat = "'Preview' is only available for string, ElementReference, IEnumerable<ElementReference> types, but found '{0}' type.";
        public const string UnableToConvertTokenType = "Unable to convert token type {0} to {1}.";
        public const string UnableToConvertValue = "Unable to convert value '{0}' to {1}.";
        public const string InvalidDataUrlPatternFormat = "Could not parse '{0}' as '\"data:(?<type>.+?),(?<data>.+)\"' data URL pattern.";
        public const string InvalidTransformMatrix = "Transformation matrix must contain exactly 6 elements.";
        public const string NonFiniteTransformValue = "Transformation matrix values must be finite numbers.";
        public const string InvalidInitialCoverage = "Initial coverage must be greater than 0 and less than or equal to 1.";
        public const string InvalidPolygonPoints = "Polygon points must contain an even number of coordinates with at least 3 vertices (6 values).";
    }
}

