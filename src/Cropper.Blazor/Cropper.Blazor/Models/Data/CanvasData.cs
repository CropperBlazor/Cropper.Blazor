namespace Cropper.Blazor.Models
{
    /// <summary>
    /// Contains cropper image wrapper (canvas) position and size data.
    /// </summary>
    public class CanvasData
    {
        /// <summary>
        /// The offset left of the image wrapper relative to the cropper container.
        /// </summary>
        public decimal Left { get; set; }

        /// <summary>
        /// The offset top of the image wrapper relative to the cropper container.
        /// </summary>
        public decimal Top { get; set; }

        /// <summary>
        /// The rendered width of the image wrapper.
        /// </summary>
        public decimal Width { get; set; }

        /// <summary>
        /// The rendered height of the image wrapper.
        /// </summary>
        public decimal Height { get; set; }

        /// <summary>
        /// The natural width of the underlying image (read only).
        /// </summary>
        public decimal NaturalWidth { get; set; }

        /// <summary>
        /// The natural height of the underlying image (read only).
        /// </summary>
        public decimal NaturalHeight { get; set; }
    }
}
