using Cropper.Blazor.Events;
using Cropper.Blazor.Events.CropEndEvent;
using Cropper.Blazor.Events.CropEvent;
using Cropper.Blazor.Events.CropMoveEvent;
using Cropper.Blazor.Events.CropReadyEvent;
using Cropper.Blazor.Events.CropStartEvent;
using Cropper.Blazor.Events.ZoomEvent;

namespace Cropper.Blazor.Base
{
    /// <summary>
    /// Provides the metadata of a ICropperComponentBase.
    /// </summary>
    public interface ICropperComponentBase
    {
        /// <summary>
        /// This event fires when the canvas (image wrapper) or the crop box changes.
        /// </summary>
        /// <remarks>
        ///  <para>
        ///   In Cropper.js v2, the <c>ready</c> event fires first when <c>image.$ready()</c> resolves,
        ///   and the <c>crop</c> event fires after <c>ready</c>.
        ///  </para>
        ///  <para>
        ///   Any initial <c>data</c> option is applied prior to event registration and does not trigger an extra <c>crop</c> event before <c>ready</c>.
        ///  </para>
        /// </remarks>
        /// <param name="jSEventData">The <see cref="JSEventData{CropEvent}"/>.</param>
        void CropperIsCropped(JSEventData<CropEvent> jSEventData);

        /// <summary>
        /// This event fires when the canvas (image wrapper) or the crop box stops changing.
        /// </summary>
        /// <param name="jSEventData">The <see cref="JSEventData{CropEndEvent}"/>.</param>
        void CropperIsEnded(JSEventData<CropEndEvent> jSEventData);

        /// <summary>
        /// This event fires when the canvas (image wrapper) or the crop box is changing.
        /// </summary>
        /// <param name="jSEventData">The <see cref="JSEventData{CropMoveEvent}"/>.</param>
        void CropperIsMoved(JSEventData<CropMoveEvent> jSEventData);

        /// <summary>
        /// This event fires when the canvas (image wrapper) or the crop box starts to change.
        /// </summary>
        /// <param name="jSEventData">The <see cref="JSEventData{CropStartEvent}"/>.</param>
        void CropperIsStarted(JSEventData<CropStartEvent> jSEventData);

        /// <summary>
        /// This event fires when a cropper instance starts to zoom in or zoom out its canvas (image wrapper).
        /// </summary>
        /// <param name="jSEventData">The <see cref="JSEventData{ZoomEvent}"/>.</param>
        void CropperIsZoomed(JSEventData<ZoomEvent> jSEventData);

        /// <summary>
        /// This event fires when the target image has been loaded and the cropper instance is ready for operating.
        /// </summary>
        /// <param name="jSEventData">The <see cref="JSEventData{CropReadyEvent}"/>.</param>
        void IsReady(JSEventData<CropReadyEvent> jSEventData);
    }
}
