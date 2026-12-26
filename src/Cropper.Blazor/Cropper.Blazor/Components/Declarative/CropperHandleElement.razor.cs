namespace Cropper.Blazor.Components
{
    /// <summary>
    /// Declarative configuration component for a Cropper.js v2 <c>&lt;cropper-handle&gt;</c> element
    /// inside a <see cref="CropperComponent"/> or nested within a <see cref="CropperSelectionElement"/>.
    /// </summary>
    /// <remarks>
    /// Populates <see cref="Models.HandleElementOptions"/> for the selection move handle when nested inside
    /// <see cref="CropperSelectionElement"/> or when <see cref="Target"/> is <see cref="CropperHandleElementTarget.Move"/>,
    /// and for the plain canvas handle when <see cref="Target"/> is <see cref="CropperHandleElementTarget.Plain"/>.
    /// </remarks>
    public partial class CropperHandleElement : CropperDeclarativeElementBase
    {
    }
}
