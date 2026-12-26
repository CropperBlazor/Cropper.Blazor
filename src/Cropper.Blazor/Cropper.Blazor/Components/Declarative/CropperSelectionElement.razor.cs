namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Declarative configuration component for a Cropper.js v2 <c>&lt;cropper-selection&gt;</c> element
    /// inside a <see cref="CropperComponent"/>.
    /// </summary>
    /// <remarks>
    /// Registers <see cref="Models.SelectionElementOptions"/> with the parent <see cref="CropperComponent"/> and
    /// optionally cascades itself to nested <see cref="CropperGridElement"/>, <see cref="CropperCrosshairElement"/>,
    /// <see cref="CropperHandleElement"/>, and <see cref="CropperResizeHandleElement"/> children.
    /// </remarks>
    public partial class CropperSelectionElement : CropperDeclarativeElementBase
    {
    }
}
