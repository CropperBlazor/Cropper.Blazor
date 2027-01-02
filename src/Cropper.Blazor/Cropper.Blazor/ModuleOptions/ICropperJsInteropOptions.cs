namespace Cropper.Blazor.ModuleOptions
{
    /// <summary>
    /// Contains cropper JavaScript interop options.
    /// </summary>
    public interface ICropperJsInteropOptions
    {
        /// <summary>
        /// Represents an internal (default) path to cropper js interop module.
        /// </summary>
        public string DefaultInternalPathToCropperModule { get; set; }

        /// <summary>
        /// Represents state regarding using global path to cropper js interop module instead of internal (default).
        /// </summary>
        public bool IsActiveGlobalPath { get; set; }

        /// <summary>
        /// Represents a global (conclusive) path to cropper js interop module.
        /// </summary>
        public string GlobalPathToCropperModule { get; set; }

        /// <summary>
        /// Represents state regarding resolving the internal module path relative to <c>NavigationManager.BaseUri</c>
        /// (including any virtual application subdirectory path) instead of only the root host name.
        /// </summary>
        public bool IsActiveBaseUri { get; set; }
    }
}
