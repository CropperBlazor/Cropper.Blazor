namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Declarative configuration component for the Cropper.js v2 resize <c>&lt;cropper-handle&gt;</c> elements
    /// inside a <see cref="CropperComponent"/> or nested within a <see cref="CropperSelectionElement"/>.
    /// </summary>
    /// <remarks>
    /// Populates <see cref="Models.ResizeHandleElementOptions"/> on the enclosing <see cref="CropperSelectionElement"/> when nested,
    /// or on the parent <see cref="CropperComponent"/> otherwise, without rendering DOM markup.
    /// </remarks>
    public partial class CropperResizeHandleElement : CropperDeclarativeElementBase
    {
    }
}
