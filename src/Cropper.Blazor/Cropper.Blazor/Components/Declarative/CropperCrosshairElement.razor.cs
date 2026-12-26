namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Declarative configuration component for the Cropper.js v2 <c>&lt;cropper-crosshair&gt;</c> element
    /// inside a <see cref="CropperComponent"/> or nested within a <see cref="CropperSelectionElement"/>.
    /// </summary>
    /// <remarks>
    /// Populates <see cref="Models.CrosshairElementOptions"/> on the enclosing <see cref="CropperSelectionElement"/> when nested,
    /// or on the parent <see cref="CropperComponent"/> otherwise, without rendering DOM markup.
    /// </remarks>
    public partial class CropperCrosshairElement : CropperDeclarativeElementBase
    {
    }
}
